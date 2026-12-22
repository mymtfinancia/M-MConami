# Guardado SQL de ficha y solicitud de crédito

El guardado de [Cliente/Home/Edit](../../taurus_cm/Areas/Cliente/Views/Home/Edit.cshtml) envía un JSON tipado por una de las tres rutas existentes de [HomeController](../../taurus_cm/Areas/Cliente/Controllers/HomeController.cs). El [acceso a datos](../../taurus_cm/DataAccess/Cliente/ClienteGuardadoDataAccess.cs) invoca `Cliente.GuardarFichaYSolicitud` con Dapper, `@Datos nvarchar(max)` y el identificador del usuario autenticado como parámetro independiente. El formulario incluye el token antifalsificación. [El JavaScript](../../taurus_cm/wwwroot/Areas/Cliente/Home/edit.js) envía el guardado de inmediato y vuelve a habilitar los botones si falla.

## Alcance y decisiones

- El procedimiento guarda datos generales, cónyuge, solicitud, fiador, negocio, garantías, referencias, consulta crediticia y geolocalización opcional en el alta. Los cambios participan en una transacción. La fecha de auditoría se obtiene en SQL Server.
- El acceso se valida con `Core.PermisosUsuario_V` y el recurso activo que abre el flujo. El alta general usa Cliente nuevo, la ficha usa Buscar y las variantes usan los recursos de prospecciones, représtamo o reestructuración. Una edición general de solicitud pendiente también puede ingresar desde su bandeja. Se comprueba el alcance por promotor, sucursal o sucursales regionales asignadas, el promotor de destino y la relación entre cliente y solicitud. La autorización comprueba la asignación al recurso sin exigir `PuedeEditar` de forma general.
- Se conservan las llamadas a `Credito.PostCreateCredito`, `Credito.CambiarPromotor` y `Credito.SincronizarDesembolsosDelDia`. La clasificación final sigue a cargo de `Credito.PostCreateCredito`. La sincronización compartida sigue revisando su ventana de 30 días y mantiene su manejo interno de errores. El guardado aborta si la sincronización deja la transacción en estado irrecuperable.
- Una lista vacía de garantías o CDR conserva los registros existentes. Una lista vacía de referencias los elimina de la solicitud editada. Los campos que pertenecen al flujo de aprobación, como los comentarios y la fecha de desembolso solicitada, conservan sus valores al editar desde esta pantalla.
- La tabla `Cliente.GuardadoFichaSolicitud` registra la clave de guardado de cada formulario confirmado y sus identificadores. Reenviar el mismo JSON desde esa pantalla devuelve el resultado anterior. Reusar la clave con datos distintos después de confirmar el guardado devuelve HTTP 409. La pantalla emite la notificación de alta una vez al recibir la confirmación cuando la empresa la tiene habilitada, incluso si esa confirmación llega tras un reintento.
- El script crea un índice por `IdCliente` en `Cliente.DatosConyugue` si no existe uno equivalente. En desarrollo, la tabla tenía aproximadamente 10 476 filas y solo tenía la clave por `Id`. Esto permite buscar el cónyuge por cliente durante la operación.
- Los adjuntos, el guardado de fiador desde Estado de Cuenta y las lecturas existentes conservan sus puntos de entrada. La consulta externa a CDR sigue siendo una operación de integración separada.

## Aplicación del script

1. En una base aislada con los objetos vigentes de SACPRO, SQL Server 2017 o posterior y compatibilidad 130 o superior, ejecutar manualmente [guardar-ficha-y-solicitud.sql](../../sql/Cliente/guardar-ficha-y-solicitud.sql). El script crea primero la tabla de reintentos y el índice auxiliar, y luego crea o actualiza el procedimiento. Requiere los tres procedimientos de crédito anteriores, la vista de permisos y las tablas de los esquemas `Cliente`, `Credito` y `Core`.
2. Verificar que la identidad de la aplicación tenga permiso de ejecución sobre `Cliente.GuardarFichaYSolicitud`. Desplegar la aplicación después del script, ya que las tres rutas web usan el nuevo contrato.
3. Ejecutar las pruebas manuales con datos sintéticos y destinos controlados. El entorno habitual inicia un servicio de cola de WhatsApp, por lo que la prueba debe usar configuración de desarrollo y una base de prueba aislada.

## Verificación

Se contrastaron en desarrollo los tipos de las columnas, relaciones, índices, recursos y definiciones de los procedimientos dependientes mediante consultas de solo lectura. Se compiló `taurus_cm.sln` con `dotnet build .\taurus_cm.sln --no-restore -m:1`. Se comprobó el JavaScript con Node.js y un formulario simulado para alta, nueva solicitud, edición y ficha. La comprobación cubrió fechas ISO, importes con separadores de miles, token antifalsificación en la solicitud y recuperación ante errores. Se verificó el contrato de datos con Newtonsoft.Json, System.Text.Json y Dapper. Con la aplicación iniciada sin acceso a un servidor SQL, las tres rutas de guardado redirigieron al inicio de sesión cuando se invocaron sin autenticar. ScriptDom validó la sintaxis de los lotes de SQL en modo T-SQL 150.

### Pruebas manuales confirmadas

| Caso | Resultado observado |
| --- | --- |
| Alta directa de cliente y solicitud | Satisfactoria según la prueba del usuario. Una consulta de solo lectura en desarrollo confirmó la ficha, la solicitud clasificada como `NUEVO` y su registro de guardado para el identificador `15387_47600`. |
| Edición de un crédito existente | Satisfactoria según la prueba del usuario. |
| Creación de un représtamo | Satisfactoria según la prueba del usuario. |
| Edición por un usuario sin el cliente asignado | La captura de `ActualizarCliente` muestra `success: false` y el mensaje «El promotor seleccionado está fuera de su alcance». |

### Pruebas pendientes

| Caso | Resultado esperado |
| --- | --- |
| Alta desde prospección, cédula duplicada y geolocalización | Confirmar el guardado desde prospección. Una cédula duplicada devuelve HTTP 409. Con geolocalización habilitada, las coordenadas quedan asociadas al cliente nuevo. |
| Ficha sin solicitud y efectos de la edición | La ficha guarda datos de cliente y cónyuge sin insertar una solicitud. Verificar la reasignación en cartera y cobros y la sincronización de desembolsos. |
| Reestructuración | Se crea una solicitud para el cliente existente y se conserva la clasificación que determina `Credito.PostCreateCredito`. |
| Garantías, CDR y referencias | Verificar varias filas y listas vacías. El guardado conserva garantías y CDR ante una lista vacía y limpia referencias ante una lista vacía. |
| Variantes de permisos | Confirmar el guardado de un usuario dentro de su alcance con acceso al recurso y sin `PuedeEditar`. Comprobar HTTP 403 para ausencia de acceso al recurso, solicitud de otro cliente o promotor de destino fuera de alcance. |
| Reintento, concurrencia y reversión | Repetir el POST de un formulario con la misma clave y JSON devuelve los mismos identificadores. Ejecutar dos altas concurrentes para la misma cédula y verificar que solo se confirma una. En la copia aislada, provocar un error controlado después de la primera escritura y comprobar que se revierten las escrituras relacionadas y la clave de guardado. |
| Latencia y bloqueos | Comparar el tiempo del POST y la duración SQL con el flujo anterior usando datos equivalentes y varias repeticiones por operación. Medir la sincronización de desembolsos y observar la concurrencia entre ediciones, porque esa dependencia compartida participa en la transacción. |

### Medición antes y después

En `Conami_Desarrollo`, Query Store estaba desactivado al consultar y el perfil de solo lectura carece de permiso para leer las estadísticas de ejecución del servidor. Los registros de `Cliente.GuardadoFichaSolicitud` tienen fecha de confirmación, sin duración. La comparación requiere repetir las pruebas con el código anterior del commit `b9780584` y con el código migrado.

Se preparó y compiló una copia separada de `b9780584` sin archivos de configuración de entorno. Para iniciarla, usar desde su carpeta `taurus_cm` el comando `dotnet run --no-build --no-launch-profile` con la configuración de desarrollo y la conexión de prueba suministradas por el entorno.

1. Usar una copia de desarrollo equivalente para cada versión, con el mismo usuario, sucursal, datos de partida, servidor y configuración de prueba. Para medir la migración completa, partir de un respaldo previo y aplicar el script solo a la copia de la versión nueva. Si solo hay un respaldo posterior, usarlo para ambas versiones y dejar constancia de que la versión anterior también se beneficia del índice nuevo. Usar cuentas y cédulas sintéticas y mantener desactivados los envíos a destinatarios reales.
2. En **Red** de DevTools, activar **Conservar registro**. Al guardar, medir la duración en milisegundos del POST `CrearCliente`, `ActualizarCliente` o `CrearSolicitud`. Registrar también **Waiting (TTFB)** si interesa identificar el tiempo hasta el primer byte. Incluye red y procesamiento del servidor. El POST excluye los dos segundos que la versión anterior esperaba antes del envío, por lo que esa reducción de la espera visible se informa aparte. [Referencia de Red en Microsoft Edge](https://learn.microsoft.com/en-us/microsoft-edge/devtools/network/reference)
3. Hacer dos guardados de calentamiento y luego diez exitosos por operación y versión. Usar cédulas distintas para altas y clientes de prueba equivalentes para représtamos. En edición, usar solicitudes del mismo estado y el mismo número de referencias, garantías y filas CDR. Conservar el código HTTP y confirmar `success: true` en cada muestra. Los reintentos y errores se anotan aparte.
4. Registrar `escenario,version,duracion_ms,ttfb_ms,http,success`. Calcular la mediana por escenario y versión. El ahorro en ms es la mediana anterior menos la nueva. La reducción porcentual es el ahorro dividido entre la mediana anterior, multiplicado por 100. Con al menos 30 mediciones por grupo, comparar también el percentil 95. El CSV compartido puede contener solo esas columnas.

Si se necesita aislar el costo de SQL, pedir al administrador que mida en la copia de desarrollo las llamadas SQL de cada POST y reporte su duración agregada. En la versión migrada, una ejecución de `Cliente.GuardarFichaYSolicitud` incluye sus procedimientos internos. Medir también `Credito.SincronizarDesembolsosDelDia` por separado para diagnosticar la edición, sin sumar su duración de nuevo a la del procedimiento exterior.

### Reintento y concurrencia

En la sesión de prueba, guardar un formulario válido y usar **Copiar como fetch** sobre el POST en **Red**. En la consola del mismo sitio, reutilizar los dos argumentos de ese `fetch` como `url` y `opciones` en el fragmento siguiente. Mantener la sesión y el token antifalsificación. No compartir el contenido copiado de la solicitud. [Referencia de Red en Microsoft Edge](https://learn.microsoft.com/en-us/microsoft-edge/devtools/network/reference)

```javascript
const original = JSON.parse(opciones.body);

const enviarGuardado = async (datos) => {
    const respuesta = await fetch(url, {
        ...opciones,
        body: JSON.stringify(datos)
    });
    return { http: respuesta.status, ...await respuesta.json() };
};
```

- **Reintento después de confirmar.** Ejecutar `await enviarGuardado(original)`. Debe devolver HTTP 200, `reintento: true` y los mismos identificadores. Cambiar un valor editable con la misma clave debe devolver HTTP 409. La tabla de guardados debe tener una sola fila por usuario y clave.
- **Dos solicitudes simultáneas con la misma clave.** A partir de un POST `CrearCliente` de prueba, preparar `datos` con una nueva cédula sintética válida, ausente en la base, y una clave nueva en `datos.solicitudGuardado`. Ejecutar `await Promise.all([enviarGuardado(datos), enviarGuardado(datos)])`. Se espera una confirmación nueva y un reintento con los mismos identificadores, con una sola ficha, una sola solicitud y una fila de guardado.
- **Dos altas simultáneas con la misma cédula y claves distintas.** Preparar otro par de cuerpos JSON con la misma cédula sintética válida, aún ausente, y un GUID distinto en cada `solicitudGuardado`. Lanzarlos juntos con `Promise.all`. Se espera un guardado confirmado y un HTTP 409 por cédula duplicada. Contar las fichas y solicitudes de prueba para comprobar que solo se creó una de cada una.

### Reversión

1. En una solicitud sintética que ya tenga garantías, tomar una lectura inicial de la ficha, solicitud, fiador, negocio y garantías. Copiar su POST válido `ActualizarCliente` y preparar un nuevo cuerpo con otra clave `solicitudGuardado`.
2. Cambiar `cliente.ExperienciaCredito` a una marca de prueba. En `credito.Garantias`, enviar una garantía con descripción de prueba, `ValorCliente: "10000000000.00"` y `ValorInstitucion: "1.00"`. El cliente y la solicitud se actualizan y las garantías anteriores se eliminan de forma provisional antes de que SQL Server intente convertir el importe a `decimal(12,2)`. En desarrollo se confirmó con un `SELECT` sintético que ese importe produce desbordamiento.
3. Ejecutar manualmente el POST y comprobar HTTP 500. Mediante lecturas, verificar que se conservaron los valores previos de la ficha y solicitud, que las garantías anteriores siguen presentes y que no hay una fila para la clave fallida en `Cliente.GuardadoFichaSolicitud`. Corregir el importe y repetir con esa misma clave si también se quiere confirmar que el error no consumió la clave de guardado.

Para comprobar las pruebas por SQL, usar el valor de la cédula sintética y las claves copiadas del JSON como parámetros. Para la reversión, comparar los valores de la ficha y solicitud y los IDs e importes de las garantías antes y después del POST.

```sql
SELECT c.Id AS IdCliente, s.Id AS IdSolicitud, s.TipoCredito
FROM Cliente.DatosGeneralesCliente AS c
LEFT JOIN Credito.SolicitudCredito AS s ON s.IdCliente = c.Id
WHERE c.Cedula = @CedulaPrueba;

SELECT SolicitudGuardado, IdCliente, IdSolicitud, CreadoEn
FROM Cliente.GuardadoFichaSolicitud
WHERE SolicitudGuardado IN (@ClavePrueba1, @ClavePrueba2);
```

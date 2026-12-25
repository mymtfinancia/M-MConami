# Información financiera de la solicitud de crédito

## Objetivo y alcance

Capturar los datos económicos y patrimoniales del cliente desde la pantalla de creación y edición de solicitudes de crédito. La captura y los totales financieros aprobados se conservan por solicitud. Los demás indicadores financieros y la evaluación de capacidad de pago corresponden a un desarrollo posterior.

Las cuatro subsecciones aprobadas son:

- Estacionalidad de las ventas diarias. Monto habitual normal, alto y bajo. Cada día tiene una única clasificación, incluido el día cerrado, o queda sin información.
- Ventas y costo de ventas mensual. Lista editable de productos o servicios, cantidad mensual, precio unitario y costo unitario.
- Frecuencia de compras. Tres importes mensuales en córdobas, correspondientes a contado, crédito y consignación.
- Información financiera del cliente. Once conceptos de activos, nueve de pasivos, ocho ingresos y nueve egresos de captura directa, con descripción de otros egresos.

## Implementación

- Sección y fila dinámica en [Edit.cshtml](../../taurus_cm/Areas/Cliente/Views/Home/Edit.cshtml), [_InformacionFinanciera.cshtml](../../taurus_cm/Areas/Cliente/Views/Home/_InformacionFinanciera.cshtml) y [_DetalleVentaFinanciera.cshtml](../../taurus_cm/Areas/Cliente/Views/Home/_DetalleVentaFinanciera.cshtml).
- [edit.js](../../taurus_cm/wwwroot/Areas/Cliente/Home/edit.js) incorpora los campos al mismo envío JSON del botón Guardar registro y permite modificar el detalle de productos.
- [InformacionFinancieraInput.cs](../../taurus_cm/Models/Cliente/InformacionFinancieraInput.cs) y [GuardarClienteRequest.cs](../../taurus_cm/Models/Cliente/GuardarClienteRequest.cs) definen el contrato tipado y las validaciones.
- [ClienteGuardadoDataAccess](../../taurus_cm/DataAccess/Cliente/ClienteGuardadoDataAccess.cs) utiliza el procedimiento de consulta y el procedimiento transaccional ya existente para recuperar y persistir la captura.
- [HomeController](../../taurus_cm/Areas/Cliente/Controllers/HomeController.cs) carga la información previamente registrada y deniega el acceso cuando el procedimiento de consulta determina que el usuario carece de permiso o alcance.

Los valores faltantes se conservan como NULL. Los montos declarados en cero se guardan como cero. Los montos y cantidades admiten valores decimales no negativos de dos posiciones decimales. Se requiere el concepto de una fila de ventas ingresada y una descripción cuando otros egresos supera cero.

Las nuevas solicitudes, incluidos représtamos y reestructuraciones, empiezan con la captura financiera vacía; la actualización de la ficha general (u_ficha) no muestra esta sección.

## Base de datos e instalación

Ejecutar manualmente, primero en una base de prueba aislada, en este orden:

1. [informacion-financiera.sql](../../sql/Cliente/informacion-financiera.sql). Crea Credito.InformacionFinanciera, Credito.EstacionalidadVentas, Credito.FrecuenciaCompras y Credito.DetalleVentasMensuales, y el procedimiento Credito.ObtenerInformacionFinanciera.
2. [guardar-ficha-y-solicitud.sql](../../sql/Cliente/guardar-ficha-y-solicitud.sql). Actualiza Cliente.GuardarFichaYSolicitud para incluir la nueva captura antes de confirmar la transacción existente. Requiere que los scripts anteriores de la ficha ya estén aplicados.

La clave foránea de cada tabla referencia Credito.SolicitudCredito.Id. Las tres tablas de captura fija tienen como máximo una fila por solicitud; el detalle admite varias filas ordenadas. Los reintentos usan el mismo identificador y huella de la operación existente. El contrato anterior permite omitir la captura financiera sin sobrescribir los datos guardados.

## Verificaciones

- Se confirmó mediante el acceso SQL de solo lectura que la solicitud tiene clave primaria Id de tipo int.
- La solución compiló correctamente con `dotnet build .\taurus_cm.sln -m:1 -nr:false -p:UseSharedCompilation=false`. La comprobación final sin restauración también terminó con cero errores y advertencias del proyecto.
- Se verificó la sintaxis con `node --check` y se probaron las funciones JavaScript de captura con un DOM simulado. Se confirmó la distinción entre cero y vacío, el día cerrado, los importes mensuales, la lista de productos y el rechazo de filas y otros egresos sin descripción.
- Se revisó el diff con `git diff --check`.
- La instalación y las comprobaciones de escritura siguen pendientes de ejecución manual en la base de prueba.

Casos de prueba manuales después de la instalación:

1. Crear una solicitud con datos de las cuatro subsecciones, incluyendo montos cero, celdas vacías, días cerrados y varios productos. Reabrir y verificar cada valor.
2. Editar una solicitud existente, modificar importes y días, agregar y eliminar filas. Guardar y comprobar la recuperación del detalle, incluida la eliminación de todas las filas.
3. Abrir una solicitud anterior sin captura financiera, guardar una captura parcial y verificar que los datos históricos de otras solicitudes permanecen disponibles.
4. Reintentar el mismo envío y comprobar que no se crea una segunda solicitud ni aparecen duplicados en las tablas nuevas.
5. Crear un représtamo y una reestructuración. Verificar que las cuatro subsecciones comienzan vacías y quedan relacionadas con las solicitudes nuevas.
6. Intentar ingresar cantidades negativas, más de dos decimales, una fila de ventas con importes sin descripción y otros egresos positivos sin descripción. Confirmar las validaciones.
7. Consultar y guardar con un promotor autorizado. Repetir con otro promotor fuera de alcance, una sucursal no asignada y un usuario sin permiso. Confirmar la denegación.
8. Actualizar exclusivamente la ficha general y confirmar que la captura de la solicitud permanece disponible al reabrirla.

La navegación y las pruebas con datos reales dependen de aplicar los scripts en el entorno de prueba.

## Ajuste de la presentación móvil

La revisión de la solicitud 15350_47601 mostró que las tablas de estacionalidad y ventas reducían demasiado el ancho de los campos en teléfonos.

- En la estacionalidad se conservan los tres importes diarios y se muestra un selector independiente por día en dispositivos con pantalla pequeña. La matriz original sigue disponible en escritorio y ambos controles se sincronizan.
- Cada producto o servicio aparece como una ficha con sus campos y etiquetas en móviles, manteniendo el detalle en tabla en escritorio. En pantallas de hasta 575 px, los campos se muestran en una columna.
- El estilo se encuentra en [home.css](../../taurus_cm/wwwroot/Areas/Cliente/Home/home.css) y se incorpora una versión automática del archivo en la vista para actualizar la caché del navegador.

Se comprobó la compilación, la sintaxis JavaScript y la sincronización bidireccional de las clasificaciones de los días con un DOM simulado. Está pendiente contrastar el tamaño visual en el teléfono con la solicitud indicada.

## Totales financieros persistidos

Se amplió la captura con los nueve resultados solicitados y los dos conceptos derivados que alimentan los ingresos y egresos. Todos se presentan como campos de solo lectura dentro de los grupos correspondientes.

| Campo | Regla de cálculo |
| --- | --- |
| Ventas mensuales del negocio | Suma de cantidad mensual por precio unitario, redondeada por producto a dos decimales. |
| Compras mensuales de mercadería | Suma de los tres montos mensuales de contado, crédito y consignación. |
| Total activos | Suma de los once activos. |
| Total ingresos | Ventas mensuales del negocio más los otros ingresos. |
| Total pasivos | Suma de los nueve pasivos. |
| Total egresos | Compras mensuales de mercadería más los otros egresos. |
| Resultado | Total ingresos menos total egresos. |
| Cuota proyectada mensual | Cuota calculada por el factor mensual aprobado. |
| Disponibilidad / resultado real | Resultado menos cuota proyectada mensual. |
| Capital | Total activos menos total pasivos. |
| Total pasivo + capital | Total pasivos más capital. |

Los factores mensuales siguen la convención de Credito.SP_CalcularCuota, confirmada en desarrollo y aprobada para esta tarea. Diario usa los días de crédito, semanal multiplica por cuatro, catorcenal y quincenal por dos y mensual por uno. Si no existe una cuota o modalidad válida, quedan vacíos la cuota proyectada y la disponibilidad. Los demás totales consideran los importes sin capturar como cero, preservando los valores NULL originales de la ficha. Los resultados pueden ser negativos.

[edit.js](../../taurus_cm/wwwroot/Areas/Cliente/Home/edit.js) calcula los importes en centavos enteros para la vista previa. El guardado transmite los datos capturados y no incluye los campos calculados. SQL Server recalcula los once importes con aritmética decimal y los guarda en Credito.InformacionFinanciera dentro de la transacción de la solicitud. La vista Credito.TotalesInformacionFinancieraV define las fórmulas compartidas por el procedimiento Credito.RecalcularTotalesInformacionFinanciera y la actualización inicial. El procedimiento de lectura devuelve los resultados persistidos cuando se solicita el nuevo conjunto de resultados; preserva los conjuntos anteriores para otros consumidores.

Se amplió también [ActualizarSolicitud](../../taurus_cm/Areas/Credit/Controllers/HomeController.cs) y el [repositorio de clientes](../../taurus_data/Repositories/Cliente/DatosGeneralesClienteRepository.cs) para recalcular los resultados en la misma transacción si se modifica la cuota o modalidad después de la captura desde el flujo de aprobación.

### Actualización de instalaciones existentes

Aplicar manualmente los dos scripts actualizados en una base de desarrollo o prueba, en este orden, antes de usar el código nuevo:

1. [informacion-financiera.sql](../../sql/Cliente/informacion-financiera.sql). Agrega las once columnas decimales, crea o actualiza la vista y los procedimientos y recalcula las fichas que ya existen.
2. [guardar-ficha-y-solicitud.sql](../../sql/Cliente/guardar-ficha-y-solicitud.sql). Incorpora el recálculo en la creación y edición de solicitudes.

La consulta y las pruebas aritméticas se realizaron con acceso de solo lectura. La implementación de SQL y la prueba de persistencia requieren ejecución manual.

### Verificaciones de los totales

- Se comprobó que la definición SQL vigente de la cuota aplica los factores aprobados y que existe la tabla financiera en desarrollo.
- Se evaluó la consulta SELECT de la vista SQL sin crear objetos y se reprodujo el ejemplo del formato con datos ficticios. Total activos C$476,000, ingresos C$498,000, pasivos C$312,000, egresos C$100,850, resultado C$397,150, cuota mensual C$1,850, disponibilidad C$395,300, capital C$164,000 y total pasivo más capital C$476,000.
- Se verificó JavaScript con los mismos valores, las cinco modalidades de pago, datos vacíos, importes negativos en los resultados, redondeo de ventas y precisión de los montos. Se probaron también las cinco modalidades y la ausencia de cuota o días efectivos con consultas SELECT en SQL Server.
- La solución compiló con cero errores.

Después de ejecutar los scripts, comprobar manualmente la solicitud 15350_47601, modificar una venta, una compra y un importe patrimonial, guardar y reabrir. Verificar que los campos siguen siendo de solo lectura, se conservan los importes calculados y cambian al modificar la cuota desde la ficha o desde la aprobación. Probar también el recálculo en una modalidad diaria y una semanal.

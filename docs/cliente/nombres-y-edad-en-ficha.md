# Nombres y edad en la ficha del cliente

En **Datos generales del cliente**, [la ficha](../../taurus_cm/Areas/Cliente/Views/Home/Edit.cshtml) reutiliza `Nombres` y `Apellidos` para el primer nombre y el primer apellido obligatorios. El segundo nombre y el segundo apellido son opcionales y se guardan como `NULL` cuando están vacíos. Las fichas previas y las precargas desde prospecciones conservan su texto en los campos reutilizados para que el usuario pueda separar los componentes al revisar la ficha.

[El formulario](../../taurus_cm/wwwroot/Areas/Cliente/Home/edit.js) muestra la edad en años cumplidos al abrir la ficha y al cambiar la cédula. [El servidor](../../taurus_cm/Helpers/EdadCedulaNicaraguense.cs) la vuelve a calcular al guardar, con la fecha de Nicaragua y el nacimiento válido más reciente que ya ocurrió. Por ejemplo, el segmento `241188` corresponde al 24 de noviembre de 1988. El valor entero de `Edad` en SQL corresponde al último guardado. Las fichas previas pueden tener `Edad = NULL` en la tabla hasta que se guarden y muestran la edad vigente si su cédula es válida.

El [guardado](../../taurus_cm/DataAccess/Cliente/ClienteGuardadoDataAccess.cs) pasa `@Edad` por separado para que un cumpleaños entre dos intentos conserve la identidad de la solicitud de guardado. `Cliente.GuardarFichaYSolicitud` usa la transacción actual para el alta, la actualización y la nueva solicitud de un cliente existente.

## Contratos, reportes y listados

Las columnas calculadas `NombresCompletos` y `ApellidosCompletos` ensamblan cada grupo y omiten los segundos componentes vacíos. Cada grupo admite hasta 100 caracteres, incluido el espacio entre componentes, para conservar el ancho en cartera. Las consultas de solicitud, ficha, búsqueda masiva, reportes y cobranza exponen los grupos con sus alias de salida existentes. `Credito.CambiarPromotor` usa los dos grupos completos al actualizar la copia en `Credito.Cartera`. El desembolso obtiene los grupos desde `Credito.SolicitudCredito_V` y `dbo.SP_INFORMACION_CONTRATO` presenta los cuatro componentes en su columna `Nombres`.

## Orden de aplicación

Ejecutar manualmente en una base aislada de SACPRO con los objetos vigentes, SQL Server 2017 o posterior y nivel de compatibilidad 130 o superior. Confirmar que los tres scripts finalizaron antes de desplegar la aplicación.

1. [agregar-segundos-nombres-y-edad.sql](../../sql/Cliente/agregar-segundos-nombres-y-edad.sql) agrega las columnas de entrada y lectura y valida la longitud de los grupos.
2. [nombres-completos-en-consultas.sql](../../sql/Cliente/nombres-completos-en-consultas.sql) actualiza las vistas y procedimientos que consumen los nombres completos.
3. [guardar-ficha-y-solicitud.sql](../../sql/Cliente/guardar-ficha-y-solicitud.sql) actualiza el procedimiento de guardado con la persistencia de los campos nuevos.

## Verificación

- La solución compiló con `dotnet build .\taurus_cm.sln --no-restore -m:1`. El primer intento con restauración terminó sin diagnóstico de errores y la compilación con paquetes locales completó con advertencias y cero errores.
- Pasaron 11 casos en JavaScript y 9 en .NET 9 para la fecha del ejemplo, el cumpleaños, el siglo, los años bisiestos y las fechas inválidas. La prueba JavaScript también cubrió una letra de control incorrecta y una cédula incompleta.
- ScriptDom analizó los tres scripts sin errores. Se revisaron las definiciones y tipos vigentes en desarrollo con acceso de solo lectura. Un `SELECT` sintético confirmó la composición de nombres con segundos componentes presentes y vacíos.
- La aplicación se inició con una conexión SQL simulada sin servidor. La ficha y las tres rutas de guardado redirigieron al inicio de sesión con HTTP 302 para solicitudes sin usuario autenticado.

### Comprobación en desarrollo

El 22 de diciembre de 2026, después de que el usuario aplicó los tres scripts, las consultas de solo lectura en `Conami_Desarrollo` confirmaron las columnas nuevas y el procedimiento actualizado. En el crédito `47600`, los cuatro componentes del nombre estaban registrados. La edad almacenada coincidió con los años cumplidos a la fecha de guardado, calculados a partir de la cédula.

Para ese crédito, una fila de cada origen coincidió con el nombre completo de la ficha en `Cliente.InformacionCliente_V`, `Credito.SolicitudCredito_V`, `Credito.Cartera`, `Credito.Cartera_V`, `Reporte.PIC`, `Reporte.EstadoCuentaResumen` y `Reporte.Clientes`. Un `SELECT` que reprodujo la proyección vigente de `dbo.SP_INFORMACION_CONTRATO` devolvió una fila con los cuatro componentes del nombre.

Queda pendiente la validación visual de los documentos generados y una prueba manual de guardado que borre un segundo componente o rechace una fecha imposible y un grupo que supere 100 caracteres.

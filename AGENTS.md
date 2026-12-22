# Instrucciones para agentes de IA en SACPRO

Estas reglas aplican a todo el repositorio. Antes de editar un módulo, revisa si su carpeta contiene instrucciones adicionales. SACPRO gestiona cartera de créditos e incluye módulos de clientes, cobranza, caja, reportes y recursos humanos.

## 0. Analiza y obtén aprobación antes de codificar

Esta regla aplica a toda nueva tarea de desarrollo en SACPRO, independientemente del módulo o del tamaño del cambio.

1. Analiza la solicitud y revisa el flujo actual. Define el objetivo y el alcance, e identifica los componentes, las dependencias y los comportamientos que podrían verse afectados.
2. Si hay dudas que puedan cambiar el alcance o la solución, formula preguntas concretas al usuario y acláralas antes de cerrar la propuesta.
3. Presenta al usuario la solución propuesta y un plan de implementación que detalle los cambios previstos, su orden y cómo verificarás el resultado.
4. Espera la aprobación explícita del usuario sobre el plan antes de escribir o modificar código. Puedes revisar el repositorio y realizar consultas de solo lectura durante el análisis.

## 1. Identifica el proyecto y la tecnología

| Ruta | Responsabilidad y tecnologías |
| --- | --- |
| [taurus_cm/](taurus_cm/) | Aplicación web en .NET 9 con ASP.NET Core MVC, áreas, vistas Razor y páginas de Identity. `Program.cs` configura rutas, dependencias, autenticación, serialización y Serilog. |
| [taurus_data/](taurus_data/) | Biblioteca .NET 9 de acceso a SQL Server con EF Core 9. Contiene `credit_managerContext`, entidades, repositorios, `IUnitOfWork`, constantes y modelos compartidos. |
| [taurus_reports/](taurus_reports/) | Biblioteca .NET 9 para Telerik Reporting. Las definiciones `.trdp` están en `Reports/`. `Service/` configura cómo se localizan y sirven. |
| [sql/](sql/) | Scripts T‑SQL organizados por dominio. Revisa `RH/` y `RH_V2/` al cambiar procesos de recursos humanos. El nombre de la carpeta por sí solo no determina el orden de aplicación de los scripts. |
| [WTask_CierreDiario/](WTask_CierreDiario/) | Ejecutable independiente en .NET 6 que usa MailKit. Está fuera de `taurus_cm.sln` y se compila por separado. |

El frontend combina Razor con recursos estáticos de Bootstrap, jQuery, DataTables y Select2. Algunas pantallas usan Vue. Para pantallas nuevas, usa vistas Razor con las librerías que ya utiliza el área. Revisa su layout y las vistas afines para identificar qué recursos reutilizar. El servidor también usa Dapper en servicios concretos y EPPlus para exportaciones Excel.

## 2. Rastrea el flujo antes de modificarlo

1. Ubica el área y la acción en `taurus_cm/Areas/<Área>/Controllers/`. Abre la vista correspondiente en `Views/<Controlador>/` y localiza sus parciales, formularios o llamadas AJAX.
2. Sigue la acción hasta la clase `DataAccess`, el repositorio o el servicio que utiliza. Identifica dónde se validan permisos, dónde vive la regla de negocio y cómo se persisten los cambios.
3. Si la operación llega a SQL Server, identifica el esquema y el objeto, sus parámetros y la forma del resultado. Busca el script y revisa los demás consumidores del mismo objeto antes de cambiar su contrato.
4. Cuando el MCP `sacpro_sql` esté disponible, úsalo con el perfil de solo lectura de la base de desarrollo para inspeccionar objetos de SQL Server. Usa `get_object` para consultar metadatos y definiciones, y `run_query` para consultas `SELECT` puntuales. Si la definición de una vista o un procedimiento almacenado no está en el repositorio, consúltala en la base de desarrollo. Si el MCP no está disponible, usa otra conexión de solo lectura si ya tienes acceso. Si careces de acceso a esa base o de permisos para ver la definición, pide al usuario el script vigente. La configuración del MCP está en el [README](README.md#sql-server-desde-codex).

| Flujo | Puntos de referencia |
| --- | --- |
| Seguimiento de prospecciones | [Seguimiento.cshtml](taurus_cm/Areas/Cliente/Views/Prospecciones/Seguimiento.cshtml) llama a `SeguimientoTabla` en [ProspeccionesController](taurus_cm/Areas/Cliente/Controllers/ProspeccionesController.cs). [ProspeccionesDataAccess](taurus_cm/DataAccess/Cliente/ProspeccionesDataAccess.cs) consulta `ProspeccionesV`, aplica restricciones y pagina el resultado para DataTables. |
| Bandejas de crédito | [BandejasController](taurus_cm/Areas/Credit/Controllers/BandejasController.cs) usa `IUnitOfWork.Creditos` para consultar y paginar la cartera. |
| Solicitud de vacaciones | [VacacionesController](taurus_cm/Areas/RecursosHumanos/Controllers/VacacionesController.cs) delega en [VacacionesDataAccess](taurus_cm/DataAccess/RecursosHumanos/VacacionesDataAccess.cs), que ejecuta `RH.sp_CrearSolicitudVacacion`. Hay una definición versionada en [diasFeriadosNacionalesVacaciones.sql](sql/RH_V2/diasFeriadosNacionalesVacaciones.sql). |

## 3. Sigue el patrón del módulo

- Mantén las acciones enfocadas en recibir y validar la entrada, comprobar el acceso, coordinar la operación y devolver la respuesta. Coloca las consultas y escrituras en el `DataAccess` o repositorio que ya usa el módulo. Usa los servicios existentes para integraciones o procesos compartidos.
- En módulos existentes, conserva el patrón del módulo. Si usa `IUnitOfWork`, extiende el repositorio del dominio cuando corresponda y conserva el punto donde se llama a `SaveChangesAsync`. Si usa `DataAccess`, amplía las clases del módulo. Reutiliza las dependencias y los modelos existentes cuando su contrato encaje.
- Para módulos nuevos, crea clases de acceso a datos en `taurus_cm/DataAccess/<Módulo>/`. Define clases DTO con propiedades tipadas para mapear los resultados de la base de datos que necesita la pantalla. Haz explícitos los tipos y la nulabilidad. Cuando la vista requiera datos adicionales de presentación, compón su ViewModel a partir de esos DTOs.
- Registra cada `DataAccess` de un módulo nuevo con alcance `Scoped` mediante `AddScoped` en `taurus_cm/Program.cs` e inyéctalo en el constructor del controlador que lo usa. Deja que el contenedor resuelva sus dependencias dentro del alcance de la solicitud.
- Usa modelos de entrada y ViewModels acordes con la pantalla. Evita enlazar directamente entidades de EF que expongan campos que el usuario no puede editar. Conserva rutas, nombres de parámetros, propiedades JSON y formatos de respuesta que consumen las vistas, los reportes o el cliente móvil.
- Para listados EF Core de solo lectura, usa `AsNoTracking()` cuando corresponda. Aplica permisos, filtros, proyección y paginación en la consulta antes de materializarla. Reutiliza `DataTableAjaxRequest`, `DataTableAjaxResult<T>` y `GetPaginatedForDataTable` en pantallas que ya sigan ese contrato.
- Sigue [.editorconfig](.editorconfig) y el estilo del archivo. Usa `PascalCase` para tipos y miembros públicos, prefijo `I` en interfaces y nombres de negocio coherentes con el módulo. Usa `async`/`await` para operaciones de E/S nuevas cuando exista una API asíncrona. Conserva la nulabilidad y da un tratamiento explícito a los valores faltantes.
- En Razor, genera las rutas con `Url.Action` o Tag Helpers e indica el área cuando corresponda. Reutiliza layouts, parciales y recursos de la pantalla. Evita introducir otro framework, duplicar librerías o modificar activos de terceros para resolver un cambio local.

## 4. Trata SQL Server y C# como un contrato

- [Program.cs](taurus_cm/Program.cs) registra `ApplicationDbContext` para Identity y `credit_managerContext` para el dominio. Las migraciones de Identity están en `taurus_cm/Data/Migrations/`. Para objetos del dominio gestionados por scripts, versiona el ajuste bajo `sql/` en el módulo correspondiente.
- El modelo `credit_managerContext` se obtiene por ingeniería inversa según [taurus_data/efpt.config.json](taurus_data/efpt.config.json). Mantén la lógica propia fuera de los archivos generados. Usa clases parciales para extenderlos cuando corresponda. Si cambias el contrato SQL, actualiza el mapeo, wrapper o modelo de resultado afectado y revisa el diff antes de aceptar una regeneración.
- Puedes incluir consultas T-SQL breves en las clases `DataAccess`. Pasa los valores variables como parámetros con la API de EF Core o Dapper que corresponda. Aplica la misma regla al invocar procedimientos almacenados. Evita concatenar valores o interpolarlos en cadenas SQL que se ejecutan como texto crudo.
- Lleva las consultas extensas o la lógica de datos compleja a SQL Server y consúmelas desde `DataAccess`. Usa una vista para una lectura reutilizable que se pueda filtrar desde la consulta. Usa un procedimiento almacenado para lógica que necesite parámetros propios, varios pasos o escrituras coordinadas. Versiona la definición en `sql/`, califica los objetos por esquema y conserva los tipos, tamaños, precisión y nulabilidad del contrato entre SQL y C#.
- Cuando aplique, usa `CREATE OR ALTER` para procedimientos e incluye comprobaciones de existencia de objetos o columnas antes de crearlos. Prepara y versiona los scripts bajo `sql/`. Documenta los prerrequisitos y el orden de ejecución, y pide al usuario que los ejecute manualmente en el entorno correspondiente.
- El acceso del agente a las bases de datos es exclusivamente de solo lectura. Está prohibido ejecutar escrituras de datos o crear, modificar o eliminar objetos de base de datos, incluso en una base aislada. Si hay una base de prueba aislada disponible, pide al usuario que ejecute allí el script manualmente. Después, verifica el resultado mediante consultas de solo lectura cuando tengas acceso, o revisa los resultados que te entregue el usuario.
- En operaciones de crédito, caja o nómina, conserva la consistencia de las escrituras relacionadas y el manejo de errores y transacciones del flujo. Si la operación puede repetirse, verifica que los reintentos o envíos duplicados no generen movimientos adicionales.
- Antes de cambiar importes, saldos, fechas de corte o estados, revisa los cálculos y validaciones vigentes en SQL y C#. Conserva `decimal`, escalas y redondeos en cálculos monetarios. Para nómina, liquidaciones, aguinaldo y vacaciones, contrasta [reglas-calculo-rh.md](sql/RH/reglas-calculo-rh.md) con el procedimiento que ejecuta la aplicación. Si discrepan, registra la diferencia y confirma la regla de negocio antes de modificarla.

## 5. Conserva los controles del flujo

- Respeta la autenticación por cookies de Identity en la web, JWT donde lo exija el cliente móvil y la política global que requiere autenticación. Usa el mecanismo de autorización que corresponda al área, también en módulos nuevos. Valida siempre en el servidor tanto el permiso para ejecutar la operación como el alcance del usuario sobre los registros afectados. Cuando corresponda, reutiliza `IApplicationUser`, `EnumPuestos` y [RestriccionesHelper](taurus_cm/Helpers/RestriccionesHelper.cs). Aplica el mismo alcance a tablas, exportaciones y consultas por ID.
- Solicita autorización explícita del usuario antes de agregar `[AllowAnonymous]` o ampliar las rutas u operaciones cubiertas por una excepción de acceso anónimo existente.
- Usa un método HTTP de escritura para cambiar estado y valida el token antifalsificación en los formularios web autenticados por cookies, incluidas sus llamadas AJAX. Comprueba la entrada y el estado de la operación en el servidor.
- Obtén configuración sensible mediante los mecanismos del entorno. Evita agregar credenciales, claves JWT, cadenas de conexión reales o datos personales a cambios, salidas y registros. Usa datos de prueba y destinos controlados para verificar escrituras, envíos de mensajes y cálculos. Las comprobaciones que escriban en una base de datos se ejecutan manualmente, como indica la sección 6.
- Mantén el alcance del cambio. Evita actualizar paquetes, regenerar grandes bloques de código, renombrar contratos públicos o reformatear archivos ajenos a la tarea.

## 6. Verifica antes de entregar

Desde la raíz, para cambios de código que afecten la solución principal, usa un SDK compatible con .NET 9 y ejecuta `dotnet build .\taurus_cm.sln`. Para cambios en el ejecutable de cierre diario, usa `dotnet build .\WTask_CierreDiario\WTask_CierreDiario.csproj`. La restauración requiere acceso a los paquetes declarados en los proyectos, incluido Telerik para la solución principal.

Para probar la web, usa `dotnet run --project .\taurus_cm\taurus_cm.csproj` con la configuración de desarrollo, una base de prueba y los servicios que requiera el flujo, siempre que el inicio y las comprobaciones respeten el acceso de solo lectura. Comprueba la ruta, el resultado esperado y al menos un caso de validación o de acceso denegado cuando corresponda. Pide al usuario que ejecute manualmente las pruebas que escriban en la base, incluidas las acciones de la aplicación que produzcan escrituras. Si cambias SQL, coordina la ejecución manual del script en una base de prueba aislada y verifica el consumidor según el mismo límite. Si cambias un reporte, verifica sus parámetros y su salida.

Para cambios de autorización, prueba un caso permitido y otro denegado. Cuando la operación tenga un alcance sobre los datos, incluye un intento sobre un registro fuera del alcance del usuario y verifica que su acceso se deniega. Si alguno de estos casos puede escribir en la base, pide al usuario que lo ejecute manualmente.

Revisa el diff y resume los cambios, las verificaciones ejecutadas y cualquier comprobación pendiente con su motivo. Si entregas un ajuste SQL, indica los scripts y el orden de aplicación cuando exista una dependencia.

## 7. Documenta e indexa cada tarea

Esta regla aplica a todas las tareas realizadas en el repositorio, incluidos los cambios de código, SQL, configuración y documentación. Antes de dar por terminada una tarea, registra el trabajo y actualiza el [índice de documentación](docs/README.md).

1. Guarda la documentación de cada tarea en `docs/<area>/<nombre-de-la-tarea>.md`. Usa nombres en minúsculas, sin tildes y con guiones. Reutiliza la carpeta del área si ya existe y créala cuando sea necesario. Para cambios transversales o de alcance general, usa `docs/general/`.
2. Registra el objetivo, el alcance, los cambios realizados, las decisiones relevantes y las verificaciones ejecutadas. Si queda una comprobación pendiente, indica qué falta y por qué. Enlaza los archivos o scripts relevantes mediante rutas relativas.
3. Agrega al índice central una entrada por cada documento de tarea nuevo, bajo su área, con un título enlazado a la ruta relativa y una descripción breve. Si actualizas un documento existente, mantén su entrada al día y corrige el enlace si cambia la ubicación.

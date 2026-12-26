# Propuesta de análisis financiero para el comité de crédito

## Objetivo y alcance

Incorporar una pestaña de consulta en `Credit/Home/VistaAprobacion` que permita evaluar la capacidad de pago, rentabilidad, patrimonio y consistencia de los datos financieros de la solicitud. Este documento registra el análisis funcional y técnico previo a la aprobación del desarrollo.

## Información disponible

La [documentación de información financiera de la solicitud](../cliente/informacion-financiera-solicitud.md) confirma que existen cuatro grupos de captura por solicitud: patrón semanal de ventas, detalle de productos con cantidad y precios de venta y costo, compras mensuales de contado/crédito/consignación y ficha de activos, pasivos, ingresos y egresos. Los montos sin información se guardan como NULL; cero es un importe declarado.

Se confirmó mediante consultas de solo lectura en `Conami_Desarrollo` la existencia de las cuatro tablas financieras, las once columnas de totales persistidos, la vista `Credito.TotalesInformacionFinancieraV` y el procedimiento `Credito.ObtenerInformacionFinanciera`. Las fórmulas versionadas se encuentran en [informacion-financiera.sql](../../sql/Cliente/informacion-financiera.sql).

Las compras ya se capturan como importes mensuales. La cuota proyectada utiliza los factores aprobados: diario por días de crédito, semanal por cuatro, catorcenal y quincenal por dos, mensual por uno. Se recomienda conservar esa convención para la cuota.

## Indicadores propuestos

| Indicador | Cálculo | Utilidad |
| --- | --- | --- |
| Excedente mensual de ficha | Ingresos − egresos registrados | Estimación mensual previa al nuevo crédito. |
| Cuota nueva mensual | Cuota proyectada persistida | Carga del financiamiento solicitado. |
| Disponibilidad posterior | Excedente de ficha − cuota nueva | Estimación del remanente mensual. |
| Compromiso de capacidad disponible | Cuota nueva / excedente positivo × 100 | Porción del excedente absorbida por el crédito. |
| Cobertura estimada de deuda | (Excedente de ficha + cuotas vigentes) / (cuotas vigentes + cuota nueva) | Veces que el excedente previo al servicio de deuda cubriría las cuotas totales. |
| Carga total de cuotas sobre ingresos brutos | (Cuotas vigentes + cuota nueva) / ingresos × 100 | Peso de las obligaciones respecto a los ingresos declarados, incluyendo ventas brutas. |
| Costo de ventas mensual | Suma de cantidad × costo unitario | Costo de los productos vendidos. |
| Ganancia bruta | Ventas − costo de ventas | Rentabilidad comercial bruta. |
| Margen bruto | Ganancia bruta / ventas × 100 | Porcentaje de ventas disponible después del costo directo. |
| Patrimonio | Activos − pasivos | Situación patrimonial declarada. |
| Endeudamiento | Pasivos / activos × 100 | Proporción de activos financiada con obligaciones. |
| Autonomía financiera | Patrimonio / activos × 100 | Proporción patrimonial propia. |
| Solvencia general | Activos / pasivos | Cobertura patrimonial de obligaciones totales. |
| Apalancamiento | Pasivos / patrimonio positivo | Dependencia de obligaciones frente al capital propio. |
| Disponibilidad inmediata | Efectivo + ahorro | Recursos líquidos declarados. |
| Consistencia de ventas | Ventas semanales estimadas × factor mensual − ventas del detalle | Detectar diferencias entre las dos estimaciones. |
| Mezcla de compras | Monto por modalidad / total de compras × 100 | Dependencia de proveedores y financiación comercial. |
| Diferencia compras y costo | Compras mensuales − costo de ventas | Identificar variaciones que merecen revisión, incluidos cambios de inventario. |
| Dependencia de ingresos complementarios | (Ingresos totales − ventas) / ingresos totales × 100 | Composición de ingresos del hogar y negocio. |
| Concentración comercial | Ventas del producto principal / ventas del detalle × 100 | Dependencia del producto principal. |

Los indicadores que utilizan el excedente de la ficha son aproximaciones. Esta ficha descuenta compras adquiridas al contado, al crédito y en consignación. Para una base económica alternativa se restaría el costo de ventas en lugar de las compras, manteniendo los demás egresos declarados y revisando la duplicación de costos directos. Para un flujo real se requieren cobros y pagos efectivos. La metodología debe ser confirmada por Negocios antes de atribuirle capacidad de pago definitiva.

Los denominadores inválidos, las cuotas desconocidas y los componentes esenciales ausentes deben dar lugar a resultados no disponibles. Una ficha parcial debe identificarse como tal, incluso cuando tenga totales persistidos, dado que las sumas actuales convierten importes NULL en cero. El patrimonio negativo y el déficit mensual se deben mostrar como resultados válidos cuando exista información suficiente.

## Presentación propuesta

- Resumen de capacidad de pago con excedente, cuota mensual nueva, disponibilidad, compromiso y cobertura. Mostrar ingresos, egresos y cuotas vigentes como sustento.
- Rentabilidad y ventas con detalle por producto, margen bruto, patrón semanal, comparación de estimaciones y distribución de compras por modalidad.
- Situación patrimonial con activos, pasivos, patrimonio, solvencia y composición de activos y obligaciones.
- Alertas explicables de captura incompleta, déficit, patrimonio negativo, márgenes negativos e inconsistencias. Los límites de política crediticia y los escenarios de sensibilidad quedan sujetos a aprobación.

La liquidez corriente, prueba ácida y capital de trabajo requieren vencimientos o clasificación corriente de activos y pasivos. Una cuota máxima exige un porcentaje de compromiso aprobado. La rotación y los días de inventario/cobro/pago requieren bases y saldos representativos adicionales. Se recomienda diferir esos indicadores.

## Integración y verificación propuestas

1. Acordar los indicadores de la primera versión, la base de capacidad de pago y el factor mensual de estacionalidad. La propuesta adjunta plantea 52/12 para ventas; la convención de cuota vigente usa cuatro semanas.
2. Reutilizar el acceso de lectura de la [captura financiera](../../taurus_cm/DataAccess/Cliente/ClienteGuardadoDataAccess.cs), verificando que el permiso para comité quede cubierto. Comprobar la relación cliente/solicitud y el alcance del usuario antes de recuperar información. Actualmente [VistaAprobacion](../../taurus_cm/Areas/Credit/Controllers/HomeController.cs) consulta los dos identificadores por separado.
3. Componer un modelo de presentación con importes decimales, totales existentes e indicadores calculados; respetar el redondeo por producto y distinguir datos ausentes de cero. Los indicadores propuestos pueden calcularse en lectura sin incorporar nuevas columnas persistidas.
4. Integrar una pestaña de análisis financiero con una vista parcial Razor y componentes Bootstrap del área en [VistaAprobacion.cshtml](../../taurus_cm/Areas/Credit/Views/Home/VistaAprobacion.cshtml). La modificación de solicitud existente ya recalcula los totales dentro de su transacción y recarga la página después de guardar.
5. Compilar la solución y verificar una solicitud completa, una sin captura previa, una parcial, ventas cero, patrimonio negativo, las modalidades de cuota, acceso autorizado y denegado, y la combinación incorrecta de identificadores. Las pruebas que produzcan escrituras serán manuales.

## Implementación aprobada

Se aprobaron las cinco secciones y la presentación simultánea de la metodología de la ficha y del resultado económico. Se agregó la pestaña Análisis financiero a [VistaAprobacion.cshtml](../../taurus_cm/Areas/Credit/Views/Home/VistaAprobacion.cshtml) con la vista parcial [_AnalisisFinanciero.cshtml](../../taurus_cm/Areas/Credit/Views/Home/_AnalisisFinanciero.cshtml). El [modelo de análisis](../../taurus_cm/Models/Credit/AnalisisFinancieroViewModel.cs) reúne el detalle, los indicadores decimales, los resultados y las alertas. Los gráficos son barras de composición y comparación implementadas con los componentes Bootstrap del área.

- La ficha usa los totales persistidos. El resultado económico utiliza el costo de ventas redondeado por producto y suma los demás egresos declarados, incluidas las cuotas vigentes. Las compras ya están en importes mensuales y no se vuelven a deducir en el resultado económico. Ambos métodos presentan el excedente, la nueva cuota, la disponibilidad posterior, el porcentaje comprometido y la cobertura.
- Se adoptaron cuatro semanas por mes para estimar las ventas del patrón semanal, en línea con la convención de cuota del sistema. Un día cerrado vale cero y una clasificación o monto faltante impide calcular la estimación semanal. Los valores informados como cero se preservan; se muestra N/D cuando faltan los componentes del indicador o su denominador no es válido. Los totales parciales se identifican mediante una alerta.
- Las alertas de diferencias son informativas, independientemente de su magnitud. La política de tolerancias, las alertas por compromiso elevado y la cuota máxima siguen pendientes de definición institucional.
- En [HomeController](../../taurus_cm/Areas/Credit/Controllers/HomeController.cs) se exige la coincidencia de cliente/solicitud y el permiso de la bandeja correspondiente a la solicitud pendiente, y se utiliza el procedimiento existente que aplica el alcance por usuario y sucursal. Se devuelve acceso denegado antes de recuperar más información si falta autorización.
- No se requirieron scripts SQL adicionales. La lectura utiliza los totales existentes y se beneficia del recálculo transaccional ya integrado en `ActualizarSolicitud`.

## Verificaciones y pendientes

- Compilación de `taurus_cm.sln` con .NET 9, cero errores. Se reportaron advertencias existentes del proyecto, incluidas las de dependencias.
- Prueba aislada del modelo de cálculo con datos ficticios: ficha C$3,000 de excedente, C$1,500 de disponibilidad y 1.6 veces de cobertura; resultado económico C$2,000 de excedente, C$500 de disponibilidad y 1.2 veces de cobertura. Se comprobaron también el margen bruto, concentración, patrimonio negativo, patrón semanal, alertas, importes faltantes, cero explícito, ausencia de captura y denominadores inválidos.
- Consulta SELECT de solo lectura en desarrollo para contrastar la definición vigente del procedimiento y el criterio de autorización sobre una muestra de 25 solicitudes pendientes. Se identificaron 252 combinaciones con permiso y alcance, 526 con permiso fuera de alcance, 159 con alcance sin permiso y 3,288 sin permiso ni alcance. No se expusieron identificadores. Esta validación verifica el criterio de datos y queda pendiente la prueba HTTP autenticada.
- Se revisó el diff y `git diff --check`.

Se programaron verificaciones visuales de solicitudes completas, parciales e históricas sin captura, pruebas HTTP de autorización y la comprobación manual del recálculo al modificar la cuota. No se inició la aplicación contra la base de desarrollo durante las pruebas del agente porque `ColillaWhatsappBackgroundService` realiza escrituras de procesamiento de cola al iniciar. No se ejecutaron escrituras en la base de datos durante el desarrollo.

### Validación visual de una solicitud de desarrollo

Se verificó mediante SELECT que la solicitud 15350_47601 está pendiente y tiene captura en las cuatro tablas financieras. La vista parcial real se compiló y renderizó en un entorno Razor aislado, con los datos financieros leídos de desarrollo y los estilos Bootstrap, Appwork y tema del sistema. Se inspeccionaron las cinco secciones en Edge en una ventana de escritorio y en una ventana más estrecha. La comparación de capacidad de pago se presentó en dos columnas en escritorio, con tablas y barras legibles, y apilada en la ventana más estrecha.

El caso mostró que el resultado económico quedaba sin calcular cuando todos los demás egresos estaban vacíos, aun teniendo el costo de ventas informado. Se corrigió la suma de dichos egresos para que utilice cero cuando no hay importes declarados, de forma coherente con el total de la ficha, manteniendo la alerta de evaluación parcial. Se confirmó que ambos métodos calculan el excedente y la disponibilidad. Las cuotas vigentes sin capturar mantienen la cobertura y la carga financiera como N/D; los pasivos sin capturar mantienen los indicadores patrimoniales derivados como N/D.

La revisión confirmó también el margen bruto y el desglose por producto, las barras de composición, el patrón semanal con domingo cerrado, las diferencias de ventas y compras y las alertas correspondientes. La compilación posterior de `taurus_cm.sln` terminó con cero errores. La validación visual aislada de esta solicitud parcial quedó completada; queda pendiente probar la pantalla integrada con autenticación y permisos de la aplicación y los demás casos descritos arriba.

## Cierre de la tarea

El usuario confirmó que las pruebas realizadas sobre la pantalla y los modales de ayuda fueron satisfactorias y autorizó el cierre de la tarea. La [ayuda de los indicadores financieros](ayuda-analisis-financiero.md) forma parte de la entrega. No se requieren scripts SQL adicionales. Los casos individuales de acceso fuera de alcance, solicitudes históricas y recálculo al guardar condiciones del crédito permanecen sin confirmación específica en este registro.

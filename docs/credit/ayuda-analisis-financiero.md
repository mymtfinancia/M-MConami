# Ayuda de los indicadores financieros del comité

## Objetivo y alcance

Facilitar la interpretación de la pestaña Análisis financiero de la pantalla de aprobación de créditos a usuarios sin conocimientos contables especializados. Se agregó un botón de ayuda a cada una de sus cinco secciones. Las explicaciones describen el objetivo de cada sección, los datos que utiliza, las fórmulas de los indicadores, ejemplos ficticios en córdobas y cómo interpretar los resultados.

## Implementación

- En [_AnalisisFinanciero.cshtml](../../taurus_cm/Areas/Credit/Views/Home/_AnalisisFinanciero.cshtml) cada encabezado tiene el botón «¿Cómo interpretar esta sección?» que abre un modal específico.
- La vista parcial [_AyudaAnalisisFinanciero.cshtml](../../taurus_cm/Areas/Credit/Views/Home/_AyudaAnalisisFinanciero.cshtml) contiene cinco modales Bootstrap con títulos accesibles, cuerpo desplazable y botones de cierre.
- La explicación de capacidad de pago compara ambas metodologías y detalla la conversión de cuotas, excedente, disponibilidad, compromiso, cobertura y carga de deuda. La rentabilidad explica ventas y costos unitarios, ganancia, margen y concentración comercial. La situación patrimonial explica activos, pasivos, patrimonio, disponibilidad inmediata, endeudamiento, autonomía, solvencia y apalancamiento. El comportamiento comercial explica el patrón semanal, las cuatro semanas por mes, las modalidades de compra, sus diferencias y los ingresos complementarios. Las alertas describen las condiciones de cálculo, el significado y los aspectos que el comité debe revisar.
- Las fórmulas se contrastaron con el [modelo de análisis](../../taurus_cm/Models/Credit/AnalisisFinancieroViewModel.cs) y los factores de cuota establecidos en [informacion-financiera.sql](../../sql/Cliente/informacion-financiera.sql). El alcance es de presentación y ayuda contextual y no requiere cambios en los cálculos ni SQL adicional.

## Verificaciones

- Compilación de `taurus_cm.sln` con cero errores y advertencias existentes del proyecto.
- Renderización Razor aislada con los datos de desarrollo previamente recuperados de la solicitud 15350_47601. Se comprobó que existen cinco activadores y cinco identificadores únicos correspondientes.
- Prueba visual en Edge con Bootstrap 4.6, los estilos de SACPRO y los scripts locales. Se abrieron los cinco modales desde sus respectivos botones y se comprobó el cierre por botón, cruz del encabezado y tecla Escape, además del desplazamiento interno del contenido y las tablas de ejemplo. Se conservaron los resultados previos de ambas metodologías.
- El usuario confirmó que las pruebas de la funcionalidad fueron satisfactorias y autorizó el cierre de la tarea. El agente realizó la revisión visual en un entorno aislado por el servicio de procesamiento de cola que se ejecuta al iniciar SACPRO. No se efectuaron cambios de datos en la base de desarrollo durante las pruebas del agente.

Estoy desarrollando un módulo de revisión y distribución de comisiones mensuales para Recursos Humanos.

El cálculo original de las comisiones ya existe y NO debe modificarse desde esta pantalla. El objetivo de este módulo es permitir que RH revise las comisiones calculadas por sucursal y, cuando corresponda, distribuya parte de la comisión de un colaborador hacia otro empleado que funcionó como colaborador de apoyo.

ESTRUCTURA EXISTENTE

1. Vista:
[Comisiones].[comisionesMensualesRH_V]

Esta vista contiene la información original de las comisiones ya calculadas y preparada para RH.

Contiene información como:
- Id de la comisión mensual
- Colaborador
- UserId
- Nombre
- Puesto
- Sucursal
- Fecha de generación
- Clientes
- Recuperación
- Porcentaje de mora
- Comisión calculada
- Tipo de colaborador

La comisión que viene de esta vista representa el MONTO ORIGINAL calculado por el sistema y no debe sobrescribirse.

2. Vista:
[Comisiones].[comisionesRevisionRH_V]

Esta vista relaciona la información de las comisiones con RH.Empleados mediante:

DatosGeneralesColaborador.UserId
=
RH.Empleados.UsuarioVinculadoId

Esta será la principal fuente de información para construir la pantalla de revisión de RH.

Debe permitir conocer:
- ComisionMensualId
- ColaboradorId
- EmpleadoId
- Nombre del empleado
- Puesto
- Sucursal
- Comisión calculada
- Si tiene apoyo
- EmpleadoApoyoId
- MontoTitular
- MontoApoyo
- Información de la revisión existente

3. Tabla:
[Comisiones].[ComisionesRevisionRH]

Esta tabla almacena el resultado de la revisión realizada por RH.

Aquí se registra principalmente:
- ComisionMensualId
- EmpleadoId
- EmpleadoApoyoId
- ComisionCalculada
- MontoTitular
- MontoApoyo
- TieneApoyo
- SucursalId
- FechaComision
- Información de auditoría

La tabla debe almacenar tanto los registros que tienen distribución como los que no tienen distribución.

FLUJO DE LA PANTALLA

Quiero manejar el proceso en pasos generales, evitando crear un paso diferente por cada sucursal.

PASO 1 - INICIO / GENERACIÓN

creacion de un btn en /RecistroursosHumanos/NominaComision/GestionComision/3 que permita comenzar el flujo y debe de usar las fechas registradass en el periodo lectivo  hasta que se haya registrado los registros en la tabla habilitar el btn de generar nomina 

PASO 2 - REVISIÓN POR SUCURSAL

Este es el paso principal. se ejecutara en el front y solo se usara la informacion donde monto calculado es mayor a 0 para no usar usuarios con monto en 0 

En la parte superior debe existir un navegador de sucursales, por ejemplo:

[✓ Managua] [✓ Masaya] [● León] [○ Chinandega] [○ Estelí]

Estados visuales:

✓ = sucursal revisada
● = sucursal actualmente seleccionada
○ = pendiente
⚠ = tiene inconsistencias

No quiero manejar 12 sucursales como 12 pasos diferentes.

Dentro del mismo paso 2, el usuario seleccionará y revisará cada sucursal.

La información se obtiene principalmente de:

[Comisiones].[comisionesRevisionRH_V]

La tabla visual debe mostrar aproximadamente:

- Colaborador
- Puesto
- Comisión calculada
- Tiene apoyo
- Colaborador de apoyo
- Monto titular
- Monto apoyo
- Total

Ejemplo:

Carlos López
Comisión calculada: C$10,000
Tiene apoyo: Sí
Apoyo: José Pérez
Monto titular: C$5,000
Monto apoyo: C$5,000
Total: C$10,000

Si no tiene apoyo:

Ana Ruiz
Comisión calculada: C$8,500
Tiene apoyo: No
Monto titular: C$8,500
Monto apoyo: C$0

El colaborador de apoyo debe seleccionarse desde los empleados disponibles de RH.

Al seleccionar un colaborador de apoyo, el sistema puede proponer inicialmente una distribución 50/50, pero los montos deben poder modificarse manualmente.

La regla obligatoria es:

MontoTitular + MontoApoyo = ComisionCalculada

Ejemplo:

Comisión calculada = C$12,000
Monto titular = C$7,000
Monto apoyo = C$5,000

Es válido porque:

C$7,000 + C$5,000 = C$12,000

Si no coincide, mostrar una inconsistencia y no permitir marcar la sucursal como revisada.

IMPORTANTE:

Nunca modificar ni sobrescribir la comisión calculada originalmente.

Siempre deben mantenerse separados:

ComisionCalculada = monto original generado por el sistema
MontoTitular = monto que finalmente recibirá el titular
MontoApoyo = monto transferido al empleado de apoyo

Al guardar la revisión, la información se almacena en:

[Comisiones].[ComisionesRevisionRH]

Una sucursal solamente puede considerarse revisada cuando todos sus registros estén correctamente procesados y las distribuciones estén cuadradas.

PASO 3 - RESUMEN CONSOLIDADO

Cuando todas las sucursales hayan sido revisadas, mostrar un resumen general.

Ejemplo:

12 sucursales
12 revisadas
86 colaboradores
14 colaboradores con apoyo
Comisión original total: C$485,000

Mostrar resumen por sucursal:

Sucursal | Colaboradores | Con apoyo | Comisión original | Titulares | Apoyos | Estado

El usuario debe poder revisar el detalle antes de continuar.

No permitir avanzar mientras existan sucursales pendientes o inconsistencias.

PASO 4 - CONFIRMACIÓN

Mostrar el consolidado final antes de generar las bonificaciones.

Ejemplo:

Comisión calculada original: C$485,000
Asignada a titulares: C$430,000
Asignada a colaboradores de apoyo: C$55,000
Total final: C$485,000

Debe cumplirse siempre:

Total titulares + Total apoyos = Total comisión original

Al confirmar, posteriormente otro proceso/SP será responsable de tomar la información almacenada en Comisiones.ComisionesRevisionRH y generar las bonificaciones correspondientes en RH.

OBJETIVO DE IMPLEMENTACIÓN

Necesito que construyas la pantalla y la lógica del front respetando este flujo.

Prioridades:

1. Evitar modificar la comisión original.
2. Facilitar la revisión sucursal por sucursal.
3. Permitir seleccionar un empleado de apoyo.
4. Permitir distribución automática 50/50 y modificación manual.
5. Validar que la distribución siempre coincida con la comisión original.
6. Guardar el resultado en Comisiones.ComisionesRevisionRH.
7. Mostrar claramente sucursales pendientes, revisadas o con errores.
8. No permitir avanzar al resumen hasta completar todas las sucursales.
9. Mostrar un resumen consolidado antes de confirmar.
10. Mantener una interfaz sencilla para reducir errores humanos.

No generes una arquitectura nueva que sustituya las vistas y tablas indicadas. Utiliza esta estructura existente como base de la solución.
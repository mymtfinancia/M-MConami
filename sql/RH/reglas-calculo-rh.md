# Reglas De Calculo RH

Documento de referencia basado en la logica encontrada en los scripts actuales de RH.

## 1. Nomina e INSS

Respuesta corta: en la implementacion actual, el INSS no va sobre el `BonoFijo` ni sobre bonificaciones de tipo `BONO`.

Lo que si esta confirmado en `SP_CalcularNominaEmpleado`:

- `TotalIngresosBase` se arma con:
  - salario del periodo
  - bonificaciones `BASE`
- `TotalIngresosBono` se arma con:
  - bono fijo del periodo
  - bonificaciones `BONO`
- las bonificaciones `MIXTO` se reparten proporcionalmente entre base y bono

Entonces, por la forma en que esta segmentada la nomina:

- `BonoFijo` no va a la base de INSS
- bonificaciones `BONO` tampoco
- bonificaciones `BASE` y la porcion `BASE` de una `MIXTO` son las que potencialmente si podrian afectar

Observacion importante:

- el procedimiento `SP_GenerarINSS` no esta documentado en los archivos revisados aqui, asi que lo prudente es decir:
  - la estructura de nomina ya separa claramente `base` y `bono`
  - pero la regla final exacta del INSS depende de como este implementado `SP_GenerarINSS`

## 2. Liquidaciones: situaciones que deben quedar activas

Las situaciones de liquidacion que deben quedar parametrizadas en `RH.TipoSalida` son:

1. `RENUNCIA_15_DIAS`
2. `RENUNCIA_INMEDIATA`
3. `DESPIDO`
4. `ART48_CAUSA_JUSTA`
5. `FALLECIMIENTO`

Cada una activa o desactiva estas piezas:

- vacaciones pendientes
- aguinaldo proporcional
- indemnizacion
- preaviso
- salario pendiente
- INSS sobre vacaciones
- INSS sobre salario pendiente
- IR sobre vacaciones
- IR sobre salario pendiente

### Regla por tipo

#### 1. Renuncia con 15 dias

Aplica:

- vacaciones
- aguinaldo
- salario pendiente
- INSS vacaciones
- INSS salario
- IR vacaciones
- IR salario

No aplica:

- indemnizacion
- preaviso patronal

#### 2. Renuncia inmediata

Aplica:

- vacaciones
- aguinaldo
- salario pendiente
- INSS vacaciones
- INSS salario
- IR vacaciones
- IR salario

No aplica:

- indemnizacion
- preaviso patronal

#### 3. Despido

Aplica:

- vacaciones
- aguinaldo
- indemnizacion
- preaviso
- salario pendiente
- INSS vacaciones
- INSS salario
- IR vacaciones
- IR salario

#### 4. Art. 48 - causa justa autorizada

Aplica:

- vacaciones
- aguinaldo
- salario pendiente
- INSS vacaciones
- INSS salario
- IR vacaciones
- IR salario

No aplica:

- indemnizacion
- preaviso

#### 5. Fallecimiento

Aplica:

- vacaciones
- aguinaldo
- salario pendiente
- INSS vacaciones
- INSS salario
- IR vacaciones
- IR salario

No aplica:

- indemnizacion
- preaviso

### Reglas de formula de liquidacion

Las reglas actuales del SP son:

- salario para liquidacion = `SalarioBase + BonoFijo`
- salario diario = salario mensual / 30
- vacaciones = salario diario x dias de vacaciones pendientes
- aguinaldo proporcional = `(salario mensual / 360) x dias de aguinaldo`
- indemnizacion:
  - dias indemnizacion = `(dias de antiguedad / 360) x dias por anio`
  - por defecto `30 dias por anio`
  - tope por defecto `5 meses`
- preaviso:
  - de 90 a 179 dias: 7 dias
  - de 180 a 359 dias: 15 dias
  - 360 dias o mas: 30 dias
- salario pendiente:
  - si sale del 1 al 15: se pagan esos dias
  - si sale despues del 15: se paga desde el 16 hasta el dia de salida

### Caso practico de salario pendiente

Si el colaborador ya cobro la primera quincena y su fecha de salida es el `20/05`, la liquidacion debe tomar solo lo trabajado en la segunda quincena.

Con la regla actual del SP, eso significa `5` dias:

- 16
- 17
- 18
- 19
- 20

O sea, en ese escenario la liquidacion esperada no son `4` dias sino `5`, salvo que negocio quiera una regla distinta donde el dia de salida no se pague. Hoy el SP lo toma de forma inclusiva.

### Deducciones en liquidacion

Hoy el SP calcula asi:

- INSS vacaciones = `Vacaciones x 7%` si el tipo de salida lo permite
- INSS salario = `SalarioPendiente x 7%` si el tipo de salida lo permite
- IR vacaciones = `Vacaciones x 13.95%` si el tipo de salida lo permite
- IR salario = `SalarioPendiente x 4.56%` si el tipo de salida lo permite

Conclusión práctica:

- para validar si una liquidacion esta bien, primero debes revisar el `TipoSalida`
- luego revisar si negocio realmente quiere esas deducciones de IR e INSS con esos porcentajes, porque hoy estan fijas en el SP

## 3. Aguinaldo: como saber si el calculo esta bien

El SP revisado es `RH.sp_CalcularAguinaldoEmpleado`.

### Periodo legal usado

El calculo usa este periodo:

- desde `01 de diciembre` del anio anterior
- hasta `30 de noviembre` del anio calculado

Ejemplo:

- Aguinaldo 2026 usa del `01/12/2025` al `30/11/2026`

### Reglas actuales

- si el empleado entro antes del inicio del periodo, se toma `01/12`
- si entro durante el periodo, se toma su fecha de ingreso
- si entro despues del 30/11 del anio calculado, no genera aguinaldo

### Base de calculo actual

Hoy el aguinaldo se calcula con:

- `SalarioBase mensual`
- `BonoFijo mensual`

Formula:

- `SalarioMensualAguinaldo = SalarioBase + BonoFijo`
- `MontoAguinaldo = (SalarioMensualAguinaldo / 12) x MesesLaborados`

### Meses laborados

- se calcula sobre base de 30 dias
- `MesesLaborados = DiasLaborados / 30`
- se limita a maximo `12 meses`

### Bonificaciones habituales

El SP ya deja comentario preparado para incluirlas, pero hoy no estan activas en el calculo.

### Deducciones

En la version actual:

- `INSS = 0`
- `IR = 0`

O sea:

- hoy el aguinaldo sale bruto = neto en este modulo

### Como validar

Para saber si esta bien:

1. verifica la fecha de ingreso
2. verifica el salario base mensual
3. verifica el bono fijo mensual
4. calcula dias laborados dentro del periodo legal
5. convierte a meses sobre base 30
6. aplica `(salario integrado / 12) x meses`

## 4. Vacaciones: SP diario

El SP que debe ejecutarse diariamente es:

- `RH.sp_GenerarVacacionesDiarias`

Ese SP:

- identifica empleados activos ese dia
- calcula el proporcional diario del mes
- registra movimiento `GANADO_DIARIO`
- actualiza el resumen anual del empleado

Adicionalmente, al cierre del mes se debe ejecutar:

- `RH.sp_CerrarVacacionesMes`

Ese cierre:

- ajusta redondeos
- deja el mes cerrado exactamente contra la meta proporcional

## 5. Bonificaciones que afectan INSS

Respuesta corta: no, eso todavia no esta aplicado en el calculo real de nomina.

Lo que si existe hoy:

- la tabla `RH.Bonificaciones` tiene el campo `AfectaINSS`
- las pantallas permiten marcarlo
- los SP de crear bonificacion lo guardan

Pero en `SP_CalcularNominaEmpleado`:

- las bonificaciones se suman por `TipoAplicacion`
- no se filtran ni se separan por `AfectaINSS`

Entonces hoy:

- marcar `AfectaINSS = 1` no cambia el calculo de nomina por si solo
- el sistema guarda el dato, pero no lo usa todavia para calcular la base de INSS

## Conclusiones rapidas

- nomina: la separacion `base` y `bono` si esta implementada
- liquidacion: ya esta bastante parametrizada por `TipoSalida`
- aguinaldo: hoy se calcula con `SalarioBase + BonoFijo`, sin deducciones
- vacaciones diarias: el SP operativo diario es `RH.sp_GenerarVacacionesDiarias`
- bonificaciones con `AfectaINSS`: el dato existe, pero todavia no impacta el calculo

## Recomendacion de prueba

Antes de dar por correcto cada modulo, conviene hacer un set de pruebas controladas con:

1. un empleado solo con salario base
2. un empleado con salario base + bono fijo
3. un empleado con bonificacion `BASE`
4. un empleado con bonificacion `BONO`
5. un empleado con bonificacion `MIXTO`
6. un empleado con vacaciones pendientes
7. un empleado con cada tipo de salida de liquidacion

Asi puedes comparar el resultado esperado contra lo que genera la BD.

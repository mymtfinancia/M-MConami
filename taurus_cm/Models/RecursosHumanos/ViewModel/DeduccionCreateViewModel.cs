using System.ComponentModel.DataAnnotations;

namespace taurus_cm.Models.RecursosHumanos.ViewModel
{
    public class DeduccionesIndexViewModel
    {
        public List<DeduccionEmpleadoListadoViewModel> Empleados { get; set; } = new();
        public List<ConceptoMovimientoRhViewModel> Conceptos { get; set; } = new();
        public bool PuedeCrearRegistro { get; set; }
        public bool PuedeSeleccionarEmpleado { get; set; }
        public int? EmpleadoActualId { get; set; }
        public bool TieneEmpleadoVinculado => EmpleadoActualId.HasValue;
        public int TotalDeduccionesActivas => Empleados.Sum(x => x.TotalDeduccionesActivas);
        public int TotalPrestamosActivos => Empleados.Sum(x => x.TotalPrestamosActivos);
        public decimal MontoDeduccionesActivas => Empleados.Sum(x => x.MontoDeduccionesActivas);
        public decimal SaldoPrestamosActivos => Empleados.Sum(x => x.SaldoPrestamosActivos);
    }

    public class DeduccionEmpleadoListadoViewModel
    {
        public int EmpleadoId { get; set; }
        public string NombreEmpleado { get; set; } = string.Empty;
        public string CodigoEmpleado { get; set; } = string.Empty;
        public string Cargo { get; set; } = string.Empty;
        public string Sucursal { get; set; } = string.Empty;
        public DateTime? FechaIngreso { get; set; }
        public decimal BonoFijo { get; set; }
        public decimal ViaticoExtra { get; set; }
        public int TotalDeduccionesActivas { get; set; }
        public int TotalPrestamosActivos { get; set; }
        public decimal MontoDeduccionesActivas { get; set; }
        public decimal SaldoPrestamosActivos { get; set; }
        public DateTime? UltimoMovimiento { get; set; }
        public bool EsEmpleadoActual { get; set; }
    }

    public class DeduccionEmpleadoDetalleViewModel
    {
        public int EmpleadoId { get; set; }
        public string NombreEmpleado { get; set; } = string.Empty;
        public string CodigoEmpleado { get; set; } = string.Empty;
        public string Cargo { get; set; } = string.Empty;
        public string Sucursal { get; set; } = string.Empty;
        public DateTime? FechaIngreso { get; set; }
        public decimal SalarioBase { get; set; }
        public decimal BonoFijo { get; set; }
        public decimal ViaticoExtra { get; set; }
        public bool PuedeCrearRegistro { get; set; }
        public bool PuedeDescartarRegistro { get; set; }
        public List<DeduccionRegistroListadoViewModel> Deducciones { get; set; } = new();
        public List<PrestamoListadoViewModel> Prestamos { get; set; } = new();
        public List<ConceptoMovimientoRhViewModel> Conceptos { get; set; } = new();
        public int TotalDeduccionesActivas => Deducciones.Count(x => x.Activa);
        public decimal MontoDeduccionesActivas => Deducciones.Where(x => x.Activa).Sum(x => x.Monto);
        public int TotalPrestamosActivos => Prestamos.Count(x => x.Saldo > 0);
        public decimal SaldoPrestamosActivos => Prestamos.Where(x => x.Saldo > 0).Sum(x => x.Saldo);
    }

    public class DeduccionRegistroListadoViewModel
    {
        public int Id { get; set; }
        public DateTime Fecha { get; set; }
        public DateTime? FechaInicio { get; set; }
        public DateTime? FechaFin { get; set; }
        public decimal Monto { get; set; }
        public string Concepto { get; set; } = string.Empty;
        public string TipoAplicacion { get; set; } = string.Empty;
        public string TipoDeduccion { get; set; } = string.Empty;
        public string TipoNomina { get; set; } = "EMPLEADO";
        public decimal? Porcentaje { get; set; }
        public decimal MontoAplicadoBase { get; set; }
        public decimal MontoAplicadoBono { get; set; }
        public bool AfectaIr { get; set; }
        public bool PrestacionesLey { get; set; }
        public bool Aprobado { get; set; }
        public bool Activa { get; set; }
        public bool PuedeDescartar { get; set; }
        public string TipoNominaTexto =>
            TipoNomina switch
            {
                "EMPLEADO" => "Nomina empleado",
                "COMISION" => "Nomina comision",
                "PERIODO_PRUEBA" => "Nomina periodo de prueba",
                _ => TipoNomina
            };
        public string TipoDeduccionTexto =>
            TipoDeduccion switch
            {
                "UNICA" => "Unica",
                "CICLICA" => "Ciclica",
                "PORCENTUAL" => "Porcentual",
                _ => TipoDeduccion
            };
    }

    public class PrestamoListadoViewModel
    {
        public int Id { get; set; }
        public DateTime Fecha { get; set; }
        public decimal Monto { get; set; }
        public int Cuotas { get; set; }
        public decimal CuotaMonto { get; set; }
        public decimal Saldo { get; set; }
        public string Frecuencia { get; set; } = string.Empty;
        public string TipoAplicacion { get; set; } = string.Empty;
        public string EstadoCodigo { get; set; } = string.Empty;
        public string EstadoNombre { get; set; } = string.Empty;
        public string Observacion { get; set; } = string.Empty;
        public int CuotasPagadas { get; set; }
        public int CuotasPendientes { get; set; }
        public DateTime? ProximoVencimiento { get; set; }
    }

    public class DeduccionCreateViewModel
    {
        [Required]
        public int EmpleadoId { get; set; }

        [Required]
        public string TipoDeduccion { get; set; } = string.Empty;

        [Required]
        public string Concepto { get; set; } = string.Empty;

        [Range(0.01, double.MaxValue)]
        public decimal Monto { get; set; }

        public decimal? Porcentaje { get; set; }
        public int? Cuotas { get; set; }

        [Required]
        public DateTime FechaInicio { get; set; }

        public DateTime? FechaFin { get; set; }
        public bool AfectaIR { get; set; }
        public string TipoAplicacion { get; set; } = "BASE";
        public string TipoNomina { get; set; } = "EMPLEADO";
        public bool PrestacionesLey { get; set; }
        public string Frecuencia { get; set; } = "QUINCENAL";
        public List<EmpleadoSelectVM> Empleados { get; set; } = new();
    }

    public class TipoNominaDisponibleDeduccionViewModel
    {
        public string Codigo { get; set; } = string.Empty;
        public string Nombre { get; set; } = string.Empty;
    }

    public class DeduccionesCreditosActivosViewModel
    {
        public List<DeduccionCreditoActivoViewModel> Creditos { get; set; } = new();
        public List<ConceptoMovimientoRhViewModel> Conceptos { get; set; } = new();
        public bool PuedeCrearRegistro { get; set; }
        public bool TieneNominaEmpleadoAbierta { get; set; }
        public bool TieneNominaEmpleadoCalculada { get; set; }
        public decimal TotalSaldoCreditos => Creditos.Sum(x => x.SaldoCredito);
        public decimal TotalCuotas => Creditos.Sum(x => x.MontoCuotaSugerido);
        public decimal TotalNetoProyectado => Creditos.Sum(x => x.NetoProyectado);
    }

    public class DeduccionCreditoActivoViewModel
    {
        public int EmpleadoId { get; set; }
        public string CodigoEmpleado { get; set; } = string.Empty;
        public string NombreEmpleado { get; set; } = string.Empty;
        public string Cargo { get; set; } = string.Empty;
        public string Sucursal { get; set; } = string.Empty;
        public string Cedula { get; set; } = string.Empty;
        public int CreditoId { get; set; }
        public string CodigoCredito { get; set; } = string.Empty;
        public int? NumeroCuota { get; set; }
        public DateTime? FechaCuota { get; set; }
        public int NominaPeriodoId { get; set; }
        public DateTime? NominaFechaInicio { get; set; }
        public DateTime? NominaFechaFin { get; set; }
        public decimal SalarioBase { get; set; }
        public decimal BonoFijo { get; set; }
        public decimal BonificacionesActivas { get; set; }
        public decimal DeduccionesActivas { get; set; }
        public decimal SaldoCredito { get; set; }
        public decimal MontoCuota { get; set; }
        public decimal MontoPendienteCuota { get; set; }
        public decimal MontoCuotaSugerido { get; set; }
        public decimal NetoActual => SalarioBase + BonoFijo + BonificacionesActivas - DeduccionesActivas;
        public decimal NetoProyectado => NetoActual - MontoCuotaSugerido;
        public bool TieneBono => BonoFijo > 0 || BonificacionesActivas > 0;
    }

    public class DeduccionesAdelantoSalarioViewModel
    {
        public int? SucursalTrabajoId { get; set; }
        public DateTime FechaProceso { get; set; } = DateTime.Today;
        public DateTime? FechaInicio { get; set; }
        public DateTime? FechaFin { get; set; }
        public bool PuedeCrearRegistro { get; set; }
        public bool PuedeAprobarSolicitud { get; set; }
        public bool PuedeRechazarSolicitud { get; set; }
        public List<DeduccionSucursalFiltroViewModel> Sucursales { get; set; } = new();
        public List<AdelantoCajaDisponibleViewModel> CajasDisponibles { get; set; } = new();
        public List<DeduccionAdelantoSalarioRowViewModel> Empleados { get; set; } = new();
        public decimal TotalSalarioBase => Empleados.Sum(x => x.SalarioBase);
        public decimal TotalBonoFijo => Empleados.Sum(x => x.BonoFijo);
        public decimal TotalBonificaciones => Empleados.Sum(x => x.BonificacionesBase + x.BonificacionesBono);
        public decimal TotalINSS => Empleados.Sum(x => x.INSS);
        public decimal TotalIR => Empleados.Sum(x => x.IR);
        public decimal TotalDeduccionesBase => Empleados.Sum(x => x.DeduccionesBase);
        public decimal TotalDeduccionesBono => Empleados.Sum(x => x.DeduccionesBono);
        public decimal TotalNetoDisponible => Empleados.Sum(x => x.NetoDisponible);
        public decimal TotalAdelantosActivos => Empleados.Sum(x => x.AdelantoActual);
    }

    public class AdelantoSalarioHistorialViewModel
    {
        public int? SucursalTrabajoId { get; set; }
        public string? EstadoCodigo { get; set; }
        public DateTime FechaInicio { get; set; } = new(DateTime.Today.Year, DateTime.Today.Month, 1);
        public DateTime FechaFin { get; set; } = DateTime.Today;
        public bool PuedeAprobarSolicitud { get; set; }
        public bool PuedeRechazarSolicitud { get; set; }
        public bool PuedeConfirmarCaja { get; set; }
        public bool PuedeCrearSolicitud { get; set; }
        public List<DeduccionSucursalFiltroViewModel> Sucursales { get; set; } = new();
        public List<AdelantoCajaDisponibleViewModel> CajasDisponibles { get; set; } = new();
        public List<AdelantoSalarioRegistroViewModel> Registros { get; set; } = new();
        public int TotalPendientes => Registros.Count(x => x.EsPendiente);
        public int TotalAprobados => Registros.Count(x => x.EsAprobado);
        public int TotalRechazados => Registros.Count(x => x.EstadoCodigo == "RECHAZADO");
        public decimal MontoAprobadoActivo => Registros.Where(x => x.EsAprobado && x.Activa).Sum(x => x.Monto);
    }

    public class AdelantoCajaDisponibleViewModel
    {
        public int IdCaja { get; set; }
        public int IdSucursal { get; set; }
        public string Sucursal { get; set; } = string.Empty;
    }

    public class DeduccionCargoFiltroViewModel
    {
        public int Id { get; set; }
        public string Nombre { get; set; } = string.Empty;
    }

    public class DeduccionSucursalFiltroViewModel
    {
        public int Id { get; set; }
        public string Nombre { get; set; } = string.Empty;
    }

    public class DeduccionAdelantoSalarioRowViewModel
    {
        public int EmpleadoId { get; set; }
        public int NominaEmpleadoId { get; set; }
        public int NominaPeriodoId { get; set; }
        public string CodigoEmpleado { get; set; } = string.Empty;
        public string NombreEmpleado { get; set; } = string.Empty;
        public int? CargoId { get; set; }
        public string Cargo { get; set; } = string.Empty;
        public int? SucursalTrabajoId { get; set; }
        public string Sucursal { get; set; } = string.Empty;
        public string FrecuenciaPago { get; set; } = "QUINCENAL";
        public DateTime? FechaInicio { get; set; }
        public DateTime? FechaFin { get; set; }
        public decimal SalarioBase { get; set; }
        public decimal BonoFijo { get; set; }
        public decimal BonificacionesBase { get; set; }
        public decimal BonificacionesBono { get; set; }
        public decimal IngresosBase { get; set; }
        public decimal IngresosBono { get; set; }
        public decimal INSS { get; set; }
        public decimal IR { get; set; }
        public decimal DeduccionesBase { get; set; }
        public decimal DeduccionesBono { get; set; }
        public decimal NetoBase { get; set; }
        public decimal NetoBono { get; set; }
        public decimal AdelantoActual { get; set; }
        public int? AdelantoDeduccionId { get; set; }
        public bool TieneAdelantoActivo => AdelantoActual > 0 && AdelantoDeduccionId.HasValue;
        public bool TieneBono => BonoFijo > 0 || IngresosBono > 0 || NetoBono > 0;
        public decimal NetoDisponible => NetoBase + NetoBono;
    }

    public class AdelantoSalarioEmpleadoDetalleViewModel
    {
        public int EmpleadoId { get; set; }
        public string CodigoEmpleado { get; set; } = string.Empty;
        public string NombreEmpleado { get; set; } = string.Empty;
        public string Cargo { get; set; } = string.Empty;
        public string Sucursal { get; set; } = string.Empty;
        public DateTime? FechaIngreso { get; set; }
        public decimal SalarioBase { get; set; }
        public decimal BonoFijo { get; set; }
        public List<DeduccionSucursalFiltroViewModel> Sucursales { get; set; } = new();
        public List<AdelantoCajaDisponibleViewModel> CajasDisponibles { get; set; } = new();
        public bool PuedeCrearRegistro { get; set; }
        public bool PuedeInactivarRegistro { get; set; }
        public bool PuedeAprobarSolicitud { get; set; }
        public bool PuedeRechazarSolicitud { get; set; }
        public List<AdelantoSalarioRegistroViewModel> Registros { get; set; } = new();
        public int TotalActivos => Registros.Count(x => x.EsAprobado && x.Activa);
        public int TotalInactivos => Registros.Count(x => !x.Activa);
        public decimal MontoActivo => Registros.Where(x => x.EsAprobado && x.Activa).Sum(x => x.Monto);
        public int TotalPendientes => Registros.Count(x => x.EstadoCodigo is "PENDIENTE" or "GENERADO");
    }

    public class AdelantoSalarioRegistroViewModel
    {
        public int Id { get; set; }
        public int EmpleadoId { get; set; }
        public int? SucursalTrabajoId { get; set; }
        public string CodigoEmpleado { get; set; } = string.Empty;
        public string NombreEmpleado { get; set; } = string.Empty;
        public string Cargo { get; set; } = string.Empty;
        public string Sucursal { get; set; } = string.Empty;
        public DateTime Fecha { get; set; }
        public decimal Monto { get; set; }
        public decimal MontoAplicadoBase { get; set; }
        public decimal MontoAplicadoBono { get; set; }
        public string TipoAplicacion { get; set; } = string.Empty;
        public bool Aprobado { get; set; }
        public bool Activa { get; set; }
        public int? EstadoProcesoId { get; set; }
        public string EstadoCodigo { get; set; } = string.Empty;
        public string EstadoNombre { get; set; } = string.Empty;
        public string Observacion { get; set; } = string.Empty;
        public string ObservacionRevision { get; set; } = string.Empty;
        public bool CajaConfirmada { get; set; }
        public int? CajaId { get; set; }
        public string CajaSucursal { get; set; } = string.Empty;
        public DateTime? CajaConfirmadaEn { get; set; }
        public string CajaConfirmacionObservacion { get; set; } = string.Empty;
        public bool PuedeInactivar { get; set; }
        public bool PuedeAprobar { get; set; }
        public bool PuedeRechazar { get; set; }
        public bool PuedeAnular { get; set; }
        public bool PuedeConfirmarCaja { get; set; }
        public bool EsPendiente => EstadoCodigo is "PENDIENTE" or "GENERADO";
        public bool EsAprobado => EstadoCodigo == "APROBADO" || (Aprobado && Activa && string.IsNullOrWhiteSpace(EstadoCodigo));
        public bool CajaPendiente => EsAprobado && Activa && !CajaConfirmada;
    }

    public class CrearAdelantoSalarioViewModel
    {
        [Required]
        public int EmpleadoId { get; set; }

        public DateTime? FechaProceso { get; set; }

        [Range(0.01, double.MaxValue)]
        public decimal Monto { get; set; }

        [Required]
        public string TipoAplicacion { get; set; } = "BASE";

        public string? Observacion { get; set; }
    }

    public class InactivarAdelantoSalarioViewModel
    {
        [Required]
        public int DeduccionId { get; set; }

        public string? Motivo { get; set; }
    }

    public class RevisarAdelantoSalarioViewModel
    {
        [Required]
        public int DeduccionId { get; set; }

        public int? IdCaja { get; set; }

        [Required]
        public string TipoAplicacion { get; set; } = "BASE";

        public string? Observacion { get; set; }
    }

    public class ConfirmarCajaAdelantoSalarioViewModel
    {
        [Required]
        public int DeduccionId { get; set; }

        public string? Observacion { get; set; }
    }

    public class EmpleadoSelectVM
    {
        public int Id { get; set; }
        public string Nombre { get; set; } = string.Empty;
        public string Codigo { get; set; } = string.Empty;
        public string Sucursal { get; set; } = string.Empty;
    }

    public class AdelantoSalarioComprobanteViewModel
    {
        public int DeduccionId { get; set; }
        public string EmpresaNombre { get; set; } = string.Empty;
        public string EmpresaAcronimo { get; set; } = string.Empty;
        public string EmpresaEslogan { get; set; } = string.Empty;
        public string EmpresaTelefono { get; set; } = string.Empty;
        public string EmpresaLogoDataUri { get; set; } = string.Empty;
        public string CodigoEmpleado { get; set; } = string.Empty;
        public string NombreEmpleado { get; set; } = string.Empty;
        public string CedulaEmpleado { get; set; } = string.Empty;
        public string CargoEmpleado { get; set; } = string.Empty;
        public string SucursalTrabajo { get; set; } = string.Empty;
        public DateTime FechaSolicitud { get; set; }
        public DateTime? FechaAprobacion { get; set; }
        public DateTime? FechaConfirmacionCaja { get; set; }
        public decimal Monto { get; set; }
        public decimal MontoBase { get; set; }
        public decimal MontoViatico { get; set; }
        public string TipoAplicacion { get; set; } = string.Empty;
        public string ObservacionSolicitud { get; set; } = string.Empty;
        public string ObservacionRevision { get; set; } = string.Empty;
        public string ObservacionCaja { get; set; } = string.Empty;
        public int? CajaId { get; set; }
        public string CajaSucursal { get; set; } = string.Empty;
        public string CajaCajero { get; set; } = string.Empty;
        public string AprobadorNombre { get; set; } = string.Empty;
        public string AprobadorCargo { get; set; } = string.Empty;
        public string ConfirmadoPorNombre { get; set; } = string.Empty;
        public string ConfirmadoPorCargo { get; set; } = string.Empty;
        public string GerenteSucursalNombre { get; set; } = string.Empty;
        public string GerenteSucursalCargo { get; set; } = string.Empty;
        public DateTime FechaEmision { get; set; } = DateTime.Now;
    }
}

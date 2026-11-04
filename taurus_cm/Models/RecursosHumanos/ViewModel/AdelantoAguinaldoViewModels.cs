namespace taurus_cm.Models.RecursosHumanos.ViewModel
{
    public class AdelantoAguinaldoIndexViewModel
    {
        public int Anio { get; set; } = DateTime.Today.Year;
        public bool PuedeCrearSolicitud { get; set; }
        public bool PuedeAprobarSolicitud { get; set; }
        public bool PuedeRechazarSolicitud { get; set; }
        public bool PuedeConfirmarCaja { get; set; }
        public bool EsUsuarioCaja { get; set; }
        public int? IdCajaPredeterminada { get; set; }
        public List<AdelantoAguinaldoEmpleadoSelectViewModel> Empleados { get; set; } = new();
        public List<DeduccionSucursalFiltroViewModel> Sucursales { get; set; } = new();
        public List<AdelantoCajaDisponibleViewModel> Cajas { get; set; } = new();
        public List<AdelantoAguinaldoSolicitudViewModel> Solicitudes { get; set; } = new();
    }

    public class AdelantoAguinaldoEmpleadoSelectViewModel
    {
        public int Id { get; set; }
        public string CodigoEmpleado { get; set; } = string.Empty;
        public string CodigoInss { get; set; } = string.Empty;
        public string NombreEmpleado { get; set; } = string.Empty;
        public string Sucursal { get; set; } = string.Empty;
    }

    public class AdelantoAguinaldoCalculoViewModel
    {
        public int EmpleadoId { get; set; }
        public int Anio { get; set; }
        public string TipoCalculo { get; set; } = string.Empty;
        public DateTime FechaInicioPeriodo { get; set; }
        public DateTime FechaCorteCalculo { get; set; }
        public decimal SalarioBase { get; set; }
        public decimal BonoFijo { get; set; }
        public decimal SalarioContrato { get; set; }
        public decimal SalarioMasAlto6Meses { get; set; }
        public decimal SalarioMensualAguinaldo { get; set; }
        public decimal SalarioDiarioAguinaldo { get; set; }
        public int DiasLaborados { get; set; }
        public decimal MesesLaborados { get; set; }
        public decimal MontoAguinaldo { get; set; }
        public decimal MontoAguinaldoAcumulado { get; set; }
        public decimal MontoAdelantadoPeriodo { get; set; }
        public decimal MontoDisponibleAdelanto { get; set; }
        public string NominasCalculoJson { get; set; } = "[]";
    }

    public class AdelantoAguinaldoSolicitudViewModel
    {
        public int Id { get; set; }
        public int EmpleadoId { get; set; }
        public string CodigoInss { get; set; } = string.Empty;
        public string CodigoEmpleado { get; set; } = string.Empty;
        public string NombreEmpleado { get; set; } = string.Empty;
        public string Cargo { get; set; } = string.Empty;
        public string Sucursal { get; set; } = string.Empty;
        public int? SucursalTrabajoId { get; set; }
        public int Anio { get; set; }
        public string TipoCalculo { get; set; } = string.Empty;
        public DateTime FechaSolicitud { get; set; }
        public DateTime FechaInicioPeriodo { get; set; }
        public DateTime FechaCorteCalculo { get; set; }
        public decimal SalarioMensualAguinaldo { get; set; }
        public int DiasLaborados { get; set; }
        public decimal MesesLaborados { get; set; }
        public decimal MontoSolicitado { get; set; }
        public string EstadoCodigo { get; set; } = string.Empty;
        public string EstadoNombre { get; set; } = string.Empty;
        public string Observacion { get; set; } = string.Empty;
        public string ObservacionRevision { get; set; } = string.Empty;
        public string AprobadoPor { get; set; } = string.Empty;
        public bool CajaConfirmada { get; set; }
        public Guid? CajaConfirmadaPorId { get; set; }
        public DateTime? CajaConfirmadaEn { get; set; }
        public string CajaConfirmacionObservacion { get; set; } = string.Empty;
        public int? IdCaja { get; set; }
        public bool PuedeConfirmarCaja { get; set; }
        public bool EsPendiente => EstadoCodigo is "PENDIENTE" or "GENERADO";
        public bool EsAprobado => EstadoCodigo == "APROBADO";
        public string TipoCalculoTexto => TipoCalculo == "FECHA_CORTE"
            ? "A fecha de corte"
            : "Al dia";
    }

    public class CrearAdelantoAguinaldoViewModel
    {
        public int EmpleadoId { get; set; }
        public int Anio { get; set; } = DateTime.Today.Year;
        public string TipoCalculo { get; set; } = "AL_DIA";
        public DateTime? FechaReferencia { get; set; }
        public decimal MontoSolicitado { get; set; }
        public string? Observacion { get; set; }
    }

    public class RevisarAdelantoAguinaldoViewModel
    {
        public int SolicitudId { get; set; }
        public string? ObservacionRevision { get; set; }
    }

    public class ConfirmarCajaAdelantoAguinaldoViewModel
    {
        public int SolicitudId { get; set; }
        public int IdCaja { get; set; }
        public string? Observacion { get; set; }
    }
}

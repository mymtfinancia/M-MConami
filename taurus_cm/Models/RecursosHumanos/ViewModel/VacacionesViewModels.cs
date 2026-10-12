namespace taurus_cm.Models.RecursosHumanos.ViewModel
{
    public class VacacionesIndexViewModel
    {
        public List<VacacionEmpleadoListadoViewModel> Empleados { get; set; } = new();
        public List<SucursalFiltroVacacionesViewModel> Sucursales { get; set; } = new();
        public List<DiaFeriadoNacionalVacacionesViewModel> DiasFeriadosNacionales { get; set; } = new();
        public int? SucursalId { get; set; }
        public List<VacacionEmpleadoListadoViewModel> TopSaldosAltos => Empleados
            .OrderByDescending(x => x.SaldoDisponible)
            .Take(10)
            .ToList();
        public bool PuedeCrearSolicitud { get; set; }
        public bool PuedeVerBandeja { get; set; }
        public bool PuedeSeleccionarEmpleado { get; set; }
        public int? EmpleadoActualId { get; set; }
        public bool TieneEmpleadoVinculado => EmpleadoActualId.HasValue;
    }

    public class VacacionEmpleadoListadoViewModel
    {
        public int EmpleadoId { get; set; }
        public string NombreEmpleado { get; set; } = string.Empty;
        public string CodigoEmpleado { get; set; } = string.Empty;
        public string Cargo { get; set; } = string.Empty;
        public string Sucursal { get; set; } = string.Empty;
        public DateTime? FechaIngreso { get; set; }
        public decimal SaldoDisponible { get; set; }
        public decimal DiasGanados { get; set; }
        public decimal DiasTomados { get; set; }
        public int TotalSolicitudes { get; set; }
        public string UltimoEstadoNombre { get; set; } = string.Empty;
        public string UltimoEstadoCodigo { get; set; } = string.Empty;
        public bool EsEmpleadoActual { get; set; }
        public string EstadoClaseCss =>
            UltimoEstadoCodigo == "APROBADO" ? "estado-aprobado" :
            UltimoEstadoCodigo == "RECHAZADO" || UltimoEstadoCodigo == "ANULADO" ? "estado-anulado" :
            string.IsNullOrWhiteSpace(UltimoEstadoCodigo) ? "estado-neutro" :
            "estado-pendiente";
    }

    public class VacacionesBandejaViewModel
    {
        public List<VacacionSolicitudListadoViewModel> Solicitudes { get; set; } = new();
        public bool PuedeGestionar { get; set; }
        public bool PuedeDescargarComprobante { get; set; }
        public int? EmpleadoFiltroId { get; set; }
        public string EmpleadoFiltroNombre { get; set; } = string.Empty;
    }

    public class VacacionesControlMensualViewModel
    {
        public int Anio { get; set; }
        public int Mes { get; set; }
        public int? SucursalId { get; set; }
        public string NombreMes { get; set; } = string.Empty;
        public List<SucursalFiltroVacacionesViewModel> Sucursales { get; set; } = new();
        public List<VacacionesControlMensualFilaViewModel> Filas { get; set; } = new();
        public decimal TotalRecibido => Filas.Sum(x => x.DiasRecibidos);
        public decimal TotalSolicitado => Filas.Sum(x => x.DiasSolicitados);
        public decimal TotalTomado => Filas.Sum(x => x.DiasTomados);
        public decimal TotalSaldo => Filas.Sum(x => x.SaldoDisponible);
    }

    public class SucursalFiltroVacacionesViewModel
    {
        public int Id { get; set; }
        public string Nombre { get; set; } = string.Empty;
    }

    public class DiaFeriadoNacionalVacacionesViewModel
    {
        public byte Mes { get; set; }
        public byte Dia { get; set; }
        public string Nombre { get; set; } = string.Empty;
    }

    public class SolicitudVacacionDetalleInputViewModel
    {
        public DateTime Fecha { get; set; }
        public decimal Dias { get; set; }
        public string? Observacion { get; set; }
    }

    public class VacacionesCargaInicialViewModel
    {
        public int Anio { get; set; }
        public string Observacion { get; set; } = "Carga inicial de saldo de vacaciones";
        public List<VacacionCargaInicialEmpleadoViewModel> Empleados { get; set; } = new();
        public int TotalEmpleados => Empleados.Count;
        public int TotalConCargaInicial => Empleados.Count(x => x.TieneCargaInicial);
        public int TotalDisponibles => Empleados.Count(x => !x.TieneCargaInicial);
    }

    public class VacacionCargaInicialEmpleadoViewModel
    {
        public int EmpleadoId { get; set; }
        public string CodigoEmpleado { get; set; } = string.Empty;
        public string NombreEmpleado { get; set; } = string.Empty;
        public string Cargo { get; set; } = string.Empty;
        public string Sucursal { get; set; } = string.Empty;
        public decimal SaldoActual { get; set; }
        public bool TieneCargaInicial { get; set; }
        public decimal? DiasCargaInicial { get; set; }
        public DateTime? FechaCargaInicial { get; set; }
    }

    public class VacacionesControlMensualFilaViewModel
    {
        public int EmpleadoId { get; set; }
        public string CodigoEmpleado { get; set; } = string.Empty;
        public string NombreEmpleado { get; set; } = string.Empty;
        public string Cargo { get; set; } = string.Empty;
        public string Sucursal { get; set; } = string.Empty;
        public decimal DiasRecibidos { get; set; }
        public decimal DiasSolicitados { get; set; }
        public decimal DiasTomados { get; set; }
        public decimal SaldoDisponible { get; set; }
    }

    public class VacacionEmpleadoDetalleViewModel
    {
        public int EmpleadoId { get; set; }
        public string NombreEmpleado { get; set; } = string.Empty;
        public string CodigoEmpleado { get; set; } = string.Empty;
        public string Cargo { get; set; } = string.Empty;
        public string Sucursal { get; set; } = string.Empty;
        public DateTime? FechaIngreso { get; set; }
        public decimal SaldoTotalDias { get; set; }
        public decimal DiasGanadosTotal { get; set; }
        public decimal DiasTomadosTotal { get; set; }
        public decimal DiasPagadosTotal { get; set; }
        public decimal DiasLiquidadosTotal { get; set; }
        public bool PuedeCrearSolicitud { get; set; }
        public List<VacacionSaldoResumenViewModel> SaldosPorAnio { get; set; } = new();
        public List<VacacionMovimientoViewModel> Movimientos { get; set; } = new();
    }

    public class VacacionSaldoResumenViewModel
    {
        public int VacacionEmpleadoId { get; set; }
        public int Anio { get; set; }
        public decimal DiasGanados { get; set; }
        public decimal DiasTomados { get; set; }
        public decimal DiasPagados { get; set; }
        public decimal DiasLiquidados { get; set; }
        public decimal SaldoDias { get; set; }
        public DateTime CreadoEn { get; set; }
        public DateTime? ActualizadoEn { get; set; }
    }

    public class VacacionMovimientoViewModel
    {
        public int Id { get; set; }
        public int Anio { get; set; }
        public DateTime FechaMovimiento { get; set; }
        public string TipoMovimiento { get; set; } = string.Empty;
        public decimal Dias { get; set; }
        public string Referencia { get; set; } = string.Empty;
        public string Observacion { get; set; } = string.Empty;
        public bool EsCierreMensual { get; set; }
        public DateTime CreadoEn { get; set; }
        public string TipoMovimientoTexto =>
            TipoMovimiento switch
            {
                "GANADO_DIARIO" => "Ganado diario",
                "AJUSTE_CIERRE" => "Ajuste de cierre",
                "TOMADO" => "Tomado",
                "PAGADO" => "Pagado",
                "LIQUIDADO" => "Liquidado",
                "AJUSTE_MANUAL" => "Ajuste manual",
                _ => TipoMovimiento
            };
    }

    public class VacacionSolicitudListadoViewModel
    {
        public int Id { get; set; }
        public int EmpleadoId { get; set; }
        public string NombreEmpleado { get; set; } = string.Empty;
        public string CodigoEmpleado { get; set; } = string.Empty;
        public string Cargo { get; set; } = string.Empty;
        public string Sucursal { get; set; } = string.Empty;
        public DateTime FechaSolicitud { get; set; }
        public DateTime FechaInicio { get; set; }
        public DateTime FechaFin { get; set; }
        public decimal DiasSolicitados { get; set; }
        public int EstadoProcesoId { get; set; }
        public string EstadoCodigo { get; set; } = string.Empty;
        public string EstadoNombre { get; set; } = string.Empty;
        public string ObservacionEmpleado { get; set; } = string.Empty;
        public string ObservacionRevision { get; set; } = string.Empty;
        public DateTime? FechaResolucion { get; set; }
        public DateTime? CreadoEn { get; set; }
        public DateTime? ModificadoEn { get; set; }
        public bool EsEditable => false;
        public string EstadoClaseCss =>
            EstadoCodigo == "APROBADO" ? "estado-aprobado" :
            EstadoCodigo == "RECHAZADO" || EstadoCodigo == "ANULADO" ? "estado-anulado" :
            "estado-pendiente";
    }

    public class SolicitudVacacionDetalleViewModel
    {
        public int Id { get; set; }
        public string NombreEmpleado { get; set; } = string.Empty;
        public string CodigoEmpleado { get; set; } = string.Empty;
        public string Sucursal { get; set; } = string.Empty;
        public DateTime FechaInicio { get; set; }
        public DateTime FechaFin { get; set; }
        public decimal DiasSolicitados { get; set; }
        public string ObservacionEmpleado { get; set; } = string.Empty;
        public List<SolicitudVacacionDetalleDiaViewModel> Detalle { get; set; } = new();
    }

    public class SolicitudVacacionDetalleDiaViewModel
    {
        public DateTime Fecha { get; set; }
        public decimal Dias { get; set; }
        public string Observacion { get; set; } = string.Empty;
    }

    public class VacacionSolicitudComprobanteViewModel
    {
        public int Id { get; set; }
        public int EmpleadoId { get; set; }
        public string EmpresaNombre { get; set; } = string.Empty;
        public string EmpresaAcronimo { get; set; } = string.Empty;
        public string EmpresaEslogan { get; set; } = string.Empty;
        public string EmpresaTelefono { get; set; } = string.Empty;
        public string EmpresaLogoDataUri { get; set; } = string.Empty;
        public string NombreEmpleado { get; set; } = string.Empty;
        public string CodigoEmpleado { get; set; } = string.Empty;
        public string Cargo { get; set; } = string.Empty;
        public string Sucursal { get; set; } = string.Empty;
        public DateTime FechaSolicitud { get; set; }
        public DateTime FechaInicio { get; set; }
        public DateTime FechaFin { get; set; }
        public decimal DiasSolicitados { get; set; }
        public string EstadoCodigo { get; set; } = string.Empty;
        public string EstadoNombre { get; set; } = string.Empty;
        public string ObservacionEmpleado { get; set; } = string.Empty;
        public string ObservacionRevision { get; set; } = string.Empty;
        public DateTime? FechaResolucion { get; set; }
    }
}

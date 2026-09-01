using System.ComponentModel.DataAnnotations;

namespace taurus_cm.Models.RecursosHumanos.ViewModel
{
    public class NominaViewModels
    {
        public class PeriodoNominaViewModel
        {
            public int Id { get; set; }
            public string NombrePeriodo { get; set; }
            public string RangoFechas { get; set; }
            public string TipoNomina { get; set; }
            public string TipoNominaCodigo { get; set; } = "EMPLEADO";
            public DateOnly FechaInicio { get; set; }
            public DateOnly FechaFin { get; set; }
            public decimal TotalIngresos { get; set; }
            public decimal TotalDeducciones { get; set; }
            public decimal TotalNeto => TotalIngresos - TotalDeducciones;
            public int EstadoId { get; set; }
            public string EstadoNombre { get; set; }

            public string EstadoClaseCss =>
                EstadoId == 1 ? "bg-success-subtle text-success" : "bg-warning-subtle text-warning";
        }

        public class CrearPeriodoViewModel
        {
            [Required(ErrorMessage = "El Ciclo Salarial es requerido")]
            public int CicloId { get; set; }

            [Required] public int Anio { get; set; }

            [Required] public int Mes { get; set; }

            [Required(ErrorMessage = "La fecha de inicio es requerida")]
            public DateOnly FechaInicio { get; set; }

            [Required(ErrorMessage = "La fecha fin es requerida")]
            public DateOnly FechaFin { get; set; }

            public string Observaciones { get; set; }
            public string TipoNomina { get; set; } = "EMPLEADO";
        }

        public class GestionNominaViewModel
        {
            public int PeriodoId { get; set; }
            public string NombrePeriodo { get; set; }
            public string RangoFechas { get; set; }
            public DateOnly FechaPago { get; set; }
            public string TipoNomina { get; set; } = "EMPLEADO";
            public string TipoNominaTexto { get; set; } = "Nómina de empleado";
            public int EstadoId { get; set; }
            public string EstadoNombre { get; set; }
            public bool EsSoloLectura => EstadoId != 1;

            public string EstadoClaseCss =>
                EstadoId == 1
                    ? "bg-success-subtle text-success"
                    : "bg-warning-subtle text-warning";

            public decimal TotalIngresosGeneral { get; set; }
            public decimal TotalDeduccionesGeneral { get; set; }
            public decimal TotalNetoGeneral => TotalIngresosGeneral - TotalDeduccionesGeneral;

            public List<DetalleEmpleadoNominaViewModel> Detalles { get; set; } = new();
            public decimal TotalINSSLaboral { get; set; }
            public decimal TotalINSSPatronal { get; set; }
            public decimal TotalIR { get; set; }
            public decimal TotalINATEC { get; set; }
        }

        public class DetalleEmpleadoNominaViewModel
        {
            public int NominaEmpleadoId { get; set; }
            public int EmpleadoId { get; set; }
            public string NombreCompleto { get; set; }
            public string CodigoEmpleado { get; set; }
            public string CodigoInss { get; set; }
            public string Iniciales => ObtenerIniciales(NombreCompleto);
            public string Cargo { get; set; }
            public int? SucursalTrabajoId { get; set; }
            public string Sucursal { get; set; }
            public decimal SalarioBase { get; set; }
            public decimal BonoFijo { get; set; }
            public decimal Ingresos { get; set; }
            public decimal Deducciones { get; set; }
            public decimal Neto => Ingresos - Deducciones;
            public decimal IngresosBase { get; set; }
            public decimal IngresosBono { get; set; }
            public decimal DeduccionesBase { get; set; }
            public decimal DeduccionesBono { get; set; }
            public decimal NetoBase { get; set; }
            public decimal NetoBono { get; set; }
            public decimal BaseInss { get; set; }
            public decimal InssLaboral { get; set; }
            public decimal InssPatronal { get; set; }
            public decimal Ir { get; set; }

            private string ObtenerIniciales(string nombre)
            {
                if (string.IsNullOrWhiteSpace(nombre)) return "EM";
                var parts = nombre.Split(' ', StringSplitOptions.RemoveEmptyEntries);
                if (parts.Length >= 2) return $"{parts[0][0]}{parts[1][0]}".ToUpper();
                return parts[0].Substring(0, Math.Min(2, parts[0].Length)).ToUpper();
            }
        }

        public class VerDetalleNominaViewModel
        {
            public int NominaEmpleadoId { get; set; }
            public int PeriodoId { get; set; }
            public string NombreEmpleado { get; set; }
            public string CodigoEmpleado { get; set; }
            public string Cargo { get; set; }
            public string Iniciales { get; set; }
            public string NombrePeriodo { get; set; }
            public string FechaPago { get; set; }
            public string Estado { get; set; }
            public List<ConceptoNominaViewModel> ListaIngresos { get; set; } = new();
            public List<ConceptoNominaViewModel> ListaDeducciones { get; set; } = new();
            public decimal TotalIngresosBase { get; set; }
            public decimal TotalIngresosBono { get; set; }
            public decimal TotalDeduccionesBase { get; set; }
            public decimal TotalDeduccionesBono { get; set; }
            public decimal NetoBase => TotalIngresosBase - TotalDeduccionesBase;
            public decimal NetoBono => TotalIngresosBono - TotalDeduccionesBono;
            public decimal TotalIngresos { get; set; }
            public decimal TotalDeducciones { get; set; }
            public decimal NetoPagar => TotalIngresos - TotalDeducciones;
            public List<ConceptoNominaViewModel> AportesPatronales { get; set; } = new();
            public decimal TotalAportesPatronales => AportesPatronales.Sum(x => x.Monto);
        }

        public class ReporteInssNominaViewModel
        {
            public int PeriodoId { get; set; }
            public string NombrePeriodo { get; set; }
            public string RangoFechas { get; set; }
            public string EstadoNombre { get; set; }
            public List<ReporteInssFilaViewModel> Filas { get; set; } = new();
            public decimal TotalSalarioBase => Filas.Sum(x => x.SalarioBase);
            public decimal TotalIngresosBase => Filas.Sum(x => x.IngresosBase);
            public decimal TotalBonificaciones => Filas.Sum(x => x.Bonificaciones);
            public decimal TotalDeducciones => Filas.Sum(x => x.Deducciones);
            public decimal TotalPrestamos => Filas.Sum(x => x.Prestamos);
            public decimal TotalDeduccionesBase => Filas.Sum(x => x.DeduccionesBase);
            public decimal TotalBaseInss => Filas.Sum(x => x.BaseInss);
            public decimal TotalInssLaboral => Filas.Sum(x => x.InssLaboral);
            public decimal TotalInssPatronal => Filas.Sum(x => x.InssPatronal);
            public decimal TotalInatec => Filas.Sum(x => x.Inatec);
        }

        public class ReporteInssFilaViewModel
        {
            public int NominaEmpleadoId { get; set; }
            public int EmpleadoId { get; set; }
            public string CodigoEmpleado { get; set; }
            public string NombreEmpleado { get; set; }
            public string Cargo { get; set; }
            public decimal SalarioBase { get; set; }
            public decimal IngresosBase { get; set; }
            public decimal Bonificaciones { get; set; }
            public decimal Deducciones { get; set; }
            public decimal Prestamos { get; set; }
            public decimal DeduccionesBase { get; set; }
            public decimal BaseInss { get; set; }
            public decimal InssLaboral { get; set; }
            public decimal InssPatronal { get; set; }
            public decimal Inatec { get; set; }
        }

        public class ReporteNominaBaseBonoViewModel
        {
            public int PeriodoId { get; set; }
            public string NombrePeriodo { get; set; }
            public string RangoFechas { get; set; }
            public string EstadoNombre { get; set; }
            public int? SucursalId { get; set; }
            public string SucursalNombre { get; set; } = "Todas las sucursales";
            public List<SucursalFiltroViewModel> Sucursales { get; set; } = new();
            public List<ReporteNominaBaseBonoFilaViewModel> Filas { get; set; } = new();
            public decimal TotalSalarioBase => Filas.Sum(x => x.SalarioBase);
            public decimal TotalBonoFijo => Filas.Sum(x => x.BonoFijo);
            public decimal TotalBonificaciones => Filas.Sum(x => x.Bonificaciones);
            public decimal TotalDeducciones => Filas.Sum(x => x.Deducciones);
            public decimal TotalInssLaboral => Filas.Sum(x => x.InssLaboral);
            public decimal TotalIr => Filas.Sum(x => x.Ir);
            public decimal TotalNetoBase => Filas.Sum(x => x.NetoBase);
            public decimal TotalNetoBono => Filas.Sum(x => x.NetoBono);
            public decimal TotalNeto => Filas.Sum(x => x.NetoTotal);
            public decimal TotalBaseValorPagar => Filas.Sum(x => x.BaseValorPagar);
            public decimal TotalBaseIngresos => Filas.Sum(x => x.BaseTotalIngresos);
            public decimal TotalBaseInss => Filas.Sum(x => x.BaseInssLaboral);
            public decimal TotalBaseOtrasDeducciones => Filas.Sum(x => x.BaseOtrasDeducciones);
            public decimal TotalBaseAdelanto => Filas.Sum(x => x.BaseAdelanto);
            public decimal TotalBasePrestamo => Filas.Sum(x => x.BasePrestamo);
            public decimal TotalBaseDeduccionesPlanilla => Filas.Sum(x => x.BaseTotalDeduccionesPlanilla);
            public decimal TotalBaseNeto => Filas.Sum(x => x.BaseNetoPagar);
            public decimal TotalBonoValorPagar => Filas.Sum(x => x.BonoValorPagar);
            public decimal TotalBonoIngresos => Filas.Sum(x => x.BonoTotalIngresos);
            public decimal TotalBonoInss => Filas.Sum(x => x.BonoInssLaboral);
            public decimal TotalBonoOtrasDeducciones => Filas.Sum(x => x.BonoOtrasDeducciones);
            public decimal TotalBonoAdelanto => Filas.Sum(x => x.BonoAdelanto);
            public decimal TotalBonoPrestamo => Filas.Sum(x => x.BonoPrestamo);
            public decimal TotalBonoDeduccionesPlanilla => Filas.Sum(x => x.BonoTotalDeduccionesPlanilla);
            public decimal TotalBonoNeto => Filas.Sum(x => x.BonoNetoPagar);
        }

        public class ReporteNominaBaseBonoFilaViewModel
        {
            public int NominaEmpleadoId { get; set; }
            public string CodigoEmpleado { get; set; }
            public string CodigoInss { get; set; }
            public string NombreEmpleado { get; set; }
            public string Cargo { get; set; }
            public int? SucursalTrabajoId { get; set; }
            public string Sucursal { get; set; }
            public decimal SalarioBase { get; set; }
            public decimal BonoFijo { get; set; }
            public decimal Bonificaciones { get; set; }
            public decimal Deducciones { get; set; }
            public decimal InssLaboral { get; set; }
            public decimal Ir { get; set; }
            public decimal NetoBase { get; set; }
            public decimal NetoBono { get; set; }
            public decimal NetoTotal => NetoBase + NetoBono;
            public decimal BaseSalarioMensual { get; set; }
            public decimal BaseValorPagar { get; set; }
            public decimal BaseTotalIngresos { get; set; }
            public decimal BaseInssLaboral { get; set; }
            public decimal BaseOtrasDeducciones { get; set; }
            public decimal BaseAdelanto { get; set; }
            public decimal BasePrestamo { get; set; }
            public decimal BaseTotalDeduccionesPlanilla => BaseInssLaboral + BaseOtrasDeducciones + BaseAdelanto + BasePrestamo;
            public decimal BaseNetoPagar => BaseTotalIngresos - BaseTotalDeduccionesPlanilla;
            public decimal BonoSalarioMensual { get; set; }
            public decimal BonoValorPagar { get; set; }
            public decimal BonoTotalIngresos { get; set; }
            public decimal BonoInssLaboral { get; set; }
            public decimal BonoOtrasDeducciones { get; set; }
            public decimal BonoAdelanto { get; set; }
            public decimal BonoPrestamo { get; set; }
            public decimal BonoTotalDeduccionesPlanilla => BonoInssLaboral + BonoOtrasDeducciones + BonoAdelanto + BonoPrestamo;
            public decimal BonoNetoPagar => BonoTotalIngresos - BonoTotalDeduccionesPlanilla;
        }

        public class SucursalFiltroViewModel
        {
            public int Id { get; set; }
            public string Nombre { get; set; }
        }

        public class ReporteNominaCompletaViewModel
        {
            public int PeriodoId { get; set; }
            public string NombrePeriodo { get; set; }
            public string RangoFechas { get; set; }
            public string EstadoNombre { get; set; }
            public int? SucursalId { get; set; }
            public string SucursalNombre { get; set; } = "Todas las sucursales";
            public List<SucursalFiltroViewModel> Sucursales { get; set; } = new();
            public List<ReporteNominaCompletaEmpleadoViewModel> Empleados { get; set; } = new();
            public decimal TotalIngresos => Empleados.Sum(x => x.TotalIngresos);
            public decimal TotalDeducciones => Empleados.Sum(x => x.TotalDeducciones);
            public decimal TotalNeto => Empleados.Sum(x => x.NetoPagar);
        }

        public class ReporteNominaCompletaEmpleadoViewModel
        {
            public int NominaEmpleadoId { get; set; }
            public int EmpleadoId { get; set; }
            public string CodigoEmpleado { get; set; }
            public string NombreEmpleado { get; set; }
            public string Cargo { get; set; }
            public int? SucursalTrabajoId { get; set; }
            public string Sucursal { get; set; }
            public decimal SalarioBase { get; set; }
            public decimal BonoFijo { get; set; }
            public decimal TotalIngresos { get; set; }
            public decimal TotalDeducciones { get; set; }
            public decimal NetoPagar { get; set; }
            public decimal BaseInss { get; set; }
            public decimal InssLaboral { get; set; }
            public decimal InssPatronal { get; set; }
            public decimal Ir { get; set; }
            public List<ConceptoNominaViewModel> Ingresos { get; set; } = new();
            public List<ConceptoNominaViewModel> Deducciones { get; set; } = new();
            public List<ConceptoNominaViewModel> AportesPatronales { get; set; } = new();
        }

        public class ConceptoNominaViewModel
        {
            public string Nombre { get; set; }
            public string Detalle { get; set; }
            public decimal Monto { get; set; }
            public bool EsDeduccion { get; set; }
        }
    }
}

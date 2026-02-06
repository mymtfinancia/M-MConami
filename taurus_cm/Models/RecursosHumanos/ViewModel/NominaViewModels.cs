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
        }

        public class GestionNominaViewModel
        {
            public int PeriodoId { get; set; }
            public string NombrePeriodo { get; set; }
            public string RangoFechas { get; set; }
            public DateOnly FechaPago { get; set; }
            public int EstadoId { get; set; }
            public string EstadoNombre { get; set; }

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
        }

        public class DetalleEmpleadoNominaViewModel
        {
            public int NominaEmpleadoId { get; set; }
            public int EmpleadoId { get; set; }
            public string NombreCompleto { get; set; }
            public string CodigoEmpleado { get; set; }
            public string Iniciales => ObtenerIniciales(NombreCompleto);
            public string Cargo { get; set; }
            public decimal Ingresos { get; set; }
            public decimal Deducciones { get; set; }
            public decimal Neto => Ingresos - Deducciones;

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
            public decimal TotalIngresos { get; set; }
            public decimal TotalDeducciones { get; set; }
            public decimal NetoPagar => TotalIngresos - TotalDeducciones;
            public List<ConceptoNominaViewModel> AportesPatronales { get; set; } = new();
            public decimal TotalAportesPatronales => AportesPatronales.Sum(x => x.Monto);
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

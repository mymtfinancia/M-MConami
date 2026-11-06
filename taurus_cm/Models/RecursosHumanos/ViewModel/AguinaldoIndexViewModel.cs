namespace taurus_cm.Models.RecursosHumanos.ViewModel
{
    public class AguinaldoListadoViewModel
    {
        public int Id { get; set; }
        public int Anio { get; set; }

        public int Estado { get; set; }
        public string ClaseEstado { get; set; } = string.Empty;

        public decimal TotalBruto { get; set; }
        public decimal TotalDeducciones { get; set; }
        public decimal TotalNeto { get; set; }

        public int TotalEmpleados { get; set; }

        public DateTime FechaGeneracion { get; set; }
    }

    public class AguinaldoDetalleViewModel
    {
        public int AguinaldoId { get; set; }

        public int EmpleadoId { get; set; }

        public string NombreEmpleado { get; set; } = string.Empty;
        public string CodigoEmpleado { get; set; } = string.Empty;
        public string CodigoInss { get; set; } = string.Empty;
        public string Cargo { get; set; } = "Sin cargo";
        public int? SucursalTrabajoId { get; set; }
        public string Sucursal { get; set; } = "Sin sucursal";

        public DateTime? FechaIngreso { get; set; }
        public DateTime FechaCorte { get; set; }

        public decimal SalarioBase { get; set; }
        public decimal SalarioPromedio { get; set; }
        public decimal Viatico { get; set; }
        public decimal ComisionMasAlta { get; set; }

        public int DiasLaborados { get; set; }
        public decimal MesesLaborados { get; set; }

        public decimal MontoAguinaldo { get; set; }

        public decimal AdelantoAguinaldo { get; set; }

        public decimal INSS { get; set; }
        public decimal IR { get; set; }

        public decimal NetoPagar { get; set; }
    }

    public class AguinaldoIndexViewModel
    {
        public List<AguinaldoListadoViewModel> Lista { get; set; } = new();
    }
}

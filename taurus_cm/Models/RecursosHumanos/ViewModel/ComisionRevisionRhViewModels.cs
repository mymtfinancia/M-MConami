using System.ComponentModel.DataAnnotations;

namespace taurus_cm.Models.RecursosHumanos.ViewModel
{
    public class ComisionRevisionRhPageViewModel
    {
        public int PeriodoId { get; set; }
        public string NombrePeriodo { get; set; } = string.Empty;
        public DateTime FechaInicio { get; set; }
        public DateTime FechaFin { get; set; }
        public bool PuedeEditar { get; set; }
        public ComisionRevisionEstadoViewModel Estado { get; set; } = new();
        public List<ComisionRevisionSucursalViewModel> Sucursales { get; set; } = new();
        public List<ComisionRevisionFilaViewModel> Filas { get; set; } = new();
        public List<ComisionRevisionEmpleadoSelectViewModel> EmpleadosApoyo { get; set; } = new();
    }

    public class ComisionRevisionEstadoViewModel
    {
        public bool Inicializada { get; set; }
        public bool TodoRevisado { get; set; }
        public bool TieneInconsistencias { get; set; }
        public int TotalSucursales { get; set; }
        public int SucursalesRevisadas { get; set; }
        public int TotalColaboradores { get; set; }
        public int ColaboradoresConApoyo { get; set; }
        public decimal TotalComisionOriginal { get; set; }
        public decimal TotalTitulares { get; set; }
        public decimal TotalApoyos { get; set; }
        public decimal TotalFinal => TotalTitulares + TotalApoyos;
    }

    public class ComisionRevisionSucursalViewModel
    {
        public int SucursalId { get; set; }
        public string Sucursal { get; set; } = string.Empty;
        public int Colaboradores { get; set; }
        public int ConApoyo { get; set; }
        public decimal ComisionOriginal { get; set; }
        public decimal Titulares { get; set; }
        public decimal Apoyos { get; set; }
        public string Estado { get; set; } = "PENDIENTE";
        public bool Revisada => Estado == "REVISADA";
        public bool TieneInconsistencias => Estado == "INCONSISTENCIA";
    }

    public class ComisionRevisionFilaViewModel
    {
        public int ComisionMensualId { get; set; }
        public int? EmpleadoId { get; set; }
        public string Nombre { get; set; } = string.Empty;
        public bool TieneEmpleadoVinculado { get; set; } = true;
        public string Puesto { get; set; } = string.Empty;
        public int SucursalId { get; set; }
        public string Sucursal { get; set; } = string.Empty;
        public DateTime? FechaGeneracion { get; set; }
        public int ClientesTotales { get; set; }
        public int ClientesVencidos { get; set; }
        public int ClientesCorrientes { get; set; }
        public decimal RecuperacionMes { get; set; }
        public decimal PorMora { get; set; }
        public decimal ComisionCalculada { get; set; }
        public int? RevisionId { get; set; }
        public bool TieneApoyo { get; set; }
        public int? EmpleadoApoyoId { get; set; }
        public decimal MontoTitular { get; set; }
        public decimal MontoApoyo { get; set; }
        public DateTime? FechaModificacion { get; set; }
        public bool EstaCuadrada => Math.Round(MontoTitular + MontoApoyo, 2) == Math.Round(ComisionCalculada, 2);
    }

    public class ComisionRevisionEmpleadoSelectViewModel
    {
        public int Id { get; set; }
        public string Nombre { get; set; } = string.Empty;
        public string Codigo { get; set; } = string.Empty;
        public string Sucursal { get; set; } = string.Empty;
    }

    public class ComisionRevisionGuardarSucursalRequest
    {
        [Required]
        public int PeriodoId { get; set; }

        [Required]
        public int SucursalId { get; set; }

        public List<ComisionRevisionGuardarFilaRequest> Filas { get; set; } = new();
    }

    public class ComisionRevisionGuardarFilaRequest
    {
        [Required]
        public int ComisionMensualId { get; set; }

        public bool TieneApoyo { get; set; }
        public int? EmpleadoApoyoId { get; set; }
        public decimal MontoTitular { get; set; }
        public decimal MontoApoyo { get; set; }
    }
}

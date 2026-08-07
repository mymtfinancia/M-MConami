namespace taurus_cm.Models.RecursosHumanos.DTO
{
    public class EmpleadoSPDto
    {
        // Campos principales
        public int? Id { get; set; }
        public string CodigoEmpleado { get; set; }
        public string Nombres { get; set; }
        public string Apellidos { get; set; }
        public string Cedula { get; set; }
        public string INSS { get; set; }
        public int? Sexo { get; set; }
        public DateTime? FechaNacimiento { get; set; }
        public int? EstadoCivilId { get; set; }
        public string Telefono { get; set; }
        public string Correo { get; set; }
        public string Direccion { get; set; }
        public int? ProfesionOficioId { get; set; }
        public int? NacionalidadId { get; set; }
        public int? DepartamentoResidenciaId { get; set; }
        public int? MunicipioResidenciaId { get; set; }
        public string TipoSangre { get; set; }
        public decimal? Peso { get; set; }
        public decimal? Altura { get; set; }
        public DateTime? FechaIngreso { get; set; }
        public DateTime? FechaContratacion { get; set; }
        public DateTime? FechaFinalizacion { get; set; }
        public int? DepartamentoId { get; set; }
        public int? CargoId { get; set; }
        public int? JefeInmediatoId { get; set; }
        public int? TipoContratoId { get; set; }
        public decimal? SalarioBase { get; set; }
        public decimal? BonoFijo { get; set; }
        public bool PeriodoPrueba { get; set; }
        public decimal? ViaticoExtra { get; set; }
        public int? MonedaId { get; set; }
        public int? CicloSalarialId { get; set; }
        public bool AfectoINSS { get; set; }
        public bool AfectoIR { get; set; }
        public bool ExcluirPrestamos { get; set; }
        public int? MetodoPagoId { get; set; }
        public string Banco { get; set; }
        public string NumeroCuenta { get; set; }
        // Jornadas
        public int? DiasLaboralesId { get; set; }
        public int? RangoHorasId { get; set; }
        public int? TipoJornadaId { get; set; }
        // Vinculación
        public string? UsuarioVinculadoId { get; set; }
        public int SucursalId { get; set; }

        // Listas (detalles)
        public List<EstudioDto> Estudios { get; set; } = new();
        public List<FamiliarDto> Familiares { get; set; } = new();
        public List<ExperienciaLaboralDto> ExperienciaLaboral { get; set; } = new();
        public List<ReferenciaPersonalDto> ReferenciasPersonales { get; set; } = new();
    }

    public class EstudioDto
    {
        public string NombreTitulo { get; set; }
        public string CentroEstudio { get; set; }
        public DateTime? FechaInicio { get; set; }
        public DateTime? FechaFinal { get; set; }
        public bool TieneTitulo { get; set; }
    }

    public class FamiliarDto
    {
        public string NombreCompleto { get; set; }
        public string Parentesco { get; set; }
        public string Telefono { get; set; }
    }

    public class ExperienciaLaboralDto
    {
        public string Empresa { get; set; }
        public string Puesto { get; set; }
        public DateTime? FechaInicio { get; set; }
        public DateTime? FechaFin { get; set; }
        public string MotivoSalida { get; set; }
    }

    public class ReferenciaPersonalDto
    {
        public string NombreCompleto { get; set; }
        public string Telefono { get; set; }
        public string Relacion { get; set; }
    }
}


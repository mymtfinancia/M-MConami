using taurus_data.Models.Database;

namespace taurus_cm.Models.RecursosHumanos.ViewModel
{
    public class ExpedienteEmpleado
    {
        public EmpleadosV empleado { get; set; }
        public List<Estudios> estudios { get; set; }
        public List<ExperienciaLaboral> experienciaLaborals { get; set; }
        public List<Familiares> familiares { get; set; }
        public List<ReferenciasPersonales1> referenciasPersonales1s { get; set; }
    }
}

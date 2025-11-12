namespace taurus_cm.Utils
{
    public class SecurityFilterModel
    {
        public SecurityFilterModel()
        {
            this.ListaMenu = new List<MenuSistema>();
            this.ListaGrupoProcesos = new List<GrupoProcesos>();
            this.PermisoPorRecurso = new PermisoPorRecurso();
            this.PerfilEmpresa = new PerfilEmpresa();
            this.InfoCaja = new InfoCaja();
        }

        public Guid UserLogedId { get; set; }
        public string UserLoged { get; set; } = string.Empty;
        public bool AplicaDispensa { get; set; }
        public string TelefonoSucursal { get; set; } = string.Empty;

        /// <summary>
        /// Listado del menu al que tiene acceso el usuario logeado
        /// </summary>
        public List<MenuSistema> ListaMenu { get; set; }
        /// <summary>
        /// Listado de todos los modulos a los que el usuario logado tiene acceso
        /// </summary>
        public List<GrupoProcesos> ListaGrupoProcesos { get; set; }
        /// <summary>
        /// Los permisos de lectura.escritura.reportes para el recurso que actualmente esta viualizando el usuario logeado
        /// </summary>
        public PermisoPorRecurso PermisoPorRecurso { get; set; }
        public PerfilEmpresa PerfilEmpresa { get; set; }

        /// <summary>
        /// Devuelve la informacion de la caja PENDIENTE DE APERTURAR para la sucursal del usuario logeado.
        /// </summary>
        public InfoCaja InfoCaja { get; set; }
    }

    public class MenuSistema
    {
        public int IdMenu { get; set; } = 0;
        public int IdGrupo { get; set; } = 0;
        public string GrupoSistema { get; set; } = string.Empty;
        public string NombreProceso { get; set; } = string.Empty;
        public string Area { get; set; } = string.Empty;
        public string Controlador { get; set; } = string.Empty;
        public string Accion { get; set; } = string.Empty;
        public int IdEstado { get; set; } = 0;
        public string Descripcion { get; set; } = string.Empty;
    }

    public class GrupoProcesos
    {
        public int IdGrupo { get; set; } = 0;
        public string NombreGrupo { get; set; } = string.Empty;
        public string IconoGrupo { get; set; } = string.Empty;
    }

    public class PermisoPorRecurso
    {
        public int IdUsuario { get; set; }
        public int Puesto { get; set; }
        public int IdGrupo { get; set; }
        public int IdProcesoSistema { get; set; }
        public string GrupoSistema { get; set; } = string.Empty;
        public string NombreProceso { get; set; } = string.Empty;
        public string Area { get; set; } = string.Empty;
        public string Controlador { get; set; } = string.Empty;
        public string Accion { get; set; } = string.Empty;
        public bool TieneAcceso { get; set; }
        public bool DescargaReportes { get; set; }
        public bool PuedeEditar { get; set; }
        public bool PuedeEliminar { get; set; }
    }

    public class PerfilEmpresa
    {
        public string NombreEmpresa { get; set; } = string.Empty;
        public string Slogan { get; set; } = string.Empty;
        public string Celular { get; set; } = string.Empty;
        public bool SinRiesgo { get; set; }
        public bool SmsHabilitado { get; set; }
        public bool SmsNuevaSolicitud { get; set; }
        public bool SmsConfirmacionPago { get; set; }
        public string CelSmsNuevaSol { get; set; } = string.Empty;
        public string TipoCalculoCuoa { get; set; } = string.Empty;
        public bool ImprimirCopiaRecibo { get; set; }
        public bool Geolocalizacion { get; set; }
        public int FrecuenciaDeRastreo { get; set; }
        public int EstadoDeFacturacion { get; set; }
        public string MensajeSistema { get; set; } = string.Empty;
        public string ApiKey { get; set; } = string.Empty;
    }

    public class InfoCaja
    {
        public int IdCaja { get; set; }
        public int IdSucursal { get; set; }
        public string Sucursal { get; set; } = string.Empty;
    }

}
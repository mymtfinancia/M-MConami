using taurus_data.Models.Database;

namespace taurus_data.Models.Cliente
{
    public class ModeloCliente
    {
        public ModeloCliente()
        {
            DatosGeneralesCliente = new DatosGeneralesCliente();
            DatosConyugue = new DatosConyugue();
            DatosDelFiador = new DatosDelFiador();
            DatosDelNegocio = new DatosDelNegocio();
            SolicitudCredito = new SolicitudCredito();

            Municipios = new List<Municipios>();
            Departamentos = new List<Departamentos>();
            Profesiones = new List<Profesiones>();
            TipoNegocio = new List<TipoNegocio>();
            Colaboradores = new List<ObtenerUsuariosResult>();
        }

        public DatosGeneralesCliente DatosGeneralesCliente { get; set; }
        public DatosConyugue DatosConyugue { get; set; }
        public DatosDelFiador DatosDelFiador { get; set; }
        public DatosDelNegocio DatosDelNegocio { get; set; }
        public SolicitudCredito SolicitudCredito { get; set; }
        public List<Garantias> Garantias { get; set; } = new List<Garantias>();
        public List<ConsultaCrediticia> ConsultaCrediticia { get; set; } = new List<ConsultaCrediticia>();
        public List<ReferenciasPersonales> ReferenciasPersonales { get; set; } = new List<ReferenciasPersonales>();

        //Catalogos
        public List<Municipios> Municipios { get; set; }
        public List<Departamentos> Departamentos { get; set; }
        public List<Profesiones> Profesiones { get; set; }
        public List<TipoNegocio> TipoNegocio { get; set; }
        public List<Pais> Paises { get; set; } = new List<Pais>();
        public List<ObtenerUsuariosResult> Colaboradores { get; set; }
        public List<ProductoGarantia> Productos { get; set; } = new List<ProductoGarantia>();
        public List<MarcaGarantia> MarcaGarantia { get; set; } = new List<MarcaGarantia>();
        public int? IdSucursal { get; set; }
    }
}

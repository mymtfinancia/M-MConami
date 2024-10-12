using taurus_data.Models.Database;

namespace taurus_cm.Models.Cliente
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
        }

        public DatosGeneralesCliente DatosGeneralesCliente { get; set; }
        public DatosConyugue DatosConyugue { get; set; }
        public DatosDelFiador DatosDelFiador { get; set; }
        public DatosDelNegocio DatosDelNegocio { get; set; }
        public SolicitudCredito SolicitudCredito { get; set; }
    }
}
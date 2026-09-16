using taurus_data.Models.Cliente;
using taurus_data.Models.Database;
using taurus_data.Repositories;

namespace taurus_data.Interfaces
{
    public interface IDatosGeneralesClienteRepository : IRepository<DatosGeneralesCliente>
    {
        Task CrearDatosGeneralesCliente(DatosGeneralesCliente cliente, SolicitudCredito credito);
        Task ActualizarDatosCliente(DatosGeneralesCliente cliente, SolicitudCredito credito);

        Task<InformacionClienteV> ObtenerInfoCliente(int id);
        Task<IEnumerable<SolicitudCreditoV>> ObtenerCreditosPorCliente(int id);
        Task<ModeloCliente> ObtenerDatosCredito(int id, int idSoliitud);
        Task<ModeloCliente> ObtenerResumenCliente(int id);
        Task<SP_CalcularCuotaResult> CalcularCuota(int modalidad, decimal capital, decimal seguro, decimal interesMensual, decimal plazoMeses, decimal cuotaDigitada, int diasDeCredito);
        Task<IEnumerable<DatosGeneralesColaboradorV>> ObtenerColaboradores();
        Task<IEnumerable<InformacionClienteV>> ObtenerInfoClienteMultiple();
        Task<IEnumerable<CarteraV>> ObtenerCarteraCliente(int idCliente);
        Task<DatosGeneralesCliente> ObtenerClientePorCedula(string cedula);
    }
}

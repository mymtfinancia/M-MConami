using Microsoft.EntityFrameworkCore;
using taurus_cm.Helpers;
using taurus_cm.Models.Cliente;
using taurus_data.Constants;
using taurus_data.Extensions;
using taurus_data.Interfaces;
using taurus_data.Models.Database;
using taurus_data.Models.Vendor;

namespace taurus_cm.DataAccess.Cliente
{
    public class ProspeccionesDataAccess
    {
        private readonly credit_managerContext _context;
        private readonly IApplicationUser _applicationUser;

        public ProspeccionesDataAccess(
            credit_managerContext context,
            IApplicationUser applicationUser)
        {
            _context = context;
            _applicationUser = applicationUser;
        }

        public async Task<DataTableAjaxResult<ProspeccionSeguimientoRowViewModel>> ObtenerSeguimientoDatatableAsync(
            DataTableAjaxRequest dataTableRequest,
            DateTime fechaInicio,
            DateTime fechaFin,
            int sucursalId = 0,
            int gestorId = 0,
            int filtroComentario = 0)
        {
            var dataTable = dataTableRequest.GetProcessed();
            var inicio = fechaInicio == default ? DateTime.Now.Date : fechaInicio.Date;
            var finExclusivo = (fechaFin == default ? DateTime.Now.Date : fechaFin.Date).AddDays(1);

            IQueryable<ProspeccionesV> prospecciones = _context.ProspeccionesV
                .AsNoTracking()
                .Where(x => x.CreadoEn.HasValue &&
                            x.CreadoEn.Value >= inicio &&
                            x.CreadoEn.Value < finExclusivo);

            prospecciones = await AplicarRestriccionesProspeccionesAsync(prospecciones);

            if (sucursalId > 0)
                prospecciones = prospecciones.Where(x => x.SucursalId == sucursalId);

            if (gestorId > 0)
                prospecciones = prospecciones.Where(x => x.GestorId == gestorId);

            if (filtroComentario == 1)
                prospecciones = prospecciones.Where(x => x.ResultadoVisita == null || x.ResultadoVisita.Trim() == string.Empty);

            if (filtroComentario == 2)
                prospecciones = prospecciones.Where(x => x.ResultadoVisita != null && x.ResultadoVisita.Trim() != string.Empty);

            var query =
                from p in prospecciones
                join g in _context.DatosGeneralesColaboradorV.AsNoTracking()
                    on p.GestorId equals g.Id into gestorJoin
                from g in gestorJoin.DefaultIfEmpty()
                select new ProspeccionSeguimientoRowViewModel
                {
                    Id = p.Id,
                    Nombre = p.Nombre ?? string.Empty,
                    Cedula = p.Cedula ?? string.Empty,
                    Telefono = p.Telefono ?? string.Empty,
                    Sucursal = p.Sucursal ?? string.Empty,
                    Gestor = g.Id > 0 ? ((g.Nombres ?? string.Empty) + " " + (g.Apellidos ?? string.Empty)).Trim() : "Sin gestor",
                    TipoNegocio = p.TipoNegocio ?? string.Empty,
                    TipoCliente = p.TipoCliente ?? string.Empty,
                    ResultadoVisita = p.ResultadoVisita ?? string.Empty,
                    FechaProximaVisita = p.FechaProximaVisita,
                    EstadoProximaVisita = p.EstadoProximaVisita ?? string.Empty,
                    CreadoEn = p.CreadoEn
                };

            return await query.GetPaginatedForDataTable(dataTable,
                x => x.Nombre.Contains(dataTable.Search) ||
                     x.Cedula.Contains(dataTable.Search) ||
                     x.Telefono.Contains(dataTable.Search) ||
                     x.Sucursal.Contains(dataTable.Search) ||
                     x.Gestor.Contains(dataTable.Search) ||
                     x.TipoNegocio.Contains(dataTable.Search) ||
                     x.TipoCliente.Contains(dataTable.Search) ||
                     x.ResultadoVisita.Contains(dataTable.Search));
        }

        public async Task<List<ProspeccionSeguimientoRowViewModel>> ObtenerSeguimientoExcelAsync(
            DateTime fechaInicio,
            DateTime fechaFin,
            int sucursalId = 0,
            int gestorId = 0)
        {
            var inicio = fechaInicio == default ? DateTime.Now.Date : fechaInicio.Date;
            var finExclusivo = (fechaFin == default ? DateTime.Now.Date : fechaFin.Date).AddDays(1);

            IQueryable<ProspeccionesV> prospecciones = _context.ProspeccionesV
                .AsNoTracking()
                .Where(x => x.CreadoEn.HasValue &&
                            x.CreadoEn.Value >= inicio &&
                            x.CreadoEn.Value < finExclusivo);

            prospecciones = await AplicarRestriccionesProspeccionesAsync(prospecciones);

            if (sucursalId > 0)
                prospecciones = prospecciones.Where(x => x.SucursalId == sucursalId);

            if (gestorId > 0)
                prospecciones = prospecciones.Where(x => x.GestorId == gestorId);

            return await (
                from p in prospecciones
                join g in _context.DatosGeneralesColaboradorV.AsNoTracking()
                    on p.GestorId equals g.Id into gestorJoin
                from g in gestorJoin.DefaultIfEmpty()
                select new ProspeccionSeguimientoRowViewModel
                {
                    Id = p.Id,
                    Nombre = p.Nombre ?? string.Empty,
                    Cedula = p.Cedula ?? string.Empty,
                    Telefono = p.Telefono ?? string.Empty,
                    Sucursal = p.Sucursal ?? string.Empty,
                    Gestor = g.Id > 0 ? ((g.Nombres ?? string.Empty) + " " + (g.Apellidos ?? string.Empty)).Trim() : "Sin gestor",
                    TipoNegocio = p.TipoNegocio ?? string.Empty,
                    TipoCliente = p.TipoCliente ?? string.Empty,
                    Direccion = p.Direccion ?? string.Empty,
                    ResultadoVisita = p.ResultadoVisita ?? string.Empty,
                    FechaProximaVisita = p.FechaProximaVisita,
                    EstadoProximaVisita = p.EstadoProximaVisita ?? string.Empty,
                    CreadoEn = p.CreadoEn
                })
                .OrderBy(x => x.Sucursal)
                .ThenBy(x => x.Gestor)
                .ThenByDescending(x => x.CreadoEn)
                .ToListAsync();
        }

        public async Task<List<SeguimientoProspeccionesSolicitudCreditoSucursalResult>> ObtenerSeguimientoSolicitudSucursalAsync(
            DateTime fechaInicio,
            DateTime fechaFin,
            int sucursalId = 0)
        {
            var resultado = await _context.Procedures.SeguimientoProspeccionesSolicitudCreditoSucursalAsync(
                fechaInicio.Date,
                fechaFin.Date,
                sucursalId > 0 ? sucursalId : null);

            var usuario = _applicationUser.UsuarioLogeado;
            if (usuario == null)
                return new List<SeguimientoProspeccionesSolicitudCreditoSucursalResult>();

            var idsSucursales = (await _applicationUser.ObtenerSucursalesAsignadasAsync())
                .Select(x => x.IdSucursal)
                .ToHashSet();

            if (usuario.IdPuesto == (int)EnumPuestos.Promotor
                || usuario.IdPuesto == (int)EnumPuestos.OficialDeCredito)
                return new List<SeguimientoProspeccionesSolicitudCreditoSucursalResult>();

            return RestriccionesHelper.AplicarRestricciones_SP(
                resultado,
                usuario,
                x => x.Where(r => r.SucursalId == usuario.IdSucursal).ToList(),
                x => x.Where(r => idsSucursales.Contains(r.SucursalId)).ToList());
        }

        public async Task<List<SeguimientoProspeccionesSolicitudCreditoGestorResult>> ObtenerSeguimientoSolicitudGestorAsync(
            DateTime fechaInicio,
            DateTime fechaFin,
            int sucursalId = 0,
            int gestorId = 0)
        {
            var resultado = await _context.Procedures.SeguimientoProspeccionesSolicitudCreditoGestorAsync(
                fechaInicio.Date,
                fechaFin.Date,
                gestorId > 0 ? gestorId : null,
                sucursalId > 0 ? sucursalId : null);

            var usuario = _applicationUser.UsuarioLogeado;
            if (usuario == null)
                return new List<SeguimientoProspeccionesSolicitudCreditoGestorResult>();

            var idsSucursales = (await _applicationUser.ObtenerSucursalesAsignadasAsync())
                .Select(x => x.IdSucursal)
                .ToHashSet();

            return RestriccionesHelper.AplicarRestricciones_SP(
                resultado,
                usuario,
                x => x.Where(r => r.SucursalId == usuario.IdSucursal).ToList(),
                x => x.Where(r => idsSucursales.Contains(r.SucursalId)).ToList(),
                x => x.Where(r => r.GestorId == usuario.Id).ToList());
        }

        public async Task<bool> ExisteProspeccionPermitidaAsync(int id)
        {
            IQueryable<ProspeccionesV> query = _context.ProspeccionesV
                .AsNoTracking()
                .Where(x => x.Id == id);

            query = await AplicarRestriccionesProspeccionesAsync(query);
            return await query.AnyAsync();
        }

        public async Task<ProspeccionSeguimientoConteosViewModel> ObtenerSeguimientoConteosAsync(
            DateTime fechaInicio,
            DateTime fechaFin,
            int sucursalId = 0,
            int gestorId = 0)
        {
            var inicio = fechaInicio == default ? DateTime.Now.Date : fechaInicio.Date;
            var finExclusivo = (fechaFin == default ? DateTime.Now.Date : fechaFin.Date).AddDays(1);

            IQueryable<ProspeccionesV> query = _context.ProspeccionesV
                .AsNoTracking()
                .Where(x => x.CreadoEn.HasValue &&
                            x.CreadoEn.Value >= inicio &&
                            x.CreadoEn.Value < finExclusivo);

            query = await AplicarRestriccionesProspeccionesAsync(query);

            if (sucursalId > 0)
                query = query.Where(x => x.SucursalId == sucursalId);

            if (gestorId > 0)
                query = query.Where(x => x.GestorId == gestorId);

            return new ProspeccionSeguimientoConteosViewModel
            {
                SinRevision = await query.CountAsync(x => x.ResultadoVisita == null || x.ResultadoVisita.Trim() == string.Empty),
                ConComentarios = await query.CountAsync(x => x.ResultadoVisita != null && x.ResultadoVisita.Trim() != string.Empty),
                Todos = await query.CountAsync()
            };
        }

        public async Task<DataTableAjaxResult<SeguimientoProspeccionesV>> ObtenerResumenProspeccionesAsync(
            DataTableAjaxRequest dataTableRequest,
            int sucursalId = 0,
            int gestorId = 0)
        {
            var dataTable = dataTableRequest.GetProcessed();
            var query = _context.SeguimientoProspeccionesV.AsNoTracking();
            query = await AplicarRestriccionesResumenAsync(query);

            if (sucursalId > 0)
                query = query.Where(x => x.SucursalId == sucursalId);
            if (gestorId > 0)
                query = query.Where(x => x.GestorId == gestorId);

            return await query.GetPaginatedForDataTable(dataTable,
                x => x.Gestor.Contains(dataTable.Search) || x.Sucursal.Contains(dataTable.Search));
        }

        public async Task<List<SeguimientoProspeccionesV>> ObtenerResumenProspeccionesExcelAsync(
            int sucursalId = 0,
            int gestorId = 0)
        {
            var query = _context.SeguimientoProspeccionesV.AsNoTracking();
            query = await AplicarRestriccionesResumenAsync(query);

            if (sucursalId > 0)
                query = query.Where(x => x.SucursalId == sucursalId);
            if (gestorId > 0)
                query = query.Where(x => x.GestorId == gestorId);

            return await query.OrderBy(x => x.Sucursal).ThenBy(x => x.Gestor).ToListAsync();
        }

        private async Task<IQueryable<ProspeccionesV>> AplicarRestriccionesProspeccionesAsync(IQueryable<ProspeccionesV> query)
        {
            var usuario = _applicationUser.UsuarioLogeado;
            if (usuario == null)
                return query.Where(x => false);

            var sucursalesAsignadas = await _applicationUser.ObtenerSucursalesAsignadasAsync();
            var idsSucursales = sucursalesAsignadas.Select(x => x.IdSucursal).ToList();

            return RestriccionesHelper.AplicarRestricciones(
                query,
                usuario,
                data => data.Where(x => x.SucursalId == usuario.IdSucursal),
                data => data.Where(x => x.SucursalId.HasValue && idsSucursales.Contains(x.SucursalId.Value)),
                data => data.Where(x => x.GestorId == usuario.Id));
        }

        private async Task<IQueryable<SeguimientoProspeccionesV>> AplicarRestriccionesResumenAsync(
            IQueryable<SeguimientoProspeccionesV> query)
        {
            var usuario = _applicationUser.UsuarioLogeado;
            if (usuario == null)
                return query.Where(x => false);

            var sucursalesAsignadas = await _applicationUser.ObtenerSucursalesAsignadasAsync();
            var idsSucursales = sucursalesAsignadas.Select(x => x.IdSucursal).ToList();

            return RestriccionesHelper.AplicarRestricciones(
                query,
                usuario,
                data => data.Where(x => x.SucursalId == usuario.IdSucursal),
                data => data.Where(x => idsSucursales.Contains(x.SucursalId)),
                data => data.Where(x => x.GestorId == usuario.Id));
        }
    }
}

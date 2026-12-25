using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using OfficeOpenXml;
using OfficeOpenXml.Table;
using System.Linq;
using System.Text.Json;
using taurus_cm.Areas.Core.Controllers;
using taurus_cm.DataAccess.Cliente;
using taurus_cm.Helpers;
using taurus_cm.Models.Cliente;
using taurus_data.Models.ViewModels;
using taurus_cm.Utils;
using taurus_data.Constants;
using taurus_data.Interfaces;
using taurus_data.Models.Cliente;
using taurus_data.Models.Database;
using taurus_data.Models.Database.Manual;
using Wangkanai.Detection.Services;
using Wangkanai.Extensions;
using Microsoft.EntityFrameworkCore.Diagnostics.Internal;
using taurus_cm.Areas.RecursosHumanos.Controllers;
using Telerik.Reporting;
using ModeloCliente = taurus_data.Models.Cliente.ModeloCliente;

namespace taurus_cm.Areas.Cliente.Controllers
{
    [SecurityFilter]
    [Area("Cliente")]
    public class HomeController : BaseController
    {
        private readonly ILogger<HomeController> _logger;
        private readonly IUnitOfWork _unitOfWork;
        private readonly credit_managerContext _context;
        private readonly IApplicationUser _aplication;
        private readonly ClienteGuardadoDataAccess _clienteGuardado;

        public HomeController(ILogger<HomeController> logger, IUnitOfWork unitOfWork, IHttpContextAccessor accessor,
            IConfiguration configuration, credit_managerContext context, IApplicationUser applicationUser,
            ClienteGuardadoDataAccess clienteGuardado) : base(accessor, configuration)
        {
            _unitOfWork = unitOfWork;
            _logger = logger;
            _context = context;
            _aplication = applicationUser;
            _clienteGuardado = clienteGuardado;
        }

        public async Task<IActionResult> AppHome()
        {
            DatosGeneralesColaborador usuarioLogeado = await _context.DatosGeneralesColaborador
                .Where(a => a.UserId.ToLower().Equals(_userLoggedId.ToString().ToLower())).FirstOrDefaultAsync();

            if (usuarioLogeado.Puesto == (int)EnumPuestos.SuperAdministrador 
                || usuarioLogeado.Puesto == (int)EnumPuestos.GerenteGeneral 
                ||  usuarioLogeado.Puesto == (int)EnumPuestos.SupervisorDeCreditos
                || usuarioLogeado.Puesto == (int)EnumPuestos.GerenteOperativa
                || usuarioLogeado.Puesto == (int)EnumPuestos.GerenteRegional)
            {
                return RedirectToAction("Wellcome");
            }
            else
                return RedirectToAction("RutaDeTrabajo", "Cobranza", new { Area = "Credit" });
        }

        [SecurityFilter("AppHome")]
        [HttpGet]
        public async Task<IActionResult> Wellcome(int? idSucursal, int? idOficial)
        {
            var aniversarios = await ObtenerAniversariosLaboralesAsync();
            var sucursalesAsignadas = await _aplication.ObtenerSucursalesAsignadasAsync();
            var idsSucursales = sucursalesAsignadas.Select(s => s.IdSucursal).ToList();

            IQueryable<MetasGestorV> metas = _context.MetasGestorV.Where(m => m.FechaCreacion.Date == DateTime.Now.Date);

            IQueryable<PrimerPagoV> primerosPagos = _context.PrimerPagoV;

            var gestores = await _context.Procedures.ObtenerUsuariosAsync(_aplication.UsuarioLogeado.UserId);

            metas = RestriccionesHelper.AplicarRestricciones(
                metas,
                _aplication.UsuarioLogeado,
                metas => metas.Where(m => m.IdSucursal == _aplication.UsuarioLogeado.IdSucursal),
                metas => metas.Where(m => idsSucursales.Contains(m.IdSucursal)));

            List<sp_MetasConsolidadoSucursalResult> resul = await _context.Procedures.sp_MetasConsolidadoSucursalAsync(null,null);
            List<SP_EstadisticasResult> data = await _context.Procedures.SP_EstadisticasAsync();

            resul = RestriccionesHelper.AplicarRestricciones_SP(
                resul,
                _aplication.UsuarioLogeado,
                resul => resul.Where(r => r.IdSucursal == _aplication.UsuarioLogeado.IdSucursal).ToList(),
                resul => resul.Where(r => idsSucursales.Contains(r.IdSucursal)).ToList());

            data = RestriccionesHelper.AplicarRestricciones_SP(
                data,
                _aplication.UsuarioLogeado,
                data => data.Where(d => d.IdSucursal == _aplication.UsuarioLogeado.IdSucursal).ToList(),
                data => data.Where(d=> idsSucursales.Contains(d.IdSucursal.Value)).ToList());

            primerosPagos = RestriccionesHelper.AplicarRestricciones(
                primerosPagos,
                _aplication.UsuarioLogeado,
                primerosPagos => primerosPagos.Where(m => m.IdSucursal == _aplication.UsuarioLogeado.IdSucursal),
                primerosPagos => primerosPagos.Where(m => idsSucursales.Contains(m.IdSucursal)));

            List<MetasGestorV> MetasGestor = await metas.ToListAsync();
            List<PrimerPagoV> primerPagoVs = await primerosPagos.ToListAsync();

            if (idSucursal.HasValue && idSucursal != 0)
            {
                resul = resul.Where(s => s.IdSucursal == idSucursal).ToList();
                MetasGestor = MetasGestor.Where(a => a.IdSucursal == idSucursal).ToList();
                data = data.Where(d => d.IdSucursal == idSucursal).ToList();
                primerPagoVs = primerPagoVs.Where(p => p.IdSucursal == idSucursal).ToList();
            }

            if (idOficial.HasValue && idOficial != 0)
                MetasGestor = MetasGestor.Where(a => a.Idpromotor == idOficial).ToList();

            var sucursales = await _context.Sucursal.ToListAsync();

            ViewBag.SP_EstadisticasResult = data;
            ViewBag.ObtenerUsuariosResult = gestores;
            ViewBag.IdSucursalSeleccionada = idSucursal ?? 0;
            ViewBag.IdOficialSeleccionado = idOficial ?? 0;
            ViewBag.Sucursal = sucursales;
            ViewBag.sp_MetasConsolidadoSucursalResult = resul;
            ViewBag.PrimerosPagos = primerPagoVs;
            ViewBag.AniversariosLaborales = aniversarios;
            await _context.DisposeAsync();
            return View(MetasGestor);
        }
        
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> MarcarAniversariosLaboralesVistos([FromBody] MarcarAniversariosLaboralesRequest request)
        {
            if (request?.ColaboradorIds == null || request.ColaboradorIds.Count == 0)
                return Json(new { success = false, message = "No hay aniversarios para marcar." });

            var puestosPermitidos = new[] { 4, 2, 9 };
            if (_aplication.UsuarioLogeado == null || !puestosPermitidos.Contains(_aplication.UsuarioLogeado.IdPuesto))
                return Forbid();

            var ids = request.ColaboradorIds.Distinct().ToList();
            var jsonIds = JsonSerializer.Serialize(ids);
            var anio = DateTime.Now.Year;

            await _context.Database.ExecuteSqlInterpolatedAsync(
                $"EXEC RH.sp_MarcarAniversariosLaboralesVistos @UsuarioId={_userLoggedId}, @AnioAniversario={anio}, @Colaboradores={jsonIds}");

            return Json(new { success = true });
        }

        private async Task<List<AniversarioLaboralViewModel>> ObtenerAniversariosLaboralesAsync()
        {
            var puestosPermitidos = new[] { 4, 2, 9 };
            if (_aplication.UsuarioLogeado == null || !puestosPermitidos.Contains(_aplication.UsuarioLogeado.IdPuesto))
                return new List<AniversarioLaboralViewModel>();

            var hoy = DateTime.Now;
            var anio = hoy.Year;
            var empleados = await _context.EmpleadosV
                .AsNoTracking()
                .Where(e => e.EstadoId == 2
                    && !string.IsNullOrEmpty(e.TiempoLaborado)
                    && e.FechaIngreso.Month == hoy.Month
                    && e.FechaIngreso.Day == hoy.Day
                    && e.FechaIngreso.Year < anio
                    && !_context.NotificacionAniversarioLaboral.Any(n =>
                        n.ColaboradorId == e.Id &&
                        n.UsuarioId == _userLoggedId &&
                        n.AnioAniversario == anio))
                .Select(e => new { e.Id, e.NombreCompleto, e.FechaIngreso })
                .ToListAsync();

            return empleados
                .Select(e => new AniversarioLaboralViewModel
                {
                    ColaboradorId = e.Id,
                    NombreCompleto = e.NombreCompleto,
                    AniosCumplidos = anio - e.FechaIngreso.Year
                })
                .Where(e => e.AniosCumplidos >= 1)
                .ToList();
        }

        public async Task<IActionResult> ExcelMetaSucursal(int idSucursal)
        {
            var sucursalesAsignadas = await _aplication.ObtenerSucursalesAsignadasAsync();
            var idsSucursales = sucursalesAsignadas.Select(s => s.IdSucursal).ToList();

            List<sp_MetasConsolidadoSucursalResult> resul = await _context.Procedures.sp_MetasConsolidadoSucursalAsync(null, null);

            resul = RestriccionesHelper.AplicarRestricciones_SP(
                resul,
                _aplication.UsuarioLogeado,
                resul => resul.Where(r => r.IdSucursal == _aplication.UsuarioLogeado.IdSucursal).ToList(),
                resul => resul.Where(r => idsSucursales.Contains(r.IdSucursal)).ToList());

            //filtrando data por sucursal
            if (idSucursal != 0)
            {
                resul = resul.Where(s => s.IdSucursal == idSucursal).ToList();
            }
            var data = resul.Select(r => new
            {
                IDSucursal = r.IdSucursal,
                NombreSucursal = r.Sucursal,
                TotalCobrosARealizar = r.CobrosARealizarTotal,
                TotalCobrosRealizados = r.CobrosHechosTotal,
                PorcentajeCobrosRealizados = r.PorcentajeCobrosHechos,
                MetaDia = r.MetaTotalDia,
                r.TotalRecuperadoDia,
                r.PorcentajeMetaDia,
                CobrosEnMora = r.CobrosHechosMora,
                MetaMoraCorriente = r.MetaTotalMora,
                r.TotalRecuperadoMora,
                r.PorcentajeMetaMora,
                CobrosEnMoraVencida = r.CobrosHechosMoraVencida,
                MetaMoraVencida = r.MetaTotalVencida,
                r.TotalRecuperadoVencido,
                PorcentajeMetaVencida = r.PorcentajeMetaVencido,
                RecuperacionOtrosConceptos = r.RecuperacionOtros,
                TotalGeneralRecuperado = r.TotalRecuperado,
                r.MoraCorrienteTotal,
                r.CantidadCreditosCorriente,
                r.MoraVencidaTotal,
                CantidadCreditosVencida = r.CantidadCreditosVencidaTotal,
                PorcentajeMetaMoraCorriente = r.PorMetaMora,
                PorcentajeMetaMoraVencida = r.PorMetaMoraVencida,
                r.CobrosARealizarMoraDia,
                r.CobrosHechosMoraDia,
                MetaMoraDia = r.MetaTotalMoraDia,
                 r.TotalRecuperadoMoraDia,
                r.PorcentajeMetaMoraDia
            }).ToList();

            using var package = new ExcelPackage();
            using ExcelWorksheet sheet = package.Workbook.Worksheets.Add("Metas");

            sheet.Cells["A2"].Value = "Reporte de metas por Sucursal";

            //Cargando tabla.
            var range = sheet.Cells["A4"].LoadFromCollection(data, true, TableStyles.Light20);
            var table = sheet.Tables.FirstOrDefault();

            //Columnas.
            int[] integerColumns = new[] { 3, 4, 6, 7, 9, 10, 11, 13, 14, 15, 17, 18, 19, 20, 21, 22, 25, 26, 27,28 };

            //Formato de columnas de tabla.
            if (table is not null)
            {
                table.ShowTotal = true;
                ExcelHelper.SetColumnsFormat(sheet, table, integerColumns, ExcelHelper.NUMBER_PRECISION_2_FORMAT, RowFunctions.Sum);
                
            }

            //Ajustando todas las columnas.
            range.AutoFitColumns();
            return File(new MemoryStream(package.GetAsByteArray()), MimeType.EXCEL, $"Metas por Sucursal {DateTime.Now:dd/MM/yyyy}.xlsx");
        }

        public async Task<IActionResult> ExcelMetasGestor(int idSucursal,int idOficial)
        {
            var sucursalesAsignadas = await _aplication.ObtenerSucursalesAsignadasAsync();
            var idsSucursales = sucursalesAsignadas.Select(s => s.IdSucursal).ToList();

            IQueryable<MetasGestorV> metas = _context.MetasGestorV.Where(m => m.FechaCreacion.Date == DateTime.Now.Date);

            metas = RestriccionesHelper.AplicarRestricciones(
                metas,
                _aplication.UsuarioLogeado,
                metas => metas.Where(m => m.IdSucursal == _aplication.UsuarioLogeado.IdSucursal),
                metas => metas.Where(m => idsSucursales.Contains(m.IdSucursal)));

            //filtrando data por sucursal
            if (idSucursal != 0)
            {
                metas = metas.Where(s => s.IdSucursal == idSucursal);
            }

            if (idOficial != 0)
            {
                metas = metas.Where(s => s.Idpromotor == idOficial);
            }

            List<MetasGestorV> MetasGestor = await metas.ToListAsync();

            var data = MetasGestor.Select(r => new
            {
                
                NombreGestor = r.Promotor,
                Sucursal = r.Sucursal,

                //tienen que ir estos encabezados: Cobro del día
                CtesCobroDia = r.CobrosArealizar,
                MontoCobroDia = r.TotalRecuperarDia,

                // Del día en mora
                CtesDiaMora = r.CobrosArealizarMoraDia,
                MontoDiaMora = r.TotalRecuperarMoraDia,

                // Meta del día
                CtesMetaDia = r.CobrosArealizar + r.CobrosArealizarMoraDia,
                MontoMetaDia = r.TotalRecuperarDia + r.TotalRecuperarMoraDia,

                // Mora corriente
                CtesMoraCorriente = r.CantidadCreditosCorriente,
                MontoMoraCorriente = r.TotalRecuperarMora,

                // Mora vencida
                CtesMoraVencida = r.CantidadCreditosVencida,
                MontoMoraVencida = r.TotalRecuperarMoraVencida,

                // Meta Total
                CtesMetaTotal = r.CobrosArealizar + r.CobrosArealizarMoraDia + r.CantidadCreditosCorriente + r.CantidadCreditosVencida,
                MontoMetaTotal = r.TotalRecuperarDia + r.TotalRecuperarMoraDia + r.TotalRecuperarMora + r.TotalRecuperarMoraVencida,
            }).ToList().OrderBy(c=> c.Sucursal).ThenBy(c=> c.NombreGestor);

            using var package = new ExcelPackage();
            using ExcelWorksheet sheet = package.Workbook.Worksheets.Add("Metas");

            sheet.Cells["A2"].Value = "Reporte de metas Gestor";

            //Cargando tabla.
            var range = sheet.Cells["A4"].LoadFromCollection(data, true, TableStyles.Light20);
            var table = sheet.Tables.FirstOrDefault();

            //Columnas.
            int[] integerColumns = new[] { 3,4,5,6,7,8,9,10,11,12,13,14};

            //Formato de columnas de tabla.
            if (table is not null)
            {
                table.ShowTotal = true;
                ExcelHelper.SetColumnsFormat(sheet, table, integerColumns, ExcelHelper.NUMBER_PRECISION_2_FORMAT, RowFunctions.Sum);

            }

            //Ajustando todas las columnas.
            range.AutoFitColumns();
            return File(new MemoryStream(package.GetAsByteArray()), MimeType.EXCEL, $"Metas por gestor {DateTime.Now:dd/MM/yyyy}.xlsx");
        }
        public async Task<IActionResult> ExcelMetasGestorAvances(int idSucursal, int idOficial)
        {
            var sucursalesAsignadas = await _aplication.ObtenerSucursalesAsignadasAsync();
            var idsSucursales = sucursalesAsignadas.Select(s => s.IdSucursal).ToList();

            IQueryable<MetasGestorV> metas = _context.MetasGestorV.Where(m => m.FechaCreacion.Date == DateTime.Now.Date);

            metas = RestriccionesHelper.AplicarRestricciones(
                metas,
                _aplication.UsuarioLogeado,
                metas => metas.Where(m => m.IdSucursal == _aplication.UsuarioLogeado.IdSucursal),
                metas => metas.Where(m => idsSucursales.Contains(m.IdSucursal)));

            //filtrando data por sucursal
            if (idSucursal != 0)
            {
                metas = metas.Where(s => s.IdSucursal == idSucursal);
            }

            if (idOficial != 0)
            {
                metas = metas.Where(s => s.Idpromotor == idOficial);
            }

            List<MetasGestorV> MetasGestor = await metas.ToListAsync();

            var data = MetasGestor.Select(r => new
            {
                NombreGestor = r.Promotor,
                Sucursal = r.Sucursal,

                // Cobro del día
                CtesCobroDia = r.CobrosArealizar,
                MontoCobroDia = r.TotalRecuperarDia,
                AvanceCtesCobroDia = r.CobrosHechos,
                AvanceMontoCobroDia = r.TotalRecuperadoDia,

                // Del día en Mora
                CtesDiaMora = r.CobrosArealizarMoraDia,
                MontoDiaMora = r.TotalRecuperarMoraDia,
                AvanceCtesDiaMora = r.CobrosHechosMoraDia,
                AvanceMontoDiaMora = r.TotalRecuperadoMoraDia,

                // Meta del día
                CtesMetaDia = r.CobrosArealizar + r.CobrosArealizarMoraDia,
                MontoMetaDia = r.TotalRecuperarDia + r.TotalRecuperarMoraDia,
                AvanceCtesMetaDia = r.CobrosHechos + r.CobrosHechosMoraDia,
                AvanceMontoMetaDia = r.TotalRecuperadoMoraDia + r.TotalRecuperadoDia,

                CumplMetaDia = (r.TotalRecuperadoDia + r.TotalRecuperadoMoraDia) > 0 ?
                   (decimal)(r.TotalRecuperadoDia + r.TotalRecuperadoMoraDia) / (r.TotalRecuperarDia + r.TotalRecuperarMoraDia) * 100 : 0,

                // Mora Corriente 
                CtesMoraCorriente = r.CantidadCreditosCorriente,
                MontoMoraCorriente = r.TotalRecuperarMora,
                AvanceCtesMoraCorriente = r.CobrosHechosMora,
                AvanceMontoMoraCorriente = r.TotalRecuperadoMora,
                CumplMoraCorriente = r.PorcentajeMetaMora, 

                // Mora Vencida 
                CtesMoraVencida = r.CantidadCreditosVencida,
                MontoMoraVencida = r.TotalRecuperarMoraVencida,
                AvanceCtesMoraVencida = r.CobrosHechosMoraVencida, 
                AvanceMontoMoraVencida = r.TotalRecuperadoMoraVencida,
                CumplMoraVencida = r.PorcentajeMetaVencido,

                // Meta Total
                CtesMetaTotal = r.CobrosArealizar + r.CobrosArealizarMoraDia,
                MontoMetaTotal = r.TotalRecuperarDia + r.TotalRecuperarMoraDia + r.TotalRecuperarMora + r.TotalRecuperarMoraVencida,
                AvanceCtesMetaTotal = r.CobrosHechos + r.CobrosHechosMoraDia + r.CobrosHechosMora + r.CobrosHechosMoraVencida,
                AvanceMontoMetaTotal = r.TotalRecuperadoDia + r.TotalRecuperadoMoraDia + r.TotalRecuperadoMora + r.TotalRecuperadoMoraVencida,

                CumplMetaTotal = (r.TotalRecuperarDia + r.TotalRecuperarMoraDia + r.TotalRecuperarMora + r.TotalRecuperarMoraVencida) > 0 ?
                     (decimal)(r.TotalRecuperadoDia + r.TotalRecuperadoMoraDia + r.TotalRecuperadoMora + r.TotalRecuperadoMoraVencida) /
                     (r.TotalRecuperarDia + r.TotalRecuperarMoraDia + r.TotalRecuperarMora + r.TotalRecuperarMoraVencida) * 100 : 0,

                // Hora último pago
                UltimoPago = r.HoraUltimoPago
            }).OrderBy(c => c.Sucursal).ThenBy(c => c.NombreGestor).ToList();


            using var package = new ExcelPackage();
            using ExcelWorksheet sheet = package.Workbook.Worksheets.Add("Metas");

            sheet.Cells["A2"].Value = "Reporte de metas Gestor";

            //Cargando tabla.
            var range = sheet.Cells["A4"].LoadFromCollection(data, true, TableStyles.Light20);
            var table = sheet.Tables.FirstOrDefault();

            //Columnas.
            int[] integerColumns = new[] { 3, 5,7,9,11,13,16,18,21,23,26,28};
            int[] decimalColumns = new[] { 4,6,8,10,12,14,17,19,22,24,27,29};
            int[] porColumns = new[] {15,20,25,30};
            int[] fechaColumns = new[] { 31 };

            //Formato de columnas de tabla.
            if (table is not null)
            {
                table.ShowTotal = true;
                ExcelHelper.SetColumnsFormat(sheet, table, integerColumns, ExcelHelper.NUMBER_PRECISION_0_FORMAT, RowFunctions.Sum);
                ExcelHelper.SetColumnsFormat(sheet, table, decimalColumns, ExcelHelper.NUMBER_PRECISION_2_FORMAT, RowFunctions.Sum);
                ExcelHelper.SetColumnsFormat(sheet, table, porColumns, ExcelHelper.NUMBER_PRECISION_2_FORMAT, RowFunctions.None);
                ExcelHelper.SetColumnsFormat(sheet, table, fechaColumns, ExcelHelper.HOURS_FORMAT, RowFunctions.None);

            }

            //Ajustando todas las columnas.
            range.AutoFitColumns();
            return File(new MemoryStream(package.GetAsByteArray()), MimeType.EXCEL, $"Metas por gestor {DateTime.Now:dd/MM/yyyy}.xlsx");
        }

        public async Task<IActionResult> ExcelPrimerosPagos(int idSucursal, int idOficial)
        {
            var sucursalesAsignadas = await _aplication.ObtenerSucursalesAsignadasAsync();
            var idsSucursales = sucursalesAsignadas.Select(s => s.IdSucursal).ToList();

            IQueryable<PrimerPagoV> primerPagoVs = _context.PrimerPagoV;

            primerPagoVs = RestriccionesHelper.AplicarRestricciones(
                primerPagoVs,
                _aplication.UsuarioLogeado,
                primerPagoVs => primerPagoVs.Where(m => m.IdSucursal == _aplication.UsuarioLogeado.IdSucursal),
                primerPagoVs => primerPagoVs.Where(m => idsSucursales.Contains(m.IdSucursal)));

            //filtrando data por sucursal
            if (idSucursal != 0)
            {
                primerPagoVs = primerPagoVs.Where(s => s.IdSucursal == idSucursal);
            }

            if (idOficial != 0)
            {
                primerPagoVs = primerPagoVs.Where(s => s.IdGestor == idOficial);
            }

            List<PrimerPagoV> primerPagoV = await primerPagoVs.OrderBy(d => d.Sucursal).ThenBy(d => d.GestorDeCobro).ToListAsync();

            using var package = new ExcelPackage();
            using ExcelWorksheet sheet = package.Workbook.Worksheets.Add("Primeros Pagos");

            sheet.Cells["A2"].Value = "Reporte de Primeros Pagos";

            //Cargando tabla.
            var range = sheet.Cells["A4"].LoadFromCollection(primerPagoV, true, TableStyles.Light20);
            var table = sheet.Tables.FirstOrDefault();

            //Columnas.
            int[] decimalColumns = new[] {7,10,12};
            int[] porColumns = new[] {11 };
            int[] fechaColumns = new[] { 13 };

            //Formato de columnas de tabla.
            if (table is not null)
            {
                table.ShowTotal = true;
                ExcelHelper.SetColumnsFormat(sheet, table, decimalColumns, ExcelHelper.NUMBER_PRECISION_2_FORMAT, RowFunctions.Sum);
                ExcelHelper.SetColumnsFormat(sheet, table, porColumns, ExcelHelper.NUMBER_PRECISION_2_FORMAT, RowFunctions.Average);
                ExcelHelper.SetColumnsFormat(sheet, table, fechaColumns, ExcelHelper.SHORTDATE_FORMAT, RowFunctions.None);

            }

            //Ajustando todas las columnas.
            range.AutoFitColumns();
            return File(new MemoryStream(package.GetAsByteArray()), MimeType.EXCEL, $"Primeros pagos del dia {DateTime.Now:dd/MM/yyyy}.xlsx");
        }
        [HttpGet]
        public async Task<IActionResult> ObtenerMetaMoraGestor(int IdPromotor)
        {
            MetasGestorV metaGestor = await _context.MetasGestorV.Where(m => m.FechaCreacion.Date == DateTime.Now.Date)
                                .FirstOrDefaultAsync(s=> s.Idpromotor == IdPromotor);

            if (metaGestor == null)
            {
                return NotFound(); 
            }
            MetasMora model = new()
            {
                Id = metaGestor.Idpromotor,
                Nombre = metaGestor.Promotor,  
                MoraCorriente = metaGestor.MoraCorriente,
                CantidadCreditosCorriente = metaGestor.CantidadCreditosCorriente,
                MoraVencida = metaGestor.MoraVencida,
                CantidadCreditosVencida = metaGestor.CantidadCreditosVencida,
                CobrosHechosMora = metaGestor.CobrosHechosMora,
                TotalRecuperarMora = metaGestor.TotalRecuperarMora,
                TotalRecuperadoMora = metaGestor.TotalRecuperadoMora,
                CobrosHechosMoraVencida = metaGestor.CobrosHechosMoraVencida,
                TotalRecuperarMoraVencida = metaGestor.TotalRecuperarMoraVencida,
                TotalRecuperadoMoraVencida = metaGestor.TotalRecuperadoMoraVencida,
                PorMetaMora = metaGestor.PorMetaMora,
                PorMetaMoraVencida = metaGestor.PorMetaMoraVencida,
                PorCentajeMetaMora = metaGestor.PorcentajeMetaMora ?? 0,
                PorCentajeMetaMoraVencida = metaGestor.PorcentajeMetaVencido ?? 0
            };

            await _context.DisposeAsync();
            return PartialView("_MetaMora",model);
        }
        [HttpGet]
        public async Task<IActionResult> ObtenerMetaMoraSucursal(int IdSucursal)
        {
            List<sp_MetasConsolidadoSucursalResult> resul = await _context.Procedures.sp_MetasConsolidadoSucursalAsync(null, null);

            var Modelo = resul.FirstOrDefault(r => r.IdSucursal == IdSucursal);

            if(Modelo == null)
            {
                return NotFound();
            }
            MetasMora model = new()
            {
                Id = Modelo.IdSucursal, 
                Nombre = Modelo.Sucursal, 
                MoraCorriente = Modelo.MoraCorrienteTotal ?? 0, 
                CantidadCreditosCorriente = Modelo.CantidadCreditosCorriente ?? 0,
                MoraVencida = Modelo.MoraVencidaTotal ?? 0,
                CantidadCreditosVencida = Modelo.CantidadCreditosVencidaTotal ?? 0,
                CobrosHechosMora = Modelo.CobrosHechosMora ?? 0,
                TotalRecuperarMora = Modelo.MetaTotalMora ?? 0,
                TotalRecuperadoMora = Modelo.TotalRecuperadoMora ?? 0,
                CobrosHechosMoraVencida = Modelo.CobrosHechosMoraVencida ?? 0,
                TotalRecuperarMoraVencida = Modelo.MetaTotalVencida ?? 0,
                TotalRecuperadoMoraVencida = Modelo.TotalRecuperadoVencido ?? 0,
                PorMetaMora = Modelo.PorMetaMora,
                PorMetaMoraVencida = Modelo.PorMetaMoraVencida,
                PorCentajeMetaMora = Modelo.PorcentajeMetaMora ?? 0,
                PorCentajeMetaMoraVencida = Modelo.PorcentajeMetaVencido ?? 0
            };

            await _context.DisposeAsync();
            return PartialView("_MetaMora", model);
        }

        [HttpGet]
        public async Task<IActionResult> Index()
        {
            var sucursalesAsignadas = await _aplication.ObtenerSucursalesAsignadasAsync();
            var idsSucursales = sucursalesAsignadas.Select(s => s.IdSucursal).ToList();

            DatosGeneralesColaboradorV usuarioLogeado = await _context.DatosGeneralesColaboradorV
                .Where(a => a.UserId.ToLower().Equals(_userLoggedId.ToString().ToLower())).FirstOrDefaultAsync();
            IQueryable<InformacionClienteV> infoClienteResult = _context.InformacionClienteV;

            infoClienteResult = infoClienteResult.Where(a => a.CantidadDeCreditos > 0);
           
            infoClienteResult = RestriccionesHelper.AplicarRestricciones(
               infoClienteResult,
               _aplication.UsuarioLogeado,
               data => data.Where(a => a.IdSucursal == usuarioLogeado.Sucursal),
               data => data.Where(a => idsSucursales.Contains(a.IdSucursal)),
               data => data.Where(a => a.IdPromotor == usuarioLogeado.Id));

            infoClienteResult = infoClienteResult.Take(25);
            var model = infoClienteResult.OrderByDescending(a => a.Id).ToList();

            return View(model);
        }


        [SecurityFilter(actionName: "Index")]
        public async Task<IActionResult> ListadoClientes(string search)
        {
            var sucursalesAsignadas = await _aplication.ObtenerSucursalesAsignadasAsync();
            var idsSucursales = sucursalesAsignadas.Select(s => s.IdSucursal).ToList();

            DatosGeneralesColaboradorV usuarioLogeado = await _context.DatosGeneralesColaboradorV
                .Where(a => a.UserId.ToLower().Equals(_userLoggedId.ToString().ToLower())).FirstOrDefaultAsync();
            IQueryable<InformacionClienteV> infoClienteResult = _context.InformacionClienteV;

            infoClienteResult = RestriccionesHelper.AplicarRestricciones(
              infoClienteResult,
              _aplication.UsuarioLogeado,
              data => data.Where(a => a.IdSucursal == usuarioLogeado.Sucursal),
              data => data.Where(a => idsSucursales.Contains(a.IdSucursal)),
              data => data.Where(a => a.IdPromotor == usuarioLogeado.Id));

            if (!string.IsNullOrEmpty(search))
            {
                infoClienteResult = infoClienteResult.Where(a => a.Nombres.Contains(search) || a.Apellidos.Contains(search) || a.Cedula.Contains(search));
            }
            else
            {
                //Solo se aplica delimitacion cuado no hay valores en la busqueda.
                infoClienteResult = infoClienteResult.Take(25);
            }

            var model = infoClienteResult.OrderByDescending(a => a.Id).ToList();

            return PartialView("_ListadoClientes", model);
        }

        /// <summary>
        /// 
        /// </summary>
        /// <param name="id">Id del cliente</param>
        /// <param name="idSolicitud">Id de la solicitud de credito</param>
        /// <param name="pageAction">El modo en el que se carga la vista</param>
        /// <returns></returns>
        ///
        [HttpGet]
        public async Task<IActionResult> Edit(int id = 0, int idSolicitud = 0, string pageAction = "", int idProspeccion = 0)
        {
            ModeloCliente model = new();
            var colaboradores = await _context.Procedures.ObtenerUsuariosAsync(this._userLoggedId);

            if (id > 0 && idSolicitud == 0)
            {
                //Ya existe el cliente, se debe agregar una nueva solicitud de credito nada mas.
                model = await _unitOfWork.DatosGeneralesCliente.ObtenerResumenCliente(id);
            }
            else
                model = await _unitOfWork.DatosGeneralesCliente.ObtenerDatosCredito(id, idSolicitud);

            if (id <= 0 && idSolicitud <= 0 && idProspeccion > 0)
            {
                var prospeccion = await _context.Prospecciones
                    .AsNoTracking()
                    .FirstOrDefaultAsync(x => x.Id == idProspeccion);

                if (prospeccion != null)
                {
                    model ??= new ModeloCliente();
                    model.DatosGeneralesCliente ??= new DatosGeneralesCliente();
                    model.DatosGeneralesCliente.Nombres = prospeccion.Nombre;
                    model.DatosGeneralesCliente.Cedula = prospeccion.Cedula;
                    model.DatosGeneralesCliente.Celular = prospeccion.Telefono;
                    model.DatosGeneralesCliente.DireccionDomicilio = prospeccion.Direccion;
                    model.DatosGeneralesCliente.IdSucursal = prospeccion.SucursalId ?? 0;
                    model.DatosGeneralesCliente.IdPromotor = prospeccion.GestorId ?? 0;
                    model.DatosGeneralesCliente.IdEstado = 1;
                }
            }

            if (model != null && model.DatosGeneralesCliente == null)
                model = new ModeloCliente();

            List<Cartera> credActivos = _context.Cartera.Where(a => a.IdCliente == id && a.Saldo > 0).ToList();

            if (model != null)
            {
                model.Municipios = _context.Municipios.OrderBy(a => a.Nombre).ToList();
                model.Profesiones = _context.Profesiones.OrderBy(a => a.Nombre).ToList();
                model.TipoNegocio = _context.TipoNegocio.OrderBy(a => a.Nombre).ToList();
                model.Colaboradores = colaboradores;
                model.Departamentos = _context.Departamentos.OrderBy(a => a.Nombre).ToList();
            }

            if (idSolicitud > 0 && !string.Equals(pageAction, "u_ficha", StringComparison.OrdinalIgnoreCase))
            {
                var informacionFinanciera = await _clienteGuardado.ObtenerInformacionFinancieraAsync(
                    id, idSolicitud, _userLoggedId, (pageAction ?? string.Empty).Trim().ToLowerInvariant(),
                    HttpContext.RequestAborted);
                if (informacionFinanciera is null)
                    return Forbid();

                ViewData["InformacionFinanciera"] = informacionFinanciera;
            }

            await _context.DisposeAsync();

            ViewBag.PageAction = pageAction;
            ViewBag.CreditosActivos = credActivos;

            return View(model);
        }

        /// <summary>
        /// 
        /// </summary>
        /// <param name="id">Id del cliente</param>
        /// <returns></returns>
        [HttpGet]
        public async Task<IActionResult> ResumenCliente(int id)
        {
            InformacionClienteV cliente = await _unitOfWork.DatosGeneralesCliente.ObtenerInfoCliente(id);
            IEnumerable<CarteraV> creditos = await _unitOfWork.DatosGeneralesCliente.ObtenerCarteraCliente(id);
            IEnumerable<FileData> files = await _unitOfWork.FileData.RetriveMultipleFileData(cliente.GuidId);

            this.ViewBag.Files = files;
            this.ViewBag.Creditos = creditos;

            return PartialView(cliente);
        }

        [HttpGet]
        public async Task<IActionResult> ConsultaCliente(string cedula)
        {
            var model = new ConsultaClienteViewModel
            {
                Cedula = cedula?.Trim() ?? string.Empty,
                BusquedaRealizada = !string.IsNullOrWhiteSpace(cedula)
            };

            if (!model.BusquedaRealizada)
                return View(model);

            var cedulaNormalizada = model.Cedula.Replace("-", "").Trim();

            model.Cliente = await _context.InformacionClienteV
                .AsNoTracking()
                .FirstOrDefaultAsync(x => x.Cedula == model.Cedula || x.Cedula.Replace("-", "") == cedulaNormalizada);

            model.Solicitudes = await _context.SolicitudCreditoV
                .AsNoTracking()
                .Where(x => x.Cedula == model.Cedula || x.Cedula.Replace("-", "") == cedulaNormalizada)
                .OrderByDescending(x => x.FechaSolicitud)
                .ThenByDescending(x => x.IdSolicitudCredito)
                .ToListAsync();

            model.SolicitudesDevueltas = model.Solicitudes
                .Where(x => x.Devuelta == true)
                .ToList();

            model.Creditos = await _context.EstadoCuentaCartera
                .AsNoTracking()
                .Where(x => x.Cedula == model.Cedula || x.Cedula.Replace("-", "") == cedulaNormalizada)
                .OrderByDescending(x => x.FechaDesembolso)
                .ToListAsync();

            var idCliente = model.Cliente?.Id ?? model.Solicitudes.Select(x => x.IdCliente).FirstOrDefault();
            if (idCliente > 0)
            {
                model.HistorialCreditos = await _context.HistorialCreditos
                    .AsNoTracking()
                    .Where(x => x.IdCliente == idCliente)
                    .OrderByDescending(x => x.FechaDesembolso)
                    .ToListAsync();
            }

            var idsCreditos = model.Creditos
                .Select(x => x.IdCredito)
                .Concat(model.HistorialCreditos.Select(x => x.IdCredito))
                .Distinct()
                .ToList();

            if (idsCreditos.Count > 0)
            {
                model.HistorialPagos = await _context.HistorialPagos
                    .AsNoTracking()
                    .Where(x => idsCreditos.Contains(x.IdCredito))
                    .OrderByDescending(x => x.FechaDePago)
                    .ThenByDescending(x => x.Id)
                    .Take(100)
                    .ToListAsync();
            }

            return View(model);
        }

        public async Task<IActionResult> RevisarCreditosActuales(string cedula)
        {
            try
            {
                SolicitudCreditoV solCredito = await _context.SolicitudCreditoV
                    .Where(a => a.Cedula.Equals(cedula))
                    .OrderByDescending(a => a.IdSolicitudCredito)
                    .FirstOrDefaultAsync();

                if (solCredito != null && solCredito.IdSolicitudCredito > 0)
                {
                    return Json(new { Success = true, Credito = solCredito });
                }

                return Json(new { Success = true, Credito = new SolicitudCreditoV() });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error al obtener informacion de creditos por cedula");
                return Json(new { Success = false, Credito = new SolicitudCreditoV() });
            }
        }

        public async Task<IActionResult> CargarMunicipios(int idDepartamento)
        {
            List<dynamic> result = new List<dynamic>();
            List<Municipios> municipios = await _context.Municipios
                .Where(a => a.IdDepartamento == idDepartamento)
                .ToListAsync();

            foreach (var item in municipios)
            {
                result.Add(new { id = item.Id, text = item.Nombre });
            }

            return Json(result);
        }
        [HttpPost]
        public IActionResult GuardarFiador(DatosDelFiador model)
        {
            if (model.Id > 0)
            {
                // Editar fiador
                var fiador = _context.DatosDelFiador.Find(model.Id);
                if (fiador != null)
                {
                    var cliente = _context.DatosGeneralesCliente.Find(model.IdCliente);
                    if (cliente != null)
                    {
                        cliente.RequiereFiador = true;
                    }
                    fiador.Nombres = model.Nombres;
                    fiador.Apellidos = model.Apellidos;
                    fiador.Cedula = model.Cedula;
                    fiador.LugarTrabajo = model.LugarTrabajo;
                    fiador.IngresosMensuales = model.IngresosMensuales;
                    fiador.Puesto = model.Puesto;
                    fiador.IdDepartamento = model.IdDepartamento;
                    fiador.IdMunicipio = model.IdMunicipio;
                    fiador.IdEstadoCivil = model.IdEstadoCivil;
                    fiador.Celular = model.Celular;
                    fiador.DireccionDomiciliar = model.DireccionDomiciliar;
                    fiador.IdModificadoPor = this._userLoggedId;
                    fiador.ModificadoEn = DateTime.Now;
                    _context.SaveChanges();
                }
            }
            else
            {
                model.IdCreadoPor = this._userLoggedId;
                model.CreadoEn = DateTime.Now;
                model.IdModificadoPor = this._userLoggedId;
                model.ModificadoEn = DateTime.Now;
                // Nuevo fiador
                _context.DatosDelFiador.Add(model);
                _context.SaveChanges();
            }

            return Json(new { success = true });
        }

        #region CRUD

        [HttpPost]
        [ValidateAntiForgeryToken]
        public Task<IActionResult> ActualizarCliente([FromBody] GuardarClienteRequest? request, CancellationToken cancellationToken)
        {
            return GuardarClienteAsync(request, OperacionGuardadoCliente.ActualizarCliente, cancellationToken);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public Task<IActionResult> CrearCliente([FromBody] GuardarClienteRequest? request, CancellationToken cancellationToken)
        {
            return GuardarClienteAsync(request, OperacionGuardadoCliente.CrearCliente, cancellationToken);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public Task<IActionResult> CrearSolicitud([FromBody] GuardarClienteRequest? request, CancellationToken cancellationToken)
        {
            return GuardarClienteAsync(request, OperacionGuardadoCliente.CrearSolicitud, cancellationToken);
        }

        private async Task<IActionResult> GuardarClienteAsync(
            GuardarClienteRequest? request,
            OperacionGuardadoCliente operacion,
            CancellationToken cancellationToken)
        {
            if (!ModelState.IsValid || request?.Cliente == null || request.SolicitudGuardado == Guid.Empty)
                return BadRequest(new { success = false, message = "Verifique los campos obligatorios, los formatos y las longitudes del formulario." });

            request.Cliente.UrlUbicacion = NormalizarUrlUbicacion(request.Cliente.UrlUbicacion);
            if (!EsUrlUbicacionValida(request.Cliente.UrlUbicacion))
                return BadRequest(new { success = false, message = "La URL de ubicación no es válida. Use una dirección que inicie con http:// o https://." });

            if (!EsCedulaClienteValida(request.Cliente.Cedula)
                || (request.Cliente.IdEstadoCivil is 1 or 3 && !EsCedulaClienteValida(request.Cliente.Conyugue?.Cedula)))
            {
                return BadRequest(new { success = false, message = "Verifique la cédula del cliente y, cuando corresponda, la del cónyuge." });
            }

            var edad = EdadCedulaNicaraguense.Calcular(request.Cliente.Cedula, EdadCedulaNicaraguense.Hoy);
            if (edad is null)
                return BadRequest(new { success = false, message = "La fecha de nacimiento de la cédula del cliente no es válida." });

            if (NombreCompletoExcedeLongitud(request.Cliente.Nombres, request.Cliente.SegundoNombre)
                || NombreCompletoExcedeLongitud(request.Cliente.Apellidos, request.Cliente.SegundoApellido))
            {
                return BadRequest(new { success = false, message = "Los nombres juntos y los apellidos juntos admiten hasta 100 caracteres cada uno." });
            }

            try
            {
                var resultado = await _clienteGuardado.GuardarAsync(request, operacion, _userLoggedId, edad.Value, cancellationToken);
                return StatusCode(resultado.Codigo, new
                {
                    success = resultado.Codigo == StatusCodes.Status200OK,
                    message = resultado.Message,
                    id = resultado.Id,
                    idSolicitud = resultado.IdSolicitud,
                    reintento = resultado.Reintento
                });
            }
            catch (SqlException ex)
            {
                _logger.LogError("Error SQL {Numero} en la operación de guardado de cliente {Operacion}.", ex.Number, operacion);
                return StatusCode(StatusCodes.Status500InternalServerError,
                    new { success = false, message = "No se pudo confirmar el guardado. Vuelva a intentar desde esta pantalla." });
            }
        }

        private static bool NombreCompletoExcedeLongitud(string primero, string? segundo)
        {
            var longitudSegundo = segundo?.Trim().Length ?? 0;
            return longitudSegundo > 0 && primero.Trim().Length + 1 + longitudSegundo > 100;
        }

        private static bool EsCedulaClienteValida(string? cedula)
        {
            if (cedula == null || !System.Text.RegularExpressions.Regex.IsMatch(cedula, @"\A[0-9]{3}-[0-9]{6}-[0-9]{4}[A-Ya-y]\z"))
                return false;

            const string letras = "ABCDEFGHJKLMNPQRSTUVWXY";
            var digitos = cedula[..^1].Replace("-", string.Empty);
            return long.TryParse(digitos, out var numero)
                && letras[(int)(numero % letras.Length)] == char.ToUpperInvariant(cedula[^1]);
        }

        private static bool EsUrlUbicacionValida(string? url)
        {
            if (string.IsNullOrWhiteSpace(url))
                return true;

            return Uri.TryCreate(url.Trim(), UriKind.Absolute, out var uri)
                && (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps)
                && !string.IsNullOrWhiteSpace(uri.Host);
        }

        private static string? NormalizarUrlUbicacion(string? url)
        {
            if (string.IsNullOrWhiteSpace(url))
                return null;

            return url.Replace("\r", string.Empty)
                .Replace("\n", string.Empty)
                .Replace("\t", string.Empty)
                .Trim();
        }

        public async Task<IActionResult> CalcularCuota(int modalidad, decimal capital, decimal seguro, decimal interesMensual, decimal plazoMeses,
            decimal cuotaDigitada, int diasDeCredito)
        {
            try
            {
                SP_CalcularCuotaResult model = await _unitOfWork
                    .DatosGeneralesCliente
                    .CalcularCuota(modalidad, capital, seguro, interesMensual, plazoMeses, cuotaDigitada, diasDeCredito);

                _unitOfWork.Dispose();

                return Json(new
                {
                    success = true,
                    message = "OK",
                    numeroCuotas = model.NumeroCuotas,
                    totalCouta = model.Cuota.Value.ToString("N"),
                    interesMensual = model.InteresMensual
                });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = ex.Message });
            }
        }

        #endregion
    }
}

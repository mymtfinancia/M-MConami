using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using OfficeOpenXml;
using OfficeOpenXml.Table;
using taurus_cm.Areas.Core.Controllers;
using taurus_cm.Helpers;
using taurus_cm.Utils;
using taurus_data.Constants;
using taurus_data.Extensions;
using taurus_data.Interfaces;
using taurus_data.Models.Credito.ArreglosCredito.DTO;
using taurus_data.Models.Credito.ArreglosCredito.VM;
using taurus_data.Models.Database;
using taurus_data.Models.Vendor;

namespace taurus_cm.Areas.Credit.Controllers
{
    [SecurityFilter("")]
    [Area("Credit")]
    public class ArregloCreditoController : BaseController
    {
        private readonly credit_managerContext _context;
        private readonly IHttpContextAccessor _httpContextAccessor;
        private readonly IConfiguration _configuration;
        private readonly IApplicationUser _applicationUser;

        public ArregloCreditoController(
            credit_managerContext context,
            IHttpContextAccessor httpContextAccessor,
            IConfiguration configuration,
            IApplicationUser applicationUser) : base(httpContextAccessor, configuration)
        {
            _context = context;
            _httpContextAccessor = httpContextAccessor;
            _configuration = configuration;
            _applicationUser = applicationUser;
        }
        [SecurityFilter("ListaArreglos")]
        public async Task<IActionResult> ListaArreglos()
        {
            var sucursalesAsignadas = await _applicationUser.ObtenerSucursalesAsignadasAsync();
            var idsSucursales = sucursalesAsignadas.Select(s => s.IdSucursal).ToList();

            DatosGeneralesColaboradorV usuarioLogeado = await _context.DatosGeneralesColaboradorV
               .Where(a => a.UserId.ToLower().Equals(_userLoggedId.ToString().ToLower())).FirstOrDefaultAsync();

            var sucursales = await _context.Sucursal.ToListAsync();

            sucursales = RestriccionesHelper.AplicarRestricciones_SP(
              sucursales,
              _applicationUser.UsuarioLogeado,
              data => data.Where(a => a.Id == usuarioLogeado.Sucursal).ToList(),
              data => data.Where(a => idsSucursales.Contains(a.Id)).ToList(),
              data => data.Where(a => a.Id == usuarioLogeado.Id).ToList());

            var sucursalesPermitidasIds = sucursales
            .Select(s => s.Id)
            .ToList();

            List<ObtenerUsuariosConCarteraResult> oficial = await _context.Procedures.ObtenerUsuariosConCarteraAsync(this._userLoggedId);

            oficial = oficial.Where(c => sucursalesPermitidasIds.Contains(c.IdSucursal)).ToList();

            ViewBag.Sucursal = sucursales;
            return View(oficial);
        }
        [HttpPost]
        public async Task<IActionResult> ListaArreglos(DataTableAjaxRequest dataTableRequest, int idOficialCredito, int idSucursal)
        {
            var sucursalesAsignadas = await _applicationUser.ObtenerSucursalesAsignadasAsync();
            var idsSucursales = sucursalesAsignadas.Select(s => s.IdSucursal).ToList();

            var dataTable = dataTableRequest.GetProcessed();

            var estadosEntabla = new List<int>
            {
                (int)EnumEstadoCredito.EnMora,
                (int)EnumEstadoCredito.Vencido
            };

            IQueryable<ArreglosPagoV> model = _context.ArreglosPagoV.OrderBy(c => c.Sucursal).ThenBy(c => c.Cliente);

            DatosGeneralesColaboradorV usuarioLogeado = await _context.DatosGeneralesColaboradorV
                .Where(a => a.UserId.ToLower().Equals(_userLoggedId.ToString().ToLower())).FirstOrDefaultAsync();

            if (idSucursal != 0)
                model = model.Where(a => a.IdSucursal == idSucursal);

            if (idOficialCredito > 0)
                model = model.Where(a => a.IdPromotor == idOficialCredito);

            model = RestriccionesHelper.AplicarRestricciones(
               model,
               _applicationUser.UsuarioLogeado,
               data => data.Where(a => a.IdSucursal == usuarioLogeado.Sucursal),
               data => data.Where(a => idsSucursales.Contains(a.IdSucursal)),
               data => data.Where(a => a.IdPromotor == usuarioLogeado.Id));

            var dataTableResult = await model.GetPaginatedForDataTable(dataTable,
                x => x.Cliente.Contains(dataTable.Search) || x.Promotor.Contains(dataTable.Search));

            await _context.DisposeAsync();
            return Json(dataTableResult);
        }
        public async Task<IActionResult> Index()
        {
            var sucursalesAsignadas = await _applicationUser.ObtenerSucursalesAsignadasAsync();

            List<ObtenerUsuariosConCarteraResult> colaboradores = await _context.Procedures.ObtenerUsuariosConCarteraAsync(this._userLoggedId);

            colaboradores = RestriccionesHelper.AplicarRestricciones_SP(
              colaboradores,
              _applicationUser.UsuarioLogeado,
              data => data.Where(a => a.Sucursal == _applicationUser.UsuarioLogeado.Sucursal).ToList(),
              data => data.Where(a => sucursalesAsignadas.Any(s => s.Nombre.Equals(a.Sucursal))).ToList(),
              data => data.Where(a => a.Id == _applicationUser.UsuarioLogeado.Id).ToList());

            var sucursales = await _context.Sucursal.ToListAsync();

            ViewBag.Sucursal = sucursales;
            return View(colaboradores);
        }

        public async Task<IActionResult> ClientesMoraVencidos(DataTableAjaxRequest dataTableRequest, int idOficialCredito, int idSucursal, int idEstado)
        {
            var sucursalesAsignadas = await _applicationUser.ObtenerSucursalesAsignadasAsync();
            var idsSucursales = sucursalesAsignadas.Select(s => s.IdSucursal).ToList();

            var dataTable = dataTableRequest.GetProcessed();

            var estadosEntabla = new List<int>
            {
                (int)EnumEstadoCredito.EnMora,
                (int)EnumEstadoCredito.Vencido
            };

            IQueryable<Clientes> model = _context.Clientes.Where(c => estadosEntabla.Contains(c.IdEstadoEnCartera))
                .OrderBy(c => c.Sucursal).ThenBy(c => c.Cliente).ThenBy(c => c.FechaVencimiento);

            DatosGeneralesColaboradorV usuarioLogeado = await _context.DatosGeneralesColaboradorV
                .Where(a => a.UserId.ToLower().Equals(_userLoggedId.ToString().ToLower())).FirstOrDefaultAsync();

            if (idSucursal != 0)
                model = model.Where(a => a.IdSucursal == idSucursal);

            if (idOficialCredito > 0)
                model = model.Where(a => a.IdPromotor == idOficialCredito);

            if (idEstado > 0)
                model = model.Where(a => a.IdEstadoEnCartera == idEstado);

            model = RestriccionesHelper.AplicarRestricciones(
               model,
               _applicationUser.UsuarioLogeado,
               data => data.Where(a => a.IdSucursal == usuarioLogeado.Sucursal),
               data => data.Where(a => idsSucursales.Contains(a.IdSucursal)),
               data => data.Where(a => a.IdPromotor == usuarioLogeado.Id));

            var dataTableResult = await model.GetPaginatedForDataTable(dataTable,
                x => x.Cliente.Contains(dataTable.Search) || x.Cedula.Contains(dataTable.Search),
                x => x.SaldoCliente);

            await _context.DisposeAsync();
            return Json(dataTableResult);
        }

        // -------------------------
        // CREATE/EDIT (misma vista)
        // -------------------------
        [HttpGet]
        public async Task<IActionResult> Create(int idCliente)
        {

            var credito = await _context.Cartera
                .Where(c => c.IdCliente == idCliente && c.Saldo > 0)
                .OrderByDescending(c => c.IdCredito)
                .FirstOrDefaultAsync();

            // Si ya existe un arreglo activo para el cliente, abrimos en modo edición (misma pantalla)
            var existente = await _context.ArregloCobro
                .Include(a => a.ArregloModalidadDia)
                .Include(a => a.ArregloModalidadFecha)
                .FirstOrDefaultAsync(a => a.IdCliente == idCliente && a.Activo && a.IdCredito == credito.IdCredito);

            if (existente != null)
                return RedirectToAction(nameof(Edit), new { idArreglo = existente.IdArreglo });

            var vm = await BuildVmForClienteAsync(idCliente);

            return View("Arreglos", vm);
        }
        [HttpGet]
        [SecurityFilter("ListaArreglos")]
        public async Task<IActionResult> Edit(int idArreglo)
        {
            var securityModel = ViewData[this.SecurityKey] as SecurityFilterModel;

            // Si no hay modelo de seguridad, decide política: aquí lo trato como no autorizado
            var puedeEditar = securityModel?.PermisoPorRecurso?.PuedeEditar == true;

            // En edición, si no puede editar => no renderizar la vista
            if (!puedeEditar)
                return RedirectToAction(nameof(Index)); 

            var arreglo = await _context.ArregloCobro
                .Include(a => a.ArregloModalidadDia)
                .Include(a => a.ArregloModalidadFecha)
                .FirstOrDefaultAsync(a => a.IdArreglo == idArreglo);

            if (arreglo == null)
                return NotFound();

            var vm = await BuildVmForClienteAsync(arreglo.IdCliente);

            vm.IdArreglo = arreglo.IdArreglo;
            vm.IdCliente = arreglo.IdCliente;
            vm.Telefono = arreglo.Telefono;
            vm.IdCredito = arreglo.IdCredito;
            vm.CodigoCredito = arreglo.CodigoCredito;
            vm.FechaArreglo = arreglo.FechaArreglo;
            vm.MontoAtraso = arreglo.MontoAtraso;
            vm.CuotasPendientes = arreglo.CuotasPendientes;
            vm.DiasEnAtraso = arreglo.DiasEnAtraso;
            vm.FechaUltimoPago = arreglo.FechaUltimoPago;
            vm.MontoArreglo = arreglo.MontoArreglo;
            vm.IdModalidad = arreglo.IdModalidad;
            vm.MotivoAtraso = arreglo.MotivoAtraso;
            vm.SaldoActual = arreglo.SaldoActual;

            vm.DiasSemana = arreglo.ArregloModalidadDia.Select(d => d.DiaSemana).ToList();
            vm.FechasPago = arreglo.ArregloModalidadFecha.Select(f => f.FechaPago.Date).ToList();

            return View("Arreglos", vm);
        }

        [HttpPost]
        public async Task<IActionResult> SaveJson([FromBody] ArregloCobroSaveRequest req)
        {
            // Validaciones básicas (además de las tuyas)
            if (req == null) return BadRequest(new { success = false, message = "Request vacío." });
            if (req.IdCliente <= 0) return BadRequest(new { success = false, message = "Cliente inválido." });

            var vm = new ArregloCobroFormVm
            {
                IdArreglo = req.IdArreglo ?? 0,
                IdCliente = req.IdCliente,
                Telefono = req.Telefono,
                IdCredito = req.IdCredito,
                CodigoCredito = req.CodigoCredito,
                DiasEnAtraso = req.DiasEnAtraso ?? 0,
                CuotasPendientes = req.CuotasPendientes ?? 0,
                MontoAtraso = req.MontoAtraso ?? 0,
                SaldoActual = req.SaldoActual ?? 0,
                FechaUltimoPago = req.FechaUltimoPago?.Date,
                FechaArreglo = (req.FechaArreglo ?? DateTime.Today).Date,
                MontoArreglo = req.MontoArreglo ?? 0,
                MotivoAtraso = req.MotivoAtraso,
                IdModalidad = req.IdModalidad ?? 1,
                DiasSemana = req.DiasSemana ?? new(),
                FechasPago = (req.FechasPago ?? new()).Select(x => x.Date).ToList()
            };

            // Validación de modalidad (igual que ya tienes)
            if (vm.IdModalidad == 1 && (vm.DiasSemana == null || vm.DiasSemana.Count == 0))
                ModelState.AddModelError(nameof(vm.DiasSemana), "Selecciona al menos un día (L..S).");

            if (vm.IdModalidad == 2 && (vm.FechasPago == null || vm.FechasPago.Count == 0))
                ModelState.AddModelError(nameof(vm.FechasPago), "Agrega al menos una fecha.");

            if (!ModelState.IsValid)
            {
                // Devuelve errores para SweetAlert (en vez de View)
                var errors = ModelState
                    .Where(kvp => kvp.Value?.Errors?.Count > 0)
                    .SelectMany(kvp => kvp.Value!.Errors.Select(e => e.ErrorMessage))
                    .ToList();

                return BadRequest(new { success = false, message = string.Join(" | ", errors) });
            }

            ArregloCobro entity;

            if (vm.IdArreglo > 0)
            {
                entity = await _context.ArregloCobro
                    .Include(a => a.ArregloModalidadDia)
                    .Include(a => a.ArregloModalidadFecha)
                    .FirstOrDefaultAsync(a => a.IdArreglo == vm.IdArreglo);

                if (entity == null)
                    return NotFound(new { success = false, message = "No encontrado." });
            }
            else
            {
                entity = new ArregloCobro
                {
                    IdCliente = vm.IdCliente,
                    IdUsuarioCrea = _applicationUser.UsuarioLogeado.Id,
                    Activo = true,
                    CreadoEn = DateTime.Now,
                    CreadoPorId = _applicationUser.UsuarioLogeado.UserId
                };

                _context.ArregloCobro.Add(entity);
            }

            // Actualizar campos principales
            entity.Telefono = vm.Telefono?.Trim();
            entity.FechaArreglo = vm.FechaArreglo.Date;
            entity.MontoAtraso = vm.MontoAtraso;
            entity.CodigoCredito = vm.CodigoCredito?.Trim();
            entity.IdCredito = vm.IdCredito;
            entity.CuotasPendientes = vm.CuotasPendientes;
            entity.DiasEnAtraso = vm.DiasEnAtraso;
            entity.FechaUltimoPago = vm.FechaUltimoPago?.Date;
            entity.MontoArreglo = vm.MontoArreglo;
            entity.IdModalidad = vm.IdModalidad;
            entity.MotivoAtraso = vm.MotivoAtraso?.Trim();
            entity.SaldoActual = vm.SaldoActual;
            entity.ModificadoEn = DateTime.Now;
            entity.ModificadoPorId = _applicationUser.UsuarioLogeado.UserId;

            // Asegurar listas no null (por si acaso)
            entity.ArregloModalidadDia ??= new List<ArregloModalidadDia>();
            entity.ArregloModalidadFecha ??= new List<ArregloModalidadFecha>();

            // Limpiar detalles actuales
            if (entity.ArregloModalidadDia.Count > 0)
                _context.ArregloModalidadDia.RemoveRange(entity.ArregloModalidadDia);

            if (entity.ArregloModalidadFecha.Count > 0)
                _context.ArregloModalidadFecha.RemoveRange(entity.ArregloModalidadFecha);

            // Reinsertar según modalidad
            if (vm.IdModalidad == 1)
            {
                var dias = vm.DiasSemana.Distinct().OrderBy(x => x).ToList();
                foreach (var d in dias)
                {
                    entity.ArregloModalidadDia.Add(new ArregloModalidadDia { DiaSemana = d });
                }
            }
            else
            {
                var fechas = vm.FechasPago.Select(f => f.Date).Distinct().OrderBy(x => x).ToList();
                foreach (var f in fechas)
                {
                    entity.ArregloModalidadFecha.Add(new ArregloModalidadFecha { FechaPago = f });
                }
            }

            await _context.SaveChangesAsync();

            return Ok(new
            {
                success = true,
                message = "Arreglo guardado correctamente.",
                idArreglo = entity.IdArreglo
            });
        }

        // (Opcional) Inactivar por IdArreglo
        [HttpPost]
        public async Task<IActionResult> Inactivate(int idArreglo)
        {
            var entity = await _context.ArregloCobro.FirstOrDefaultAsync(a => a.IdArreglo == idArreglo);
            if (entity == null) return NotFound();

            entity.Activo = false;
            entity.InactivadoEn = DateTime.Now;
            entity.InactivadoPor = _applicationUser.UsuarioLogeado.Id;

            await _context.SaveChangesAsync();


            return Json(new {success = true, message = "El arreglo fue inactivado correctamente." });
        }

        // -------------------------
        // Helpers
        // -------------------------

        private async Task<ArregloCobroFormVm> BuildVmForClienteAsync(int idCliente)
        {
            // Fuente actual disponible: Reporte.Clientes
            var cli = await _context.Clientes.FirstOrDefaultAsync(c => c.IdCliente == idCliente);

            var vm = new ArregloCobroFormVm
            {
                IdCliente = idCliente,
                ClienteNombre = cli?.Cliente,
                ClienteCedula = cli?.Cedula,
                Sucursal = cli?.Sucursal,
                SaldoCliente = cli?.SaldoCliente,
                FechaVencimientoTexto = cli?.FechaVencimiento
            };

            // Buscar crédito activo (si existe) para autocompletar datos de crédito
            var credito = await _context.Cartera
                .Where(c => c.IdCliente == idCliente && c.Saldo > 0)
                .OrderByDescending(c => c.IdCredito)
                .FirstOrDefaultAsync();

            if (credito != null)
            {
                vm.IdCredito = credito.IdCredito;
                vm.CodigoCredito = credito.CodigoCredito;
                vm.MontoAtraso = credito.MontoEnMora;
                vm.FechaUltimoPago = credito.FechaDelUltimoPago;

                // Cuotas pendientes: contar plan de pagos con monto pendiente
                try
                {
                    if (vm.IdCredito.HasValue)
                    {
                        vm.CuotasPendientes = await _context.PlanDePago
                            .Where(p => p.IdCredito == vm.IdCredito.Value && p.MontoPendiente > 0)
                            .CountAsync();
                    }
                }
                catch
                {
                    vm.CuotasPendientes = null;
                }

                // Calcular días en atraso si hay fecha de último pago
                if (vm.FechaUltimoPago.HasValue)
                {
                    vm.DiasEnAtraso = credito.DiasMora;
                }
            }

            return vm;
        }

        private static List<DateTime> ParseFechasCsv(string? csv)
        {
            if (string.IsNullOrWhiteSpace(csv))
                return new List<DateTime>();

            var partes = csv.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
            var fechas = new List<DateTime>(partes.Length);

            foreach (var p in partes)
            {
                if (DateTime.TryParse(p, out var dt))
                    fechas.Add(dt.Date);
            }

            return fechas;
        }

        [HttpGet]
        public async Task<IActionResult> Detalle(int idCliente)
        {
            if (idCliente <= 0) return BadRequest();

            var credito = await _context.Cartera
                .Where(c => c.IdCliente == idCliente && c.Saldo > 0)
                .OrderByDescending(c => c.IdCredito)
                .FirstOrDefaultAsync();

            // Historial completo (incluye modalidad)
            var historialEntities = await _context.ArregloCobro
                .Where(a => a.IdCliente == idCliente && a.IdCredito == credito.IdCredito)
                .Include(a => a.ArregloModalidadDia)
                .Include(a => a.ArregloModalidadFecha)
                .OrderByDescending(a => a.Activo)
                .ThenByDescending(a => a.FechaArreglo)
                .ToListAsync();

            if (historialEntities.Count == 0)
                return RedirectToAction(nameof(Create), new { idCliente });

            // Arreglo "Actual" = el activo si existe, si no el último por fecha
            var actualEntity = historialEntities.FirstOrDefault(a => a.Activo)
                              ?? historialEntities.OrderByDescending(a => a.FechaArreglo).First();

            var actualVm = await BuildVmForClienteAsync(idCliente);

            // Mapear entity -> vm (mismo mapeo que Edit, pero sin intención de editar)
            actualVm.IdArreglo = actualEntity.IdArreglo;
            actualVm.IdCliente = actualEntity.IdCliente;
            actualVm.Telefono = actualEntity.Telefono;
            actualVm.IdCredito = actualEntity.IdCredito;
            actualVm.CodigoCredito = actualEntity.CodigoCredito;
            actualVm.FechaArreglo = actualEntity.FechaArreglo;
            actualVm.MontoAtraso = actualEntity.MontoAtraso;
            actualVm.CuotasPendientes = actualEntity.CuotasPendientes;
            actualVm.DiasEnAtraso = actualEntity.DiasEnAtraso;
            actualVm.FechaUltimoPago = actualEntity.FechaUltimoPago;
            actualVm.MontoArreglo = actualEntity.MontoArreglo;
            actualVm.IdModalidad = actualEntity.IdModalidad;
            actualVm.MotivoAtraso = actualEntity.MotivoAtraso;
            actualVm.SaldoActual = actualEntity.SaldoActual;

            actualVm.DiasSemana = actualEntity.ArregloModalidadDia.Select(d => d.DiaSemana).ToList();
            actualVm.FechasPago = actualEntity.ArregloModalidadFecha.Select(f => f.FechaPago.Date).ToList();

            var vm = new ArregloCobroDetalleVm
            {
                Actual = actualVm,
                Historial = historialEntities.Select(a => new ArregloCobroHistItemVm
                {
                    IdArreglo = a.IdArreglo,
                    Activo = a.Activo,
                    FechaArreglo = a.FechaArreglo,
                    MontoArreglo = a.MontoArreglo,
                    IdModalidad = a.IdModalidad,
                    DiasSemana = a.ArregloModalidadDia.Select(x => x.DiaSemana).ToList(),
                    FechasPago = a.ArregloModalidadFecha.Select(x => x.FechaPago.Date).OrderBy(x => x).ToList(),
                    InactivadoEn = a.InactivadoEn,
                    InactivadoPor = a.InactivadoPor
                }).ToList()
            };

            return View("Detalle", vm);
        }

        #region Excel
        public async Task<IActionResult> ExcelArreglos(int sucursal, int idgestor)
        {
            var sucursalesAsignadas = await _applicationUser.ObtenerSucursalesAsignadasAsync();
            var idsSucursales = sucursalesAsignadas.Select(s => s.IdSucursal).ToList();

            DatosGeneralesColaboradorV usuarioLogeado = await _context.DatosGeneralesColaboradorV
              .Where(a => a.UserId.ToLower().Equals(_userLoggedId.ToString().ToLower())).FirstOrDefaultAsync();

            IQueryable<ArreglosPagoV> data = _context.ArreglosPagoV.OrderBy(c => c.Cliente);

            data = RestriccionesHelper.AplicarRestricciones(
               data,
               _applicationUser.UsuarioLogeado,
               data => data.Where(a => a.IdSucursal == usuarioLogeado.Sucursal),
               data => data.Where(a => idsSucursales.Contains(a.IdSucursal)),
               data => data.Where(a => a.IdPromotor == usuarioLogeado.Id));

            if (sucursal != 0)
            {
                data = data.Where(a => a.IdSucursal == sucursal);
            }
            if (idgestor != 0)
            {
                data = data.Where(a => a.IdPromotor == idgestor);
            }

            var result = data.Select(c => new {
                c.CodigoCredito,
                c.Cliente,
                c.TipoCredito,
                c.Estado,
                c.Sucursal,
                c.Promotor,

                c.FechaCancelacion,
                c.Saldo,
                c.FechaDelUltimoPago,
                c.DiasMora,

                c.MontoArreglo,
                c.Telefono,
                c.MotivoAtraso,
                c.CreadoPor

            }).ToList();

            using var package = new ExcelPackage();
            using ExcelWorksheet sheet = package.Workbook.Worksheets.Add("Datos");

            sheet.Cells["C1"].Value = (ViewData[this.SecurityKey] as SecurityFilterModel).PerfilEmpresa.NombreEmpresa;
            sheet.Cells["C2"].Value = $"REPORTE ARREGLOS DE PAGO  {DateTime.Now:dd/MM/yyyy hh:mm tt}";

            //Cargando tabla.
            var range = sheet.Cells["A4"].LoadFromCollection(result, true, TableStyles.Light20);
            var table = sheet.Tables.FirstOrDefault();

            if (table is not null)
            {
                //Columnas para sumatoria
                int[] numberColumns = new[] { 8, 11 };
                int[] dateColumns = new[] { 7, 9 };
                table.ShowTotal = true;

                ExcelHelper.SetColumnsFormat(sheet, table, numberColumns, ExcelHelper.NUMBER_PRECISION_2_FORMAT, RowFunctions.Sum);
                ExcelHelper.SetColumnsFormat(sheet, table, dateColumns, ExcelHelper.SHORTDATE_FORMAT, RowFunctions.None);
            }

            //Ajustando todas las columnas.
            range.AutoFitColumns();
            return File(new MemoryStream(package.GetAsByteArray()), MimeType.EXCEL, $"Reporte_Arreglos {DateTime.Now}.xlsx");
        }
        #endregion
    }
}

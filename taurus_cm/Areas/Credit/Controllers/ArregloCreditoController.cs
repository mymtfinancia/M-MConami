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
        public async Task<IActionResult> ListaArreglos(
             DataTableAjaxRequest dataTableRequest,
             int idOficialCredito,
             int idSucursal,
             DateTime fechaInicio,
             DateTime fechaFin)
        {
            var dataTable = dataTableRequest.GetProcessed();

            var sucursalesAsignadas = await _applicationUser.ObtenerSucursalesAsignadasAsync();
            var idsSucursales = sucursalesAsignadas.Select(s => s.IdSucursal).ToList();

            var model = _context.ArreglosPagoV
             .FromSqlInterpolated($@"
                SELECT *
                FROM Credito.ArreglosPago_V
                WHERE FechaArreglo >= {fechaInicio}
                AND FechaArreglo <= {fechaFin}
                AND ({idSucursal} = 0 OR IdSucursal = {idSucursal})
            ")
             .AsNoTracking();


            DatosGeneralesColaboradorV usuarioLogeado = await _context.DatosGeneralesColaboradorV
                .FirstOrDefaultAsync(a => a.UserId.ToLower() == _userLoggedId.ToString().ToLower());

            if (idOficialCredito > 0)
                model = model.Where(a => a.IdPromotor == idOficialCredito);

            model = RestriccionesHelper.AplicarRestricciones(
                model,
                _applicationUser.UsuarioLogeado,
                data => data.Where(a => a.IdSucursal == usuarioLogeado.Sucursal),
                data => data.Where(a => idsSucursales.Contains(a.IdSucursal)),
                data => data.Where(a => a.IdPromotor == usuarioLogeado.Id));

            var dataTableResult = await model.GetPaginatedForDataTable(
                dataTable,
                x => x.Cliente.Contains(dataTable.Search) ||
                     x.Promotor.Contains(dataTable.Search));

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
        public async Task<IActionResult> Create(int idCliente, bool omitirValidacionActivo = false)
        {

            var credito = await _context.Cartera
                .Where(c => c.IdCliente == idCliente && c.Saldo > 0)
                .OrderByDescending(c => c.IdCredito)
                .FirstOrDefaultAsync();

            // Si ya existe un arreglo activo para el cliente, abrimos en modo edición (misma pantalla)
            var existente = credito == null
                ? null
                : await _context.ArregloCobro
                    .Include(a => a.ArregloModalidadDia)
                    .Include(a => a.ArregloModalidadFecha)
                    .FirstOrDefaultAsync(a => a.IdCliente == idCliente && a.Activo && a.IdCredito == credito.IdCredito);

            if (existente != null && !omitirValidacionActivo)
                return RedirectToAction(nameof(Edit), new { idArreglo = existente.IdArreglo });

            var vm = await BuildVmForClienteAsync(idCliente);

            return View("Arreglos", vm);
        }

        [HttpGet]
        public async Task<IActionResult> ValidarArregloActivo(int idCliente)
        {
            if (idCliente <= 0)
                return BadRequest(new { success = false, message = "Cliente inválido." });

            var credito = await _context.Cartera
                .Where(c => c.IdCliente == idCliente && c.Saldo > 0)
                .OrderByDescending(c => c.IdCredito)
                .FirstOrDefaultAsync();

            if (credito == null)
                return Json(new
                {
                    success = true,
                    tieneArregloActivo = false,
                    urlCrear = Url.Action(nameof(Create), new { idCliente })
                });

            var arregloActivo = await _context.ArregloCobro
                .AsNoTracking()
                .FirstOrDefaultAsync(a => a.IdCliente == idCliente && a.Activo && a.IdCredito == credito.IdCredito);

            return Json(new
            {
                success = true,
                tieneArregloActivo = arregloActivo != null,
                idArreglo = arregloActivo?.IdArreglo,
                urlCrear = Url.Action(nameof(Create), new { idCliente }),
                urlCrearNuevo = Url.Action(nameof(Create), new { idCliente, omitirValidacionActivo = true }),
                urlVerActual = arregloActivo != null ? Url.Action(nameof(Edit), new { idArreglo = arregloActivo.IdArreglo }) : null
            });
        }

        [HttpPost]
        public async Task<IActionResult> InactivarYCrearNuevo(int idCliente)
        {
            if (idCliente <= 0)
                return BadRequest(new { success = false, message = "Cliente inválido." });

            var credito = await _context.Cartera
                .Where(c => c.IdCliente == idCliente && c.Saldo > 0)
                .OrderByDescending(c => c.IdCredito)
                .FirstOrDefaultAsync();

            if (credito == null)
            {
                return Json(new
                {
                    success = true,
                    redirectUrl = Url.Action(nameof(Create), new { idCliente })
                });
            }

            var arregloActivo = await _context.ArregloCobro
                .FirstOrDefaultAsync(a => a.IdCliente == idCliente && a.Activo && a.IdCredito == credito.IdCredito);

            if (arregloActivo != null)
            {
                arregloActivo.Activo = false;
                arregloActivo.InactivadoEn = DateTime.Now;
                arregloActivo.InactivadoPor = _applicationUser.UsuarioLogeado.Id;

                await _context.SaveChangesAsync();
            }

            return Json(new
            {
                success = true,
                redirectUrl = Url.Action(nameof(Create), new { idCliente, omitirValidacionActivo = true })
            });
        }
        [HttpGet]
        [SecurityFilter("ListaArreglos")]
        public async Task<IActionResult> Edit(int idArreglo)
        {
            var securityModel = ViewData[this.SecurityKey] as SecurityFilterModel;
            var puedeEditar = securityModel?.PermisoPorRecurso?.PuedeEditar == true;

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

            vm.IdModalidad = arreglo.IdModalidad;
            vm.MotivoAtraso = arreglo.MotivoAtraso;
            vm.SaldoActual = arreglo.SaldoActual;

            // Modalidad 1: Día (con monto)
            vm.DiasPago = arreglo.ArregloModalidadDia
                .OrderBy(x => x.DiaSemana)
                .Select(x => new ArregloCobroDiaPagoItem
                {
                    diaSemana = x.DiaSemana,
                    monto = x.Monto ?? 0m
                })
                .ToList();

            // Modalidad 2: Fecha(s) (con monto)
            vm.PagosFecha = arreglo.ArregloModalidadFecha
                .OrderBy(x => x.FechaPago)
                .Select(x => new ArregloCobroFechaPagoItem
                {
                    fecha = x.FechaPago.Date,
                    monto = x.Monto ?? 0m
                })
                .ToList();

            return View("Arreglos", vm);
        }

        [HttpPost]
        public async Task<IActionResult> SaveJson([FromBody] ArregloCobroSaveRequest req)
        {
            if (req == null) return BadRequest(new { success = false, message = "Request vacío." });
            if (req.IdCliente <= 0) return BadRequest(new { success = false, message = "Cliente inválido." });

            var idModalidad = req.IdModalidad ?? 1;

            // Validación server-side de modalidad + montos (imprescindible)
            if (idModalidad == 1)
            {
                if (req.DiasPago == null || req.DiasPago.Count == 0)
                    ModelState.AddModelError(nameof(req.DiasPago), "Selecciona al menos un día y asigna su monto.");

                if (req.DiasPago != null)
                {
                    foreach (var d in req.DiasPago)
                    {
                        if (d.diaSemana < 1 || d.diaSemana > 6)
                            ModelState.AddModelError(nameof(req.DiasPago), "Día de semana inválido.");

                        if (d.monto <= 0)
                            ModelState.AddModelError(nameof(req.DiasPago), "Cada día debe tener un monto mayor a 0.");
                    }

                    var repetidos = req.DiasPago
                        .GroupBy(x => x.diaSemana)
                        .Where(g => g.Count() > 1)
                        .Select(g => g.Key)
                        .ToList();

                    if (repetidos.Count > 0)
                        ModelState.AddModelError(nameof(req.DiasPago), "No puedes repetir días en la modalidad Día.");
                }
            }
            else if (idModalidad == 2)
            {
                if (req.PagosFecha == null || req.PagosFecha.Count == 0)
                    ModelState.AddModelError(nameof(req.PagosFecha), "Agrega al menos una fecha con su monto.");

                if (req.PagosFecha != null)
                {
                    foreach (var p in req.PagosFecha)
                    {
                        if (p.fecha == default)
                            ModelState.AddModelError(nameof(req.PagosFecha), "Fecha de pago inválida.");

                        if (p.monto <= 0)
                            ModelState.AddModelError(nameof(req.PagosFecha), "Cada fecha debe tener un monto mayor a 0.");
                    }

                    var repetidas = req.PagosFecha
                        .GroupBy(x => x.fecha.Date)
                        .Where(g => g.Count() > 1)
                        .Select(g => g.Key)
                        .ToList();

                    if (repetidas.Count > 0)
                        ModelState.AddModelError(nameof(req.PagosFecha), "No puedes repetir fechas en la modalidad Fecha(s).");

                    var atraso = req.MontoAtraso ?? 0m;
                    var suma = req.PagosFecha.Sum(x => x.monto);

                    // Igualdad exacta con tolerancia mínima (2 decimales)
                    if (Math.Round(suma, 2) != Math.Round(atraso, 2))
                        ModelState.AddModelError(nameof(req.PagosFecha), $"La suma de montos (C$ {suma:N2}) debe ser igual al monto en atraso (C$ {atraso:N2}).");
                }
            }
            else
            {
                ModelState.AddModelError(nameof(req.IdModalidad), "Modalidad inválida.");
            }

            if (!ModelState.IsValid)
            {
                var errors = ModelState
                    .Where(kvp => kvp.Value?.Errors?.Count > 0)
                    .SelectMany(kvp => kvp.Value!.Errors.Select(e => e.ErrorMessage))
                    .ToList();

                return BadRequest(new { success = false, message = string.Join(" | ", errors) });
            }

            ArregloCobro entity;

            if (req.IdArreglo.GetValueOrDefault() > 0)
            {
                entity = await _context.ArregloCobro
                    .Include(a => a.ArregloModalidadDia)
                    .Include(a => a.ArregloModalidadFecha)
                    .FirstOrDefaultAsync(a => a.IdArreglo == req.IdArreglo.Value);

                if (entity == null)
                    return NotFound(new { success = false, message = "No encontrado." });
            }
            else
            {
                entity = new ArregloCobro
                {
                    IdCliente = req.IdCliente,
                    IdUsuarioCrea = _applicationUser.UsuarioLogeado.Id,
                    Activo = true,
                    CreadoEn = DateTime.Now,
                    CreadoPorId = _applicationUser.UsuarioLogeado.UserId
                };

                _context.ArregloCobro.Add(entity);
            }

            // Actualizar campos principales
            entity.Telefono = req.Telefono?.Trim();
            entity.FechaArreglo = (req.FechaArreglo ?? DateTime.Today).Date;
            entity.MontoAtraso = req.MontoAtraso;
            entity.CodigoCredito = req.CodigoCredito?.Trim();
            entity.IdCredito = req.IdCredito;
            entity.CuotasPendientes = req.CuotasPendientes;
            entity.DiasEnAtraso = req.DiasEnAtraso;
            entity.FechaUltimoPago = req.FechaUltimoPago?.Date;
            entity.IdModalidad = (byte)idModalidad;
            entity.MotivoAtraso = req.MotivoAtraso?.Trim();
            entity.SaldoActual = req.SaldoActual;
            entity.ModificadoEn = DateTime.Now;
            entity.ModificadoPorId = _applicationUser.UsuarioLogeado.UserId;

            // Asegurar colecciones
            entity.ArregloModalidadDia ??= new List<ArregloModalidadDia>();
            entity.ArregloModalidadFecha ??= new List<ArregloModalidadFecha>();

            // Limpiar detalles actuales
            if (entity.ArregloModalidadDia.Count > 0)
                _context.ArregloModalidadDia.RemoveRange(entity.ArregloModalidadDia);

            if (entity.ArregloModalidadFecha.Count > 0)
                _context.ArregloModalidadFecha.RemoveRange(entity.ArregloModalidadFecha);

            // Reinsertar según modalidad (con montos)
            if (idModalidad == 1)
            {
                var dias = (req.DiasPago ?? new())
                    .Select(x => new { Dia = x.diaSemana, Monto = x.monto })
                    .Distinct()
                    .OrderBy(x => x.Dia)
                    .ToList();

                foreach (var d in dias)
                {
                    entity.ArregloModalidadDia.Add(new ArregloModalidadDia
                    {
                        DiaSemana = d.Dia,
                        Monto = d.Monto
                    });
                }
            }
            else
            {
                var fechas = (req.PagosFecha ?? new())
                    .Select(x => new { Fecha = x.fecha.Date, Monto = x.monto })
                    .OrderBy(x => x.Fecha)
                    .ToList();

                foreach (var f in fechas)
                {
                    entity.ArregloModalidadFecha.Add(new ArregloModalidadFecha
                    {
                        FechaPago = f.Fecha,
                        Monto = f.Monto
                    });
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

            if (credito == null)
                return NotFound();

            var vm = await BuildDetalleVmAsync(idCliente, credito.IdCredito);

            if (vm == null)
                return RedirectToAction(nameof(Create), new { idCliente });

            return View("Detalle", vm);
        }

        [HttpGet]
        public async Task<IActionResult> DetalleModalPorCredito(int idCredito)
        {
            if (idCredito <= 0) return BadRequest();

            var credito = await _context.Cartera
                .AsNoTracking()
                .FirstOrDefaultAsync(c => c.IdCredito == idCredito);

            if (credito == null)
                return NotFound();

            var vm = await BuildDetalleVmAsync(credito.IdCliente, idCredito);

            if (vm == null)
                return NotFound();

            return PartialView("_DetalleModal", vm);
        }

        [HttpGet]
        public async Task<IActionResult> DetalleItemModal(int idArreglo)
        {
            if (idArreglo <= 0) return BadRequest();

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
            vm.IdModalidad = arreglo.IdModalidad;
            vm.MotivoAtraso = arreglo.MotivoAtraso;
            vm.SaldoActual = arreglo.SaldoActual;

            vm.DiasPago = arreglo.ArregloModalidadDia
                .OrderBy(x => x.DiaSemana)
                .Select(x => new ArregloCobroDiaPagoItem
                {
                    diaSemana = x.DiaSemana,
                    monto = x.Monto ?? 0m
                })
                .ToList();

            vm.PagosFecha = arreglo.ArregloModalidadFecha
                .OrderBy(x => x.FechaPago)
                .Select(x => new ArregloCobroFechaPagoItem
                {
                    fecha = x.FechaPago.Date,
                    monto = x.Monto ?? 0m
                })
                .ToList();

            ViewBag.ArregloActivo = arreglo.Activo;
            ViewBag.InactivadoEn = arreglo.InactivadoEn;

            return PartialView("_DetalleItemModal", vm);
        }

        private async Task<ArregloCobroDetalleVm?> BuildDetalleVmAsync(int idCliente, int idCredito)
        {
            var historialEntities = await _context.ArregloCobro
                .Where(a => a.IdCliente == idCliente && a.IdCredito == idCredito)
                .Include(a => a.ArregloModalidadDia)
                .Include(a => a.ArregloModalidadFecha)
                .OrderByDescending(a => a.Activo)
                .ThenByDescending(a => a.FechaArreglo)
                .ToListAsync();

            if (historialEntities.Count == 0)
                return null;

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
            actualVm.IdModalidad = actualEntity.IdModalidad;
            actualVm.MotivoAtraso = actualEntity.MotivoAtraso;
            actualVm.SaldoActual = actualEntity.SaldoActual;

            // Modalidad 1: Día (con monto)
            actualVm.DiasPago = actualEntity.ArregloModalidadDia
                .OrderBy(x => x.DiaSemana)
                .Select(x => new ArregloCobroDiaPagoItem
                {
                    diaSemana = x.DiaSemana,
                    monto = x.Monto ?? 0m
                })
                .ToList();

            // Modalidad 2: Fecha(s) (con monto)
            actualVm.PagosFecha = actualEntity.ArregloModalidadFecha
                .OrderBy(x => x.FechaPago)
                .Select(x => new ArregloCobroFechaPagoItem
                {
                    fecha = x.FechaPago.Date,
                    monto = x.Monto ?? 0m
                })
                .ToList();

            return new ArregloCobroDetalleVm
            {
                Actual = actualVm,
                Historial = historialEntities.Select(a => new ArregloCobroHistItemVm
                {
                    IdArreglo = a.IdArreglo,
                    Activo = a.Activo,
                    FechaArreglo = a.FechaArreglo,
                    IdModalidad = a.IdModalidad,
                    DiasPago = a.ArregloModalidadDia
                    .Select(x => new ArregloCobroDiaPagoItemVm
                    {
                        DiaSemana = x.DiaSemana,
                        Monto = x.Monto ?? 0m
                    })
                    .OrderBy(x => x.DiaSemana)
                    .ToList(),
                                PagosFecha = a.ArregloModalidadFecha
                    .Select(x => new ArregloCobroFechaPagoItemVm
                    {
                        FechaPago = x.FechaPago.Date,
                        Monto = x.Monto ?? 0m
                    })
                    .OrderBy(x => x.FechaPago)
                    .ToList(),
                    InactivadoEn = a.InactivadoEn,
                    InactivadoPor = a.InactivadoPor
                }).ToList()
            };
        }

        #region Excel
        public async Task<IActionResult> ExcelArreglos(int sucursal, int idgestor,DateTime fecinicio, DateTime fecfin)
        {
            var sucursalesAsignadas = await _applicationUser.ObtenerSucursalesAsignadasAsync();
            var idsSucursales = sucursalesAsignadas.Select(s => s.IdSucursal).ToList();

            DatosGeneralesColaboradorV usuarioLogeado = await _context.DatosGeneralesColaboradorV
              .Where(a => a.UserId.ToLower().Equals(_userLoggedId.ToString().ToLower())).FirstOrDefaultAsync();

            IQueryable<ArreglosPagoV> data = _context.ArreglosPagoV.Where(a => a.FechaArreglo.Date >= fecinicio.Date && a.FechaArreglo <= fecfin.Date).OrderBy(c => c.Cliente);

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

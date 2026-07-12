using Dapper;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Abstractions;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.Razor;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.AspNetCore.Mvc.Routing;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Spire.Doc;
using Spire.Doc.Documents;
using System.Data;
using System.Globalization;
using System.Net.Http.Json;
using System.Net;
using System.Net.Mail;
using taurus_cm.Component.RecursosHumanos;
using taurus_cm.Data;
using taurus_cm.Models.RecursosHumanos.ViewModel;
using taurus_data.Models.Database;

namespace taurus_cm.Services.RecursosHumanos;

public sealed class EvolutionApiOptions
{
    public string SendMediaUrl { get; set; } = string.Empty;
    public string ApiKey { get; set; } = string.Empty;
    public string Caption { get; set; } = "Tu colilla de pago";
}

public sealed class ColillaWhatsappQueueOptions
{
    public int PollingSeconds { get; set; } = 20;
    public int BatchSize { get; set; } = 5;
    public int MaxIntentos { get; set; } = 3;
    public string RootPath { get; set; } = @"C:/Custom/Web/financiera/Files/Colillas";
}

public sealed class ColillaEmailOptions
{
    public string Host { get; set; } = string.Empty;
    public int Port { get; set; } = 587;
    public bool EnableSsl { get; set; } = true;
    public string UserName { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;
    public string FromEmail { get; set; } = string.Empty;
    public string FromName { get; set; } = "Recursos Humanos";
    public string Subject { get; set; } = "Tu colilla de pago";
    public string Body { get; set; } = "Hola estimado colaborador, adjuntamos tu colilla de pago en formato PDF.";
}

public sealed class ColillaEnqueueResult
{
    public int Creados { get; set; }
    public int Saltados { get; set; }
    public int SinTelefono { get; set; }
    public int SinCorreo { get; set; }
}

public interface IColillaWhatsappQueueService
{
    Task<ColillaEnqueueResult> EnqueuePeriodoAsync(int nominaPeriodoId, Guid? creadoPorId, CancellationToken cancellationToken = default);
}

internal sealed class ColillaWhatsappQueueService : IColillaWhatsappQueueService
{
    private readonly credit_managerContext _context;
    private readonly ApplicationDbContext _identityContext;
    private readonly EvolutionApiOptions _evolutionOptions;

    public ColillaWhatsappQueueService(
        credit_managerContext context,
        ApplicationDbContext identityContext,
        IOptions<EvolutionApiOptions> evolutionOptions)
    {
        _context = context;
        _identityContext = identityContext;
        _evolutionOptions = evolutionOptions.Value;
    }

    public async Task<ColillaEnqueueResult> EnqueuePeriodoAsync(int nominaPeriodoId, Guid? creadoPorId, CancellationToken cancellationToken = default)
    {
        if (nominaPeriodoId <= 0)
        {
            throw new InvalidOperationException("El periodo de nomina es invalido.");
        }

        var nominas = await _context.Set<NominaEmpleados>()
            .Include(x => x.Empleado)
            .Where(x => x.NominaPeriodoId == nominaPeriodoId)
            .OrderBy(x => x.Empleado.CodigoEmpleado)
            .ToListAsync(cancellationToken);

        if (nominas.Count == 0)
        {
            throw new InvalidOperationException("No existen empleados calculados en esta nomina.");
        }

        var userIds = nominas
            .Select(x => x.Empleado.UsuarioVinculadoId)
            .Where(x => !string.IsNullOrWhiteSpace(x))
            .Distinct()
            .ToList();

        var usuariosVinculados = await _identityContext.Users
            .Where(x => userIds.Contains(x.Id))
            .Select(x => new { x.Id, x.PhoneNumber, x.Email })
            .ToDictionaryAsync(x => x.Id, cancellationToken);

        var enviarPorWhatsapp = await _context.DatosInstitucion
            .AsNoTracking()
            .Select(x => x.MandarColillaInterna)
            .FirstOrDefaultAsync(cancellationToken);

        var canalEnvio = enviarPorWhatsapp ? "WHATSAPP" : "EMAIL";

        await using var connection = _context.Database.GetDbConnection();
        await EnsureOpenAsync(connection, cancellationToken);

        var existentes = (await connection.QueryAsync<int>(
            new CommandDefinition(
                @"SELECT NominaEmpleadoId
                  FROM RH.ColillaWhatsappQueue
                  WHERE NominaPeriodoId = @NominaPeriodoId
                    AND Estado IN ('PENDIENTE','PROCESANDO','ENVIADO')",
                new { NominaPeriodoId = nominaPeriodoId },
                cancellationToken: cancellationToken)))
            .ToHashSet();

        var result = new ColillaEnqueueResult();

        foreach (var nomina in nominas)
        {
            if (existentes.Contains(nomina.Id))
            {
                result.Saltados++;
                continue;
            }

            var telefonoOrigen = nomina.Empleado.Telefono;
            var correoDestino = nomina.Empleado.Correo;
            if (string.IsNullOrWhiteSpace(telefonoOrigen)
                && !string.IsNullOrWhiteSpace(nomina.Empleado.UsuarioVinculadoId)
                && usuariosVinculados.TryGetValue(nomina.Empleado.UsuarioVinculadoId, out var usuarioTelefono))
            {
                telefonoOrigen = usuarioTelefono.PhoneNumber;
            }

            if (string.IsNullOrWhiteSpace(correoDestino)
                && !string.IsNullOrWhiteSpace(nomina.Empleado.UsuarioVinculadoId)
                && usuariosVinculados.TryGetValue(nomina.Empleado.UsuarioVinculadoId, out var usuarioCorreo))
            {
                correoDestino = usuarioCorreo.Email;
            }

            var telefono = NormalizarTelefono(telefonoOrigen);
            if (enviarPorWhatsapp && string.IsNullOrWhiteSpace(telefono))
            {
                result.SinTelefono++;
                continue;
            }

            correoDestino = NormalizarCorreo(correoDestino);
            if (!enviarPorWhatsapp && string.IsNullOrWhiteSpace(correoDestino))
            {
                result.SinCorreo++;
                continue;
            }

            var caption = _evolutionOptions.Caption;
            var fileName = $"colilla_{SanitizeFileName(nomina.Empleado.CodigoEmpleado)}_{nomina.Id}.pdf";

            await connection.ExecuteAsync(new CommandDefinition(
                @"INSERT INTO RH.ColillaWhatsappQueue
                  (
                      NominaPeriodoId,
                      NominaEmpleadoId,
                      EmpleadoId,
                      TelefonoDestino,
                      CorreoDestino,
                      CanalEnvio,
                      Estado,
                      Intentos,
                      FechaProgramada,
                      Caption,
                      FileName,
                      CreadoPorId,
                      CreadoEn,
                      ActualizadoEn
                  )
                  VALUES
                  (
                      @NominaPeriodoId,
                      @NominaEmpleadoId,
                      @EmpleadoId,
                      @TelefonoDestino,
                      @CorreoDestino,
                      @CanalEnvio,
                      'PENDIENTE',
                      0,
                      SYSDATETIME(),
                      @Caption,
                      @FileName,
                      @CreadoPorId,
                      SYSDATETIME(),
                      SYSDATETIME()
                  )",
                new
                {
                    NominaPeriodoId = nominaPeriodoId,
                    NominaEmpleadoId = nomina.Id,
                    EmpleadoId = nomina.EmpleadoId,
                    TelefonoDestino = telefono ?? string.Empty,
                    CorreoDestino = correoDestino,
                    CanalEnvio = canalEnvio,
                    Caption = caption,
                    FileName = fileName,
                    CreadoPorId = creadoPorId
                },
                cancellationToken: cancellationToken));

            result.Creados++;
        }

        return result;
    }

    internal static string? NormalizarTelefono(string? telefono)
    {
        if (string.IsNullOrWhiteSpace(telefono))
        {
            return null;
        }

        var digits = new string(telefono.Where(char.IsDigit).ToArray());
        if (digits.Length == 8)
        {
            digits = $"505{digits}";
        }

        return digits.Length >= 11 ? digits : null;
    }

    internal static string? NormalizarCorreo(string? correo)
    {
        if (string.IsNullOrWhiteSpace(correo))
        {
            return null;
        }

        var value = correo.Trim();
        try
        {
            _ = new MailAddress(value);
            return value;
        }
        catch
        {
            return null;
        }
    }

    internal static string SanitizeFileName(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return "empleado";
        }

        var invalid = Path.GetInvalidFileNameChars();
        return new string(value.Where(c => !invalid.Contains(c)).ToArray()).Replace(' ', '_');
    }

    private static async Task EnsureOpenAsync(IDbConnection connection, CancellationToken cancellationToken)
    {
        if (connection is System.Data.Common.DbConnection dbConnection
            && dbConnection.State != ConnectionState.Open)
        {
            await dbConnection.OpenAsync(cancellationToken);
        }
    }
}

public sealed class ColillaPdfGenerator
{
    private readonly credit_managerContext _context;
    private readonly IHttpContextAccessor _httpContextAccessor;
    private readonly IServiceProvider _serviceProvider;
    private readonly IRazorViewEngine _viewEngine;
    private readonly ITempDataProvider _tempDataProvider;
    private readonly ColillaWhatsappQueueOptions _options;

    public ColillaPdfGenerator(
        credit_managerContext context,
        IHttpContextAccessor httpContextAccessor,
        IServiceProvider serviceProvider,
        IRazorViewEngine viewEngine,
        ITempDataProvider tempDataProvider,
        IOptions<ColillaWhatsappQueueOptions> options)
    {
        _context = context;
        _httpContextAccessor = httpContextAccessor;
        _serviceProvider = serviceProvider;
        _viewEngine = viewEngine;
        _tempDataProvider = tempDataProvider;
        _options = options.Value;
    }

    internal async Task<ColillaMediaResult> GenerateAsync(ColillaQueueItem item, CancellationToken cancellationToken)
    {
        var component = new NominaComponent(_context, _httpContextAccessor);
        var model = await component.ObtenerDetalleEmpleadoAsync(item.NominaEmpleadoId);

        var rootPath = _options.RootPath;
        if (string.IsNullOrWhiteSpace(rootPath))
        {
            throw new InvalidOperationException("Configura ColillaWhatsappQueue:RootPath para guardar las colillas.");
        }

        var normalizedRootPath = rootPath.Replace('/', Path.DirectorySeparatorChar);
        var folder = Path.Combine(normalizedRootPath, item.NominaPeriodoId.ToString(CultureInfo.InvariantCulture));
        Directory.CreateDirectory(folder);

        var fileName = string.IsNullOrWhiteSpace(item.FileName)
            ? $"colilla_{ColillaWhatsappQueueService.SanitizeFileName(model.CodigoEmpleado)}_{item.NominaEmpleadoId}.pdf"
            : item.FileName;

        var fullPath = Path.Combine(folder, fileName);
        var htmlPath = Path.ChangeExtension(fullPath, ".html");
        var html = await RenderColillaHtmlAsync(model, folder, cancellationToken);
        await File.WriteAllTextAsync(htmlPath, html, cancellationToken);

        var document = new Document();
        document.LoadFromFile(htmlPath, FileFormat.Html, XHTMLValidationType.None);
        document.SaveToFile(fullPath, FileFormat.PDF);

        var bytes = await File.ReadAllBytesAsync(fullPath, cancellationToken);
        var base64 = Convert.ToBase64String(bytes);

        var relativeUrl = $"{item.NominaPeriodoId}/{fileName}".Replace("\\", "/");

        return new ColillaMediaResult
        {
            FileName = fileName,
            LocalPath = fullPath,
            RelativeUrl = relativeUrl,
            MediaPayload = base64
        };
    }

    public async Task<(byte[] Bytes, string FileName)> GeneratePreviewAsync(int nominaEmpleadoId, CancellationToken cancellationToken = default)
    {
        var component = new NominaComponent(_context, _httpContextAccessor);
        var model = await component.ObtenerDetalleEmpleadoAsync(nominaEmpleadoId);

        var rootPath = _options.RootPath;
        if (string.IsNullOrWhiteSpace(rootPath))
        {
            throw new InvalidOperationException("Configura ColillaWhatsappQueue:RootPath para guardar las colillas.");
        }

        var tempFolder = Path.Combine(
            rootPath.Replace('/', Path.DirectorySeparatorChar),
            "_preview");

        Directory.CreateDirectory(tempFolder);

        var safeCode = ColillaWhatsappQueueService.SanitizeFileName(model.CodigoEmpleado);
        var htmlPath = Path.Combine(tempFolder, $"preview_{safeCode}_{nominaEmpleadoId}.html");
        var pdfPath = Path.Combine(tempFolder, $"preview_{safeCode}_{nominaEmpleadoId}.pdf");
        var html = await RenderColillaHtmlAsync(model, tempFolder, cancellationToken);
        await File.WriteAllTextAsync(htmlPath, html, cancellationToken);

        var document = new Document();
        document.LoadFromFile(htmlPath, FileFormat.Html, XHTMLValidationType.None);
        document.SaveToFile(pdfPath, FileFormat.PDF);

        var bytes = await File.ReadAllBytesAsync(pdfPath, cancellationToken);
        return (bytes, $"colilla_{safeCode}_{nominaEmpleadoId}.pdf");
    }

    private async Task<string> RenderColillaHtmlAsync(
        NominaViewModels.VerDetalleNominaViewModel model,
        string assetFolder,
        CancellationToken cancellationToken)
    {
        var institucion = await _context.DatosInstitucion
            .AsNoTracking()
            .Select(x => new
            {
                x.Nombre,
                x.Acronimo,
                x.Eslogan,
                x.Logo
            })
            .FirstOrDefaultAsync(cancellationToken);

        string logoRenderPath = string.Empty;
        if (institucion?.Logo != null && institucion.Logo.Length > 0)
        {
            var logoPath = Path.Combine(assetFolder, "logo_colilla.png");
            await File.WriteAllBytesAsync(logoPath, institucion.Logo, cancellationToken);
            logoRenderPath = new Uri(logoPath).AbsoluteUri;
        }

        var httpContext = new DefaultHttpContext
        {
            RequestServices = _serviceProvider
        };

        var actionContext = new ActionContext(
            httpContext,
            new RouteData(),
            new ActionDescriptor(),
            new ModelStateDictionary());

        await using var writer = new StringWriter();
        var viewPath = "/Areas/RecursosHumanos/Views/Nomina/ColillaPdf.cshtml";
        var viewResult = _viewEngine.GetView(executingFilePath: null, viewPath: viewPath, isMainPage: true);
        if (!viewResult.Success)
        {
            throw new InvalidOperationException($"No se pudo cargar la vista de colilla: {viewPath}");
        }

        var viewData = new ViewDataDictionary<NominaViewModels.VerDetalleNominaViewModel>(
            new EmptyModelMetadataProvider(),
            new ModelStateDictionary())
        {
            Model = model
        };

        viewData["InstitucionNombre"] = institucion?.Nombre ?? "M&M T-Financia";
        viewData["InstitucionAcronimo"] = institucion?.Acronimo ?? string.Empty;
        viewData["InstitucionEslogan"] = institucion?.Eslogan ?? string.Empty;
        viewData["InstitucionLogoRenderPath"] = logoRenderPath;
        viewData["InstitucionLogoDataUri"] = institucion?.Logo != null && institucion.Logo.Length > 0
            ? $"data:image/png;base64,{Convert.ToBase64String(institucion.Logo)}"
            : string.Empty;

        var tempData = new TempDataDictionary(httpContext, _tempDataProvider);
        var viewContext = new ViewContext(
            actionContext,
            viewResult.View,
            viewData,
            tempData,
            writer,
            new HtmlHelperOptions());

        await viewResult.View.RenderAsync(viewContext);
        return writer.ToString();
    }
}

internal sealed class ColillaWhatsappBackgroundService : BackgroundService
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly IHttpClientFactory _httpClientFactory;
    private readonly ILogger<ColillaWhatsappBackgroundService> _logger;
    private readonly ColillaWhatsappQueueOptions _queueOptions;
    private readonly EvolutionApiOptions _evolutionOptions;
    private readonly ColillaEmailOptions _emailOptions;

    public ColillaWhatsappBackgroundService(
        IServiceScopeFactory scopeFactory,
        IHttpClientFactory httpClientFactory,
        IOptions<ColillaWhatsappQueueOptions> queueOptions,
        IOptions<EvolutionApiOptions> evolutionOptions,
        IOptions<ColillaEmailOptions> emailOptions,
        ILogger<ColillaWhatsappBackgroundService> logger)
    {
        _scopeFactory = scopeFactory;
        _httpClientFactory = httpClientFactory;
        _logger = logger;
        _queueOptions = queueOptions.Value;
        _evolutionOptions = evolutionOptions.Value;
        _emailOptions = emailOptions.Value;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await ProcessBatchAsync(stoppingToken);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error general procesando cola de colillas por WhatsApp.");
            }

            await Task.Delay(TimeSpan.FromSeconds(Math.Max(5, _queueOptions.PollingSeconds)), stoppingToken);
        }
    }

    private async Task ProcessBatchAsync(CancellationToken cancellationToken)
    {
        for (var i = 0; i < Math.Max(1, _queueOptions.BatchSize); i++)
        {
            await using var scope = _scopeFactory.CreateAsyncScope();
            var context = scope.ServiceProvider.GetRequiredService<credit_managerContext>();
            var generator = scope.ServiceProvider.GetRequiredService<ColillaPdfGenerator>();

            await using var connection = context.Database.GetDbConnection();
            await EnsureOpenAsync(connection, cancellationToken);

            var item = await ClaimNextAsync(connection, cancellationToken);
            if (item is null)
            {
                break;
            }

            try
            {
                var media = await generator.GenerateAsync(item, cancellationToken);
                var responseBody = item.CanalEnvio == "EMAIL"
                    ? await SendToEmailAsync(item, media, cancellationToken)
                    : await SendToEvolutionAsync(item, media, cancellationToken);

                await connection.ExecuteAsync(new CommandDefinition(
                    @"UPDATE RH.ColillaWhatsappQueue
                      SET Estado = 'ENVIADO',
                          EnviadoEn = SYSDATETIME(),
                          ProcesandoEn = NULL,
                          ErrorMensaje = NULL,
                          MediaUrl = @MediaUrl,
                          RutaArchivoLocal = @RutaArchivoLocal,
                          RespuestaApi = @RespuestaApi,
                          ActualizadoEn = SYSDATETIME()
                      WHERE Id = @Id",
                    new
                    {
                        item.Id,
                        MediaUrl = (string?)null,
                        RutaArchivoLocal = media.LocalPath,
                        RespuestaApi = responseBody
                    },
                    cancellationToken: cancellationToken));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "No se pudo enviar la colilla {QueueId} del empleado {EmpleadoId}.", item.Id, item.EmpleadoId);

                await connection.ExecuteAsync(new CommandDefinition(
                    @"UPDATE RH.ColillaWhatsappQueue
                      SET Estado = 'ERROR',
                          ProcesandoEn = NULL,
                          ErrorMensaje = @ErrorMensaje,
                          ActualizadoEn = SYSDATETIME()
                      WHERE Id = @Id",
                    new
                    {
                        item.Id,
                        ErrorMensaje = ex.Message.Length > 1000 ? ex.Message[..1000] : ex.Message
                    },
                    cancellationToken: cancellationToken));
            }
        }
    }

    private async Task<ColillaQueueItem?> ClaimNextAsync(IDbConnection connection, CancellationToken cancellationToken)
    {
        return await connection.QuerySingleOrDefaultAsync<ColillaQueueItem>(new CommandDefinition(
            $@"WITH cte AS
               (
                   SELECT TOP (1) *
                   FROM RH.ColillaWhatsappQueue WITH (READPAST, UPDLOCK, ROWLOCK)
                   WHERE Estado IN ('PENDIENTE','ERROR')
                     AND Intentos < @MaxIntentos
                     AND FechaProgramada <= SYSDATETIME()
                   ORDER BY FechaProgramada, Id
               )
               UPDATE cte
                  SET Estado = 'PROCESANDO',
                      Intentos = Intentos + 1,
                      ProcesandoEn = SYSDATETIME(),
                      ActualizadoEn = SYSDATETIME()
               OUTPUT
                    inserted.Id,
                    inserted.NominaPeriodoId,
                    inserted.NominaEmpleadoId,
                    inserted.EmpleadoId,
                    inserted.TelefonoDestino,
                    inserted.CorreoDestino,
                    inserted.CanalEnvio,
                    inserted.Caption,
                    inserted.FileName;",
            new { MaxIntentos = Math.Max(1, _queueOptions.MaxIntentos) },
            cancellationToken: cancellationToken));
    }

    private async Task<string> SendToEvolutionAsync(ColillaQueueItem item, ColillaMediaResult media, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(_evolutionOptions.SendMediaUrl))
        {
            throw new InvalidOperationException("Configura EvolutionApi:SendMediaUrl antes de enviar colillas.");
        }

        var client = _httpClientFactory.CreateClient();
        client.DefaultRequestHeaders.Remove("apikey");
        client.DefaultRequestHeaders.Remove("x-api-key");

        if (!string.IsNullOrWhiteSpace(_evolutionOptions.ApiKey))
        {
            client.DefaultRequestHeaders.Add("apikey", _evolutionOptions.ApiKey);
            client.DefaultRequestHeaders.Add("x-api-key", _evolutionOptions.ApiKey);
        }

        using var response = await client.PostAsJsonAsync(
            _evolutionOptions.SendMediaUrl,
            new EvolutionSendMediaRequest
            {
                number = item.TelefonoDestino,
                mediatype = "document",
                mimetype = "application/pdf",
                caption = string.IsNullOrWhiteSpace(item.Caption) ? _evolutionOptions.Caption : item.Caption,
                media = media.MediaPayload,
                fileName = media.FileName
            },
            cancellationToken);

        var body = await response.Content.ReadAsStringAsync(cancellationToken);
        if (!response.IsSuccessStatusCode)
        {
            throw new InvalidOperationException($"Evolution API devolvio {(int)response.StatusCode}: {body}");
        }

        return body;
    }

    private async Task<string> SendToEmailAsync(ColillaQueueItem item, ColillaMediaResult media, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(item.CorreoDestino))
        {
            throw new InvalidOperationException("El colaborador no tiene correo destino para enviar la colilla.");
        }

        if (string.IsNullOrWhiteSpace(_emailOptions.Host))
        {
            throw new InvalidOperationException("Configura ColillaEmail:Host antes de enviar colillas por correo.");
        }

        if (string.IsNullOrWhiteSpace(_emailOptions.FromEmail))
        {
            throw new InvalidOperationException("Configura ColillaEmail:FromEmail antes de enviar colillas por correo.");
        }

        using var message = new MailMessage
        {
            From = new MailAddress(_emailOptions.FromEmail, _emailOptions.FromName),
            Subject = string.IsNullOrWhiteSpace(item.Caption) ? _emailOptions.Subject : item.Caption,
            Body = _emailOptions.Body,
            IsBodyHtml = false
        };

        message.To.Add(item.CorreoDestino);
        message.Attachments.Add(new Attachment(media.LocalPath, "application/pdf")
        {
            Name = media.FileName
        });

        using var client = new SmtpClient(_emailOptions.Host, _emailOptions.Port)
        {
            EnableSsl = _emailOptions.EnableSsl
        };

        if (!string.IsNullOrWhiteSpace(_emailOptions.UserName))
        {
            client.Credentials = new NetworkCredential(_emailOptions.UserName, _emailOptions.Password);
        }

        await client.SendMailAsync(message, cancellationToken);
        return $"Correo enviado a {item.CorreoDestino}";
    }

    private static async Task EnsureOpenAsync(IDbConnection connection, CancellationToken cancellationToken)
    {
        if (connection is System.Data.Common.DbConnection dbConnection
            && dbConnection.State != ConnectionState.Open)
        {
            await dbConnection.OpenAsync(cancellationToken);
        }
    }
}

internal sealed class ColillaQueueItem
{
    public int Id { get; set; }
    public int NominaPeriodoId { get; set; }
    public int NominaEmpleadoId { get; set; }
    public int EmpleadoId { get; set; }
    public string TelefonoDestino { get; set; } = string.Empty;
    public string? CorreoDestino { get; set; }
    public string CanalEnvio { get; set; } = "WHATSAPP";
    public string? Caption { get; set; }
    public string? FileName { get; set; }
}

internal sealed class ColillaMediaResult
{
    public string FileName { get; set; } = string.Empty;
    public string LocalPath { get; set; } = string.Empty;
    public string RelativeUrl { get; set; } = string.Empty;
    public string MediaPayload { get; set; } = string.Empty;
}

internal sealed class EvolutionSendMediaRequest
{
    public string number { get; set; } = string.Empty;
    public string mediatype { get; set; } = "document";
    public string mimetype { get; set; } = "application/pdf";
    public string caption { get; set; } = string.Empty;
    public string media { get; set; } = string.Empty;
    public string fileName { get; set; } = string.Empty;
}

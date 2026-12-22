using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.ResponseCompression;
using Microsoft.EntityFrameworkCore;
using Serilog;
using SixLabors.ImageSharp.Web.Caching;
using SixLabors.ImageSharp.Web.DependencyInjection;
using SixLabors.ImageSharp.Web.Processors;
using SixLabors.ImageSharp.Web.Providers;
using System.IO.Compression;
using System.Text;
using System.Text.Json.Serialization;
using taurus_cm.Data;
using taurus_cm.DataAccess.Cliente;
using taurus_cm.Services.RecursosHumanos;
using taurus_cm.Utils.Injections;
using taurus_cm.Utils.Services;
using taurus_data.Interfaces;
using taurus_data.Models.Database;
using taurus_data.Repositories.Core;
using taurus_data.Repositories.Reports;
using taurus_reports.Service;
using WebEssentials.AspNetCore.Pwa;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Identity.UI.Services;
using Microsoft.IdentityModel.Tokens;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection");

builder.Services.AddDbContext<ApplicationDbContext>(options => options.UseSqlServer(connectionString));
builder.Services.AddSqlServer<credit_managerContext>(connectionString);

builder.Services.AddDatabaseDeveloperPageExceptionFilter();
builder.Services.AddDefaultIdentity<IdentityUser>()
                .AddRoles<IdentityRole>()
                .AddEntityFrameworkStores<ApplicationDbContext>();

builder.Services.Configure<SecurityStampValidatorOptions>(o => o.ValidationInterval = TimeSpan.FromSeconds(5));

builder.Services.AddDetection();

Newtonsoft.Json.JsonConvert.DefaultSettings = () =>
    new Newtonsoft.Json.JsonSerializerSettings
    {
        ReferenceLoopHandling = Newtonsoft.Json.ReferenceLoopHandling.Ignore,
        PreserveReferencesHandling = Newtonsoft.Json.PreserveReferencesHandling.Objects
    };

builder.Services.AddControllersWithViews()
    .AddJsonOptions(options =>
    {
        options.JsonSerializerOptions.PropertyNameCaseInsensitive = true;
        options.JsonSerializerOptions.PropertyNamingPolicy = null;
        options.JsonSerializerOptions.ReferenceHandler = ReferenceHandler.Preserve;
        options.JsonSerializerOptions.MaxDepth = 128;
    });
builder.Services.AddRazorPages().AddNewtonsoftJson();
builder.Services.AddHttpClient();
builder.Services.AddHttpContextAccessor();
builder.Services.Configure<EvolutionApiOptions>(builder.Configuration.GetSection("EvolutionApi"));
builder.Services.Configure<ColillaWhatsappQueueOptions>(builder.Configuration.GetSection("ColillaWhatsappQueue"));
builder.Services.Configure<ColillaEmailOptions>(builder.Configuration.GetSection("ColillaEmail"));
builder.Services.AddScoped<IColillaWhatsappQueueService, ColillaWhatsappQueueService>();
builder.Services.AddScoped<ColillaPdfGenerator>();
builder.Services.AddHostedService<ColillaWhatsappBackgroundService>();

// JWT (móvil) + cookies (web)
builder.Services.AddAuthentication(options =>
{
    options.DefaultScheme = IdentityConstants.ApplicationScheme; // cookies por defecto (web)
})
.AddJwtBearer(JwtBearerDefaults.AuthenticationScheme, options =>
{
    var jwtIssuer = builder.Configuration["Jwt:Issuer"];
    var jwtAudience = builder.Configuration["Jwt:Audience"];
    var jwtKey = builder.Configuration["Jwt:Key"];

    options.TokenValidationParameters = new TokenValidationParameters
    {
        ValidateIssuer = true,
        ValidIssuer = jwtIssuer,

        ValidateAudience = true,
        ValidAudience = jwtAudience,

        ValidateIssuerSigningKey = true,
        IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtKey!)),

        ValidateLifetime = true,
        ClockSkew = TimeSpan.FromSeconds(30)
    };
});

builder.Services.AddAuthorization(options =>
{
    options.FallbackPolicy = new AuthorizationPolicyBuilder()
        .RequireAuthenticatedUser()
        .Build();
});

builder.Services.AddResponseCompression(opt =>
{
    opt.EnableForHttps = true;
    opt.Providers.Add<BrotliCompressionProvider>();
    opt.Providers.Add<GzipCompressionProvider>();
});
builder.Services.Configure<BrotliCompressionProviderOptions>(opt =>
{
    opt.Level = CompressionLevel.Fastest;
});

builder.Services.Configure<GzipCompressionProviderOptions>(opt =>
{
    opt.Level = CompressionLevel.Optimal;
});


//builder.Services.AddProgressiveWebApp(new PwaOptions
//{
//    RegisterServiceWorker = true,
//    RegisterWebmanifest = false,
//    Strategy = ServiceWorkerStrategy.CustomStrategy,
//    CustomServiceWorkerStrategyFileName = "sw.js"
//});

#region Custom
//Loger
Log.Logger = new LoggerConfiguration().CreateBootstrapLogger();
builder.Host.UseSerilog(((ctx, lc) => lc
    .ReadFrom.Configuration(ctx.Configuration)));

//Dependencias personalizadas
builder.Services.AddScoped<IApplicationUser, ApplicationUser>();
builder.Services.AddScoped<IUnitOfWork, UnitOfWork>();
builder.Services.AddScoped<ClienteGuardadoDataAccess>();
builder.Services.AddScoped<IReportsRepository, ReportsRepository>();
builder.Services.AddTransient<IEmailSender, EmailSender>();

//Tratamiento de imagenes
builder.Services.AddScoped<IImageSharpDependency, ImageSharpDependency>();
builder.Services.ConfigureImageSharpDefaults(builder.Configuration);

//Reportes.
builder.Services.AddTelerikReporting(builder.Configuration);
#endregion

var app = builder.Build();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.UseMigrationsEndPoint();
}
else
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();

app.UseDetection();
app.UseRouting();

app.UseAuthentication();
app.UseAuthorization();

//Middlewares.
app.UseMiddleware<ExceptionLoggerMiddleware>();

app.UseImageSharp();

app.UseEndpoints(endpoints =>
{
    endpoints.MapControllerRoute(
      name: "areas",
      pattern: "{area=Cliente}/{controller=Home}/{action=AppHome}/{id?}"
    );
});

app.MapRazorPages();
app.MapControllers();
app.Run();
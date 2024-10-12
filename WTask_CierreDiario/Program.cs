using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using WTask_CierreDiario.Helpers;
using WTask_CierreDiario.Settings;

IHostBuilder builder = Host.CreateDefaultBuilder(args);
builder.ConfigureServices((context, services) =>
{
    services.Configure<MailSettings>(context.Configuration.GetSection(nameof(MailSettings)));
});

using IHost host = builder.Build();

await EmailHelper.GetClient(host);
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Text;
using System.Threading.Tasks;
using Telerik.Reporting;
using Telerik.Reporting.Cache.File;
using Telerik.Reporting.Services;
using Telerik.Reporting.Services.AspNetCore;

namespace taurus_reports.Service
{
    public static class ServicesExtension
    {
        public static void AddTelerikReporting(this IServiceCollection services, IConfiguration configuration)
        {
            services.TryAddSingleton<IReportServiceConfiguration>(sp =>
            {
                var host = sp.GetService<IWebHostEnvironment>();
                var appId = configuration.GetValue<string>("AppId");

                var config = new ReportServiceConfiguration()
                {
                    HostAppId = appId,
                    ReportingEngineConfiguration = sp.GetService<IConfiguration>(),
                    Storage = new FileStorage(),
                    ReportSourceResolver = new UriReportSourceResolver(
                        TelerikHelper.GetReportSourceDirectory(host)
                    )
                };

                return config;
            });
        }
    }
}

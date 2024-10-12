using DocumentFormat.OpenXml.Drawing.Charts;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Hosting;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Telerik.Reporting.Services;

namespace taurus_reports.Service
{
    public static class TelerikHelper
    {
        public static string GetReportSourceDirectory(IWebHostEnvironment host)
        {
            return Path.Combine(host.ContentRootPath, host.IsEnvironment("Development") ? "../taurus_reports/" : "", "Reports");
        }
    }
}

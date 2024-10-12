using MailKit.Net.Smtp;
using MailKit.Security;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using MimeKit;
using MimeKit.Text;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Xml.Linq;
using WTask_CierreDiario.Settings;

namespace WTask_CierreDiario.Helpers
{
    internal class EmailHelper
    {
        public static async Task GetClient(IHost host)
        {
            var config = host.Services.GetRequiredService<IOptions<MailSettings>>().Value;

            var email = new MimeMessage();

            var from = MailboxAddress.Parse(config.From);
            from.Name = config.DisplayName;

            email.From.Add(from);
            email.To.AddRange(config.To.Select(address => MailboxAddress.Parse(address)));
            email.Subject = "test";
            email.Body = new TextPart(TextFormat.Html) { Text = "Hola" };

            using var smtp = new SmtpClient();
            await smtp.ConnectAsync(config.Host, config.Port, SecureSocketOptions.StartTlsWhenAvailable);
            await smtp.AuthenticateAsync(config.UserName, config.Password);
            smtp.Send(email);
            await smtp.DisconnectAsync(true);

            //smtp.Send(email);*/
            Console.WriteLine("Hika");
        }
    }
}

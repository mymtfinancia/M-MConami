using System.Net;
using System.Net.Mail;
using Microsoft.AspNetCore.Identity.UI.Services;

namespace taurus_cm.Utils.Services
{
    public class EmailSender : IEmailSender
    {
        private readonly IConfiguration _configuration;
        private readonly ILogger<EmailSender> _logger;

        public EmailSender(IConfiguration configuration, ILogger<EmailSender> logger)
        {
            _configuration = configuration;
            _logger = logger;
        }

        public async Task SendEmailAsync(string email, string subject, string htmlMessage)
        {
            var emailSection = _configuration.GetSection("Email");
            var host = emailSection["Host"];
            var userName = emailSection["UserName"];
            var password = emailSection["Password"];
            var fromEmail = emailSection["FromEmail"] ?? userName;

            if (string.IsNullOrWhiteSpace(host) || string.IsNullOrWhiteSpace(userName) ||
                string.IsNullOrWhiteSpace(password) || string.IsNullOrWhiteSpace(fromEmail))
            {
                _logger.LogWarning("La configuracion de email esta incompleta.");
                return;
            }

            using var message = new MailMessage
            {
                From = new MailAddress(fromEmail, emailSection["FromName"] ?? fromEmail),
                Subject = subject,
                Body = htmlMessage,
                IsBodyHtml = true
            };
            message.To.Add(email);

            using var client = new SmtpClient(host, emailSection.GetValue("Port", 587))
            {
                EnableSsl = emailSection.GetValue("EnableSsl", true),
                Credentials = new NetworkCredential(userName, password)
            };

            await client.SendMailAsync(message);
        }
    }
}

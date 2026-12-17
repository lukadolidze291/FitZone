using Fitness.Core.Interfaces;
using Fitness.Core.Models;
using System.Net;
using System.Net.Mail;

namespace Fitness.Application.Services.Implementations
{
    public class EmailServices : IEmailService
    {
        private readonly SmtpSettings _settings;

        public EmailServices(SmtpSettings settings)
        {
            _settings = settings;
        }

        public (bool Success, string Message) SendEmail(string to, string subject, string body, bool isHtml = false)
        {
            if (!_settings.IsConfigured)
                return (false, "Email is not configured. Fill in the Smtp section of AppSettings.Local.json.");

            try
            {
                using var client = new SmtpClient(_settings.Host, _settings.Port)
                {
                    UseDefaultCredentials = false,
                    Credentials = new NetworkCredential(_settings.UserName, _settings.Password),
                    EnableSsl = _settings.EnableSsl
                };

                using var message = new MailMessage
                {
                    From = new MailAddress(_settings.FromAddress),
                    Subject = subject,
                    Body = body,
                    IsBodyHtml = isHtml
                };
                message.To.Add(to);

                client.Send(message);
                return (true, "Email sent.");
            }
            catch (SmtpException ex)
            {
                return (false, $"Could not send the email: {ex.Message}");
            }
            catch (FormatException)
            {
                return (false, "One of the email addresses is not valid.");
            }
            catch (InvalidOperationException ex)
            {
                return (false, $"Could not send the email: {ex.Message}");
            }
        }
    }
}

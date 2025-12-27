using MailKit.Net.Smtp;
using MimeKit;
using Microsoft.Extensions.Configuration;
using System.Threading.Tasks;
using System;

namespace ECommerceApp.Services
{
    public class EmailService : IEmailService
    {
        private readonly IConfiguration _configuration;

        public EmailService(IConfiguration configuration)
        {
            _configuration = configuration;
        }

        public async Task SendEmailAsync(string toEmail, string subject, string message)
        {
            var emailSettings = _configuration.GetSection("EmailSettings");
            var host = emailSettings["MailServer"];
            var port = int.Parse(emailSettings["MailPort"]);
            var pass = emailSettings["Password"];

            var emailMessage = new MimeMessage();
            emailMessage.From.Add(new MailboxAddress(emailSettings["SenderName"], emailSettings["SenderEmail"]));
            emailMessage.To.Add(new MailboxAddress("", toEmail));
            emailMessage.Subject = subject;

            var bodyBuilder = new BodyBuilder
            {
                HtmlBody = message
            };
            emailMessage.Body = bodyBuilder.ToMessageBody();

            using (var client = new SmtpClient())
            {
                // Accept all certificates for development/testing
                client.ServerCertificateValidationCallback = (s, c, h, e) => true;

                // Set timeout to 10 seconds to fail fast
                client.Timeout = 10000; 

                try 
                {
                    // Modifie cette ligne précisément :
                    await client.ConnectAsync(host, port, MailKit.Security.SecureSocketOptions.StartTls);
                    await client.AuthenticateAsync(emailSettings["SenderEmail"], pass);
                    await client.SendAsync(emailMessage);
                    await client.DisconnectAsync(true);
                }
                catch (Exception ex)
                {
                    // Throw distinct exceptions for debugging
                    throw new Exception($"Erreur SMTP ({host}:{port}) - PassLen: {pass?.Length} - Details: {ex.Message}");
                }
            }
        }
    }
}

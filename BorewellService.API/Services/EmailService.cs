
using System.Net;
using System.Net.Mail;

namespace BorewellService.API.Services
{
    public class EmailService
    {
        private readonly IConfiguration _configuration;

        public EmailService(IConfiguration configuration)
        {
            _configuration = configuration;
        }

        public async Task SendOtpAsync(string email, string otp)
        {
            var senderEmail = _configuration["EmailSettings:SenderEmail"];
            var appPassword = _configuration["EmailSettings:AppPassword"];
            var senderName = _configuration["EmailSettings:SenderName"];
            var smtpServer = _configuration["EmailSettings:SmtpServer"];
            var smtpPort = _configuration.GetValue<int>("EmailSettings:SmtpPort");

            if (string.IsNullOrWhiteSpace(senderEmail) ||
                string.IsNullOrWhiteSpace(appPassword) ||
                string.IsNullOrWhiteSpace(smtpServer))
            {
                throw new InvalidOperationException(
                    "Gmail email settings are missing.");
            }

            using var message = new MailMessage();

            message.From = new MailAddress(
                senderEmail,
                senderName ?? "BorewellCare");

            message.To.Add(email);
            message.Subject = "BorewellCare - Password Reset OTP";

            message.Body = $@"
Hello,

Your BorewellCare password reset OTP is:

{otp}

This OTP is valid for 5 minutes.

If you did not request a password reset, please ignore this email.

Regards,
BorewellCare Team";

            using var smtp = new SmtpClient(smtpServer, smtpPort)
            {
                Credentials = new NetworkCredential(
                    senderEmail,
                    appPassword),
                EnableSsl = true
            };

            await smtp.SendMailAsync(message);
        }
    }
}

using System.Net;
using System.Net.Mail;
using StoreApp.Models;

namespace StoreApp.Services
{
    public class EmailService : IEmailService
    {
        private readonly IConfiguration _configuration;
        private readonly ILogger<EmailService> _logger;

        public EmailService(IConfiguration configuration, ILogger<EmailService> logger)
        {
            _configuration = configuration;
            _logger = logger;
        }

        public async Task SendContactEmailAsync(ContactViewModel model)
        {
            var smtpServer = _configuration["EmailSettings:SmtpServer"] ?? "smtp.gmail.com";
            var smtpPortStr = _configuration["EmailSettings:SmtpPort"];
            int smtpPort = int.TryParse(smtpPortStr, out var port) ? port : 587;
            var senderEmail = _configuration["EmailSettings:SenderEmail"] ?? string.Empty;
            var senderPassword = _configuration["EmailSettings:SenderPassword"] ?? string.Empty;
            var receiverEmail = _configuration["EmailSettings:ReceiverEmail"] ?? senderEmail;
            var enableSsl = !bool.TryParse(_configuration["EmailSettings:EnableSsl"], out var ssl) || ssl;

            if (string.IsNullOrWhiteSpace(senderEmail) || string.IsNullOrWhiteSpace(senderPassword) || string.IsNullOrWhiteSpace(receiverEmail))
            {
                _logger.LogInformation(
                    "SMTP kimlik bilgileri yapılandırılmamış; mesaj veritabanına kaydedildi (Simülasyon modu). Gönderen: {Email} ({Name})",
                    model.Email, model.Name);
                return;
            }

            var subjectText = string.IsNullOrWhiteSpace(model.Subject)
                ? $"[StoreApp İletişim] {model.Name} yeni mesaj gönderdi"
                : $"[StoreApp İletişim] {model.Subject} - {model.Name}";

            using var mailMessage = new MailMessage
            {
                From = new MailAddress(senderEmail, "StoreApp İletişim Formu"),
                Subject = subjectText,
                Body = $@"<html>
<body style='font-family: Inter, Segoe UI, Arial, sans-serif; color: #1e293b; background: #f8fafc; padding: 24px;'>
    <div style='max-width: 600px; margin: 0 auto; background: #ffffff; border-radius: 16px; padding: 28px; border: 1px solid #e2e8f0;'>
        <h2 style='margin-top:0; color: #0f172a;'>StoreApp — Yeni İletişim Mesajı</h2>
        <hr style='border: none; border-top: 2px solid #2563eb; margin: 16px 0;'/>
        <p><strong>Ad Soyad:</strong> {WebUtility.HtmlEncode(model.Name)}</p>
        <p><strong>E-posta:</strong> <a href='mailto:{WebUtility.HtmlEncode(model.Email)}'>{WebUtility.HtmlEncode(model.Email)}</a></p>
        <p><strong>Telefon:</strong> {WebUtility.HtmlEncode(model.Phone)}</p>
        <p><strong>Konu:</strong> {WebUtility.HtmlEncode(model.Subject)}</p>
        <p><strong>Tarih:</strong> {DateTime.Now:dd.MM.yyyy HH:mm:ss}</p>
        <div style='background: #f1f5f9; padding: 16px; border-left: 4px solid #2563eb; border-radius: 8px; white-space: pre-wrap; margin-top: 16px;'>
{WebUtility.HtmlEncode(model.Message)}
        </div>
    </div>
</body>
</html>",
                IsBodyHtml = true
            };

            mailMessage.To.Add(receiverEmail);
            if (!string.IsNullOrWhiteSpace(model.Email))
            {
                mailMessage.ReplyToList.Add(new MailAddress(model.Email, model.Name));
            }

            using var smtpClient = new SmtpClient(smtpServer, smtpPort)
            {
                EnableSsl = enableSsl,
                Credentials = new NetworkCredential(senderEmail, senderPassword)
            };

            await smtpClient.SendMailAsync(mailMessage);
            _logger.LogInformation("İletişim e-postası gönderildi: {ReceiverEmail}", receiverEmail);
        }
    }
}

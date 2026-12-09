using System.Net;
using System.Net.Mail;

namespace DayHocTrucTuyen.Services;

public record EmailSendResult(bool SentViaSmtp, bool UsedDevFallback, string Message);

public interface IEmailService
{
    bool IsSmtpConfigured();
    Task<EmailSendResult> SendHtmlEmailAsync(string toEmail, string subject, string htmlBody);
}

public class EmailService : IEmailService
{
    private readonly IConfiguration _configuration;
    private readonly IWebHostEnvironment _env;
    private readonly ILogger<EmailService> _logger;

    public EmailService(IConfiguration configuration, IWebHostEnvironment env, ILogger<EmailService> logger)
    {
        _configuration = configuration;
        _env = env;
        _logger = logger;
    }

    public bool IsSmtpConfigured()
    {
        var sender = _configuration["SmtpSettings:SenderEmail"];
        var appPassword = _configuration["SmtpSettings:AppPassword"];
        return !string.IsNullOrWhiteSpace(sender)
            && !string.IsNullOrWhiteSpace(appPassword)
            && !appPassword.Contains("YOUR_", StringComparison.OrdinalIgnoreCase);
    }

    public async Task<EmailSendResult> SendHtmlEmailAsync(string toEmail, string subject, string htmlBody)
    {
        if (!IsSmtpConfigured())
        {
            if (_env.IsDevelopment())
            {
                _logger.LogInformation("[DEV FALLBACK EMAIL] To={Email} | Subject={Subject}", toEmail, subject);
                return new EmailSendResult(
                    SentViaSmtp: false,
                    UsedDevFallback: true,
                    Message: "Chế độ Development: chưa cấu hình Gmail AppPassword trong appsettings.json nên không gửi mail thật.");
            }

            return new EmailSendResult(
                SentViaSmtp: false,
                UsedDevFallback: false,
                Message: "Hệ thống chưa được cấu hình máy chủ SMTP để gửi email.");
        }

        var host = _configuration["SmtpSettings:Host"] ?? "smtp.gmail.com";
        var port = int.TryParse(_configuration["SmtpSettings:Port"], out var p) ? p : 587;
        var enableSsl = !bool.TryParse(_configuration["SmtpSettings:EnableSsl"], out var ssl) || ssl;
        var senderName = _configuration["SmtpSettings:SenderName"] ?? "Dạy Học Trực Tuyến";
        var senderEmail = _configuration["SmtpSettings:SenderEmail"]!;
        var appPassword = _configuration["SmtpSettings:AppPassword"]!;

        try
        {
            using var message = new MailMessage
            {
                From = new MailAddress(senderEmail, senderName),
                Subject = subject,
                Body = htmlBody,
                IsBodyHtml = true
            };
            message.To.Add(toEmail);

            using var client = new SmtpClient(host, port)
            {
                EnableSsl = enableSsl,
                Credentials = new NetworkCredential(senderEmail, appPassword)
            };

            await client.SendMailAsync(message);
            return new EmailSendResult(true, false, "Đã gửi email thành công.");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Lỗi gửi email SMTP tới {Email}", toEmail);
            return new EmailSendResult(false, _env.IsDevelopment(), $"Không thể gửi email qua SMTP: {ex.Message}");
        }
    }
}

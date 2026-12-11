using System.Net;
using System.Net.Mail;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using San3ty.Application.Interfaces.Notifications;

namespace San3ty.Infrastructure.Services;

public class SmtpEmailService(
    IConfiguration configuration,
    ILogger<SmtpEmailService> logger) : IEmailService
{
    public bool IsConfigured()
    {
        var host = configuration["Email:SmtpHost"];
        var fromEmail = configuration["Email:FromEmail"];
        return !string.IsNullOrWhiteSpace(host) && !string.IsNullOrWhiteSpace(fromEmail);
    }

    public async Task<(bool Success, string? ErrorMessage)> SendEmailAsync(string toEmail, string subject, string htmlBody)
    {
        var host = configuration["Email:SmtpHost"];
        var fromEmail = configuration["Email:FromEmail"];

        if (string.IsNullOrWhiteSpace(host) || string.IsNullOrWhiteSpace(fromEmail))
        {
            logger.LogWarning("SMTP email delivery skipped because Email:SmtpHost or Email:FromEmail is not configured.");
            return (false, "خدمة إرسال البريد الإلكتروني (SMTP) غير مهيأة حالياً.");
        }

        var port = int.TryParse(configuration["Email:SmtpPort"], out var parsedPort) ? parsedPort : 587;
        var enableSsl = !bool.TryParse(configuration["Email:EnableSsl"], out var parsedSsl) || parsedSsl;
        var smtpUser = configuration["Email:SmtpUser"];
        var smtpPassword = configuration["Email:SmtpPassword"];
        var fromName = configuration["Email:FromName"] ?? "صنعتي | San3ty";

        try
        {
            using var message = new MailMessage
            {
                From = new MailAddress(fromEmail, fromName),
                Subject = subject,
                Body = htmlBody,
                IsBodyHtml = true
            };
            message.To.Add(new MailAddress(toEmail));

            using var client = new SmtpClient(host, port)
            {
                EnableSsl = enableSsl,
                DeliveryMethod = SmtpDeliveryMethod.Network,
                UseDefaultCredentials = false
            };

            if (!string.IsNullOrWhiteSpace(smtpUser))
            {
                client.Credentials = new NetworkCredential(smtpUser, smtpPassword ?? string.Empty);
            }

            await client.SendMailAsync(message);
            return (true, null);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Failed to send SMTP email to {Email}.", toEmail);
            return (false, "تعذر إرسال البريد الإلكتروني عبر خادم SMTP.");
        }
    }
}

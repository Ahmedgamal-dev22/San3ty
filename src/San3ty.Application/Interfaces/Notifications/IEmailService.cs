namespace San3ty.Application.Interfaces.Notifications;

public interface IEmailService
{
    bool IsConfigured();
    Task<(bool Success, string? ErrorMessage)> SendEmailAsync(string toEmail, string subject, string htmlBody);
}

namespace BackHackaton.Application.Common.Interfaces;

public interface IEmailService
{
    Task SendEmailAsync(string to, string subject, string htmlBody, CancellationToken cancellationToken = default);
    Task SendEmailVerificationAsync(string to, string userName, string verificationToken, CancellationToken cancellationToken = default);
    Task SendPasswordResetAsync(string to, string userName, string resetToken, CancellationToken cancellationToken = default);
    Task SendTwoFactorCodeAsync(string to, string userName, string code, CancellationToken cancellationToken = default);
    Task SendWelcomeEmailAsync(string to, string userName, CancellationToken cancellationToken = default);
    Task SendNotificationEmailAsync(string to, string userName, string title, string message, CancellationToken cancellationToken = default);
}

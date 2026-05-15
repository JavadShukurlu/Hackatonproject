using MailKit.Net.Smtp;
using MailKit.Security;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using MimeKit;
using BackHackaton.Application.Common.Interfaces;
using BackHackaton.Infrastructure.Settings;

namespace BackHackaton.Infrastructure.Services;

public class EmailService : IEmailService
{
    private readonly EmailSettings _settings;
    private readonly ILogger<EmailService> _logger;

    public EmailService(IOptions<EmailSettings> settings, ILogger<EmailService> logger)
    {
        _settings = settings.Value;
        _logger = logger;
    }

    public async Task SendEmailAsync(string to, string subject, string htmlBody, CancellationToken cancellationToken = default)
    {
        try
        {
            var message = new MimeMessage();
            message.From.Add(new MailboxAddress(_settings.FromName, _settings.FromEmail));
            message.To.Add(MailboxAddress.Parse(to));
            message.Subject = subject;
            message.Body = new TextPart("html") { Text = htmlBody };

            using var client = new SmtpClient();
            await client.ConnectAsync(_settings.Host, _settings.Port,
                _settings.UseSsl ? SecureSocketOptions.StartTls : SecureSocketOptions.None, cancellationToken);
            await client.AuthenticateAsync(_settings.UserName, _settings.Password, cancellationToken);
            await client.SendAsync(message, cancellationToken);
            await client.DisconnectAsync(true, cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to send email to {To} with subject {Subject}", to, subject);
        }
    }

    public Task SendEmailVerificationAsync(string to, string userName, string verificationToken, CancellationToken cancellationToken = default)
    {
        var body = $"<h2>Verify Your Email Address</h2>" +
            $"<p>Hello {userName},</p>" +
            "<p>Please verify your email address by clicking the link below:</p>" +
            $"<a href='{{APP_URL}}/auth/verify-email?token={verificationToken}' style='background:#4F46E5;color:white;padding:12px 24px;text-decoration:none;border-radius:6px;'>Verify Email</a>" +
            "<p>This link expires in 24 hours.</p>";
        return SendEmailAsync(to, "Verify Your Email - BackHackaton", body, cancellationToken);
    }

    public Task SendPasswordResetAsync(string to, string userName, string resetToken, CancellationToken cancellationToken = default)
    {
        var body = "<h2>Reset Your Password</h2>" +
            $"<p>Hello {userName},</p>" +
            "<p>Click the link below to reset your password:</p>" +
            $"<a href='{{APP_URL}}/auth/reset-password?token={Uri.EscapeDataString(resetToken)}&email={Uri.EscapeDataString(to)}' style='background:#EF4444;color:white;padding:12px 24px;text-decoration:none;border-radius:6px;'>Reset Password</a>" +
            "<p>This link expires in 1 hour. If you did not request this, please ignore this email.</p>";
        return SendEmailAsync(to, "Password Reset - BackHackaton", body, cancellationToken);
    }

    public Task SendTwoFactorCodeAsync(string to, string userName, string code, CancellationToken cancellationToken = default)
    {
        var body = $"""
            <h2>Your Two-Factor Authentication Code</h2>
            <p>Hello {userName},</p>
            <p>Your verification code is:</p>
            <h1 style="letter-spacing:8px;color:#4F46E5;font-size:40px;">{code}</h1>
            <p>This code expires in 5 minutes.</p>
            """;
        return SendEmailAsync(to, "2FA Code - BackHackaton", body, cancellationToken);
    }

    public Task SendWelcomeEmailAsync(string to, string userName, CancellationToken cancellationToken = default)
    {
        var body = $"""
            <h2>Welcome to BackHackaton!</h2>
            <p>Hello {userName},</p>
            <p>Your account has been created successfully. We're excited to have you on board!</p>
            <p>Please verify your email to unlock all features.</p>
            """;
        return SendEmailAsync(to, "Welcome to BackHackaton!", body, cancellationToken);
    }

    public Task SendNotificationEmailAsync(string to, string userName, string title, string message, CancellationToken cancellationToken = default)
    {
        var body = $"""
            <h2>{title}</h2>
            <p>Hello {userName},</p>
            <p>{message}</p>
            """;
        return SendEmailAsync(to, $"{title} - BackHackaton", body, cancellationToken);
    }
}

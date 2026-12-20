using MailKit;
using SiteAvailableScanner.Application;
using SiteAvailableScanner.Domain.Entities;
using SiteAvailableScanner.Domain.ValueObjects;

namespace SiteAvailableScanner.Infrastructure;

using MailKit.Net.Smtp;
using MailKit.Security;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using MimeKit;

public class EmailNotificationSender : INotificationSender
{
    private readonly EmailOptions _options;
    private readonly ILogger<EmailNotificationSender> _logger;

    public EmailNotificationSender(
        IOptions<EmailOptions> options,
        ILogger<EmailNotificationSender> logger)
    {
        _options = options.Value;
        _logger = logger;
    }

    public async Task SendAsync(
        User recipient, SiteMonitor monitor, StatusTransition transition, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(recipient);
        ArgumentNullException.ThrowIfNull(monitor);

        if (recipient.Emails.Count == 0)
        {
            _logger.LogWarning(
                "User {UserId} has no email addresses, notification for monitor {MonitorId} skipped.",
                recipient.Id, monitor.Id);
            return;
        }

        var subject = BuildSubject(monitor, transition);
        var body = BuildBody(recipient, monitor, transition);
        var addresses = recipient.Emails.Select(e => e.Value).ToList();

        if (_options.UseSmtp)
            await SendViaSmtpAsync(addresses, subject, body, monitor.Id, recipient.Id, ct);
        else
            LogInsteadOfSending(addresses, subject, body);
    }

    private void LogInsteadOfSending(List<string> addresses, string subject, string body)
    {
        foreach (var address in addresses)
        {
            _logger.LogInformation(
                """
                [FAKE EMAIL]
                To:      {To}
                Subject: {Subject}
                {Body}
                """,
                address, subject, body);
        }
    }

    private async Task SendViaSmtpAsync(
        List<string> addresses, string subject, string body,
        Guid monitorId, Guid userId, CancellationToken ct)
    {
        // Одно соединение на все адреса пользователя
        using var client = new SmtpClient();

        await client.ConnectAsync(_options.Host, _options.Port, SecureSocketOptions.Auto, ct);

        if (!string.IsNullOrEmpty(_options.Username))
            await client.AuthenticateAsync(_options.Username, _options.Password, ct);

        List<Exception>? errors = null;

        foreach (var address in addresses)
        {
            ct.ThrowIfCancellationRequested();

            try
            {
                var message = new MimeMessage();
                message.From.Add(new MailboxAddress(_options.FromName, _options.FromAddress));
                message.To.Add(MailboxAddress.Parse(address));
                message.Subject = subject;
                message.Body = new TextPart("plain") { Text = body };

                await client.SendAsync(message, ct);
            }
            catch (OperationCanceledException) when (ct.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex,
                    "Failed to send notification for monitor {MonitorId} to user {UserId}.",
                    monitorId, userId);

                (errors ??= []).Add(ex);
            }
        }
        
        try
        {
            await client.DisconnectAsync(quit: true, ct);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _logger.LogDebug(ex, "SMTP disconnect failed.");
        }

        if (errors is not null)
            throw new AggregateException(
                $"Failed to deliver notification to {errors.Count} of {addresses.Count} address(es).",
                errors);
    }

    private static string BuildSubject(SiteMonitor monitor, StatusTransition transition)
        => $"[{Sanitize(monitor.Name)}] {transition.From} → {transition.To}";

    private static string BuildBody(User recipient, SiteMonitor monitor, StatusTransition transition)
    {
        var lines = new List<string>
        {
            $"Здравствуйте, {recipient.Username}!",
            "",
            $"Статус монитора «{monitor.Name}» изменился: {transition.From} → {transition.To}.",
            "",
            $"Сайт: {monitor.Url}"
        };

        if (monitor.LastCheckResult is { } last)
        {
            lines.Add($"Последняя проверка: {last.CheckedAt.UtcDateTime:yyyy-MM-dd HH:mm:ss} UTC");
            lines.Add($"Время отклика: {last.ResponseTime.TotalMilliseconds:F0} мс");
        }

        return string.Join(Environment.NewLine, lines);
    }

    private static string Sanitize(string value)
        => value.Replace('\r', ' ').Replace('\n', ' ');
}
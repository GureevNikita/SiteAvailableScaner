using SiteAvailableScanner.Domain.Errors;
using SiteAvailableScanner.Domain.Results;

namespace SiteAvailableScanner.Domain.ValueObjects;

public record EmailAddress
{
    public string Value { get; }

    private EmailAddress(string value) => Value = value;

    public static Result<EmailAddress> Create(string? rawEmail)
    {
        if (string.IsNullOrWhiteSpace(rawEmail))
            return Result<EmailAddress>.Failure(EmailErrors.Empty);

        var normalized = rawEmail.Trim().ToLowerInvariant();
        if (normalized.Contains(' ')
            || !System.Net.Mail.MailAddress.TryCreate(normalized, out var parsed)
            || !parsed.Host.Contains('.'))
        {
            return Result<EmailAddress>.Failure(EmailErrors.InvalidFormat);
        }

        return Result<EmailAddress>.Success(new EmailAddress(normalized));
    }
}
using SiteAvailableScanner.Domain.Enums;

namespace SiteAvailableScanner.Domain.ValueObjects;

/// <summary>
/// "Сырой" исход пробы (проверки без анализа полученных данных), далее из него будет формироваться
/// CheckResult
/// </summary>
public record ProbeOutcome
{
    public DateTimeOffset CheckedAt { get; }
    public TimeSpan ResponseTime { get; }
    public int? StatusCode { get; } // Обычно HTTP, Но при расширении могут быть и другие протоколы
    public FailureReason? NetworkFailure { get; }
    
    public ProbeOutcome(
        DateTimeOffset checkedAt,
        TimeSpan responseTime,
        int? httpStatusCode = null,
        FailureReason? networkFailure = null)
    {
        if (responseTime < TimeSpan.Zero)
            throw new ArgumentOutOfRangeException(nameof(responseTime), 
                "Response time cannot be negative.");

        CheckedAt = checkedAt;
        ResponseTime = responseTime;
        StatusCode = httpStatusCode;
        NetworkFailure = networkFailure;
    }
}
using SiteAvailableScanner.Domain.Entities;

namespace SiteAvailableScanner.Domain.Services;

/// <summary>
/// Считаем процент успешных проверок
/// </summary>
public static class UptimeCalculator
{
    public static double Calculate(IReadOnlyCollection<CheckResult> checkResults)
    {
        throw new NotImplementedException();
    }
}
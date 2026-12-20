using SiteAvailableScanner.Domain.Entities;
using SiteAvailableScanner.Domain.Enums;

namespace SiteAvailableScanner.Domain.Services;

/// <summary>
/// Считаем процент успешных проверок
/// </summary>
public interface IUptimeCalculator
{
    double CalculateUptimePercent(IEnumerable<CheckResult> checkResults);

    double CalculateFailurePercent(
        IEnumerable<CheckResult> checkResults);

    TimeSpan? CalculateAverageResponseTime( 
        IEnumerable<CheckResult> checkResults);

    CheckStatus? GetLastStatus(
        IEnumerable<CheckResult> checkResults);
}



public class UptimeCalculator : IUptimeCalculator
{
    public double CalculateUptimePercent(IEnumerable<CheckResult> checkResults)
    {
        var results = checkResults.ToArray();

        if (results.Length == 0)
            return 0;

        var availableCount = results.Count(IsAvailable);

        return availableCount * 100.0 / results.Length;
    }

    public double CalculateFailurePercent(
        IEnumerable<CheckResult> checkResults)
    {
        var results = checkResults.ToArray();

        if (results.Length == 0)
            return 0;

        var failureCount = results.Count(IsFailure);

        return failureCount * 100.0 / results.Length;
    }

    public TimeSpan? CalculateAverageResponseTime(
        IEnumerable<CheckResult> checkResults)
    {
        var results = checkResults
            .Where(result => !IsFailure(result))
            .ToArray();

        if (results.Length == 0)
            return null;

        var averageMilliseconds = results.Average(
            result => result.ResponseTime.TotalMilliseconds);

        return TimeSpan.FromMilliseconds(averageMilliseconds);
    }

    public CheckStatus? GetLastStatus(
        IEnumerable<CheckResult> checkResults)
    {
        return checkResults
            .OrderBy(result => result.CheckedAt)
            .LastOrDefault()
            ?.Status;
    }

    private static bool IsAvailable(CheckResult result) =>
        result.Status != CheckStatus.Unavailable;

    private static bool IsFailure(CheckResult result) =>
        result.Status == CheckStatus.Unavailable;
}

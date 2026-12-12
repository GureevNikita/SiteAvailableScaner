using SiteAvailableScanner.Domain.Entities;

namespace SiteAvailableScanner.Domain.Services;

/// <summary>
/// Считаем процент успешных проверок
/// </summary>
public interface IUptimeCalculator
{
    double Calculate(IEnumerable<CheckResult> checkResults);
}

public class UptimeCalculator : IUptimeCalculator
{
    // Считает процент успешных проверок
    public double Calculate(IEnumerable<CheckResult> checkResults)
    {
        // логика
        throw  new NotImplementedException();
    }
}

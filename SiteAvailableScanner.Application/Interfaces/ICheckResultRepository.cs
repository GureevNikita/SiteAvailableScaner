using SiteAvailableScanner.Domain.Entities;

namespace SiteAvailableScanner.Application;

public interface ICheckResultRepository
{
    Task<IReadOnlyList<CheckResult>> GetForPeriodAsync(
        Guid monitorId, DateTimeOffset from, DateTimeOffset to,
        CancellationToken ct);
}
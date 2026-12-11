using SiteAvailableScanner.Domain.Entities;
namespace SiteAvailableScanner.Application;

public interface ISiteMonitorRepository
{
    Task<SiteMonitor?> GetByIdAsync(
        Guid ownerId, Guid monitorId, CancellationToken ct);

    Task<IReadOnlyList<SiteMonitor>> GetByOwnerAsync(
        Guid ownerId, CancellationToken ct);

    Task<IReadOnlyList<SiteMonitor>> GetDueForCheckAsync(
        DateTimeOffset now, CancellationToken ct);

    Task AddAsync(SiteMonitor monitor, CancellationToken ct);
    Task UpdateAsync(SiteMonitor monitor, CancellationToken ct);
    Task DeleteAsync(SiteMonitor monitor, CancellationToken ct);
}
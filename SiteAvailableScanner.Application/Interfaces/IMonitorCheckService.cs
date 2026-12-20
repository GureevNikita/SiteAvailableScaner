using SiteAvailableScanner.Domain.Entities;
using SiteAvailableScanner.Domain.Results;

namespace SiteAvailableScanner.Application;

public interface IMonitorCheckService
{
    Task CheckDueMonitorsAsync(CancellationToken ct = default);
    
    Task<Result<CheckResult>> CheckOneMonitorAsync(Guid ownerId, Guid monitorId, CancellationToken ct = default);
}

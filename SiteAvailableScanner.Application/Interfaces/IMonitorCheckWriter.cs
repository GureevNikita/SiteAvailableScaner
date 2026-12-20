using SiteAvailableScanner.Domain.Entities;

namespace SiteAvailableScanner.Application;

public interface IMonitorCheckWriter
{ 
    Task SaveAsync(SiteMonitor monitor, CheckResult result, CancellationToken ct);
}
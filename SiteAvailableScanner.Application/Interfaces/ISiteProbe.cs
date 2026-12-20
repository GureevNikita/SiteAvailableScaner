using SiteAvailableScanner.Domain.ValueObjects;

namespace SiteAvailableScanner.Application;

public interface ISiteProbe
{
    Task<ProbeOutcome> ProbeAsync(
        Uri url,
        TimeSpan timeout,
        CancellationToken cancellationToken = default);
}
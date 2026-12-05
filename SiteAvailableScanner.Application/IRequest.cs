using SiteAwaliableScanner.Domain;

namespace SiteAvailableScanner.Application;

public interface IRequest
{
    Task<SiteAvailableReport> MakeRequestsToSiteAsync(
        Site site,
        CancellationToken cancellationToken = default);
}
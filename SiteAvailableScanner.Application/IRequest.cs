using SiteAvailableScanner.Domain.Entities;

namespace SiteAvailableScanner.Application;
using SiteAvailableScanner.Domain;
public interface IRequest
{
    SiteAvailableReport MakeRequestToSite(SiteMonitor siteMonitor);
}
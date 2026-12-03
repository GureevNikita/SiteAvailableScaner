namespace SiteAvailableScanner.Application;
using SiteAvailableScanner.Domain;
public interface IRequest
{
    SiteAvailableReport MakeRequestToSite(Site site);
}
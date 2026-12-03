namespace SiteAwaliableScanner.Domain;

public class User
{
    public List<(Site, List<AvailableStatus>)> SubscribedSites { get; set; } = [];
    public List<string> Emails { get; set; } = [];
    
}
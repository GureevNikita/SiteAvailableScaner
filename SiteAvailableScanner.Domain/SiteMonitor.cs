namespace SiteAvailableScanner.Domain;

public class SiteMonitor
{
    public Guid Id { get; set; }
    public string SiteName { get; set; }
    public List<Subscription> Subscriptions { get; set; } = [];
}
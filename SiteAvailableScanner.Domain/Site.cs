namespace SiteAwaliableScanner.Domain;

public class Site
{
    public int SiteId { get; set; }
    public string SiteName { get; set; }
    public TimeSpan CheckPeriod { get; set; }
}
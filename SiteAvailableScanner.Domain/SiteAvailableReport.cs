namespace SiteAwaliableScanner.Domain;

public class SiteAvailableReport
{
    public SiteCheck LastCheck { get; set; }
    public Site Site { get; set; }
    public TimeSpan checkPeriod { get; set; }
}
namespace SiteAvailableScanner.Domain;

public class SiteAvailableReport
{
    SiteCheck LastCheck { get; set; }
    Site Site { get; set; }
    TimeSpan checkPeriod { get; set; }
}
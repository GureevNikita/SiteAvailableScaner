namespace SiteAvailableScanner.Domain;

public class CheckResult
{
    public AvailableStatus Status  { get; set; }
    TimeSpan Time { get; set; }
    int Ping { get; set; }
}
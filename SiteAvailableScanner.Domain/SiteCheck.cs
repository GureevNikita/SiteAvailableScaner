namespace SiteAvailableScanner.Domain;

public class SiteCheck
{
    public AvailableStatus Status  { get; set; }
    TimeSpan Time { get; set; }
    int Ping { get; set; }
}
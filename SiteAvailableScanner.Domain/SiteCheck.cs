namespace SiteAwaliableScanner.Domain;

public class SiteCheck
{
    public AvailableStatus Status  { get; set; }
    public TimeSpan Time { get; set; }
    public int Ping { get; set; }
}
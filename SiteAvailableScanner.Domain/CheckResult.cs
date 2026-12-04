using SiteAvailableScanner.Domain.Enums;

namespace SiteAvailableScanner.Domain;

public class CheckResult
{
    public CheckStatus Status  { get; set; }
    TimeSpan Time { get; set; }
    int Ping { get; set; }
}
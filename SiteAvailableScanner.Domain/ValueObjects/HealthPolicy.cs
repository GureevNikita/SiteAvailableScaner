namespace SiteAvailableScanner.Domain.ValueObjects;

/// <summary>
/// Set up Availability Thresholds (Пороги того, что сайт медленный, разрешенные коды ответа и подобное)
/// </summary>
public sealed record HealthPolicy
{
    public int SlowResponseThreshold {get; set;}
    public int ExpectedStatusCodes  {get; set;}
}
using SiteAvailableScanner.Domain.Errors;
using SiteAvailableScanner.Domain.Results;

namespace SiteAvailableScanner.Domain.ValueObjects;

/// <summary>
/// Set up Availability Thresholds (Пороги того, что сайт медленный, разрешенные коды ответа и подобное)
/// </summary>
public record HealthPolicy
{
    public TimeSpan SlowResponseThreshold { get; }
    public IReadOnlySet<int> ExpectedStatusCodes { get; }

    private HealthPolicy(TimeSpan slowResponseThreshold, HashSet<int> expectedStatusCodes)
    {
        SlowResponseThreshold = slowResponseThreshold;
        ExpectedStatusCodes = expectedStatusCodes;
    }

    public static Result<HealthPolicy> Create(
        TimeSpan slowResponseThreshold,
        IEnumerable<int>? expectedStatusCodes = null)
    {
        if (slowResponseThreshold <= TimeSpan.Zero)
            return Result<HealthPolicy>.Failure(HealthPolicyErrors.NonPositiveThreshold);

        var codes = (expectedStatusCodes ?? [200]).ToHashSet();

        if (codes.Count == 0)
            return Result<HealthPolicy>.Failure(HealthPolicyErrors.EmptyStatusCodes);

        if (codes.Any(code => code is < 100 or > 599))
            return Result<HealthPolicy>.Failure(HealthPolicyErrors.InvalidStatusCode);

        return Result<HealthPolicy>.Success(new HealthPolicy(slowResponseThreshold, codes));
    }
}
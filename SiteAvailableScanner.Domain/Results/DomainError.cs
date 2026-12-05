namespace SiteAvailableScanner.Domain.Results;

public record DomainError(string Code, string Message)
{
    public static DomainError None { get; } = new(string.Empty, string.Empty);
}
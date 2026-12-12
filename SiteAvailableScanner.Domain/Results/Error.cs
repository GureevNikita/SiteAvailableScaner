namespace SiteAvailableScanner.Domain.Results;

public record Error(string Code, string Message)
{
    public static Error None { get; } = new(string.Empty, string.Empty);
}
using SiteAvailableScanner.Domain.Enums;

namespace SiteAvailableScanner.Domain.Rules;

public readonly record  struct RuleEvaluation
{
    public CheckStatus CheckStatus { get; }
    public FailureReason? FailureReason { get; }
}
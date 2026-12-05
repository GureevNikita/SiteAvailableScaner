using SiteAvailableScanner.Domain.Enums;

namespace SiteAvailableScanner.Domain.Rules;

public readonly record struct RuleEvaluation(CheckStatus CheckStatus, FailureReason? FailureReason = null);
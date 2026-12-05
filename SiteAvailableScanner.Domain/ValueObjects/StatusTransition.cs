using SiteAvailableScanner.Domain.Enums;

namespace SiteAvailableScanner.Domain;

public readonly record struct StatusTransition(CheckStatus From, CheckStatus To);
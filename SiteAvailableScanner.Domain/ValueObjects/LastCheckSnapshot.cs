using SiteAvailableScanner.Domain.Enums;

namespace SiteAvailableScanner.Domain.ValueObjects;

public record LastCheckSnapshot(CheckStatus Status, DateTimeOffset CheckedAt, TimeSpan ResponseTime);
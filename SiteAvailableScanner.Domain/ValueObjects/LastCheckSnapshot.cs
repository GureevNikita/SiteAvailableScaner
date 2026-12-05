using SiteAvailableScanner.Domain.Enums;

namespace SiteAvailableScanner.Domain.ValueObjects;

public sealed record LastCheckSnapshot(CheckStatus Status, DateTimeOffset CheckedAt, TimeSpan ResponseTime);
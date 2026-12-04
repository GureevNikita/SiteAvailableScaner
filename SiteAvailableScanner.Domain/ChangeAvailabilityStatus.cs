using SiteAvailableScanner.Domain.Enums;

namespace SiteAvailableScanner.Domain;

public record struct ChangeAvailabilityStatus (CheckStatus ChangeFrom, CheckStatus ChangeTo);
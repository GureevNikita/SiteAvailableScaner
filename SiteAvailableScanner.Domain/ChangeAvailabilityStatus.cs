namespace SiteAvailableScanner.Domain;

public record struct ChangeAvailabilityStatus (AvailableStatus ChangeFrom, AvailableStatus ChangeTo);
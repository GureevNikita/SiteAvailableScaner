namespace SiteAvailableScanner.Domain;

public class Subscription_WILL_BE_DELETED
{
    public Guid Id { get; init; } = Guid.NewGuid();

    public Guid UserId { get; set; }
    public Guid SiteId { get; set; }

    public List<ChangeAvailabilityStatus> NotifyOnStatuses { get; set; } = [];
}
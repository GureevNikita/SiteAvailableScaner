using SiteAvailableScanner.Domain.Entities;
using SiteAvailableScanner.Domain.ValueObjects;

namespace SiteAvailableScanner.Application;

public interface INotificationSender
{
    Task SendAsync(
        User recipient, SiteMonitor monitor, StatusTransition transition,
        CancellationToken ct);
}
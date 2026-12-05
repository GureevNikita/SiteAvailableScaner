// Можно сделать из этого типа управление мониторами, а не самой подпиской
// Которой больше нет, так как у каждого пользователя свой набор мониторов, который
// Он лично настраивает (и следит за ними)










// using SiteAvailableScanner.Domain;
// using SiteAvailableScanner.Domain.Entities;
//
// namespace SiteAvailableScanner.Application;
//
// public class SubscribeManager
// {
//     private readonly Dictionary<Guid, User> _users = new();
//     private readonly Dictionary<Guid, SiteMonitor> _sites = new();
//
//     public bool AddUser(User user) => _users.TryAdd(user.Id, user);
//     public bool Remove(Guid userId) => _users.Remove(userId);
//
//     public IEnumerable<(Guid userId, User user)> GetUsers()
//     {
//         foreach (var (userId, user) in _users)
//             yield return (userId, user);
//     }
//
//     public bool TryGetSubscriptionsByUserId(Guid userId, out List<Subscription_WILL_BE_DELETED>? subscriptions)
//     {
//         if (_users.TryGetValue(userId, out var user))
//         {
//             subscriptions = user.Subscriptions_WILL_BE_DELETED;
//             return true;
//         }
//
//         subscriptions = null;
//         return false;
//     }
//
//     public bool AddSite(SiteMonitor siteMonitor) => _sites.TryAdd(siteMonitor.Id, siteMonitor);
//     public bool RemoveSite(Guid siteId) => _sites.Remove(siteId);
//
//     public IEnumerable<(Guid siteId, SiteMonitor site)> GetSites()
//     {
//         foreach (var (siteId, site) in _sites)
//             yield return (siteId, site);
//     }
//
//     public bool TryGetSubscriptionsBySiteId(Guid siteId, out List<Subscription_WILL_BE_DELETED>? subscriptions)
//     {
//         if (_sites.TryGetValue(siteId, out var site))
//         {
//             subscriptions = site.Subscriptions_WILL_BE_DELETED;
//             return true;
//         }
//
//         subscriptions = null;
//         return false;
//     }
// }
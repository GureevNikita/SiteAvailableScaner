using SiteAvailableScanner.Application.Models;
using SiteAvailableScanner.Domain.Entities;
using SiteAvailableScanner.Domain.Enums;
using SiteAvailableScanner.Domain.ValueObjects;

namespace SiteAvailableScanner.Application.Tests;


// готовые тестовые данные
public static class TestData
{
    public static readonly DateTimeOffset Now = new(2026, 12, 12, 12, 0, 0, TimeSpan.Zero);
    
    public static HealthPolicy Policy() =>
        HealthPolicy.Create(TimeSpan.FromSeconds(1), [200]).Value;

    public static EmailAddress Email(string value = "owner@example.com") =>
        EmailAddress.Create(value).Value;

    public static User NewUser(string name = "Иван", string email = "owner@example.com")
    {
        var user = User.Create(name).Value;
        user.AddEmail(Email(email));
        return user;
    }

    public static MonitorSettings Settings(string name = "Мой сайт", string url = "https://example.com") =>
        new(name, new Uri(url), TimeSpan.FromMinutes(1), TimeSpan.FromSeconds(5), Policy(), AllTransitions());
    
    public static SiteMonitor NewMonitor(
        Guid userId,
        string url = "https://example.com",
        IEnumerable<StatusTransition>? notifyOn = null) =>
        SiteMonitor.Create("Мой сайт", new Uri(url), userId,
            TimeSpan.FromMinutes(1), TimeSpan.FromSeconds(5), Policy(), notifyOn).Value;

    public static StatusTransition Transition(CheckStatus from, CheckStatus to) =>
        StatusTransition.Create(from, to).Value;

    public static List<StatusTransition> AllTransitions() =>
    [
        Transition(CheckStatus.Available, CheckStatus.Unavailable),
        Transition(CheckStatus.Available, CheckStatus.Slowed),
        Transition(CheckStatus.Slowed, CheckStatus.Available),
        Transition(CheckStatus.Slowed, CheckStatus.Unavailable),
        Transition(CheckStatus.Unavailable, CheckStatus.Available),
        Transition(CheckStatus.Unavailable, CheckStatus.Slowed),
    ];

    // варианты ответа сайта
    public static ProbeOutcome Ok(int responseMs = 100) =>
        new(Now, TimeSpan.FromMilliseconds(responseMs), statusCode: 200);
    
    public static ProbeOutcome Slow() =>
        new(Now, TimeSpan.FromSeconds(3), statusCode: 200);
    
    public static ProbeOutcome ServerError() =>
        new(Now, TimeSpan.FromMilliseconds(100), statusCode: 500);
    
    public static ProbeOutcome NoResponse() =>
        new(Now, TimeSpan.FromSeconds(5), networkFailure: FailureReason.Timeout);
}

using Microsoft.Extensions.Logging.Abstractions;
using SiteAvailableScanner.Application.Errors;
using SiteAvailableScanner.Domain.Enums;
using SiteAvailableScanner.Domain.Rules;
using SiteAvailableScanner.Domain.Services;
using static SiteAvailableScanner.Application.Tests.TestData;

namespace SiteAvailableScanner.Application.Tests;


public class MonitorCheckServiceTests
{
    private readonly InMemoryUserRepository _users = new();
    private readonly InMemorySiteMonitorRepository _monitors = new();
    private readonly FakeSiteProbe _site = new();
    private readonly SpyMonitorCheckWriter _writer = new();
    private readonly SpyNotificationSender _notifications = new();
    private readonly MonitorCheckService _service;

    public MonitorCheckServiceTests()
    {
        var calculator = new AvailabilityCalculator(
        [
            new NetworkHealthRule(),
            new HttpStatusHealthRule(),
            new ResponseTimeHealthRule()
        ]);

        _service = new MonitorCheckService(
            _monitors, _users, _site, calculator, _writer, _notifications,
            new FixedTimeProvider(Now), NullLogger<MonitorCheckService>.Instance);
    }

    private Domain.Entities.SiteMonitor AddMonitorWithOwner(
        IEnumerable<Domain.ValueObjects.StatusTransition>? notifyOn = null)
    {
        var owner = NewUser();
        _users.Users[owner.Id] = owner;

        var monitor = NewMonitor(owner.Id, notifyOn: notifyOn);
        _monitors.Monitors.Add(monitor);
        return monitor;
    }

    [Fact(DisplayName = "Сайт ответил 200 быстро -> Available, результат сохранён")]
    public async Task CheckOne_SiteIsOk_ReturnsAvailableAndSavesResult()
    {
        var monitor = AddMonitorWithOwner();
        _site.Respond = _ => Ok();

        var result = await _service.CheckOneMonitorAsync(monitor.UserId, monitor.Id);

        Assert.True(result.IsSuccess);
        Assert.Equal(CheckStatus.Available, result.Value.Status);
        Assert.Single(_writer.Saved);
        Assert.Equal(CheckStatus.Available, monitor.LastCheckResult?.Status);
    }

    [Fact(DisplayName = "Сайт ответил дольше порога HealthPolicy -> Slowed")]
    public async Task CheckOne_SiteIsSlow_ReturnsSlowed()
    {
        var monitor = AddMonitorWithOwner();
        _site.Respond = _ => Slow();

        var result = await _service.CheckOneMonitorAsync(monitor.UserId, monitor.Id);

        Assert.Equal(CheckStatus.Slowed, result.Value.Status);
        Assert.Null(result.Value.FailureReason);
    }

    [Fact(DisplayName = "Сайт ответил неожиданным кодом (500) -> Unavailable с причиной UnexpectedStatusCode")]
    public async Task CheckOne_SiteReturns500_ReturnsUnavailable()
    {
        var monitor = AddMonitorWithOwner();
        _site.Respond = _ => ServerError();

        var result = await _service.CheckOneMonitorAsync(monitor.UserId, monitor.Id);

        Assert.Equal(CheckStatus.Unavailable, result.Value.Status);
        Assert.Equal(FailureReason.UnexpectedStatusCode, result.Value.FailureReason);
    }

    [Fact(DisplayName = "Сайт не ответил вовремя -> Unavailable с причиной Timeout")]
    public async Task CheckOne_SiteTimesOut_ReturnsUnavailable()
    {
        var monitor = AddMonitorWithOwner();
        _site.Respond = _ => NoResponse();

        var result = await _service.CheckOneMonitorAsync(monitor.UserId, monitor.Id);

        Assert.Equal(CheckStatus.Unavailable, result.Value.Status);
        Assert.Equal(FailureReason.Timeout, result.Value.FailureReason);
    }

    [Fact(DisplayName = "Проверка чужого или несуществующего монитора -> MonitorNotFound, сайт не дёргаем")]
    public async Task CheckOne_MonitorOfAnotherUser_ReturnsMonitorNotFound()
    {
        var monitor = AddMonitorWithOwner();
        var stranger = Guid.NewGuid();

        var result = await _service.CheckOneMonitorAsync(stranger, monitor.Id);

        Assert.True(result.IsFailure);
        Assert.Equal(ApplicationErrors.MonitorNotFound, result.Error);
        Assert.Empty(_site.ProbedUrls);
        Assert.Empty(_writer.Saved);
    }

    [Fact(DisplayName = "Первая проверка монитора уведомление не отправляет — не с чем сравнивать")]
    public async Task CheckOne_FirstCheck_DoesNotNotify()
    {
        var monitor = AddMonitorWithOwner();
        _site.Respond = _ => ServerError();

        await _service.CheckOneMonitorAsync(monitor.UserId, monitor.Id);

        Assert.Empty(_notifications.Sent);
    }

    [Fact(DisplayName = "Сайт был доступен и упал -> владелец получает уведомление Available -> Unavailable")]
    public async Task CheckOne_SiteWentDown_NotifiesOwner()
    {
        var monitor = AddMonitorWithOwner();

        _site.Respond = _ => Ok();
        await _service.CheckOneMonitorAsync(monitor.UserId, monitor.Id);

        _site.Respond = _ => ServerError();
        await _service.CheckOneMonitorAsync(monitor.UserId, monitor.Id);

        var sent = Assert.Single(_notifications.Sent);
        Assert.Equal(CheckStatus.Available, sent.From);
        Assert.Equal(CheckStatus.Unavailable, sent.To);
    }

    [Fact(DisplayName = "Статус не изменился -> повторное уведомление не отправляется")]
    public async Task CheckOne_SameStatusTwice_DoesNotNotify()
    {
        var monitor = AddMonitorWithOwner();
        _site.Respond = _ => Ok();

        await _service.CheckOneMonitorAsync(monitor.UserId, monitor.Id);
        await _service.CheckOneMonitorAsync(monitor.UserId, monitor.Id);

        Assert.Empty(_notifications.Sent);
        Assert.Equal(2, _writer.Saved.Count);
    }

    [Fact(DisplayName = "Уведомления приходят только о тех переходах, которые выбрал пользователь")]
    public async Task CheckOne_TransitionNotSelected_DoesNotNotify()
    {
        var monitor = AddMonitorWithOwner(notifyOn: [Transition(CheckStatus.Available, CheckStatus.Unavailable)]);

        _site.Respond = _ => Ok();
        await _service.CheckOneMonitorAsync(monitor.UserId, monitor.Id);

        _site.Respond = _ => Slow();
        await _service.CheckOneMonitorAsync(monitor.UserId, monitor.Id);

        Assert.Empty(_notifications.Sent);
    }

    [Fact(DisplayName = "Ошибка отправки письма не ломает проверку — результат всё равно сохранён")]
    public async Task CheckOne_NotificationFails_CheckStillSucceeds()
    {
        var monitor = AddMonitorWithOwner();
        _notifications.FailWith = new InvalidOperationException("SMTP is down");

        _site.Respond = _ => Ok();
        await _service.CheckOneMonitorAsync(monitor.UserId, monitor.Id);

        _site.Respond = _ => ServerError();
        var result = await _service.CheckOneMonitorAsync(monitor.UserId, monitor.Id);

        Assert.True(result.IsSuccess);
        Assert.Equal(2, _writer.Saved.Count);
    }

    [Fact(DisplayName = "Плановая проверка: проверяются только мониторы, у которых пришло время, пауза пропускается")]
    public async Task CheckDue_ChecksOnlyActiveMonitors()
    {
        var owner = NewUser();
        _users.Users[owner.Id] = owner;

        var active = NewMonitor(owner.Id, url: "https://active.example.com");
        var paused = NewMonitor(owner.Id, url: "https://paused.example.com");
        paused.Pause();
        _monitors.Monitors.AddRange([active, paused]);

        await _service.CheckDueMonitorsAsync();

        var probed = Assert.Single(_site.ProbedUrls);
        Assert.Equal(active.Url, probed);
    }

    [Fact(DisplayName = "Плановая проверка: сбой на одном мониторе не мешает проверить остальные")]
    public async Task CheckDue_OneMonitorThrows_OthersAreStillChecked()
    {
        var owner = NewUser();
        _users.Users[owner.Id] = owner;

        var broken = NewMonitor(owner.Id, url: "https://broken.example.com");
        var healthy = NewMonitor(owner.Id, url: "https://healthy.example.com");
        _monitors.Monitors.AddRange([broken, healthy]);

        _site.Respond = url => url == broken.Url
            ? throw new InvalidOperationException("unexpected bug")
            : Ok();

        await _service.CheckDueMonitorsAsync();

        var saved = Assert.Single(_writer.Saved);
        Assert.Equal(healthy.Id, saved.SiteMonitorId);
    }
}

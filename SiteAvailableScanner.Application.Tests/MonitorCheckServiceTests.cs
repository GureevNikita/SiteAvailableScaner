using FakeItEasy;
using FakeItEasy.Configuration;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Time.Testing;
using SiteAvailableScanner.Application.Errors;
using SiteAvailableScanner.Domain.Entities;
using SiteAvailableScanner.Domain.Enums;
using SiteAvailableScanner.Domain.Rules;
using SiteAvailableScanner.Domain.Services;
using SiteAvailableScanner.Domain.ValueObjects;
using static SiteAvailableScanner.Application.Tests.TestData;

namespace SiteAvailableScanner.Application.Tests;

public class MonitorCheckServiceTests
{
    private readonly IUserRepository _users = A.Fake<IUserRepository>();
    private readonly ISiteMonitorRepository _monitors = A.Fake<ISiteMonitorRepository>();
    private readonly ISiteProbe _site = A.Fake<ISiteProbe>();
    private readonly IMonitorCheckWriter _writer = A.Fake<IMonitorCheckWriter>();
    private readonly INotificationSender _notifications = A.Fake<INotificationSender>();

    private readonly List<SiteMonitor> _stored = [];
    private readonly User _owner = NewUser();
    private readonly MonitorCheckService _service;

    public MonitorCheckServiceTests()
    {
        A.CallTo(() => _users.GetUserByIdAsync(A<Guid>._, A<CancellationToken>._))
            .Returns((User?)null);
        A.CallTo(() => _users.GetUserByIdAsync(_owner.Id, A<CancellationToken>._))
            .Returns(_owner);
        
        A.CallTo(() => _monitors.GetByIdAsync(A<Guid>._, A<Guid>._, A<CancellationToken>._))
            .Returns((SiteMonitor?)null);
        
        A.CallTo(() => _monitors.GetDueForCheckAsync(A<DateTimeOffset>._, A<CancellationToken>._))
            .ReturnsLazily(call => Task.FromResult<IReadOnlyList<SiteMonitor>>(
                _stored
                    .Where(m => m.IsDueForCheck(call.GetArgument<DateTimeOffset>(0)))
                    .ToList()));
        
        SiteResponds(Ok());

        var calculator = new AvailabilityCalculator(
        [
            new NetworkHealthRule(),
            new HttpStatusHealthRule(),
            new ResponseTimeHealthRule()
        ]);

        _service = new MonitorCheckService(
            _monitors, _users, _site, calculator, _writer, _notifications,
            new FakeTimeProvider(Now), NullLogger<MonitorCheckService>.Instance);
    }

    private SiteMonitor Store(SiteMonitor monitor)
    {
        _stored.Add(monitor);
        A.CallTo(() => _monitors.GetByIdAsync(monitor.UserId, monitor.Id, A<CancellationToken>._))
            .Returns(monitor);
        return monitor;
    }

    private SiteMonitor AddMonitorWithOwner(IEnumerable<StatusTransition>? notifyOn = null) =>
        Store(NewMonitor(_owner.Id, notifyOn: notifyOn));
    
    private void SiteResponds(ProbeOutcome outcome) =>
        A.CallTo(() => _site.ProbeAsync(A<Uri>._, A<TimeSpan>._, A<CancellationToken>._))
            .Returns(outcome);

    private IReturnValueArgumentValidationConfiguration<Task<ProbeOutcome>> AnyProbe() =>
        A.CallTo(() => _site.ProbeAsync(A<Uri>._, A<TimeSpan>._, A<CancellationToken>._));

    private IReturnValueArgumentValidationConfiguration<Task> AnySave() =>
        A.CallTo(() => _writer.SaveAsync(A<SiteMonitor>._, A<CheckResult>._, A<CancellationToken>._));

    private IReturnValueArgumentValidationConfiguration<Task> AnyNotification() =>
        A.CallTo(() => _notifications.SendAsync(
            A<User>._, A<SiteMonitor>._, A<StatusTransition>._, A<CancellationToken>._));


    [Fact(DisplayName = "Сайт ответил 200 быстро -> Available, результат сохранён")]
    public async Task CheckOne_SiteIsOk_ReturnsAvailableAndSavesResult()
    {
        var monitor = AddMonitorWithOwner();
        SiteResponds(Ok());

        var result = await _service.CheckOneMonitorAsync(monitor.UserId, monitor.Id);

        Assert.True(result.IsSuccess);
        Assert.Equal(CheckStatus.Available, result.Value.Status);
        A.CallTo(() => _writer.SaveAsync(
                monitor,
                A<CheckResult>.That.Matches(r => r.Status == CheckStatus.Available),
                A<CancellationToken>._))
            .MustHaveHappenedOnceExactly();
        Assert.Equal(CheckStatus.Available, monitor.LastCheckResult?.Status);
    }

    [Fact(DisplayName = "Сайт ответил дольше порога HealthPolicy -> Slowed")]
    public async Task CheckOne_SiteIsSlow_ReturnsSlowed()
    {
        var monitor = AddMonitorWithOwner();
        SiteResponds(Slow());

        var result = await _service.CheckOneMonitorAsync(monitor.UserId, monitor.Id);

        Assert.Equal(CheckStatus.Slowed, result.Value.Status);
        Assert.Null(result.Value.FailureReason);
    }

    [Fact(DisplayName = "Сайт ответил неожиданным кодом (500) -> Unavailable с причиной UnexpectedStatusCode")]
    public async Task CheckOne_SiteReturns500_ReturnsUnavailable()
    {
        var monitor = AddMonitorWithOwner();
        SiteResponds(ServerError());

        var result = await _service.CheckOneMonitorAsync(monitor.UserId, monitor.Id);

        Assert.Equal(CheckStatus.Unavailable, result.Value.Status);
        Assert.Equal(FailureReason.UnexpectedStatusCode, result.Value.FailureReason);
    }

    [Fact(DisplayName = "Сайт не ответил вовремя -> Unavailable с причиной Timeout")]
    public async Task CheckOne_SiteTimesOut_ReturnsUnavailable()
    {
        var monitor = AddMonitorWithOwner();
        SiteResponds(NoResponse());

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
        AnyProbe().MustNotHaveHappened();
        AnySave().MustNotHaveHappened();
    }

    [Fact(DisplayName = "Первая проверка монитора уведомление не отправляет — не с чем сравнивать")]
    public async Task CheckOne_FirstCheck_DoesNotNotify()
    {
        var monitor = AddMonitorWithOwner();
        SiteResponds(ServerError());

        await _service.CheckOneMonitorAsync(monitor.UserId, monitor.Id);

        AnyNotification().MustNotHaveHappened();
    }

    [Fact(DisplayName = "Сайт был доступен и упал -> владелец получает уведомление Available -> Unavailable")]
    public async Task CheckOne_SiteWentDown_NotifiesOwner()
    {
        var monitor = AddMonitorWithOwner();

        SiteResponds(Ok());
        await _service.CheckOneMonitorAsync(monitor.UserId, monitor.Id);

        SiteResponds(ServerError());
        await _service.CheckOneMonitorAsync(monitor.UserId, monitor.Id);

        A.CallTo(() => _notifications.SendAsync(
                _owner,
                monitor,
                Transition(CheckStatus.Available, CheckStatus.Unavailable),
                A<CancellationToken>._))
            .MustHaveHappenedOnceExactly();
        AnyNotification().MustHaveHappenedOnceExactly();
    }

    [Fact(DisplayName = "Статус не изменился -> повторное уведомление не отправляется")]
    public async Task CheckOne_SameStatusTwice_DoesNotNotify()
    {
        var monitor = AddMonitorWithOwner();
        SiteResponds(Ok());

        await _service.CheckOneMonitorAsync(monitor.UserId, monitor.Id);
        await _service.CheckOneMonitorAsync(monitor.UserId, monitor.Id);

        AnyNotification().MustNotHaveHappened();
        AnySave().MustHaveHappenedTwiceExactly();
    }

    [Fact(DisplayName = "Уведомления приходят только о тех переходах, которые выбрал пользователь")]
    public async Task CheckOne_TransitionNotSelected_DoesNotNotify()
    {
        var monitor = AddMonitorWithOwner(notifyOn: [Transition(CheckStatus.Available, CheckStatus.Unavailable)]);

        SiteResponds(Ok());
        await _service.CheckOneMonitorAsync(monitor.UserId, monitor.Id);

        SiteResponds(Slow());
        await _service.CheckOneMonitorAsync(monitor.UserId, monitor.Id);

        AnyNotification().MustNotHaveHappened();
    }

    [Fact(DisplayName = "Ошибка отправки письма не ломает проверку — результат всё равно сохранён")]
    public async Task CheckOne_NotificationFails_CheckStillSucceeds()
    {
        var monitor = AddMonitorWithOwner();
        AnyNotification().Throws(new InvalidOperationException("SMTP is down"));

        SiteResponds(Ok());
        await _service.CheckOneMonitorAsync(monitor.UserId, monitor.Id);

        SiteResponds(ServerError());
        var result = await _service.CheckOneMonitorAsync(monitor.UserId, monitor.Id);

        Assert.True(result.IsSuccess);
        AnyNotification().MustHaveHappenedOnceExactly();
        AnySave().MustHaveHappenedTwiceExactly();
    }

    [Fact(DisplayName = "Плановая проверка: проверяются только мониторы, у которых пришло время, пауза пропускается")]
    public async Task CheckDue_ChecksOnlyActiveMonitors()
    {
        var active = Store(NewMonitor(_owner.Id, url: "https://active.example.com"));
        var paused = Store(NewMonitor(_owner.Id, url: "https://paused.example.com"));
        paused.Pause();

        await _service.CheckDueMonitorsAsync();

        A.CallTo(() => _site.ProbeAsync(active.Url, A<TimeSpan>._, A<CancellationToken>._))
            .MustHaveHappenedOnceExactly();
        AnyProbe().MustHaveHappenedOnceExactly();
    }

    [Fact(DisplayName = "Плановая проверка: сбой на одном мониторе не мешает проверить остальные")]
    public async Task CheckDue_OneMonitorThrows_OthersAreStillChecked()
    {
        var broken = Store(NewMonitor(_owner.Id, url: "https://broken.example.com"));
        var healthy = Store(NewMonitor(_owner.Id, url: "https://healthy.example.com"));

        A.CallTo(() => _site.ProbeAsync(broken.Url, A<TimeSpan>._, A<CancellationToken>._))
            .Throws(new InvalidOperationException("unexpected bug"));

        await _service.CheckDueMonitorsAsync();

        A.CallTo(() => _writer.SaveAsync(
                healthy, A<CheckResult>._, A<CancellationToken>._))
            .MustHaveHappenedOnceExactly();
        AnySave().MustHaveHappenedOnceExactly();
    }
}
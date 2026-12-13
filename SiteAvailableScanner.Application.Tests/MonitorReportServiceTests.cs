using SiteAvailableScanner.Application.Errors;
using SiteAvailableScanner.Domain.Entities;
using SiteAvailableScanner.Domain.Enums;
using SiteAvailableScanner.Domain.Services;
using static SiteAvailableScanner.Application.Tests.TestData;

namespace SiteAvailableScanner.Application.Tests;


public class MonitorReportServiceTests
{
    private readonly InMemorySiteMonitorRepository _monitors = new();
    private readonly InMemoryCheckResultRepository _checkResults = new();
    private readonly MonitorReportService _service;
    private readonly SiteMonitor _monitor;

    public MonitorReportServiceTests()
    {
        _service = new MonitorReportService(_monitors, _checkResults, new UptimeCalculator());

        _monitor = NewMonitor(Guid.NewGuid());
        _monitors.Monitors.Add(_monitor);
    }

    private void AddCheck(CheckStatus status, int responseMs, int minutesAgo) =>
        _checkResults.Results.Add(new CheckResult(
            _monitor.Id, status, Now.AddMinutes(-minutesAgo), TimeSpan.FromMilliseconds(responseMs)));

    [Fact(DisplayName = "Отчёт: считает проверки, падения, аптайм (Slowed тоже считается доступным) и последний статус")]
    public async Task Get_WithChecks_CalculatesReport()
    {
        AddCheck(CheckStatus.Available, responseMs: 100, minutesAgo: 30);
        AddCheck(CheckStatus.Slowed, responseMs: 300, minutesAgo: 20);
        AddCheck(CheckStatus.Unavailable, responseMs: 5000, minutesAgo: 10);
        AddCheck(CheckStatus.Available, responseMs: 200, minutesAgo: 1);

        var result = await _service.GetAsync(_monitor.UserId, _monitor.Id, Now.AddHours(-1), Now);

        Assert.True(result.IsSuccess);
        var report = result.Value;
        Assert.Equal(4, report.CheckCount);
        Assert.Equal(1, report.FailureCount);
        Assert.Equal(75, report.UptimePercent);
        Assert.Equal(200, report.AverageResponseTimeMs); // (100 + 300 + 200) / 3 — падения не учитываются
        Assert.Equal(CheckStatus.Available, report.LastStatus);
    }

    [Fact(DisplayName = "Отчёт без проверок за период — пустой, но не ошибка")]
    public async Task Get_NoChecks_ReturnsEmptyReport()
    {
        var result = await _service.GetAsync(_monitor.UserId, _monitor.Id, Now.AddHours(-1), Now);

        Assert.True(result.IsSuccess);
        Assert.Equal(0, result.Value.CheckCount);
        Assert.Null(result.Value.LastStatus);
        Assert.Null(result.Value.AverageResponseTimeMs);
    }

    [Fact(DisplayName = "Начало периода позже конца -> InvalidReportPeriod")]
    public async Task Get_FromAfterTo_ReturnsInvalidPeriod()
    {
        var result = await _service.GetAsync(_monitor.UserId, _monitor.Id, Now, Now.AddHours(-1));

        Assert.Equal(ApplicationErrors.InvalidReportPeriod, result.Error);
    }

    [Fact(DisplayName = "Отчёт по чужому монитору -> MonitorNotFound")]
    public async Task Get_MonitorOfAnotherUser_ReturnsMonitorNotFound()
    {
        var result = await _service.GetAsync(Guid.NewGuid(), _monitor.Id, Now.AddHours(-1), Now);

        Assert.Equal(ApplicationErrors.MonitorNotFound, result.Error);
    }
}

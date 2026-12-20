using SiteAvailableScanner.Application.Errors;
using SiteAvailableScanner.Domain.Errors;
using static SiteAvailableScanner.Application.Tests.TestData;

namespace SiteAvailableScanner.Application.Tests;


public class SiteMonitorServiceTests
{
    private readonly InMemoryUserRepository _users = new();
    private readonly InMemorySiteMonitorRepository _monitors = new();
    private readonly SiteMonitorService _service;
    private readonly Guid _ownerId;

    public SiteMonitorServiceTests()
    {
        _service = new SiteMonitorService(_users, _monitors);

        var owner = NewUser();
        _users.Users[owner.Id] = owner;
        _ownerId = owner.Id;
    }

    [Fact(DisplayName = "Создание монитора: монитор сохраняется и принадлежит владельцу")]
    public async Task Create_ValidSettings_SavesMonitor()
    {
        var result = await _service.CreateMonitorAsync(_ownerId, Settings("Блог", "https://blog.example.com"));

        Assert.True(result.IsSuccess);
        var saved = Assert.Single(_monitors.Monitors);
        Assert.Equal("Блог", saved.Name);
        Assert.Equal(_ownerId, saved.UserId);
        Assert.False(saved.IsPaused);
    }

    [Fact(DisplayName = "Создание монитора для несуществующего пользователя -> UserNotFound")]
    public async Task Create_UnknownUser_ReturnsUserNotFound()
    {
        var result = await _service.CreateMonitorAsync(Guid.NewGuid(), Settings());

        Assert.Equal(ApplicationErrors.UserNotFound, result.Error);
        Assert.Empty(_monitors.Monitors);
    }

    [Fact(DisplayName = "Создание монитора с пустым именем -> ошибка валидации из Domain, ничего не сохраняется")]
    public async Task Create_EmptyName_ReturnsValidationError()
    {
        var result = await _service.CreateMonitorAsync(_ownerId, Settings(name: "  "));

        Assert.Equal(SiteMonitorErrors.EmptyName, result.Error);
        Assert.Empty(_monitors.Monitors);
    }

    [Fact(DisplayName = "Список мониторов содержит только мониторы текущего пользователя")]
    public async Task GetList_ReturnsOnlyOwnMonitors()
    {
        _monitors.Monitors.Add(NewMonitor(_ownerId));
        _monitors.Monitors.Add(NewMonitor(Guid.NewGuid())); // чужой

        var list = await _service.GetMonitorListAsync(_ownerId);

        Assert.Single(list);
        Assert.All(list, m => Assert.Equal(_ownerId, m.UserId));
    }

    [Fact(DisplayName = "Изменение настроек монитора применяется и сохраняется")]
    public async Task Change_ValidSettings_UpdatesMonitor()
    {
        var monitor = NewMonitor(_ownerId);
        _monitors.Monitors.Add(monitor);

        var result = await _service.ChangeAsync(_ownerId, monitor.Id, Settings("Новое имя", "https://new.example.com"));

        Assert.True(result.IsSuccess);
        Assert.Equal("Новое имя", monitor.Name);
        Assert.Equal(new Uri("https://new.example.com"), monitor.Url);
        Assert.Equal(1, _monitors.UpdateCount);
    }

    [Fact(DisplayName = "Пауза и возобновление монитора")]
    public async Task PauseAndResume_ToggleIsPaused()
    {
        var monitor = NewMonitor(_ownerId);
        _monitors.Monitors.Add(monitor);

        await _service.PauseMonitorAsync(_ownerId, monitor.Id);
        Assert.True(monitor.IsPaused);

        await _service.ResumeMonitorAsync(_ownerId, monitor.Id);
        Assert.False(monitor.IsPaused);

        Assert.Equal(2, _monitors.UpdateCount);
    }

    [Fact(DisplayName = "Нельзя поставить на паузу чужой монитор -> MonitorNotFound")]
    public async Task Pause_MonitorOfAnotherUser_ReturnsMonitorNotFound()
    {
        var foreignMonitor = NewMonitor(Guid.NewGuid());
        _monitors.Monitors.Add(foreignMonitor);

        var result = await _service.PauseMonitorAsync(_ownerId, foreignMonitor.Id);

        Assert.Equal(ApplicationErrors.MonitorNotFound, result.Error);
        Assert.False(foreignMonitor.IsPaused);
    }

    [Fact(DisplayName = "Удаление монитора")]
    public async Task Delete_ExistingMonitor_RemovesIt()
    {
        var monitor = NewMonitor(_ownerId);
        _monitors.Monitors.Add(monitor);

        var result = await _service.DeleteAsync(_ownerId, monitor.Id);

        Assert.True(result.IsSuccess);
        Assert.Empty(_monitors.Monitors);
    }

    [Fact(DisplayName = "Удаление несуществующего монитора -> MonitorNotFound")]
    public async Task Delete_UnknownMonitor_ReturnsMonitorNotFound()
    {
        var result = await _service.DeleteAsync(_ownerId, Guid.NewGuid());

        Assert.Equal(ApplicationErrors.MonitorNotFound, result.Error);
    }
}

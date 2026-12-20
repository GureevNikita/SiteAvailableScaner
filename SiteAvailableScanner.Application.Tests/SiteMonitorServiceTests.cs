using FakeItEasy;
using SiteAvailableScanner.Application.Errors;
using SiteAvailableScanner.Domain.Entities;
using SiteAvailableScanner.Domain.Errors;
using static SiteAvailableScanner.Application.Tests.TestData;

namespace SiteAvailableScanner.Application.Tests;

public class SiteMonitorServiceTests
{
    private readonly IUserRepository _users = A.Fake<IUserRepository>();
    private readonly ISiteMonitorRepository _monitors = A.Fake<ISiteMonitorRepository>();
    private readonly SiteMonitorService _service;
    private readonly User _owner = NewUser();
    private readonly Guid _ownerId;

    public SiteMonitorServiceTests()
    {
        _ownerId = _owner.Id;
        
        A.CallTo(() => _users.GetUserByIdAsync(A<Guid>._, A<CancellationToken>._))
            .Returns((User?)null);
        A.CallTo(() => _users.GetUserByIdAsync(_ownerId, A<CancellationToken>._))
            .Returns(_owner);
        
        A.CallTo(() => _monitors.GetByIdAsync(A<Guid>._, A<Guid>._, A<CancellationToken>._))
            .Returns((SiteMonitor?)null);

        _service = new SiteMonitorService(_users, _monitors);
    }
    
    private SiteMonitor Store(SiteMonitor monitor)
    {
        A.CallTo(() => _monitors.GetByIdAsync(monitor.UserId, monitor.Id, A<CancellationToken>._))
            .Returns(monitor);
        return monitor;
    }

    [Fact(DisplayName = "Создание монитора: монитор сохраняется и принадлежит владельцу")]
    public async Task Create_ValidSettings_SavesMonitor()
    {
        var result = await _service.CreateMonitorAsync(_ownerId, Settings("Блог", "https://blog.example.com"));

        Assert.True(result.IsSuccess);
        A.CallTo(() => _monitors.AddAsync(
                A<SiteMonitor>.That.Matches(m => m.Name == "Блог"
                                                 && m.UserId == _ownerId
                                                 && !m.IsPaused),
                A<CancellationToken>._))
            .MustHaveHappenedOnceExactly();
    }

    [Fact(DisplayName = "Создание монитора для несуществующего пользователя -> UserNotFound")]
    public async Task Create_UnknownUser_ReturnsUserNotFound()
    {
        var result = await _service.CreateMonitorAsync(Guid.NewGuid(), Settings());

        Assert.Equal(ApplicationErrors.UserNotFound, result.Error);
        A.CallTo(() => _monitors.AddAsync(A<SiteMonitor>._, A<CancellationToken>._)).MustNotHaveHappened();
    }

    [Fact(DisplayName = "Создание монитора с пустым именем -> ошибка валидации из Domain, ничего не сохраняется")]
    public async Task Create_EmptyName_ReturnsValidationError()
    {
        var result = await _service.CreateMonitorAsync(_ownerId, Settings(name: "  "));

        Assert.Equal(SiteMonitorErrors.EmptyName, result.Error);
        A.CallTo(() => _monitors.AddAsync(A<SiteMonitor>._, A<CancellationToken>._)).MustNotHaveHappened();
    }

    [Fact(DisplayName = "Список мониторов запрашивается по текущему пользователю и возвращается как есть")]
    public async Task GetList_ReturnsMonitorsOfOwner()
    {
        IReadOnlyList<SiteMonitor> own = [NewMonitor(_ownerId), NewMonitor(_ownerId)];
        A.CallTo(() => _monitors.GetSiteMonitorsListByOwnerAsync(_ownerId, A<CancellationToken>._))
            .Returns(own);

        var list = await _service.GetMonitorListAsync(_ownerId);

        Assert.Equal(own, list);
        A.CallTo(() => _monitors.GetSiteMonitorsListByOwnerAsync(_ownerId, A<CancellationToken>._))
            .MustHaveHappenedOnceExactly();
    }

    [Fact(DisplayName = "Изменение настроек монитора применяется и сохраняется")]
    public async Task Change_ValidSettings_UpdatesMonitor()
    {
        var monitor = Store(NewMonitor(_ownerId));

        var result = await _service.ChangeAsync(_ownerId, monitor.Id, Settings("Новое имя", "https://new.example.com"));

        Assert.True(result.IsSuccess);
        Assert.Equal("Новое имя", monitor.Name);
        Assert.Equal(new Uri("https://new.example.com"), monitor.Url);
        A.CallTo(() => _monitors.UpdateAsync(monitor, A<CancellationToken>._)).MustHaveHappenedOnceExactly();
    }

    [Fact(DisplayName = "Пауза и возобновление монитора")]
    public async Task PauseAndResume_ToggleIsPaused()
    {
        var monitor = Store(NewMonitor(_ownerId));

        await _service.PauseMonitorAsync(_ownerId, monitor.Id);
        Assert.True(monitor.IsPaused);

        await _service.ResumeMonitorAsync(_ownerId, monitor.Id);
        Assert.False(monitor.IsPaused);

        A.CallTo(() => _monitors.UpdateAsync(monitor, A<CancellationToken>._)).MustHaveHappenedTwiceExactly();
    }

    [Fact(DisplayName = "Нельзя поставить на паузу чужой монитор -> MonitorNotFound")]
    public async Task Pause_MonitorOfAnotherUser_ReturnsMonitorNotFound()
    {
        var foreignMonitor = Store(NewMonitor(Guid.NewGuid()));

        var result = await _service.PauseMonitorAsync(_ownerId, foreignMonitor.Id);

        Assert.Equal(ApplicationErrors.MonitorNotFound, result.Error);
        Assert.False(foreignMonitor.IsPaused);
        A.CallTo(() => _monitors.UpdateAsync(A<SiteMonitor>._, A<CancellationToken>._)).MustNotHaveHappened();
    }


    [Fact(DisplayName = "Удаление монитора")]
    public async Task Delete_ExistingMonitor_RemovesIt()
    {
        var monitor = Store(NewMonitor(_ownerId));

        var result = await _service.DeleteAsync(_ownerId, monitor.Id);

        Assert.True(result.IsSuccess);
        A.CallTo(() => _monitors.DeleteAsync(monitor, A<CancellationToken>._)).MustHaveHappenedOnceExactly();
    }

    [Fact(DisplayName = "Удаление несуществующего монитора -> MonitorNotFound")]
    public async Task Delete_UnknownMonitor_ReturnsMonitorNotFound()
    {
        var result = await _service.DeleteAsync(_ownerId, Guid.NewGuid());

        Assert.Equal(ApplicationErrors.MonitorNotFound, result.Error);
        A.CallTo(() => _monitors.DeleteAsync(A<SiteMonitor>._, A<CancellationToken>._)).MustNotHaveHappened();
    }
}
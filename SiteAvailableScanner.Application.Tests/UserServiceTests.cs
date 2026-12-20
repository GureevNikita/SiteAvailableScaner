using FakeItEasy;
using SiteAvailableScanner.Application.Errors;
using SiteAvailableScanner.Domain.Entities;
using SiteAvailableScanner.Domain.Errors;
using static SiteAvailableScanner.Application.Tests.TestData;

namespace SiteAvailableScanner.Application.Tests;

public class UserServiceTests
{
    private readonly IUserRepository _users = A.Fake<IUserRepository>();
    private readonly UserService _service;

    public UserServiceTests()
    {
        A.CallTo(() => _users.GetUserByIdAsync(A<Guid>._, A<CancellationToken>._))
            .Returns((User?)null);

        _service = new UserService(_users);
    }
    
    private User GivenUser(User user)
    {
        A.CallTo(() => _users.GetUserByIdAsync(user.Id, A<CancellationToken>._)).Returns(user);
        return user;
    }

    [Fact(DisplayName = "Создание пользователя с email-ами: пользователь сохраняется")]
    public async Task Create_ValidData_SavesUser()
    {
        var result = await _service.CreateUserAsync("Иван", [Email("a@example.com"), Email("b@example.com")]);

        Assert.True(result.IsSuccess);
        A.CallTo(() => _users.AddAsync(
                A<User>.That.Matches(u => u.Id == result.Value.Id
                                          && u.Username == "Иван"
                                          && u.Emails.Count == 2),
                A<CancellationToken>._))
            .MustHaveHappenedOnceExactly();
    }

    [Fact(DisplayName = "Создание пользователя с пустым именем -> ошибка, ничего не сохраняется")]
    public async Task Create_EmptyName_ReturnsError()
    {
        var result = await _service.CreateUserAsync("", []);

        Assert.Equal(UserErrors.EmptyUsername, result.Error);
        A.CallTo(() => _users.AddAsync(A<User>._, A<CancellationToken>._)).MustNotHaveHappened();
    }

    [Fact(DisplayName = "Одинаковые email-ы при создании -> DuplicateEmail, ничего не сохраняется")]
    public async Task Create_DuplicateEmails_ReturnsError()
    {
        var result = await _service.CreateUserAsync("Иван", [Email("a@example.com"), Email("A@Example.com")]);

        Assert.Equal(UserErrors.DuplicateEmail, result.Error);
        A.CallTo(() => _users.AddAsync(A<User>._, A<CancellationToken>._)).MustNotHaveHappened();
    }

    [Fact(DisplayName = "Смена имени пользователя")]
    public async Task ChangeName_ExistingUser_UpdatesName()
    {
        var user = GivenUser(NewUser("Иван"));

        var result = await _service.ChangeNameAsync(user.Id, "Пётр");

        Assert.True(result.IsSuccess);
        Assert.Equal("Пётр", user.Username);
        A.CallTo(() => _users.UpdateAsync(user, A<CancellationToken>._)).MustHaveHappenedOnceExactly();
    }

    [Fact(DisplayName = "Смена имени несуществующего пользователя -> UserNotFound")]
    public async Task ChangeName_UnknownUser_ReturnsUserNotFound()
    {
        var result = await _service.ChangeNameAsync(Guid.NewGuid(), "Пётр");

        Assert.Equal(ApplicationErrors.UserNotFound, result.Error);
        A.CallTo(() => _users.UpdateAsync(A<User>._, A<CancellationToken>._)).MustNotHaveHappened();
    }

    [Fact(DisplayName = "Добавление и удаление email-а")]
    public async Task AddAndRemoveEmail_ChangesUserEmails()
    {
        var user = GivenUser(NewUser(email: "first@example.com"));

        await _service.AddEmailAsync(user.Id, Email("second@example.com"));
        Assert.Equal(2, user.Emails.Count);

        await _service.RemoveEmailAsync(user.Id, Email("first@example.com"));
        Assert.Equal("second@example.com", Assert.Single(user.Emails).Value);

        A.CallTo(() => _users.UpdateAsync(user, A<CancellationToken>._)).MustHaveHappenedTwiceExactly();
    }

    [Fact(DisplayName = "Удаление email-а, которого нет у пользователя -> EmailNotFound, в БД ничего не пишется")]
    public async Task RemoveEmail_NotExisting_ReturnsError()
    {
        var user = GivenUser(NewUser());

        var result = await _service.RemoveEmailAsync(user.Id, Email("other@example.com"));

        Assert.Equal(UserErrors.EmailNotFound, result.Error);
        A.CallTo(() => _users.UpdateAsync(A<User>._, A<CancellationToken>._)).MustNotHaveHappened();
    }

    [Fact(DisplayName = "Получение всех пользователей, когда их нет -> пустой список")]
    public async Task GetAll_NoUsers_ReturnsEmptyList()
    {
        IReadOnlyList<User> empty = [];
        A.CallTo(() => _users.GetAllAsync(A<CancellationToken>._)).Returns(empty);

        var result = await _service.GetAllAsync();

        Assert.Empty(result);
    }

    [Fact(DisplayName = "Получение всех пользователей: возвращается то, что отдал репозиторий")]
    public async Task GetAll_ReturnsUsersFromRepository()
    {
        IReadOnlyList<User> stored = [NewUser("Алиса"), NewUser("Борис"), NewUser("Виктор")];
        A.CallTo(() => _users.GetAllAsync(A<CancellationToken>._)).Returns(stored);

        var result = await _service.GetAllAsync();

        Assert.Equal(stored, result);
    }

    [Fact(DisplayName = "Получение всех пользователей: токен отмены передаётся в репозиторий")]
    public async Task GetAll_PassesCancellationToken()
    {
        using var cts = new CancellationTokenSource();
        IReadOnlyList<User> empty = [];
        A.CallTo(() => _users.GetAllAsync(cts.Token)).Returns(empty);

        await _service.GetAllAsync(cts.Token);

        A.CallTo(() => _users.GetAllAsync(cts.Token)).MustHaveHappenedOnceExactly();
    }

    [Fact(DisplayName = "Удаление существующего пользователя: репозиторий вызывается с его Id")]
    public async Task Delete_ExistingUser_RemovesUser()
    {
        var user = GivenUser(NewUser("Иван"));

        var result = await _service.DeleteAsync(user.Id);

        Assert.True(result.IsSuccess);
        A.CallTo(() => _users.DeleteAsync(user.Id, A<CancellationToken>._)).MustHaveHappenedOnceExactly();
    }

    [Fact(DisplayName = "Удаление пользователя не затрагивает остальных")]
    public async Task Delete_ExistingUser_DoesNotDeleteOthers()
    {
        var toDelete = GivenUser(NewUser("Иван"));
        GivenUser(NewUser("Пётр"));

        await _service.DeleteAsync(toDelete.Id);
        
        A.CallTo(() => _users.DeleteAsync(A<Guid>._, A<CancellationToken>._)).MustHaveHappenedOnceExactly();
        A.CallTo(() => _users.DeleteAsync(toDelete.Id, A<CancellationToken>._)).MustHaveHappenedOnceExactly();
    }

    [Fact(DisplayName = "Удаление несуществующего пользователя -> UserNotFound, удаление в БД не вызывается")]
    public async Task Delete_UnknownUser_ReturnsUserNotFound()
    {
        GivenUser(NewUser("Иван"));

        var result = await _service.DeleteAsync(Guid.NewGuid());

        Assert.Equal(ApplicationErrors.UserNotFound, result.Error);
        A.CallTo(() => _users.DeleteAsync(A<Guid>._, A<CancellationToken>._)).MustNotHaveHappened();
    }

    [Fact(DisplayName = "Повторное удаление того же пользователя -> UserNotFound")]
    public async Task Delete_SameUserTwice_SecondCallReturnsUserNotFound()
    {
        var user = NewUser("Иван");
        A.CallTo(() => _users.GetUserByIdAsync(user.Id, A<CancellationToken>._))
            .Returns(user).Once()
            .Then.Returns((User?)null);

        var first = await _service.DeleteAsync(user.Id);
        var second = await _service.DeleteAsync(user.Id);

        Assert.True(first.IsSuccess);
        Assert.Equal(ApplicationErrors.UserNotFound, second.Error);
        A.CallTo(() => _users.DeleteAsync(user.Id, A<CancellationToken>._)).MustHaveHappenedOnceExactly();
    }
}
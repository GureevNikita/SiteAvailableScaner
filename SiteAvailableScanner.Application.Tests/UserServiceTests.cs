using SiteAvailableScanner.Application.Errors;
using SiteAvailableScanner.Domain.Errors;
using static SiteAvailableScanner.Application.Tests.TestData;

namespace SiteAvailableScanner.Application.Tests;

public class UserServiceTests
{
    private readonly InMemoryUserRepository _users = new();
    private readonly UserService _service;

    public UserServiceTests()
    {
        _service = new UserService(_users);
    }

    [Fact(DisplayName = "Создание пользователя с email-ами: пользователь сохраняется")]
    public async Task Create_ValidData_SavesUser()
    {
        var result = await _service.CreateUserAsync("Иван", [Email("a@example.com"), Email("b@example.com")]);

        Assert.True(result.IsSuccess);
        var saved = _users.Users[result.Value.Id];
        Assert.Equal("Иван", saved.Username);
        Assert.Equal(2, saved.Emails.Count);
    }

    [Fact(DisplayName = "Создание пользователя с пустым именем -> ошибка, ничего не сохраняется")]
    public async Task Create_EmptyName_ReturnsError()
    {
        var result = await _service.CreateUserAsync("", []);

        Assert.Equal(UserErrors.EmptyUsername, result.Error);
        Assert.Empty(_users.Users);
    }

    [Fact(DisplayName = "Одинаковые email-ы при создании -> DuplicateEmail, ничего не сохраняется")]
    public async Task Create_DuplicateEmails_ReturnsError()
    {
        var result = await _service.CreateUserAsync("Иван", [Email("a@example.com"), Email("A@Example.com")]);

        Assert.Equal(UserErrors.DuplicateEmail, result.Error);
        Assert.Empty(_users.Users);
    }

    [Fact(DisplayName = "Смена имени пользователя")]
    public async Task ChangeName_ExistingUser_UpdatesName()
    {
        var user = NewUser("Иван");
        _users.Users[user.Id] = user;

        var result = await _service.ChangeNameAsync(user.Id, "Пётр");

        Assert.True(result.IsSuccess);
        Assert.Equal("Пётр", user.Username);
        Assert.Equal(1, _users.UpdateCount);
    }

    [Fact(DisplayName = "Смена имени несуществующего пользователя -> UserNotFound")]
    public async Task ChangeName_UnknownUser_ReturnsUserNotFound()
    {
        var result = await _service.ChangeNameAsync(Guid.NewGuid(), "Пётр");

        Assert.Equal(ApplicationErrors.UserNotFound, result.Error);
    }

    [Fact(DisplayName = "Добавление и удаление email-а")]
    public async Task AddAndRemoveEmail_ChangesUserEmails()
    {
        var user = NewUser(email: "first@example.com");
        _users.Users[user.Id] = user;

        await _service.AddEmailAsync(user.Id, Email("second@example.com"));
        Assert.Equal(2, user.Emails.Count);

        await _service.RemoveEmailAsync(user.Id, Email("first@example.com"));
        Assert.Equal("second@example.com", Assert.Single(user.Emails).Value);
    }

    [Fact(DisplayName = "Удаление email-а, которого нет у пользователя -> EmailNotFound, в БД ничего не пишется")]
    public async Task RemoveEmail_NotExisting_ReturnsError()
    {
        var user = NewUser();
        _users.Users[user.Id] = user;

        var result = await _service.RemoveEmailAsync(user.Id, Email("other@example.com"));

        Assert.Equal(UserErrors.EmailNotFound, result.Error);
        Assert.Equal(0, _users.UpdateCount);
    }

    [Fact(DisplayName = "Получение всех пользователей, когда их нет -> пустой список")]
    public async Task GetAll_NoUsers_ReturnsEmptyList()
    {
        var result = await _service.GetAllAsync();

        Assert.Empty(result);
    }

    [Fact(DisplayName = "Получение всех пользователей: возвращаются все сохранённые")]
    public async Task GetAll_ReturnsAllUsers()
    {
        var first = NewUser("Алиса");
        var second = NewUser("Борис");
        var third = NewUser("Виктор");
        _users.Users[first.Id] = first;
        _users.Users[second.Id] = second;
        _users.Users[third.Id] = third;

        var result = await _service.GetAllAsync();

        Assert.Equal(3, result.Count);
        Assert.Equivalent(
            new[] { first.Id, second.Id, third.Id },
            result.Select(u => u.Id));
    }

    [Fact(DisplayName = "Удаление существующего пользователя: он пропадает из хранилища")]
    public async Task Delete_ExistingUser_RemovesUser()
    {
        var user = NewUser("Иван");
        _users.Users[user.Id] = user;

        var result = await _service.DeleteAsync(user.Id);

        Assert.True(result.IsSuccess);
        Assert.DoesNotContain(user.Id, _users.Users.Keys);
        Assert.Equal(1, _users.DeleteCount);
    }

    [Fact(DisplayName = "Удаление пользователя не затрагивает остальных")]
    public async Task Delete_ExistingUser_KeepsOtherUsers()
    {
        var toDelete = NewUser("Иван");
        var other = NewUser("Пётр");
        _users.Users[toDelete.Id] = toDelete;
        _users.Users[other.Id] = other;

        await _service.DeleteAsync(toDelete.Id);

        Assert.Equal(other.Id, Assert.Single(_users.Users).Key);
    }

    [Fact(DisplayName = "Удаление несуществующего пользователя -> UserNotFound, удаление в БД не вызывается")]
    public async Task Delete_UnknownUser_ReturnsUserNotFound()
    {
        var existing = NewUser("Иван");
        _users.Users[existing.Id] = existing;

        var result = await _service.DeleteAsync(Guid.NewGuid());

        Assert.Equal(ApplicationErrors.UserNotFound, result.Error);
        Assert.Equal(0, _users.DeleteCount);
        Assert.Single(_users.Users);
    }

    [Fact(DisplayName = "Повторное удаление того же пользователя -> UserNotFound")]
    public async Task Delete_SameUserTwice_SecondCallReturnsUserNotFound()
    {
        var user = NewUser("Иван");
        _users.Users[user.Id] = user;

        var first = await _service.DeleteAsync(user.Id);
        var second = await _service.DeleteAsync(user.Id);

        Assert.True(first.IsSuccess);
        Assert.Equal(ApplicationErrors.UserNotFound, second.Error);
        Assert.Equal(1, _users.DeleteCount);
    }
}
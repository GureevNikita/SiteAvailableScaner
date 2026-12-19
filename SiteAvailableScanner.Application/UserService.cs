using SiteAvailableScanner.Application.Errors;
using SiteAvailableScanner.Domain.Entities;
using SiteAvailableScanner.Domain.Results;
using SiteAvailableScanner.Domain.ValueObjects;

namespace SiteAvailableScanner.Application;

public class UserService(IUserRepository usersDb)
{
    public async Task<Result<User>> CreateUserAsync(
        string name,
        IEnumerable<EmailAddress> emails,
        CancellationToken ct = default)
    {
        var userResult = User.Create(name);
        
        if (userResult.IsFailure)
            return userResult;

        var user = userResult.Value;

        foreach (var email in emails)
        {
            var addEmailResult = user.AddEmail(email);
            if (addEmailResult.IsFailure)
                return Result<User>.Failure(addEmailResult.Error);
        }

        await usersDb.AddAsync(user, ct);

        return Result<User>.Success(user);
    }
    
    public async Task<IReadOnlyList<User>> GetAllAsync(CancellationToken ct = default)
        => await usersDb.GetAllAsync(ct);

    public async Task<Result<User>> GetUserAsync(Guid userId, CancellationToken ct = default)
    {
        var user = await usersDb.GetUserByIdAsync(userId, ct);
        return user is null
            ? Result<User>.Failure(ApplicationErrors.UserNotFound)
            : Result<User>.Success(user);
    }
    
    public async Task<Result> DeleteAsync(Guid userId, CancellationToken ct = default)
    {
        var user = await usersDb.GetUserByIdAsync(userId, ct);
        if (user is null)
            return Result.Failure(ApplicationErrors.UserNotFound);

        await usersDb.DeleteAsync(userId, ct);
        return Result.Success();
    }

    public async Task<Result> ChangeNameAsync(Guid userId, string newName, CancellationToken ct = default)
    {
        var user = await usersDb.GetUserByIdAsync(userId, ct);
        if (user is null)
            return Result.Failure(ApplicationErrors.UserNotFound);

        var result = user.ChangeUsername(newName);
        if (result.IsFailure)
            return result;

        await usersDb.UpdateAsync(user, ct);
        return Result.Success();
    }
    
    public async Task<Result> AddEmailAsync(Guid userId, EmailAddress email, CancellationToken ct = default)
    {
        var user = await usersDb.GetUserByIdAsync(userId, ct);
        if (user is null)
            return Result.Failure(ApplicationErrors.UserNotFound);

        var result = user.AddEmail(email);
        if (result.IsFailure)
            return result;

        await usersDb.UpdateAsync(user, ct);
        return Result.Success();
    }
    
    public async Task<Result> RemoveEmailAsync(Guid userId, EmailAddress email, CancellationToken ct = default)
    {
        var user = await usersDb.GetUserByIdAsync(userId, ct);
        if (user is null)
            return Result.Failure(ApplicationErrors.UserNotFound);

        var result = user.RemoveEmail(email);
        if (result.IsFailure)
            return result;

        await usersDb.UpdateAsync(user, ct);
        return Result.Success();
    }
}
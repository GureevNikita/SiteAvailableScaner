using SiteAvailableScaner.Contracts;
using SiteAvailableScanner.Application;
using SiteAvailableScanner.Domain.ValueObjects;

namespace SiteAvailableScaner.Endpoints;

public static class UserEndpoints
{
    public static void MapUserEndpoints(this IEndpointRouteBuilder app)
    {
        var users = app.MapGroup("/api/users");

        users.MapGet("/", async (UserService service, CancellationToken ct) =>
            Results.Ok((await service.GetAllAsync(ct)).Select(UserSummary.From)));

        users.MapPost("/", async (CreateUserRequest request, UserService service, CancellationToken ct) =>
        {
            var emails = new List<EmailAddress>();
            foreach (var raw in request.Emails ?? [])
            {
                var email = EmailAddress.Create(raw);
                if (email.IsFailure)
                    return email.Error.ToHttpError();

                emails.Add(email.Value);
            }

            var result = await service.CreateUserAsync(request.Name, emails, ct);
            return result.IsSuccess
                ? Results.Created($"/api/users/{result.Value.Id}", UserResponse.From(result.Value))
                : result.Error.ToHttpError();
        });

        users.MapGet("/{userId:guid}", async (Guid userId, UserService service, CancellationToken ct) =>
            (await service.GetUserAsync(userId, ct)).ToHttp(UserResponse.From));

        users.MapDelete("/{userId:guid}", async (Guid userId, UserService service, CancellationToken ct) =>
            (await service.DeleteAsync(userId, ct)).ToHttp());

        users.MapPut("/{userId:guid}/name",
            async (Guid userId, ChangeUserNameRequest request, UserService service, CancellationToken ct) =>
                (await service.ChangeNameAsync(userId, request.Name, ct)).ToHttp());

        users.MapPost("/{userId:guid}/emails",
            async (Guid userId, EmailRequest request, UserService service, CancellationToken ct) =>
            {
                var email = EmailAddress.Create(request.Email);
                if (email.IsFailure)
                    return email.Error.ToHttpError();

                return (await service.AddEmailAsync(userId, email.Value, ct)).ToHttp();
            });

        users.MapDelete("/{userId:guid}/emails/{email}",
            async (Guid userId, string email, UserService service, CancellationToken ct) =>
            {
                var address = EmailAddress.Create(email);
                if (address.IsFailure)
                    return address.Error.ToHttpError();

                return (await service.RemoveEmailAsync(userId, address.Value, ct)).ToHttp();
            });
    }
}

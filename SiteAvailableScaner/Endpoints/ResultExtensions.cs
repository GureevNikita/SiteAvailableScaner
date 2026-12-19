using SiteAvailableScanner.Domain.Results;

namespace SiteAvailableScaner.Endpoints;

public static class ResultExtensions
{
    public static IResult ToHttpError(this Error error) =>
        error.Code.EndsWith(".NotFound")
            ? Results.NotFound(error)
            : Results.BadRequest(error);

    public static IResult ToHttp(this Result result) =>
        result.IsSuccess ? Results.NoContent() : result.Error.ToHttpError();

    public static IResult ToHttp<T>(this Result<T> result, Func<T, object> map) =>
        result.IsSuccess ? Results.Ok(map(result.Value)) : result.Error.ToHttpError();
}

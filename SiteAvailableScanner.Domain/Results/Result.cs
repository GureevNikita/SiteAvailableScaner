namespace SiteAvailableScanner.Domain.Results;

public class Result
{
    public bool IsSuccess { get; }
    public bool IsFailure => !IsSuccess;
    public DomainError Error { get; }

    protected Result(bool isSuccess, DomainError error)
    {
        if (isSuccess && error != DomainError.None)
            throw new InvalidOperationException("Success result can't have error");

        if (!isSuccess && error == DomainError.None)
            throw new InvalidOperationException("Failure result must have error");

        IsSuccess = isSuccess;
        Error = error;
    }

    public static Result Success() => new(true, DomainError.None);
    public static Result Failure(DomainError error) => new(false, error);

    public TOut Match<TOut>(Func<TOut> onSuccess, Func<DomainError, TOut> onFailure) =>
        IsSuccess ? onSuccess() : onFailure(Error);
}
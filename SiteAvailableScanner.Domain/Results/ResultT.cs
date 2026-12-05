namespace SiteAvailableScanner.Domain.Results;

public class Result<T> : Results.Result
{
    private readonly T? _value;

    private Result(T value) : base(true, DomainError.None)
    {
        _value = value;
    }

    private Result(DomainError error) : base(false, error)
    {
        _value = default;
    }

    public T Value => IsSuccess
        // ReSharper disable once NullableWarningSuppressionIsUsed
        ? _value!
        : throw new InvalidOperationException("Cannot access the value of a non-success result.");

    public static Result<T> Success(T value) => new(value);
    public new static Result<T> Failure(DomainError error) => new(error);

    public TOut Match<TOut>(Func<T, TOut> onSuccess, Func<DomainError, TOut> onFailure) =>
        IsSuccess ? onSuccess(Value) : onFailure(Error);
}
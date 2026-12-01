using System.Diagnostics.CodeAnalysis;

namespace MonzoWebCrawler.Contracts
{
    public sealed record Result<TValue> where TValue : notnull
    {
        public TValue? Value { get; }

        public Error? Error { get; }

        [MemberNotNullWhen(true, nameof(Value))]
        [MemberNotNullWhen(false, nameof(Error))]
        public bool IsSuccess { get; }

        private Result(TValue value)
        {
            ArgumentNullException.ThrowIfNull(value);

            Value = value;
            IsSuccess = true;
            Error = null;
        }

        private Result(Error error)
        {
            ArgumentNullException.ThrowIfNull(error);

            Value = default;
            IsSuccess = false;
            Error = error;
        }

        public static implicit operator Result<TValue>(TValue value) => new(value);
        public static implicit operator Result<TValue>(Error error) => new(error);
    }

    public sealed record Error
    {
        public required string Code { get; init; }
        public required string Detail { get; init; }
    }
}

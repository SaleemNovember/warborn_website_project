namespace WarbornWebAPI.Common
{
    public enum ServiceErrorKind
    {
        BadRequest,
        Unauthorized,
        Forbidden,
        NotFound
    }

    public sealed class ServiceError
    {
        public ServiceErrorKind Kind { get; }
        public object? Body { get; }

        private ServiceError(ServiceErrorKind kind, object? body)
        {
            Kind = kind;
            Body = body;
        }

        public static ServiceError BadRequest(object? body = null) => new(ServiceErrorKind.BadRequest, body);
        public static ServiceError Unauthorized(object? body = null) => new(ServiceErrorKind.Unauthorized, body);
        public static ServiceError Forbidden() => new(ServiceErrorKind.Forbidden, null);
        public static ServiceError NotFound(object? body = null) => new(ServiceErrorKind.NotFound, body);
    }

    public class ServiceResult
    {
        public ServiceError? Error { get; }
        public bool IsSuccess => Error is null;

        protected ServiceResult(ServiceError? error)
        {
            Error = error;
        }

        public static ServiceResult Success() => new(null);
        public static ServiceResult Failure(ServiceError error) => new(error);
    }

    public sealed class ServiceResult<T> : ServiceResult
    {
        public T? Value { get; }

        private ServiceResult(T value) : base(null)
        {
            Value = value;
        }

        private ServiceResult(ServiceError error) : base(error)
        {
        }

        public static ServiceResult<T> Success(T value) => new(value);
        public static new ServiceResult<T> Failure(ServiceError error) => new(error);
    }
}

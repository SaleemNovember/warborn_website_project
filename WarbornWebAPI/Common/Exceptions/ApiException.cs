using Microsoft.AspNetCore.Http;

namespace WarbornWebAPI.Common.Exceptions
{
    public abstract class ApiException : Exception
    {
        protected ApiException(int statusCode, string title, string? detail = null, Exception? innerException = null)
            : base(detail ?? title, innerException)
        {
            StatusCode = statusCode;
            Title = title;
            Detail = detail;
        }

        public int StatusCode { get; }
        public string Title { get; }
        public string? Detail { get; }
        public string Type => StatusCode switch
        {
            StatusCodes.Status400BadRequest => "https://tools.ietf.org/html/rfc9110#section-15.5.1",
            StatusCodes.Status401Unauthorized => "https://tools.ietf.org/html/rfc9110#section-15.5.2",
            StatusCodes.Status403Forbidden => "https://tools.ietf.org/html/rfc9110#section-15.5.4",
            StatusCodes.Status404NotFound => "https://tools.ietf.org/html/rfc9110#section-15.5.5",
            StatusCodes.Status409Conflict => "https://tools.ietf.org/html/rfc9110#section-15.5.10",
            _ => "https://tools.ietf.org/html/rfc9110#section-15.6.1"
        };
    }

    public sealed class BadRequestException : ApiException
    {
        public BadRequestException(string? detail = null, Exception? innerException = null)
            : base(StatusCodes.Status400BadRequest, "Bad Request", detail, innerException)
        {
        }
    }

    public sealed class UnauthorizedException : ApiException
    {
        public UnauthorizedException(string? detail = null, Exception? innerException = null)
            : base(StatusCodes.Status401Unauthorized, "Unauthorized", detail, innerException)
        {
        }
    }

    public sealed class ForbiddenException : ApiException
    {
        public ForbiddenException(string? detail = null, Exception? innerException = null)
            : base(StatusCodes.Status403Forbidden, "Forbidden", detail, innerException)
        {
        }
    }

    public sealed class NotFoundException : ApiException
    {
        public NotFoundException(string? detail = null, Exception? innerException = null)
            : base(StatusCodes.Status404NotFound, "Not Found", detail, innerException)
        {
        }
    }

    public sealed class ConflictException : ApiException
    {
        public ConflictException(string? detail = null, Exception? innerException = null)
            : base(StatusCodes.Status409Conflict, "Conflict", detail, innerException)
        {
        }
    }
}

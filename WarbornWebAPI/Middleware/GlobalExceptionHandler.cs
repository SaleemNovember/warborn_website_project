using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using WarbornWebAPI.Common.Exceptions;

namespace WarbornWebAPI.Middleware
{
    public sealed class GlobalExceptionHandler : IExceptionHandler
    {
        private readonly ILogger<GlobalExceptionHandler> _logger;
        private readonly IProblemDetailsService _problemDetailsService;

        public GlobalExceptionHandler(
            ILogger<GlobalExceptionHandler> logger,
            IProblemDetailsService problemDetailsService)
        {
            _logger = logger;
            _problemDetailsService = problemDetailsService;
        }

        public async ValueTask<bool> TryHandleAsync(
            HttpContext httpContext,
            Exception exception,
            CancellationToken cancellationToken)
        {
            if (exception is ApiException apiException)
            {
                _logger.LogWarning(
                    "Handled API exception {ExceptionType} ({StatusCode}) for {Method} {Path}",
                    exception.GetType().Name,
                    apiException.StatusCode,
                    httpContext.Request.Method,
                    httpContext.Request.Path);

                return await WriteProblemDetailsAsync(
                    httpContext,
                    apiException.StatusCode,
                    apiException.Title,
                    apiException.Detail,
                    apiException.Type,
                    cancellationToken);
            }

            _logger.LogError(
                exception,
                "Unhandled exception for {Method} {Path}",
                httpContext.Request.Method,
                httpContext.Request.Path);

            return await WriteProblemDetailsAsync(
                httpContext,
                StatusCodes.Status500InternalServerError,
                "An unexpected error occurred.",
                "The request could not be completed. Please try again later.",
                "https://tools.ietf.org/html/rfc9110#section-15.6.1",
                cancellationToken);
        }

        private async ValueTask<bool> WriteProblemDetailsAsync(
            HttpContext httpContext,
            int statusCode,
            string title,
            string? detail,
            string type,
            CancellationToken cancellationToken)
        {
            httpContext.Response.StatusCode = statusCode;

            return await _problemDetailsService.TryWriteAsync(new ProblemDetailsContext
            {
                HttpContext = httpContext,
                ProblemDetails = new ProblemDetails
                {
                    Status = statusCode,
                    Title = title,
                    Detail = detail,
                    Type = type,
                    Instance = httpContext.Request.Path
                }
            });
        }
    }
}

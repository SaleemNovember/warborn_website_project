using Microsoft.AspNetCore.Mvc;

namespace WarbornWebAPI.Common
{
    public static class ServiceResultExtensions
    {
        public static IActionResult ToActionResult(this ServiceError error)
        {
            return error.Kind switch
            {
                ServiceErrorKind.BadRequest => new BadRequestObjectResult(error.Body),
                ServiceErrorKind.Unauthorized => error.Body is null
                    ? new UnauthorizedResult()
                    : new UnauthorizedObjectResult(error.Body),
                ServiceErrorKind.Forbidden => new ForbidResult(),
                ServiceErrorKind.NotFound => error.Body is null
                    ? new NotFoundResult()
                    : new NotFoundObjectResult(error.Body),
                _ => throw new ArgumentOutOfRangeException(nameof(error))
            };
        }
    }
}

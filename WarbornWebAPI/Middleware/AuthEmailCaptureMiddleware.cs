using WarbornWebAPI.Common;

namespace WarbornWebAPI.Middleware
{
    public sealed class AuthEmailCaptureMiddleware
    {
        private const int MaxBodyBytes = 16 * 1024;
        private readonly RequestDelegate _next;

        public AuthEmailCaptureMiddleware(RequestDelegate next)
        {
            _next = next;
        }

        public async Task InvokeAsync(HttpContext context)
        {
            if (ShouldCapture(context))
            {
                await CaptureAsync(context);
            }

            await _next(context);
        }

        private static bool ShouldCapture(HttpContext context)
        {
            return HttpMethods.IsPost(context.Request.Method)
                && context.Request.Path.StartsWithSegments("/api/auth", StringComparison.OrdinalIgnoreCase)
                && context.Request.ContentType?.StartsWith("application/json", StringComparison.OrdinalIgnoreCase) == true;
        }

        private static async Task CaptureAsync(HttpContext context)
        {
            context.Request.EnableBuffering();

            var buffer = new byte[MaxBodyBytes];
            var total = 0;

            while (total < buffer.Length)
            {
                var read = await context.Request.Body.ReadAsync(
                    buffer.AsMemory(total, buffer.Length - total),
                    context.RequestAborted);

                if (read == 0)
                    break;

                total += read;
            }

            context.Request.Body.Position = 0;

            var email = AuthRateLimiting.ExtractEmail(buffer.AsMemory(0, total));
            if (email.Length > 0)
            {
                context.Items[AuthRateLimiting.EmailItemKey] = email;
            }
        }
    }
}

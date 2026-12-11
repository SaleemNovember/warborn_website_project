using System.Security.Claims;

namespace WarbornWebAPI.Common
{
    public static class ClaimsPrincipalExtensions
    {
        public static int GetRequiredMemberId(this ClaimsPrincipal principal)
        {
            var value = principal.FindFirstValue(ClaimTypes.NameIdentifier);

            return int.TryParse(value, out var memberId)
                ? memberId
                : throw new InvalidOperationException("Authenticated principal is missing a valid name identifier claim.");
        }
    }
}

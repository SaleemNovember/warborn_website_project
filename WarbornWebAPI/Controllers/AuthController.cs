using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using WarbornWebAPI.Common;
using WarbornWebAPI.DTOs;
using WarbornWebAPI.Services;

namespace WarbornWebAPI.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class AuthController : ControllerBase
    {
        private readonly IAuthService _authService;

        public AuthController(IAuthService authService)
        {
            _authService = authService;
        }

        [EnableRateLimiting(AuthRateLimiting.PolicyName)]
        [HttpPost("register")]
        public async Task<IActionResult> Register(RegisterDto request, CancellationToken cancellationToken)
        {
            await _authService.RegisterAsync(request, cancellationToken);
            return Ok();
        }

        [EnableRateLimiting(AuthRateLimiting.PolicyName)]
        [HttpPost("login")]
        public async Task<IActionResult> Login(LoginDto request, CancellationToken cancellationToken)
        {
            return Ok(await _authService.LoginAsync(request, cancellationToken));
        }

        [Authorize]
        [HttpGet("me")]
        public async Task<IActionResult> GetCurrentUser(CancellationToken cancellationToken)
        {
            return Ok(await _authService.GetCurrentUserAsync(
                User.GetRequiredMemberId(),
                cancellationToken));
        }

        [Authorize]
        [HttpDelete("delete")]
        public async Task<IActionResult> DeleteAccount(CancellationToken cancellationToken)
        {
            await _authService.DeleteAccountAsync(User.GetRequiredMemberId(), cancellationToken);
            return Ok("Account deleted successfully");
        }
    }
}

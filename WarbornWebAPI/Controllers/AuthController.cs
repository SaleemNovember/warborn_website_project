using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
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

        [HttpPost("register")]
        public async Task<IActionResult> Register(RegisterDto request, CancellationToken cancellationToken)
        {
            await _authService.RegisterAsync(request, cancellationToken);
            return Ok();
        }

        [HttpPost("login")]
        public async Task<IActionResult> Login(LoginDto request, CancellationToken cancellationToken)
        {
            return Ok(await _authService.LoginAsync(request, cancellationToken));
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

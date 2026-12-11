using WarbornWebAPI.DTOs;

namespace WarbornWebAPI.Services
{
    public interface IAuthService
    {
        Task RegisterAsync(RegisterDto request, CancellationToken cancellationToken = default);
        Task<LoginResponse> LoginAsync(LoginDto request, CancellationToken cancellationToken = default);
        Task<CurrentUserResponse> GetCurrentUserAsync(int memberId, CancellationToken cancellationToken = default);
        Task DeleteAccountAsync(int memberId, CancellationToken cancellationToken = default);
    }
}

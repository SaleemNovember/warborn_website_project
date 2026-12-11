using WarbornWebAPI.Common;
using WarbornWebAPI.DTOs;

namespace WarbornWebAPI.Services
{
    public interface IAuthService
    {
        Task<ServiceResult> RegisterAsync(RegisterDto request, CancellationToken cancellationToken = default);
        Task<ServiceResult<LoginResponse>> LoginAsync(LoginDto request, CancellationToken cancellationToken = default);
        Task<ServiceResult> DeleteAccountAsync(int memberId, CancellationToken cancellationToken = default);
    }
}

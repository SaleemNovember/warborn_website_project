using WarbornWebAPI.Common;
using WarbornWebAPI.DTOs;

namespace WarbornWebAPI.Services
{
    public interface IMemberService
    {
        Task<List<MemberResponse>> GetAllAsync(CancellationToken cancellationToken = default);
        Task<ServiceResult<MemberResponse>> GetByIdAsync(int id, CancellationToken cancellationToken = default);
        Task<ServiceResult> UpdateAsync(int id, UpdateMemberDto request, CancellationToken cancellationToken = default);
    }
}

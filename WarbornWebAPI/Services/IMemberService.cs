using WarbornWebAPI.DTOs;

namespace WarbornWebAPI.Services
{
    public interface IMemberService
    {
        Task<List<MemberResponse>> GetAllAsync(CancellationToken cancellationToken = default);
        Task<MemberResponse> GetByIdAsync(int id, CancellationToken cancellationToken = default);
        Task UpdateAsync(int id, UpdateMemberDto request, int actingMemberId, bool isAdmin, CancellationToken cancellationToken = default);
    }
}

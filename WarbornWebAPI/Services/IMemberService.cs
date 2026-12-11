using WarbornWebAPI.Common;
using WarbornWebAPI.DTOs;

namespace WarbornWebAPI.Services
{
    public interface IMemberService
    {
        Task<List<MemberResponse>> GetAllAsync(string? search, CancellationToken cancellationToken = default);
        Task<PagedResponse<MemberResponse>> GetPagedAsync(PaginationQuery pagination, CancellationToken cancellationToken = default);
        Task<MemberResponse> GetByIdAsync(int id, CancellationToken cancellationToken = default);
        Task UpdateAsync(int id, UpdateMemberDto request, int actingMemberId, bool isAdmin, CancellationToken cancellationToken = default);
    }
}

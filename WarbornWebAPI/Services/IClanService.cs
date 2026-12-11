using WarbornWebAPI.Common;
using WarbornWebAPI.DTOs;

namespace WarbornWebAPI.Services
{
    public interface IClanService
    {
        Task<List<ClanResponse>> GetAllAsync(string? search, CancellationToken cancellationToken = default);
        Task<PagedResponse<ClanResponse>> GetPagedAsync(PaginationQuery pagination, CancellationToken cancellationToken = default);
        Task<ClanResponse> GetByIdAsync(int id, CancellationToken cancellationToken = default);
        Task<List<MemberResponse>> GetMembersAsync(int clanId, CancellationToken cancellationToken = default);
        Task<List<JoinClanRequestResponse>> GetPendingJoinRequestsAsync(int memberId, int clanId, CancellationToken cancellationToken = default);
        Task<ClanResponse> CreateAsync(int memberId, CreateClanDto request, CancellationToken cancellationToken = default);
        Task JoinAsync(int memberId, int clanId, CancellationToken cancellationToken = default);
        Task AcceptMemberAsync(int memberId, int clanId, int targetMemberId, CancellationToken cancellationToken = default);
        Task RejectMemberAsync(int memberId, int clanId, int targetMemberId, CancellationToken cancellationToken = default);
        Task KickMemberAsync(int memberId, int clanId, int targetMemberId, CancellationToken cancellationToken = default);
        Task LeaveAsync(int memberId, int clanId, CancellationToken cancellationToken = default);
        Task TransferLeadershipAsync(int memberId, int clanId, int targetMemberId, CancellationToken cancellationToken = default);
        Task DisbandAsync(int memberId, int clanId, CancellationToken cancellationToken = default);
    }
}

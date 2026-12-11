using WarbornWebAPI.Common;
using WarbornWebAPI.DTOs;

namespace WarbornWebAPI.Services
{
    public interface IClanService
    {
        Task<List<ClanResponse>> GetAllAsync(CancellationToken cancellationToken = default);
        Task<ServiceResult<ClanResponse>> GetByIdAsync(int id, CancellationToken cancellationToken = default);
        Task<ServiceResult<ClanResponse>> CreateAsync(int memberId, CreateClanDto request, CancellationToken cancellationToken = default);
        Task<ServiceResult> JoinAsync(int memberId, int clanId, CancellationToken cancellationToken = default);
        Task<ServiceResult> AcceptMemberAsync(int memberId, int clanId, int targetMemberId, CancellationToken cancellationToken = default);
        Task<ServiceResult> RejectMemberAsync(int memberId, int clanId, int targetMemberId, CancellationToken cancellationToken = default);
        Task<ServiceResult> KickMemberAsync(int memberId, int clanId, int targetMemberId, CancellationToken cancellationToken = default);
        Task<ServiceResult> LeaveAsync(int memberId, int clanId, CancellationToken cancellationToken = default);
        Task<ServiceResult> TransferLeadershipAsync(int memberId, int clanId, int targetMemberId, CancellationToken cancellationToken = default);
        Task<ServiceResult> DisbandAsync(int memberId, int clanId, CancellationToken cancellationToken = default);
    }
}

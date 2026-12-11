using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using WarbornWebAPI.Common;
using WarbornWebAPI.DTOs;
using WarbornWebAPI.Services;

namespace WarbornWebAPI.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class ClansController : ControllerBase
    {
        private readonly IClanService _clanService;

        public ClansController(IClanService clanService)
        {
            _clanService = clanService;
        }

        /// <summary>
        /// Lists clans ordered by id. Without page/pageSize the response is the
        /// legacy array; providing either returns a paged envelope.
        /// </summary>
        [HttpGet]
        public async Task<IActionResult> GetAllClans(
            [FromQuery] int? page,
            [FromQuery] int? pageSize,
            [FromQuery] string? search,
            CancellationToken cancellationToken)
        {
            var pagination = PaginationQuery.FromQuery(page, pageSize, search);

            if (pagination.IsPaged)
                return Ok(await _clanService.GetPagedAsync(pagination, cancellationToken));

            return Ok(await _clanService.GetAllAsync(pagination.Search, cancellationToken));
        }

        [HttpGet("{id}")]
        public async Task<IActionResult> GetClan(int id, CancellationToken cancellationToken)
        {
            return Ok(await _clanService.GetByIdAsync(id, cancellationToken));
        }

        [HttpGet("{id}/members")]
        public async Task<IActionResult> GetClanMembers(int id, CancellationToken cancellationToken)
        {
            return Ok(await _clanService.GetMembersAsync(id, cancellationToken));
        }

        [Authorize]
        [HttpGet("{id}/join-requests")]
        public async Task<IActionResult> GetPendingJoinRequests(int id, CancellationToken cancellationToken)
        {
            return Ok(await _clanService.GetPendingJoinRequestsAsync(
                User.GetRequiredMemberId(),
                id,
                cancellationToken));
        }

        [Authorize]
        [HttpPost("create")]
        public async Task<IActionResult> CreateClan(CreateClanDto request, CancellationToken cancellationToken)
        {
            return Ok(await _clanService.CreateAsync(User.GetRequiredMemberId(), request, cancellationToken));
        }

        [Authorize]
        [HttpPost("{id}/join")]
        public async Task<IActionResult> JoinClan(int id, CancellationToken cancellationToken)
        {
            await _clanService.JoinAsync(User.GetRequiredMemberId(), id, cancellationToken);
            return Ok();
        }

        [Authorize]
        [HttpPost("{id}/accept/{memberId}")]
        public async Task<IActionResult> AcceptMember(int id, int memberId, CancellationToken cancellationToken)
        {
            await _clanService.AcceptMemberAsync(User.GetRequiredMemberId(), id, memberId, cancellationToken);
            return Ok();
        }

        [Authorize]
        [HttpPost("{id}/reject/{memberId}")]
        public async Task<IActionResult> RejectMember(int id, int memberId, CancellationToken cancellationToken)
        {
            await _clanService.RejectMemberAsync(User.GetRequiredMemberId(), id, memberId, cancellationToken);
            return Ok();
        }

        [Authorize]
        [HttpPost("{id}/kick/{memberId}")]
        public async Task<IActionResult> KickMember(int id, int memberId, CancellationToken cancellationToken)
        {
            await _clanService.KickMemberAsync(User.GetRequiredMemberId(), id, memberId, cancellationToken);
            return Ok();
        }

        [Authorize]
        [HttpPost("{id}/leave")]
        public async Task<IActionResult> LeaveClan(int id, CancellationToken cancellationToken)
        {
            await _clanService.LeaveAsync(User.GetRequiredMemberId(), id, cancellationToken);
            return Ok();
        }

        [Authorize]
        [HttpPost("{id}/transfer/{memberId}")]
        public async Task<IActionResult> TransferLeadership(int id, int memberId, CancellationToken cancellationToken)
        {
            await _clanService.TransferLeadershipAsync(User.GetRequiredMemberId(), id, memberId, cancellationToken);
            return Ok();
        }

        [Authorize]
        [HttpDelete("{id}")]
        public async Task<IActionResult> DisbandClan(int id, CancellationToken cancellationToken)
        {
            await _clanService.DisbandAsync(User.GetRequiredMemberId(), id, cancellationToken);
            return Ok();
        }
    }
}

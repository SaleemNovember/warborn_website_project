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

        [HttpGet]
        public async Task<IActionResult> GetAllClans(CancellationToken cancellationToken)
        {
            return Ok(await _clanService.GetAllAsync(cancellationToken));
        }

        [HttpGet("{id}")]
        public async Task<IActionResult> GetClan(int id, CancellationToken cancellationToken)
        {
            var result = await _clanService.GetByIdAsync(id, cancellationToken);
            return result.IsSuccess ? Ok(result.Value) : result.Error!.ToActionResult();
        }

        [Authorize]
        [HttpPost("create")]
        public async Task<IActionResult> CreateClan(CreateClanDto request, CancellationToken cancellationToken)
        {
            var result = await _clanService.CreateAsync(User.GetRequiredMemberId(), request, cancellationToken);
            return result.IsSuccess ? Ok(result.Value) : result.Error!.ToActionResult();
        }

        [Authorize]
        [HttpPost("{id}/join")]
        public async Task<IActionResult> JoinClan(int id, CancellationToken cancellationToken)
        {
            var result = await _clanService.JoinAsync(User.GetRequiredMemberId(), id, cancellationToken);
            return result.IsSuccess ? Ok() : result.Error!.ToActionResult();
        }

        [Authorize]
        [HttpPost("{id}/accept/{memberId}")]
        public async Task<IActionResult> AcceptMember(int id, int memberId, CancellationToken cancellationToken)
        {
            var result = await _clanService.AcceptMemberAsync(User.GetRequiredMemberId(), id, memberId, cancellationToken);
            return result.IsSuccess ? Ok() : result.Error!.ToActionResult();
        }

        [Authorize]
        [HttpPost("{id}/reject/{memberId}")]
        public async Task<IActionResult> RejectMember(int id, int memberId, CancellationToken cancellationToken)
        {
            var result = await _clanService.RejectMemberAsync(User.GetRequiredMemberId(), id, memberId, cancellationToken);
            return result.IsSuccess ? Ok() : result.Error!.ToActionResult();
        }

        [Authorize]
        [HttpPost("{id}/kick/{memberId}")]
        public async Task<IActionResult> KickMember(int id, int memberId, CancellationToken cancellationToken)
        {
            var result = await _clanService.KickMemberAsync(User.GetRequiredMemberId(), id, memberId, cancellationToken);
            return result.IsSuccess ? Ok() : result.Error!.ToActionResult();
        }

        [Authorize]
        [HttpPost("{id}/leave")]
        public async Task<IActionResult> LeaveClan(int id, CancellationToken cancellationToken)
        {
            var result = await _clanService.LeaveAsync(User.GetRequiredMemberId(), id, cancellationToken);
            return result.IsSuccess ? Ok() : result.Error!.ToActionResult();
        }

        [Authorize]
        [HttpPost("{id}/transfer/{memberId}")]
        public async Task<IActionResult> TransferLeadership(int id, int memberId, CancellationToken cancellationToken)
        {
            var result = await _clanService.TransferLeadershipAsync(User.GetRequiredMemberId(), id, memberId, cancellationToken);
            return result.IsSuccess ? Ok() : result.Error!.ToActionResult();
        }

        [Authorize]
        [HttpDelete("{id}")]
        public async Task<IActionResult> DisbandClan(int id, CancellationToken cancellationToken)
        {
            var result = await _clanService.DisbandAsync(User.GetRequiredMemberId(), id, cancellationToken);
            return result.IsSuccess ? Ok() : result.Error!.ToActionResult();
        }
    }
}

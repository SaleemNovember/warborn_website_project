using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using WarbornWebAPI.Common;
using WarbornWebAPI.DTOs;
using WarbornWebAPI.Services;

namespace WarbornWebAPI.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class MembersController : ControllerBase
    {
        private readonly IMemberService _memberService;

        public MembersController(IMemberService memberService)
        {
            _memberService = memberService;
        }

        [HttpGet]
        public async Task<IActionResult> GetAllMembers(CancellationToken cancellationToken)
        {
            return Ok(await _memberService.GetAllAsync(cancellationToken));
        }

        [HttpGet("{id}")]
        public async Task<IActionResult> GetMember(int id, CancellationToken cancellationToken)
        {
            return Ok(await _memberService.GetByIdAsync(id, cancellationToken));
        }

        [Authorize]
        [HttpPut("{id}")]
        public async Task<IActionResult> UpdateMember(int id, UpdateMemberDto request, CancellationToken cancellationToken)
        {
            await _memberService.UpdateAsync(
                id,
                request,
                User.GetRequiredMemberId(),
                User.IsAdmin(),
                cancellationToken);

            return Ok("Member updated successfully");
        }
    }
}

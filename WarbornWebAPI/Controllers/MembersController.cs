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

        /// <summary>
        /// Lists members ordered by id. Without page/pageSize the response is the
        /// legacy array; providing either returns a paged envelope.
        /// </summary>
        [HttpGet]
        public async Task<IActionResult> GetAllMembers(
            [FromQuery] int? page,
            [FromQuery] int? pageSize,
            [FromQuery] string? search,
            CancellationToken cancellationToken)
        {
            var pagination = PaginationQuery.FromQuery(page, pageSize, search);

            if (pagination.IsPaged)
                return Ok(await _memberService.GetPagedAsync(pagination, cancellationToken));

            return Ok(await _memberService.GetAllAsync(pagination.Search, cancellationToken));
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

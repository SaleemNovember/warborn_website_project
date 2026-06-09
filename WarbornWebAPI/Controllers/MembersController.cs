using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using WarbornWebAPI.Data;
using WarbornWebAPI.DTOs;

namespace WarbornWebAPI.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class MembersController : ControllerBase
    {
        private readonly AppDbContext _db;
        public MembersController(AppDbContext db)
        {
            _db = db;
        }

        [HttpGet]
        public async Task<IActionResult> GetAllMembers()
        {
            var members = await _db.Members
                .Select(m => new
                {
                    m.Id,
                    m.Name,
                    m.DuelRank,
                    m.ClanId,
                    m.ClanName,
                    m.ClanRole,
                    m.Role,
                    m.CreateAt
                })
                .ToListAsync();

            return Ok(members);
        }

        [HttpGet("{id}")]
        public async Task<IActionResult> GetMember(int id)
        {
            var member = await _db.Members
                .Select(m => new
                {
                    m.Id,
                    m.Name,
                    m.DuelRank,
                    m.ClanId,
                    m.ClanName,
                    m.ClanRole,
                    m.Role,
                    m.CreateAt
                })
                .FirstOrDefaultAsync(m => m.Id == id);

            if (member == null)
            {
                return NotFound();
            }

            return Ok(member);
        }

        [Authorize]
        [HttpPut("{id}")]
        public async Task<IActionResult> UpdateMember(int id, UpdateMemberDto request)
        {
            var member = await _db.Members.FindAsync(id);

            if (member == null)
                return NotFound("Member not found");

            member.ClanId = request.ClanId;
            member.ClanName = request.ClanName;
            member.DuelRank = request.DuelRank;
            member.ClanRole = request.ClanRole;

            await _db.SaveChangesAsync();
            return Ok("Member updated successfully");
        }
    }
}
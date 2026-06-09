using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
using WarbornWebAPI.Data;
using WarbornWebAPI.DTOs;
using WarbornWebAPI.Models;

namespace WarbornWebAPI.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class ClansController : ControllerBase
    {
        private readonly AppDbContext _db;
        public ClansController(AppDbContext db)
        {
            _db = db;
        }
        [HttpGet]
        public async Task<IActionResult> GetAllClans()
        {
            var clans = await _db.Clans
                .Select(c => new
                {
                    c.Id,
                    c.Name,
                    c.LeaderId,
                    c.ClanRank,
                    c.Description,
                    c.CreateAt
                })
                .ToListAsync();

            return Ok(clans);
        }

        [HttpGet("{id}")]
        public async Task<IActionResult> GetClan(int id)
        {
            var clan = await _db.Clans
                .Select(c => new
                {
                    c.Id,
                    c.Name,
                    c.LeaderId,
                    c.ClanRank,
                    c.Description,
                    c.CreateAt
                })
                .FirstOrDefaultAsync(c => c.Id == id);

            if (clan == null)
            {
                return NotFound();
            }
            return Ok(clan);
        }

        [Authorize]
        [HttpPost("create")]
        public async Task<IActionResult> CreateClan(CreateClanDto request)
        {
            var idClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;

            if (idClaim == null)
                return Unauthorized();

            var member = await _db.Members.FindAsync(int.Parse(idClaim));

            if (member == null)
                return NotFound();

            if (member.ClanId != null)
                return BadRequest("You are already in a clan.");

            if (await _db.Clans.AnyAsync(c => c.Name == request.Name))
                return BadRequest("Clan name already exists.");

            var clan = new Clan
            {
                Name = request.Name,
                LeaderId = member.Id,
                ClanRank = "Unranked",
                Description = request.Description
            };

            _db.Clans.Add(clan);
            await _db.SaveChangesAsync();

            member.ClanId = clan.Id;
            member.ClanName = clan.Name;
            member.ClanRole = "Leader";
            await _db.SaveChangesAsync();

            return Ok(clan);
        }

        [Authorize]
        [HttpPost("{id}/join")]
        public async Task<IActionResult> JoinClan(int id)
        {
            var idClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;

            if (idClaim == null)
                return Unauthorized();

            var member = await _db.Members.FindAsync(int.Parse(idClaim));

            if (member == null)
                return NotFound();

            if (member.ClanId != null)
                return BadRequest("You are already in a clan.");

            var clan = await _db.Clans.FindAsync(id);
            if (clan == null)
                return NotFound("Clan not found.");

            var existingRequest = await _db.JoinClanRequests.AnyAsync(j => j.ClanId == id && j.MemberId == member.Id && j.Status == "Pending");

            if (existingRequest)
                return BadRequest("You already have a pending request for this clan.");

            var joinRequest = new JoinClanRequest
            {
                ClanId = id,
                MemberId = member.Id,
                Status = "Pending"
            };

            _db.JoinClanRequests.Add(joinRequest);
            await _db.SaveChangesAsync();
            return Ok();
        }

        [Authorize]
        [HttpPost("{id}/accept/{memberId}")]
        public async Task<IActionResult> AcceptMember(int id, int memberId)
        {
            var idClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;

            if (idClaim == null)
                return Unauthorized();

            var member = await _db.Members.FindAsync(int.Parse(idClaim));

            if (member == null)
                return NotFound();

            if (member.ClanId != id || member.ClanRole != "Leader")
                return Forbid();

            var clan = await _db.Clans.FindAsync(id);

            if (clan == null)
                return NotFound();

            var JoinClanRequest = await _db.JoinClanRequests.FirstOrDefaultAsync(j => j.ClanId == id && j.MemberId == memberId && j.Status == "Pending");

            if (JoinClanRequest == null)
                return NotFound("Join request not found.");

            var newMember = await _db.Members.FindAsync(memberId);

            if (newMember == null)
                return NotFound();

            newMember.ClanId = id;
            newMember.ClanName = clan.Name;
            newMember.ClanRole = "Militia";
            JoinClanRequest.Status = "Accepted";
            await _db.SaveChangesAsync();
            return Ok();
        }

        [Authorize]
        [HttpPost("{id}/reject/{memberId}")]
        public async Task<IActionResult> RejectMember(int id, int memberId)
        {
            var idClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (idClaim == null)
                return Unauthorized();

            var member = await _db.Members.FindAsync(int.Parse(idClaim));

            if (member == null)
                return NotFound();

            if (member.ClanId != id || member.ClanRole != "Leader")
                return Forbid();

            var JoinClanRequest = await _db.JoinClanRequests.FirstOrDefaultAsync(j => j.ClanId == id && j.MemberId == memberId && j.Status == "Pending");

            if (JoinClanRequest == null)
                return NotFound("Join request not found.");

            JoinClanRequest.Status = "Rejected";
            await _db.SaveChangesAsync();
            return Ok();
        }

        [Authorize]
        [HttpPost("{id}/kick/{memberId}")]
        public async Task<IActionResult> KickMember(int id, int memberId)
        {
            var idClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (idClaim == null)
                return Unauthorized();

            var member = await _db.Members.FindAsync(int.Parse(idClaim));
            if (member == null)
                return NotFound();

            if (member.ClanId != id || member.ClanRole != "Leader")
                return Forbid();

            var memberToKick = await _db.Members.FindAsync(memberId);
            if (memberToKick == null || memberToKick.ClanId != id)
                return NotFound("Member not found in this clan.");

            memberToKick.ClanId = null;
            memberToKick.ClanName = null;
            memberToKick.ClanRole = "Militia";
            await _db.SaveChangesAsync();
            return Ok();
        }

        [Authorize]
        [HttpPost("{id}/leave")]
        public async Task<IActionResult> LeaveClan(int id)
        {
            var idClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (idClaim == null)
                return Unauthorized();

            var member = await _db.Members.FindAsync(int.Parse(idClaim));
            if (member == null || member.ClanId != id)
                return NotFound("Member not found in this clan.");

            if (member.ClanRole == "Leader")
                return BadRequest("You are the leader. Transfer leadership or disband the clan before leaving.");

            member.ClanId = null;
            member.ClanName = null;
            member.ClanRole = "Militia";
            await _db.SaveChangesAsync();
            return Ok();
        }

        [Authorize]
        [HttpPost("{id}/transfer/{memberId}")]
        public async Task<IActionResult> TransferLeadership(int id, int memberId)
        {
            var idClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (idClaim == null)
                return Unauthorized();

            var member = await _db.Members.FindAsync(int.Parse(idClaim));
            if (member == null || member.ClanId != id)
                return NotFound("Member not found in this clan.");

            if (member.ClanRole != "Leader")
                return BadRequest("Only the leader can transfer leadership.");

            var newLeader = await _db.Members.FindAsync(memberId);
            if (newLeader == null || newLeader.ClanId != id)
                return NotFound("New leader not found in this clan.");

            var clan = await _db.Clans.FindAsync(id);
            if (clan == null)
                return NotFound("Clan not found.");

            member.ClanRole = "Militia";
            newLeader.ClanRole = "Leader";
            clan.LeaderId = newLeader.Id;
            await _db.SaveChangesAsync();
            return Ok();
        }

        [Authorize]
        [HttpDelete("{id}")]
        public async Task<IActionResult> DisbandClan(int id)
        {
            var idClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (idClaim == null)
                return Unauthorized();

            var member = await _db.Members.FindAsync(int.Parse(idClaim));
            if (member == null || member.ClanId != id)
                return NotFound("Member not found in this clan.");

            if (member.ClanRole != "Leader")
                return BadRequest("Only the leader can disband the clan.");

            var clan = await _db.Clans.FindAsync(id);
            if (clan == null)
                return NotFound("Clan not found.");

            var members = await _db.Members.Where(m => m.ClanId == id).ToListAsync();
            foreach (var m in members)
            {
                m.ClanId = null;
                m.ClanName = null;
                m.ClanRole = "Militia";
            }

            var joinRequests = await _db.JoinClanRequests.Where(j => j.ClanId == id).ToListAsync();
            _db.JoinClanRequests.RemoveRange(joinRequests);

            _db.Clans.Remove(clan);
            await _db.SaveChangesAsync();
            return Ok();
        }
    }
}
using Microsoft.EntityFrameworkCore;
using WarbornWebAPI.Common;
using WarbornWebAPI.Data;
using WarbornWebAPI.DTOs;
using WarbornWebAPI.Models;

namespace WarbornWebAPI.Services
{
    public sealed class ClanService : IClanService
    {
        private readonly AppDbContext _db;

        public ClanService(AppDbContext db)
        {
            _db = db;
        }

        public async Task<List<ClanResponse>> GetAllAsync(CancellationToken cancellationToken = default)
        {
            return await _db.Clans
                .Select(c => new ClanResponse(
                    c.Id,
                    c.Name,
                    c.LeaderId,
                    c.ClanRank,
                    c.Description,
                    c.CreateAt))
                .ToListAsync(cancellationToken);
        }

        public async Task<ServiceResult<ClanResponse>> GetByIdAsync(int id, CancellationToken cancellationToken = default)
        {
            var clan = await _db.Clans
                .Where(c => c.Id == id)
                .Select(c => new ClanResponse(
                    c.Id,
                    c.Name,
                    c.LeaderId,
                    c.ClanRank,
                    c.Description,
                    c.CreateAt))
                .FirstOrDefaultAsync(cancellationToken);

            if (clan == null)
                return ServiceResult<ClanResponse>.Failure(ServiceError.NotFound());

            return ServiceResult<ClanResponse>.Success(clan);
        }

        public async Task<ServiceResult<ClanResponse>> CreateAsync(int memberId, CreateClanDto request, CancellationToken cancellationToken = default)
        {
            var member = await _db.Members.FindAsync(new object?[] { memberId }, cancellationToken);

            if (member == null)
                return ServiceResult<ClanResponse>.Failure(ServiceError.NotFound());

            if (member.ClanId != null)
                return ServiceResult<ClanResponse>.Failure(ServiceError.BadRequest("You are already in a clan."));

            if (await _db.Clans.AnyAsync(c => c.Name == request.Name, cancellationToken))
                return ServiceResult<ClanResponse>.Failure(ServiceError.BadRequest("Clan name already exists."));

            var clan = new Clan
            {
                Name = request.Name,
                LeaderId = member.Id,
                ClanRank = Ranks.Unranked,
                Description = request.Description
            };

            _db.Clans.Add(clan);
            await _db.SaveChangesAsync(cancellationToken);

            member.ClanId = clan.Id;
            member.ClanName = clan.Name;
            member.ClanRole = ClanRoles.Leader;
            await _db.SaveChangesAsync(cancellationToken);

            return ServiceResult<ClanResponse>.Success(new ClanResponse(
                clan.Id,
                clan.Name,
                clan.LeaderId,
                clan.ClanRank,
                clan.Description,
                clan.CreateAt));
        }

        public async Task<ServiceResult> JoinAsync(int memberId, int clanId, CancellationToken cancellationToken = default)
        {
            var member = await _db.Members.FindAsync(new object?[] { memberId }, cancellationToken);

            if (member == null)
                return ServiceResult.Failure(ServiceError.NotFound());

            if (member.ClanId != null)
                return ServiceResult.Failure(ServiceError.BadRequest("You are already in a clan."));

            var clan = await _db.Clans.FindAsync(new object?[] { clanId }, cancellationToken);
            if (clan == null)
                return ServiceResult.Failure(ServiceError.NotFound("Clan not found."));

            var existingRequest = await _db.JoinClanRequests.AnyAsync(
                j => j.ClanId == clanId && j.MemberId == member.Id && j.Status == JoinRequestStatuses.Pending,
                cancellationToken);

            if (existingRequest)
                return ServiceResult.Failure(ServiceError.BadRequest("You already have a pending request for this clan."));

            var joinRequest = new JoinClanRequest
            {
                ClanId = clanId,
                MemberId = member.Id,
                Status = JoinRequestStatuses.Pending
            };

            _db.JoinClanRequests.Add(joinRequest);
            await _db.SaveChangesAsync(cancellationToken);
            return ServiceResult.Success();
        }

        public async Task<ServiceResult> AcceptMemberAsync(int memberId, int clanId, int targetMemberId, CancellationToken cancellationToken = default)
        {
            var member = await _db.Members.FindAsync(new object?[] { memberId }, cancellationToken);

            if (member == null)
                return ServiceResult.Failure(ServiceError.NotFound());

            if (member.ClanId != clanId || member.ClanRole != ClanRoles.Leader)
                return ServiceResult.Failure(ServiceError.Forbidden());

            var clan = await _db.Clans.FindAsync(new object?[] { clanId }, cancellationToken);

            if (clan == null)
                return ServiceResult.Failure(ServiceError.NotFound());

            var joinRequest = await _db.JoinClanRequests.FirstOrDefaultAsync(
                j => j.ClanId == clanId && j.MemberId == targetMemberId && j.Status == JoinRequestStatuses.Pending,
                cancellationToken);

            if (joinRequest == null)
                return ServiceResult.Failure(ServiceError.NotFound("Join request not found."));

            var newMember = await _db.Members.FindAsync(new object?[] { targetMemberId }, cancellationToken);

            if (newMember == null)
                return ServiceResult.Failure(ServiceError.NotFound());

            newMember.ClanId = clanId;
            newMember.ClanName = clan.Name;
            newMember.ClanRole = ClanRoles.Militia;
            joinRequest.Status = JoinRequestStatuses.Accepted;
            await _db.SaveChangesAsync(cancellationToken);
            return ServiceResult.Success();
        }

        public async Task<ServiceResult> RejectMemberAsync(int memberId, int clanId, int targetMemberId, CancellationToken cancellationToken = default)
        {
            var member = await _db.Members.FindAsync(new object?[] { memberId }, cancellationToken);

            if (member == null)
                return ServiceResult.Failure(ServiceError.NotFound());

            if (member.ClanId != clanId || member.ClanRole != ClanRoles.Leader)
                return ServiceResult.Failure(ServiceError.Forbidden());

            var joinRequest = await _db.JoinClanRequests.FirstOrDefaultAsync(
                j => j.ClanId == clanId && j.MemberId == targetMemberId && j.Status == JoinRequestStatuses.Pending,
                cancellationToken);

            if (joinRequest == null)
                return ServiceResult.Failure(ServiceError.NotFound("Join request not found."));

            joinRequest.Status = JoinRequestStatuses.Rejected;
            await _db.SaveChangesAsync(cancellationToken);
            return ServiceResult.Success();
        }

        public async Task<ServiceResult> KickMemberAsync(int memberId, int clanId, int targetMemberId, CancellationToken cancellationToken = default)
        {
            var member = await _db.Members.FindAsync(new object?[] { memberId }, cancellationToken);

            if (member == null)
                return ServiceResult.Failure(ServiceError.NotFound());

            if (member.ClanId != clanId || member.ClanRole != ClanRoles.Leader)
                return ServiceResult.Failure(ServiceError.Forbidden());

            var memberToKick = await _db.Members.FindAsync(new object?[] { targetMemberId }, cancellationToken);
            if (memberToKick == null || memberToKick.ClanId != clanId)
                return ServiceResult.Failure(ServiceError.NotFound("Member not found in this clan."));

            ClanMembership.Clear(memberToKick);
            await _db.SaveChangesAsync(cancellationToken);
            return ServiceResult.Success();
        }

        public async Task<ServiceResult> LeaveAsync(int memberId, int clanId, CancellationToken cancellationToken = default)
        {
            var member = await _db.Members.FindAsync(new object?[] { memberId }, cancellationToken);

            if (member == null || member.ClanId != clanId)
                return ServiceResult.Failure(ServiceError.NotFound("Member not found in this clan."));

            if (member.ClanRole == ClanRoles.Leader)
                return ServiceResult.Failure(ServiceError.BadRequest("You are the leader. Transfer leadership or disband the clan before leaving."));

            ClanMembership.Clear(member);
            await _db.SaveChangesAsync(cancellationToken);
            return ServiceResult.Success();
        }

        public async Task<ServiceResult> TransferLeadershipAsync(int memberId, int clanId, int targetMemberId, CancellationToken cancellationToken = default)
        {
            var member = await _db.Members.FindAsync(new object?[] { memberId }, cancellationToken);

            if (member == null || member.ClanId != clanId)
                return ServiceResult.Failure(ServiceError.NotFound("Member not found in this clan."));

            if (member.ClanRole != ClanRoles.Leader)
                return ServiceResult.Failure(ServiceError.BadRequest("Only the leader can transfer leadership."));

            var newLeader = await _db.Members.FindAsync(new object?[] { targetMemberId }, cancellationToken);
            if (newLeader == null || newLeader.ClanId != clanId)
                return ServiceResult.Failure(ServiceError.NotFound("New leader not found in this clan."));

            var clan = await _db.Clans.FindAsync(new object?[] { clanId }, cancellationToken);
            if (clan == null)
                return ServiceResult.Failure(ServiceError.NotFound("Clan not found."));

            member.ClanRole = ClanRoles.Militia;
            newLeader.ClanRole = ClanRoles.Leader;
            clan.LeaderId = newLeader.Id;
            await _db.SaveChangesAsync(cancellationToken);
            return ServiceResult.Success();
        }

        public async Task<ServiceResult> DisbandAsync(int memberId, int clanId, CancellationToken cancellationToken = default)
        {
            var member = await _db.Members.FindAsync(new object?[] { memberId }, cancellationToken);

            if (member == null || member.ClanId != clanId)
                return ServiceResult.Failure(ServiceError.NotFound("Member not found in this clan."));

            if (member.ClanRole != ClanRoles.Leader)
                return ServiceResult.Failure(ServiceError.BadRequest("Only the leader can disband the clan."));

            var clan = await _db.Clans.FindAsync(new object?[] { clanId }, cancellationToken);
            if (clan == null)
                return ServiceResult.Failure(ServiceError.NotFound("Clan not found."));

            var members = await _db.Members
                .Where(m => m.ClanId == clanId)
                .ToListAsync(cancellationToken);

            foreach (var clanMember in members)
            {
                ClanMembership.Clear(clanMember);
            }

            var joinRequests = await _db.JoinClanRequests
                .Where(j => j.ClanId == clanId)
                .ToListAsync(cancellationToken);

            _db.JoinClanRequests.RemoveRange(joinRequests);
            _db.Clans.Remove(clan);
            await _db.SaveChangesAsync(cancellationToken);
            return ServiceResult.Success();
        }
    }
}

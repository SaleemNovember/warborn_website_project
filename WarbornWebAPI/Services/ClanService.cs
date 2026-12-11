using Microsoft.EntityFrameworkCore;
using MySqlConnector;
using WarbornWebAPI.Common;
using WarbornWebAPI.Common.Exceptions;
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

        public async Task<List<ClanResponse>> GetAllAsync(string? search, CancellationToken cancellationToken = default)
        {
            return await Project(
                    ApplySearch(_db.Clans.AsNoTracking(), search)
                        .OrderBy(c => c.Id))
                .ToListAsync(cancellationToken);
        }

        public async Task<PagedResponse<ClanResponse>> GetPagedAsync(
            PaginationQuery pagination,
            CancellationToken cancellationToken = default)
        {
            var query = ApplySearch(_db.Clans.AsNoTracking(), pagination.Search);

            var totalCount = await query.CountAsync(cancellationToken);

            var items = await Project(
                    query
                        .OrderBy(c => c.Id)
                        .Skip(pagination.Skip)
                        .Take(pagination.PageSize))
                .ToListAsync(cancellationToken);

            return new PagedResponse<ClanResponse>(
                items,
                pagination.Page,
                pagination.PageSize,
                totalCount);
        }

        public async Task<ClanResponse> GetByIdAsync(int id, CancellationToken cancellationToken = default)
        {
            var clan = await Project(_db.Clans.Where(c => c.Id == id))
                .FirstOrDefaultAsync(cancellationToken);

            if (clan == null)
                throw new NotFoundException();

            return clan;
        }

        public async Task<List<MemberResponse>> GetMembersAsync(int clanId, CancellationToken cancellationToken = default)
        {
            if (!await _db.Clans.AnyAsync(c => c.Id == clanId, cancellationToken))
                throw new NotFoundException("Clan not found.");

            return await _db.Members
                .AsNoTracking()
                .Where(m => m.ClanId == clanId)
                .OrderByDescending(m => m.ClanRole == ClanRoles.Leader)
                .ThenBy(m => m.Name)
                .Select(m => new MemberResponse(
                    m.Id,
                    m.Name,
                    m.DuelRank,
                    m.ClanId,
                    m.ClanName,
                    m.ClanRole,
                    m.CreateAt))
                .ToListAsync(cancellationToken);
        }

        public async Task<List<JoinClanRequestResponse>> GetPendingJoinRequestsAsync(
            int memberId,
            int clanId,
            CancellationToken cancellationToken = default)
        {
            var member = await _db.Members.FindAsync(new object?[] { memberId }, cancellationToken);

            if (member == null)
                throw new NotFoundException();

            if (member.ClanId != clanId || member.ClanRole != ClanRoles.Leader)
                throw new ForbiddenException();

            if (!await _db.Clans.AnyAsync(c => c.Id == clanId, cancellationToken))
                throw new NotFoundException("Clan not found.");

            return await _db.JoinClanRequests
                .AsNoTracking()
                .Where(j => j.ClanId == clanId && j.Status == JoinRequestStatuses.Pending)
                .Join(
                    _db.Members.AsNoTracking(),
                    j => j.MemberId,
                    m => m.Id,
                    (j, m) => new { Request = j, Member = m })
                .OrderBy(x => x.Request.CreatedAt)
                .ThenBy(x => x.Request.Id)
                .Select(x => new JoinClanRequestResponse(
                    x.Request.Id,
                    x.Request.ClanId,
                    x.Request.MemberId,
                    x.Member.Name,
                    x.Member.DuelRank,
                    x.Request.CreatedAt))
                .ToListAsync(cancellationToken);
        }

        public async Task<ClanResponse> CreateAsync(int memberId, CreateClanDto request, CancellationToken cancellationToken = default)
        {
            var member = await _db.Members.FindAsync(new object?[] { memberId }, cancellationToken);

            if (member == null)
                throw new NotFoundException();

            if (member.ClanId != null)
                throw new BadRequestException("You are already in a clan.");

            if (await _db.Clans.AnyAsync(c => c.Name == request.Name, cancellationToken))
                throw new BadRequestException("Clan name already exists.");

            await using var transaction = await _db.Database.BeginTransactionAsync(cancellationToken);

            var clan = new Clan
            {
                Name = request.Name,
                LeaderId = member.Id,
                ClanRank = Ranks.Unranked,
                Description = request.Description
            };

            _db.Clans.Add(clan);
            await _db.SaveChangesAsync(cancellationToken);

            ClanMembership.Join(member, clan, ClanRoles.Leader);
            await _db.SaveChangesAsync(cancellationToken);

            await transaction.CommitAsync(cancellationToken);

            return new ClanResponse(
                clan.Id,
                clan.Name,
                clan.LeaderId,
                clan.ClanRank,
                clan.Description,
                clan.CreateAt);
        }

        public async Task JoinAsync(int memberId, int clanId, CancellationToken cancellationToken = default)
        {
            var member = await _db.Members.FindAsync(new object?[] { memberId }, cancellationToken);

            if (member == null)
                throw new NotFoundException();

            if (member.ClanId != null)
                throw new BadRequestException("You are already in a clan.");

            var clan = await _db.Clans.FindAsync(new object?[] { clanId }, cancellationToken);
            if (clan == null)
                throw new NotFoundException("Clan not found.");

            var existingRequest = await _db.JoinClanRequests.AnyAsync(
                j => j.ClanId == clanId && j.MemberId == member.Id && j.Status == JoinRequestStatuses.Pending,
                cancellationToken);

            if (existingRequest)
                throw new BadRequestException("You already have a pending request for this clan.");

            var joinRequest = new JoinClanRequest
            {
                ClanId = clanId,
                MemberId = member.Id,
                Status = JoinRequestStatuses.Pending
            };

            _db.JoinClanRequests.Add(joinRequest);

            try
            {
                await _db.SaveChangesAsync(cancellationToken);
            }
            catch (DbUpdateException exception) when (IsDuplicateEntry(exception))
            {
                throw new BadRequestException("You already have a pending request for this clan.");
            }
        }

        public async Task AcceptMemberAsync(int memberId, int clanId, int targetMemberId, CancellationToken cancellationToken = default)
        {
            var member = await _db.Members.FindAsync(new object?[] { memberId }, cancellationToken);

            if (member == null)
                throw new NotFoundException();

            if (member.ClanId != clanId || member.ClanRole != ClanRoles.Leader)
                throw new ForbiddenException();

            var clan = await _db.Clans.FindAsync(new object?[] { clanId }, cancellationToken);

            if (clan == null)
                throw new NotFoundException();

            var joinRequest = await _db.JoinClanRequests.FirstOrDefaultAsync(
                j => j.ClanId == clanId && j.MemberId == targetMemberId && j.Status == JoinRequestStatuses.Pending,
                cancellationToken);

            if (joinRequest == null)
                throw new NotFoundException("Join request not found.");

            var newMember = await _db.Members.FindAsync(new object?[] { targetMemberId }, cancellationToken);

            if (newMember == null)
                throw new NotFoundException();

            if (newMember.ClanId != null)
                throw new ConflictException("Member is already in a clan.");

            var otherPendingRequests = await _db.JoinClanRequests
                .Where(j => j.MemberId == targetMemberId
                    && j.Id != joinRequest.Id
                    && j.Status == JoinRequestStatuses.Pending)
                .ToListAsync(cancellationToken);

            foreach (var pendingRequest in otherPendingRequests)
            {
                pendingRequest.Status = JoinRequestStatuses.Rejected;
            }

            ClanMembership.Join(newMember, clan, ClanRoles.Militia);
            joinRequest.Status = JoinRequestStatuses.Accepted;
            await _db.SaveChangesAsync(cancellationToken);
        }

        public async Task RejectMemberAsync(int memberId, int clanId, int targetMemberId, CancellationToken cancellationToken = default)
        {
            var member = await _db.Members.FindAsync(new object?[] { memberId }, cancellationToken);

            if (member == null)
                throw new NotFoundException();

            if (member.ClanId != clanId || member.ClanRole != ClanRoles.Leader)
                throw new ForbiddenException();

            var joinRequest = await _db.JoinClanRequests.FirstOrDefaultAsync(
                j => j.ClanId == clanId && j.MemberId == targetMemberId && j.Status == JoinRequestStatuses.Pending,
                cancellationToken);

            if (joinRequest == null)
                throw new NotFoundException("Join request not found.");

            joinRequest.Status = JoinRequestStatuses.Rejected;
            await _db.SaveChangesAsync(cancellationToken);
        }

        public async Task KickMemberAsync(int memberId, int clanId, int targetMemberId, CancellationToken cancellationToken = default)
        {
            var member = await _db.Members.FindAsync(new object?[] { memberId }, cancellationToken);

            if (member == null)
                throw new NotFoundException();

            if (member.ClanId != clanId || member.ClanRole != ClanRoles.Leader)
                throw new ForbiddenException();

            var memberToKick = await _db.Members.FindAsync(new object?[] { targetMemberId }, cancellationToken);
            if (memberToKick == null || memberToKick.ClanId != clanId)
                throw new NotFoundException("Member not found in this clan.");

            ClanMembership.Clear(memberToKick);
            await _db.SaveChangesAsync(cancellationToken);
        }

        public async Task LeaveAsync(int memberId, int clanId, CancellationToken cancellationToken = default)
        {
            var member = await _db.Members.FindAsync(new object?[] { memberId }, cancellationToken);

            if (member == null || member.ClanId != clanId)
                throw new NotFoundException("Member not found in this clan.");

            if (member.ClanRole == ClanRoles.Leader)
                throw new BadRequestException("You are the leader. Transfer leadership or disband the clan before leaving.");

            ClanMembership.Clear(member);
            await _db.SaveChangesAsync(cancellationToken);
        }

        public async Task TransferLeadershipAsync(int memberId, int clanId, int targetMemberId, CancellationToken cancellationToken = default)
        {
            var member = await _db.Members.FindAsync(new object?[] { memberId }, cancellationToken);

            if (member == null || member.ClanId != clanId)
                throw new NotFoundException("Member not found in this clan.");

            if (member.ClanRole != ClanRoles.Leader)
                throw new BadRequestException("Only the leader can transfer leadership.");

            var newLeader = await _db.Members.FindAsync(new object?[] { targetMemberId }, cancellationToken);
            if (newLeader == null || newLeader.ClanId != clanId)
                throw new NotFoundException("New leader not found in this clan.");

            var clan = await _db.Clans.FindAsync(new object?[] { clanId }, cancellationToken);
            if (clan == null)
                throw new NotFoundException("Clan not found.");

            member.ClanRole = ClanRoles.Militia;
            newLeader.ClanRole = ClanRoles.Leader;
            clan.LeaderId = newLeader.Id;
            await _db.SaveChangesAsync(cancellationToken);
        }

        public async Task DisbandAsync(int memberId, int clanId, CancellationToken cancellationToken = default)
        {
            var member = await _db.Members.FindAsync(new object?[] { memberId }, cancellationToken);

            if (member == null || member.ClanId != clanId)
                throw new NotFoundException("Member not found in this clan.");

            if (member.ClanRole != ClanRoles.Leader)
                throw new BadRequestException("Only the leader can disband the clan.");

            var clan = await _db.Clans.FindAsync(new object?[] { clanId }, cancellationToken);
            if (clan == null)
                throw new NotFoundException("Clan not found.");

            await ClanCascade.RemoveAsync(_db, clan, cancellationToken);
            await _db.SaveChangesAsync(cancellationToken);
        }

        private static bool IsDuplicateEntry(Exception exception)
        {
            for (Exception? current = exception; current != null; current = current.InnerException)
            {
                if (current is MySqlException { Number: 1062 })
                    return true;
            }

            return false;
        }

        private static IQueryable<Clan> ApplySearch(IQueryable<Clan> query, string? search)
        {
            if (string.IsNullOrWhiteSpace(search))
                return query;

            var term = search.Trim();

            return query.Where(c =>
                c.Name.Contains(term) ||
                (c.Description != null && c.Description.Contains(term)));
        }

        private static IQueryable<ClanResponse> Project(IQueryable<Clan> query)
        {
            return query.Select(c => new ClanResponse(
                c.Id,
                c.Name,
                c.LeaderId,
                c.ClanRank,
                c.Description,
                c.CreateAt));
        }
    }
}

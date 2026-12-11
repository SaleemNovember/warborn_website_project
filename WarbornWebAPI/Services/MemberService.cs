using Microsoft.EntityFrameworkCore;
using WarbornWebAPI.Common;
using WarbornWebAPI.Common.Exceptions;
using WarbornWebAPI.Data;
using WarbornWebAPI.DTOs;
using WarbornWebAPI.Models;

namespace WarbornWebAPI.Services
{
    public sealed class MemberService : IMemberService
    {
        private readonly AppDbContext _db;

        public MemberService(AppDbContext db)
        {
            _db = db;
        }

        public async Task<List<MemberResponse>> GetAllAsync(string? search, CancellationToken cancellationToken = default)
        {
            return await Project(
                    ApplySearch(_db.Members.AsNoTracking(), search)
                        .OrderBy(m => m.Id))
                .ToListAsync(cancellationToken);
        }

        public async Task<PagedResponse<MemberResponse>> GetPagedAsync(
            PaginationQuery pagination,
            CancellationToken cancellationToken = default)
        {
            var query = ApplySearch(_db.Members.AsNoTracking(), pagination.Search);

            var totalCount = await query.CountAsync(cancellationToken);

            var items = await Project(
                    query
                        .OrderBy(m => m.Id)
                        .Skip(pagination.Skip)
                        .Take(pagination.PageSize))
                .ToListAsync(cancellationToken);

            return new PagedResponse<MemberResponse>(
                items,
                pagination.Page,
                pagination.PageSize,
                totalCount);
        }

        public async Task<MemberResponse> GetByIdAsync(int id, CancellationToken cancellationToken = default)
        {
            var member = await Project(_db.Members.Where(m => m.Id == id))
                .FirstOrDefaultAsync(cancellationToken);

            if (member == null)
                throw new NotFoundException();

            return member;
        }

        public async Task UpdateAsync(int id, UpdateMemberDto request, int actingMemberId, bool isAdmin, CancellationToken cancellationToken = default)
        {
            if (id != actingMemberId && !isAdmin)
                throw new ForbiddenException("You can only update your own profile.");

            var member = await _db.Members.FindAsync(new object?[] { id }, cancellationToken);

            if (member == null)
                throw new NotFoundException("Member not found");

            member.DuelRank = request.DuelRank;

            await _db.SaveChangesAsync(cancellationToken);
        }

        private static IQueryable<Member> ApplySearch(IQueryable<Member> query, string? search)
        {
            if (string.IsNullOrWhiteSpace(search))
                return query;

            var term = search.Trim();

            return query.Where(m => m.Name.Contains(term));
        }

        private static IQueryable<MemberResponse> Project(IQueryable<Member> query)
        {
            return query.Select(m => new MemberResponse(
                m.Id,
                m.Name,
                m.DuelRank,
                m.ClanId,
                m.ClanName,
                m.ClanRole,
                m.Role,
                m.CreateAt));
        }
    }
}

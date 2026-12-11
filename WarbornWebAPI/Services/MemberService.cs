using Microsoft.EntityFrameworkCore;
using WarbornWebAPI.Common;
using WarbornWebAPI.Data;
using WarbornWebAPI.DTOs;

namespace WarbornWebAPI.Services
{
    public sealed class MemberService : IMemberService
    {
        private readonly AppDbContext _db;

        public MemberService(AppDbContext db)
        {
            _db = db;
        }

        public async Task<List<MemberResponse>> GetAllAsync(CancellationToken cancellationToken = default)
        {
            return await _db.Members
                .Select(m => new MemberResponse(
                    m.Id,
                    m.Name,
                    m.DuelRank,
                    m.ClanId,
                    m.ClanName,
                    m.ClanRole,
                    m.Role,
                    m.CreateAt))
                .ToListAsync(cancellationToken);
        }

        public async Task<ServiceResult<MemberResponse>> GetByIdAsync(int id, CancellationToken cancellationToken = default)
        {
            var member = await _db.Members
                .Where(m => m.Id == id)
                .Select(m => new MemberResponse(
                    m.Id,
                    m.Name,
                    m.DuelRank,
                    m.ClanId,
                    m.ClanName,
                    m.ClanRole,
                    m.Role,
                    m.CreateAt))
                .FirstOrDefaultAsync(cancellationToken);

            if (member == null)
                return ServiceResult<MemberResponse>.Failure(ServiceError.NotFound());

            return ServiceResult<MemberResponse>.Success(member);
        }

        public async Task<ServiceResult> UpdateAsync(int id, UpdateMemberDto request, CancellationToken cancellationToken = default)
        {
            var member = await _db.Members.FindAsync(new object?[] { id }, cancellationToken);

            if (member == null)
                return ServiceResult.Failure(ServiceError.NotFound("Member not found"));

            member.ClanId = request.ClanId;
            member.ClanName = request.ClanName;
            member.DuelRank = request.DuelRank;
            member.ClanRole = request.ClanRole;

            await _db.SaveChangesAsync(cancellationToken);
            return ServiceResult.Success();
        }
    }
}

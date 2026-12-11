using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using MySqlConnector;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using WarbornWebAPI.Common;
using WarbornWebAPI.Common.Exceptions;
using WarbornWebAPI.Data;
using WarbornWebAPI.DTOs;
using WarbornWebAPI.Models;

namespace WarbornWebAPI.Services
{
    public sealed class AuthService : IAuthService
    {
        private readonly AppDbContext _db;
        private readonly IConfiguration _config;

        public AuthService(AppDbContext db, IConfiguration config)
        {
            _db = db;
            _config = config;
        }

        public async Task RegisterAsync(RegisterDto request, CancellationToken cancellationToken = default)
        {
            var email = EmailNormalizer.Normalize(request.Email);

            if (await _db.Members.AnyAsync(
                    m => m.Name == request.Name || m.Email.ToLower() == email,
                    cancellationToken))
            {
                throw new ConflictException("An account with these details already exists.");
            }

            var member = new Member
            {
                Name = request.Name,
                Email = email,
                Password = BCrypt.Net.BCrypt.HashPassword(request.Password),
            };

            _db.Members.Add(member);

            try
            {
                await _db.SaveChangesAsync(cancellationToken);
            }
            catch (DbUpdateException exception) when (IsDuplicateEntry(exception))
            {
                throw new ConflictException("An account with these details already exists.", exception);
            }
        }

        public async Task<LoginResponse> LoginAsync(LoginDto request, CancellationToken cancellationToken = default)
        {
            var email = EmailNormalizer.Normalize(request.Email);
            var member = await _db.Members.FirstOrDefaultAsync(m => m.Email.ToLower() == email, cancellationToken);

            if (member == null)
                throw new UnauthorizedException("Invalid email or password");

            if (!BCrypt.Net.BCrypt.Verify(request.Password, member.Password))
                throw new UnauthorizedException("Invalid email or password");

            var token = GenerateToken(member);

            return new LoginResponse(
                token,
                member.Name,
                member.Role,
                member.DuelRank,
                member.ClanId,
                member.ClanName,
                member.ClanRole,
                member.CreateAt);
        }

        public async Task<CurrentUserResponse> GetCurrentUserAsync(int memberId, CancellationToken cancellationToken = default)
        {
            var member = await _db.Members
                .AsNoTracking()
                .Where(m => m.Id == memberId)
                .Select(m => new CurrentUserResponse(
                    m.Id,
                    m.Name,
                    m.Email,
                    m.Role,
                    m.DuelRank,
                    m.ClanId,
                    m.ClanName,
                    m.ClanRole,
                    m.CreateAt))
                .FirstOrDefaultAsync(cancellationToken);

            if (member == null)
                throw new NotFoundException("Member not found.");

            return member;
        }

        public async Task DeleteAccountAsync(int memberId, CancellationToken cancellationToken = default)
        {
            await using var transaction = await _db.Database.BeginTransactionAsync(cancellationToken);

            var member = await _db.Members.FindAsync(new object?[] { memberId }, cancellationToken);

            if (member == null)
                throw new NotFoundException();

            var ledClans = await _db.Clans
                .Where(c => c.LeaderId == member.Id)
                .ToListAsync(cancellationToken);

            foreach (var clan in ledClans)
            {
                await ClanCascade.RemoveAsync(_db, clan, cancellationToken);
            }

            var joinRequests = await _db.JoinClanRequests
                .Where(j => j.MemberId == member.Id)
                .ToListAsync(cancellationToken);

            _db.JoinClanRequests.RemoveRange(joinRequests);

            // Clan.LeaderId (Restrict) and Member.ClanId (SetNull) form a cycle for EF's
            // delete ordering, so flush clan removal before marking the member deleted.
            await _db.SaveChangesAsync(cancellationToken);

            ClanMembership.Clear(member);
            _db.Members.Remove(member);

            await _db.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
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

        private string GenerateToken(Member member)
        {
            var claims = new[]
            {
                new Claim(ClaimTypes.NameIdentifier, member.Id.ToString()),
                new Claim(ClaimTypes.Name, member.Name),
                new Claim(ClaimTypes.Role, member.Role),
            };

            var key = new SymmetricSecurityKey(
                Encoding.UTF8.GetBytes(_config["Jwt:Key"]!)
            );

            var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

            var token = new JwtSecurityToken(
                issuer: _config["Jwt:Issuer"],
                audience: _config["Jwt:Audience"],
                claims: claims,
                expires: DateTime.UtcNow.AddDays(7),
                signingCredentials: creds
            );

            return new JwtSecurityTokenHandler().WriteToken(token);
        }
    }
}

using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.AspNetCore.Authorization;
using BCrypt.Net;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using WarbornWebAPI.Data;
using WarbornWebAPI.Models;
using WarbornWebAPI.DTOs;

namespace WarbornWebAPI.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class AuthController : ControllerBase
    {
        private readonly AppDbContext _db;
        private readonly IConfiguration _config;

        public AuthController(AppDbContext db, IConfiguration config)
        {
            _db = db;
            _config = config;
        }

        [HttpPost("register")]
        public async Task<IActionResult> Register(RegisterDto request)
        {
            if (await _db.Members.AnyAsync(m => m.Name == request.Name))
                return BadRequest(new { message = "Name already exists." });

            if (await _db.Members.AnyAsync(m => m.Email == request.Email))
                return BadRequest(new { message = "Email already exists." });

            string hashedPassword = BCrypt.Net.BCrypt.HashPassword(request.Password);

            var member = new Member
            {
                Name = request.Name,
                Email = request.Email,
                Password = hashedPassword,
            };

            _db.Members.Add(member);
            await _db.SaveChangesAsync();

            return Ok();
        }

        [HttpPost("login")]
        public async Task<IActionResult> Login(LoginDto request)
        {
            var member = await _db.Members.FirstOrDefaultAsync(m => m.Email == request.Email);

            if (member == null)
                return Unauthorized(new { message = "Invalid email or password" });

            if (!BCrypt.Net.BCrypt.Verify(request.Password, member.Password))
                return Unauthorized(new { message = "Invalid email or password" });

            string token = GenerateToken(member);

            return Ok(new
            {
                token,
                name = member.Name,
                role = member.Role,
                duelRank = member.DuelRank,
                clanId = member.ClanId,
                clanName = member.ClanName,
                clanRole = member.ClanRole,
                createAt = member.CreateAt
            });
        }

        [Authorize]
        [HttpDelete("delete")]
        public async Task<IActionResult> DeleteAccount()
        {
            var idClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;

            if (idClaim == null)
                return Unauthorized();

            var member = await _db.Members.FindAsync(int.Parse(idClaim));

            if (member == null)
                return NotFound();

            _db.Members.Remove(member);
            await _db.SaveChangesAsync();
            return Ok("Account deleted successfully");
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

using System.IdentityModel.Tokens.Jwt;
using System.Net.Http.Headers;
using System.Security.Claims;
using System.Text;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.IdentityModel.Tokens;
using WarbornWebAPI.Common;
using WarbornWebAPI.Data;
using WarbornWebAPI.Models;

namespace WarbornWebAPI.Tests.Infrastructure;

/// <summary>
/// Boots the real API pipeline on a shared SQLite in-memory database. No local
/// MySQL instance or Docker daemon is required, and each test starts from an
/// empty schema via <see cref="ResetDatabaseAsync"/>.
/// </summary>
public sealed class ApiFactory : WebApplicationFactory<Program>
{
    public const string JwtKey = "test-signing-key-that-is-long-enough-for-hmac-sha256";
    public const string JwtIssuer = "warborn-tests";
    public const string JwtAudience = "warborn-tests-client";

    private readonly SqliteConnection _connection = new("Data Source=:memory:");
    private bool _initialized;

    public ApiFactory()
    {
        _connection.Open();
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.UseContentRoot(FindApiProjectPath());

        builder.ConfigureAppConfiguration((_, configuration) =>
        {
            configuration.AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Jwt:Key"] = JwtKey,
                ["Jwt:Issuer"] = JwtIssuer,
                ["Jwt:Audience"] = JwtAudience,
            });
        });

        builder.ConfigureTestServices(services =>
        {
            services.RemoveAll<DbContextOptions<AppDbContext>>();
            services.RemoveAll<IDbContextOptionsConfiguration<AppDbContext>>();
            services.RemoveAll<AppDbContext>();
            services.AddDbContext<AppDbContext>(options => options.UseSqlite(_connection));
        });
    }

    public async Task InitializeAsync()
    {
        if (_initialized)
            return;

        using var client = CreateClient();
        await using var scope = Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        await db.Database.EnsureCreatedAsync();
        _initialized = true;
    }

    public async Task ResetDatabaseAsync()
    {
        await InitializeAsync();

        await using var scope = Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        await db.Database.EnsureDeletedAsync();
        await db.Database.EnsureCreatedAsync();
    }

    public async Task<Member> AddMemberAsync(
        string name,
        string? role = null,
        string password = "Password1!")
    {
        await InitializeAsync();

        await using var scope = Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var member = new Member
        {
            Name = name,
            Email = $"{Slug(name)}@example.test",
            Password = BCrypt.Net.BCrypt.HashPassword(password),
            Role = role ?? MemberRoles.User,
            DuelRank = Ranks.Unranked,
        };

        db.Members.Add(member);
        await db.SaveChangesAsync();
        return member;
    }

    public HttpClient CreateClientFor(Member member)
    {
        var client = CreateClient();
        client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", CreateToken(member));
        return client;
    }

    public static string CreateToken(Member member, TimeSpan? lifetime = null)
    {
        var claims = new[]
        {
            new Claim(ClaimTypes.NameIdentifier, member.Id.ToString()),
            new Claim(ClaimTypes.Name, member.Name),
            new Claim(ClaimTypes.Role, member.Role),
        };

        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(JwtKey));
        var credentials = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);
        var token = new JwtSecurityToken(
            issuer: JwtIssuer,
            audience: JwtAudience,
            claims: claims,
            expires: DateTime.UtcNow.Add(lifetime ?? TimeSpan.FromMinutes(10)),
            signingCredentials: credentials);

        return new JwtSecurityTokenHandler().WriteToken(token);
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);

        if (disposing)
            _connection.Dispose();
    }

    private static string Slug(string value)
    {
        return value.Replace(" ", "-", StringComparison.Ordinal).ToLowerInvariant();
    }

    private static string FindApiProjectPath()
    {
        for (var directory = new DirectoryInfo(AppContext.BaseDirectory); directory != null; directory = directory.Parent)
        {
            var candidate = Path.Combine(directory.FullName, "WarbornWebAPI", "WarbornWebAPI.csproj");

            if (File.Exists(candidate))
                return Path.GetDirectoryName(candidate)!;
        }

        throw new InvalidOperationException("Could not locate the WarbornWebAPI project directory.");
    }
}

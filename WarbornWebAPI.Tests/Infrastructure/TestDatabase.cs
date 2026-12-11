using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using WarbornWebAPI.Data;
using WarbornWebAPI.Models;

namespace WarbornWebAPI.Tests;

/// <summary>
/// A disposable SQLite in-memory database used by service-level tests.
/// SQLite is relational (unlike the EF in-memory provider), so transactions,
/// foreign keys and unique indexes behave like the production database.
/// </summary>
public sealed class TestDatabase : IAsyncDisposable
{
    private readonly SqliteConnection _connection;

    private TestDatabase(SqliteConnection connection, AppDbContext context)
    {
        _connection = connection;
        Context = context;
    }

    public AppDbContext Context { get; }

    public static async Task<TestDatabase> CreateAsync()
    {
        var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();

        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlite(connection)
            .Options;

        var context = new AppDbContext(options);
        await context.Database.EnsureCreatedAsync();

        return new TestDatabase(connection, context);
    }

    public async ValueTask DisposeAsync()
    {
        await Context.DisposeAsync();
        await _connection.DisposeAsync();
    }
}

internal static class TestData
{
    public static Member NewMember(string name, string? role = null)
    {
        return new Member
        {
            Name = name,
            Email = $"{Slug(name)}@example.test",
            Password = BCrypt.Net.BCrypt.HashPassword("Password1!"),
            Role = role ?? WarbornWebAPI.Common.MemberRoles.User,
            DuelRank = WarbornWebAPI.Common.Ranks.Unranked,
        };
    }

    public static Clan NewClan(string name, Member leader)
    {
        return new Clan
        {
            Name = name,
            LeaderId = leader.Id,
            ClanRank = WarbornWebAPI.Common.Ranks.Unranked,
            Description = $"{name} description",
        };
    }

    public static string Slug(string value)
    {
        return value.Replace(" ", "-", StringComparison.Ordinal).ToLowerInvariant();
    }
}

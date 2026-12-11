using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using WarbornWebAPI.Common;
using WarbornWebAPI.Common.Exceptions;
using WarbornWebAPI.Data;
using WarbornWebAPI.DTOs;
using WarbornWebAPI.Models;
using WarbornWebAPI.Services;

namespace WarbornWebAPI.Tests.Services;

public class AuthServiceTests
{
    [Fact]
    public async Task RegisterAsync_NormalizesEmailAndStoresBcryptHash()
    {
        await using var database = await TestDatabase.CreateAsync();
        var service = CreateService(database.Context);

        await service.RegisterAsync(new RegisterDto
        {
            Name = "Alice",
            Email = "  ALICE@Example.Test ",
            Password = "Password1!",
        });

        var member = await database.Context.Members.SingleAsync();

        Assert.Equal("Alice", member.Name);
        Assert.Equal("alice@example.test", member.Email);
        Assert.NotEqual("Password1!", member.Password);
        Assert.True(BCrypt.Net.BCrypt.Verify("Password1!", member.Password));
        Assert.Equal(MemberRoles.User, member.Role);
        Assert.Equal(Ranks.Unranked, member.DuelRank);
    }

    [Fact]
    public async Task RegisterAsync_DuplicateNameOrEmail_ThrowsGenericConflict()
    {
        await using var database = await TestDatabase.CreateAsync();
        var service = CreateService(database.Context);

        await service.RegisterAsync(new RegisterDto
        {
            Name = "Alice",
            Email = "alice@example.test",
            Password = "Password1!",
        });

        var nameConflict = await Assert.ThrowsAsync<ConflictException>(
            () => service.RegisterAsync(new RegisterDto
            {
                Name = "Alice",
                Email = "other@example.test",
                Password = "Password1!",
            }));

        var emailConflict = await Assert.ThrowsAsync<ConflictException>(
            () => service.RegisterAsync(new RegisterDto
            {
                Name = "Bob",
                Email = "ALICE@example.test",
                Password = "Password1!",
            }));

        Assert.Equal("An account with these details already exists.", nameConflict.Message);
        Assert.Equal(nameConflict.Message, emailConflict.Message);
    }

    [Fact]
    public async Task LoginAsync_WithValidCredentials_ReturnsTokenAndProfile()
    {
        await using var database = await TestDatabase.CreateAsync();
        var service = CreateService(database.Context);

        await service.RegisterAsync(new RegisterDto
        {
            Name = "Alice",
            Email = "alice@example.test",
            Password = "Password1!",
        });

        var response = await service.LoginAsync(new LoginDto
        {
            Email = "ALICE@example.test",
            Password = "Password1!",
        });

        Assert.False(string.IsNullOrWhiteSpace(response.Token));
        Assert.Equal(3, response.Token.Split('.').Length);
        Assert.Equal("Alice", response.Name);
        Assert.Null(response.ClanId);
    }

    [Fact]
    public async Task LoginAsync_UnknownEmailAndWrongPassword_ReturnSameMessage()
    {
        await using var database = await TestDatabase.CreateAsync();
        var service = CreateService(database.Context);

        await service.RegisterAsync(new RegisterDto
        {
            Name = "Alice",
            Email = "alice@example.test",
            Password = "Password1!",
        });

        var unknown = await Assert.ThrowsAsync<UnauthorizedException>(
            () => service.LoginAsync(new LoginDto
            {
                Email = "nobody@example.test",
                Password = "Password1!",
            }));

        var wrongPassword = await Assert.ThrowsAsync<UnauthorizedException>(
            () => service.LoginAsync(new LoginDto
            {
                Email = "alice@example.test",
                Password = "WrongPassword1!",
            }));

        Assert.Equal("Invalid email or password", unknown.Message);
        Assert.Equal(unknown.Message, wrongPassword.Message);
    }

    [Fact]
    public async Task DeleteAccountAsync_AsLeader_DisbandsClanAndDeletesRequests()
    {
        await using var database = await TestDatabase.CreateAsync();
        var db = database.Context;
        var service = CreateService(db);
        var leader = await AddMemberAsync(db, "Alice");
        var clan = await AddClanAsync(db, leader, "Iron Wolves");

        var applicant = await AddMemberAsync(db, "Bob");
        db.JoinClanRequests.Add(new JoinClanRequest { ClanId = clan.Id, MemberId = applicant.Id });
        await db.SaveChangesAsync();

        await service.DeleteAccountAsync(leader.Id);

        db.ChangeTracker.Clear();
        Assert.False(await db.Members.AnyAsync(m => m.Id == leader.Id));
        Assert.False(await db.Clans.AnyAsync(c => c.Id == clan.Id));
        Assert.False(await db.JoinClanRequests.AnyAsync(j => j.ClanId == clan.Id));

        var storedApplicant = await db.Members.SingleAsync(m => m.Id == applicant.Id);
        Assert.Null(storedApplicant.ClanId);
    }

    [Fact]
    public async Task GetCurrentUserAsync_ReturnsPrivateProfile()
    {
        await using var database = await TestDatabase.CreateAsync();
        var service = CreateService(database.Context);
        var member = await AddMemberAsync(database.Context, "Alice");

        var response = await service.GetCurrentUserAsync(member.Id);

        Assert.Equal(member.Id, response.Id);
        Assert.Equal(member.Email, response.Email);
        Assert.Equal(MemberRoles.User, response.Role);
    }

    [Fact]
    public async Task GetCurrentUserAsync_WhenMemberDoesNotExist_ThrowsNotFound()
    {
        await using var database = await TestDatabase.CreateAsync();
        var service = CreateService(database.Context);

        await Assert.ThrowsAsync<NotFoundException>(() => service.GetCurrentUserAsync(999));
    }

    private static AuthService CreateService(AppDbContext db)
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Jwt:Key"] = "test-signing-key-that-is-long-enough-for-hmac-sha256",
                ["Jwt:Issuer"] = "warborn-tests",
                ["Jwt:Audience"] = "warborn-tests-client",
            })
            .Build();

        return new AuthService(db, configuration);
    }

    private static async Task<Member> AddMemberAsync(AppDbContext db, string name)
    {
        var member = TestData.NewMember(name);
        db.Members.Add(member);
        await db.SaveChangesAsync();
        return member;
    }

    private static async Task<Clan> AddClanAsync(AppDbContext db, Member leader, string name)
    {
        var clan = TestData.NewClan(name, leader);
        db.Clans.Add(clan);
        await db.SaveChangesAsync();

        ClanMembership.Join(leader, clan, ClanRoles.Leader);
        await db.SaveChangesAsync();
        return clan;
    }
}

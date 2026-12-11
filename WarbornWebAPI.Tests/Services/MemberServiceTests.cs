using Microsoft.EntityFrameworkCore;
using WarbornWebAPI.Common;
using WarbornWebAPI.Common.Exceptions;
using WarbornWebAPI.Data;
using WarbornWebAPI.DTOs;
using WarbornWebAPI.Models;
using WarbornWebAPI.Services;

namespace WarbornWebAPI.Tests.Services;

public class MemberServiceTests
{
    [Fact]
    public async Task GetPagedAsync_AppliesSearchAndPagination()
    {
        await using var database = await TestDatabase.CreateAsync();
        var db = database.Context;
        db.Members.AddRange(
            NewMember("Alice"),
            NewMember("Alicia"),
            NewMember("Bob"));
        await db.SaveChangesAsync();

        var service = new MemberService(db);
        var page = await service.GetPagedAsync(PaginationQuery.FromQuery(1, 1, "Ali"));

        Assert.Equal(2, page.TotalCount);
        Assert.Equal(1, page.Page);
        Assert.Equal(1, page.PageSize);
        Assert.Single(page.Items);
        Assert.StartsWith("Ali", page.Items[0].Name, StringComparison.Ordinal);
    }

    [Fact]
    public async Task GetByIdAsync_WhenMissing_ThrowsNotFound()
    {
        await using var database = await TestDatabase.CreateAsync();
        var service = new MemberService(database.Context);

        await Assert.ThrowsAsync<NotFoundException>(() => service.GetByIdAsync(42));
    }

    [Fact]
    public async Task UpdateAsync_AsSelf_ChangesOnlyDuelRank()
    {
        await using var database = await TestDatabase.CreateAsync();
        var db = database.Context;
        var member = await AddMemberAsync(db, "Alice");

        var service = new MemberService(db);
        await service.UpdateAsync(
            member.Id,
            new UpdateMemberDto { DuelRank = "Veteran" },
            actingMemberId: member.Id,
            isAdmin: false);

        db.ChangeTracker.Clear();
        var stored = await db.Members.SingleAsync(m => m.Id == member.Id);
        Assert.Equal("Veteran", stored.DuelRank);
        Assert.Equal("Alice", stored.Name);
        Assert.Null(stored.ClanId);
    }

    [Fact]
    public async Task UpdateAsync_AsOtherUser_ThrowsForbidden()
    {
        await using var database = await TestDatabase.CreateAsync();
        var db = database.Context;
        var member = await AddMemberAsync(db, "Alice");
        var other = await AddMemberAsync(db, "Bob");

        var service = new MemberService(db);

        await Assert.ThrowsAsync<ForbiddenException>(
            () => service.UpdateAsync(
                member.Id,
                new UpdateMemberDto { DuelRank = "Veteran" },
                actingMemberId: other.Id,
                isAdmin: false));
    }

    [Fact]
    public async Task UpdateAsync_AsAdmin_CanUpdateAnotherMember()
    {
        await using var database = await TestDatabase.CreateAsync();
        var db = database.Context;
        var member = await AddMemberAsync(db, "Alice");
        var admin = await AddMemberAsync(db, "Root", MemberRoles.Admin);

        var service = new MemberService(db);
        await service.UpdateAsync(
            member.Id,
            new UpdateMemberDto { DuelRank = "Champion" },
            actingMemberId: admin.Id,
            isAdmin: true);

        db.ChangeTracker.Clear();
        var stored = await db.Members.SingleAsync(m => m.Id == member.Id);
        Assert.Equal("Champion", stored.DuelRank);
    }

    private static Member NewMember(string name)
    {
        return new Member
        {
            Name = name,
            Email = $"{name.ToLowerInvariant()}@example.test",
            Password = "not-used",
        };
    }

    private static async Task<Member> AddMemberAsync(AppDbContext db, string name, string role = MemberRoles.User)
    {
        var member = TestData.NewMember(name, role);
        db.Members.Add(member);
        await db.SaveChangesAsync();
        return member;
    }
}

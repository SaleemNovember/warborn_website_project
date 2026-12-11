using Microsoft.EntityFrameworkCore;
using WarbornWebAPI.Common;
using WarbornWebAPI.Common.Exceptions;
using WarbornWebAPI.Data;
using WarbornWebAPI.Models;
using WarbornWebAPI.Services;

namespace WarbornWebAPI.Tests.Services;

public class ClanServiceTests
{
    [Fact]
    public async Task CreateAsync_AsClanlessMember_CreatesClanAndLeaderMembership()
    {
        await using var database = await TestDatabase.CreateAsync();
        var db = database.Context;
        var member = await AddMemberAsync(db, "Alice");

        var service = new ClanService(db);
        var response = await service.CreateAsync(member.Id, new DTOs.CreateClanDto
        {
            Name = "Iron Wolves",
            Description = "A test clan",
        });

        Assert.Equal("Iron Wolves", response.Name);
        Assert.Equal(member.Id, response.LeaderId);

        db.ChangeTracker.Clear();
        var storedMember = await db.Members.SingleAsync(m => m.Id == member.Id);
        var storedClan = await db.Clans.SingleAsync(c => c.Id == response.Id);

        Assert.Equal(storedClan.Id, storedMember.ClanId);
        Assert.Equal("Iron Wolves", storedMember.ClanName);
        Assert.Equal(ClanRoles.Leader, storedMember.ClanRole);
        Assert.Equal(member.Id, storedClan.LeaderId);
    }

    [Fact]
    public async Task CreateAsync_WhenMemberAlreadyHasClan_ThrowsBadRequest()
    {
        await using var database = await TestDatabase.CreateAsync();
        var db = database.Context;
        var leader = await AddMemberAsync(db, "Alice");
        await AddClanAsync(db, leader, "Existing Clan");

        var service = new ClanService(db);

        var exception = await Assert.ThrowsAsync<BadRequestException>(
            () => service.CreateAsync(leader.Id, new DTOs.CreateClanDto { Name = "Second Clan" }));

        Assert.Contains("already in a clan", exception.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task CreateAsync_WhenClanNameExists_ThrowsBadRequest()
    {
        await using var database = await TestDatabase.CreateAsync();
        var db = database.Context;
        var leader = await AddMemberAsync(db, "Alice");
        await AddClanAsync(db, leader, "Iron Wolves");

        var other = await AddMemberAsync(db, "Bob");
        var service = new ClanService(db);

        var exception = await Assert.ThrowsAsync<BadRequestException>(
            () => service.CreateAsync(other.Id, new DTOs.CreateClanDto { Name = "Iron Wolves" }));

        Assert.Contains("name already exists", exception.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task JoinAsync_CreatesPendingRequest_AndRejectsDuplicate()
    {
        await using var database = await TestDatabase.CreateAsync();
        var db = database.Context;
        var leader = await AddMemberAsync(db, "Alice");
        var clan = await AddClanAsync(db, leader, "Iron Wolves");
        var applicant = await AddMemberAsync(db, "Bob");

        var service = new ClanService(db);
        await service.JoinAsync(applicant.Id, clan.Id);

        var request = await db.JoinClanRequests.SingleAsync();
        Assert.Equal(applicant.Id, request.MemberId);
        Assert.Equal(JoinRequestStatuses.Pending, request.Status);

        var exception = await Assert.ThrowsAsync<BadRequestException>(
            () => service.JoinAsync(applicant.Id, clan.Id));

        Assert.Contains("pending", exception.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task AcceptMemberAsync_AddsMemberAndRejectsOtherPendingRequests()
    {
        await using var database = await TestDatabase.CreateAsync();
        var db = database.Context;
        var leader = await AddMemberAsync(db, "Alice");
        var firstClan = await AddClanAsync(db, leader, "Iron Wolves");

        var otherLeader = await AddMemberAsync(db, "Carol");
        var secondClan = await AddClanAsync(db, otherLeader, "Storm Riders");

        var applicant = await AddMemberAsync(db, "Bob");
        db.JoinClanRequests.AddRange(
            new JoinClanRequest { ClanId = firstClan.Id, MemberId = applicant.Id },
            new JoinClanRequest { ClanId = secondClan.Id, MemberId = applicant.Id });
        await db.SaveChangesAsync();

        var service = new ClanService(db);
        await service.AcceptMemberAsync(leader.Id, firstClan.Id, applicant.Id);

        db.ChangeTracker.Clear();
        var storedApplicant = await db.Members.SingleAsync(m => m.Id == applicant.Id);
        Assert.Equal(firstClan.Id, storedApplicant.ClanId);
        Assert.Equal("Iron Wolves", storedApplicant.ClanName);
        Assert.Equal(ClanRoles.Militia, storedApplicant.ClanRole);

        var requests = await db.JoinClanRequests.OrderBy(j => j.ClanId).ToListAsync();
        Assert.Equal(JoinRequestStatuses.Accepted, requests.Single(r => r.ClanId == firstClan.Id).Status);
        Assert.Equal(JoinRequestStatuses.Rejected, requests.Single(r => r.ClanId == secondClan.Id).Status);
    }

    [Fact]
    public async Task AcceptMemberAsync_WhenTargetAlreadyInClan_ThrowsConflict()
    {
        await using var database = await TestDatabase.CreateAsync();
        var db = database.Context;
        var leader = await AddMemberAsync(db, "Alice");
        var clan = await AddClanAsync(db, leader, "Iron Wolves");

        var otherLeader = await AddMemberAsync(db, "Carol");
        var otherClan = await AddClanAsync(db, otherLeader, "Storm Riders");

        var applicant = await AddMemberAsync(db, "Bob");
        db.JoinClanRequests.Add(new JoinClanRequest { ClanId = clan.Id, MemberId = applicant.Id });
        await db.SaveChangesAsync();

        applicant.ClanId = otherClan.Id;
        applicant.ClanName = otherClan.Name;
        applicant.ClanRole = ClanRoles.Militia;
        await db.SaveChangesAsync();

        var service = new ClanService(db);

        await Assert.ThrowsAsync<ConflictException>(
            () => service.AcceptMemberAsync(leader.Id, clan.Id, applicant.Id));
    }

    [Fact]
    public async Task AcceptMemberAsync_AsNonLeader_ThrowsForbidden()
    {
        await using var database = await TestDatabase.CreateAsync();
        var db = database.Context;
        var leader = await AddMemberAsync(db, "Alice");
        var clan = await AddClanAsync(db, leader, "Iron Wolves");
        var militia = await AddMemberAsync(db, "Bob");
        JoinMember(db, militia, clan, ClanRoles.Militia);
        await db.SaveChangesAsync();

        var applicant = await AddMemberAsync(db, "Carol");
        db.JoinClanRequests.Add(new JoinClanRequest { ClanId = clan.Id, MemberId = applicant.Id });
        await db.SaveChangesAsync();

        var service = new ClanService(db);

        await Assert.ThrowsAsync<ForbiddenException>(
            () => service.AcceptMemberAsync(militia.Id, clan.Id, applicant.Id));
    }

    [Fact]
    public async Task RejectMemberAsync_MarksRequestRejected_WithoutChangingMembership()
    {
        await using var database = await TestDatabase.CreateAsync();
        var db = database.Context;
        var leader = await AddMemberAsync(db, "Alice");
        var clan = await AddClanAsync(db, leader, "Iron Wolves");
        var applicant = await AddMemberAsync(db, "Bob");

        var request = new JoinClanRequest { ClanId = clan.Id, MemberId = applicant.Id };
        db.JoinClanRequests.Add(request);
        await db.SaveChangesAsync();

        var service = new ClanService(db);
        await service.RejectMemberAsync(leader.Id, clan.Id, applicant.Id);

        db.ChangeTracker.Clear();
        var storedRequest = await db.JoinClanRequests.SingleAsync();
        var storedApplicant = await db.Members.SingleAsync(m => m.Id == applicant.Id);

        Assert.Equal(JoinRequestStatuses.Rejected, storedRequest.Status);
        Assert.Null(storedApplicant.ClanId);
        Assert.Null(storedApplicant.ClanName);
        Assert.Equal(string.Empty, storedApplicant.ClanRole);
    }

    [Fact]
    public async Task RejectMemberAsync_AsNonLeader_ThrowsForbidden()
    {
        await using var database = await TestDatabase.CreateAsync();
        var db = database.Context;
        var leader = await AddMemberAsync(db, "Alice");
        var clan = await AddClanAsync(db, leader, "Iron Wolves");
        var militia = await AddMemberAsync(db, "Bob");
        JoinMember(db, militia, clan, ClanRoles.Militia);
        var applicant = await AddMemberAsync(db, "Carol");
        db.JoinClanRequests.Add(new JoinClanRequest { ClanId = clan.Id, MemberId = applicant.Id });
        await db.SaveChangesAsync();

        var service = new ClanService(db);

        await Assert.ThrowsAsync<ForbiddenException>(
            () => service.RejectMemberAsync(militia.Id, clan.Id, applicant.Id));
    }

    [Fact]
    public async Task KickMemberAsync_AsNonLeader_ThrowsForbidden()
    {
        await using var database = await TestDatabase.CreateAsync();
        var db = database.Context;
        var leader = await AddMemberAsync(db, "Alice");
        var clan = await AddClanAsync(db, leader, "Iron Wolves");
        var militia = await AddMemberAsync(db, "Bob");
        JoinMember(db, militia, clan, ClanRoles.Militia);
        await db.SaveChangesAsync();

        var service = new ClanService(db);

        await Assert.ThrowsAsync<ForbiddenException>(
            () => service.KickMemberAsync(militia.Id, clan.Id, leader.Id));
    }

    [Fact]
    public async Task KickMemberAsync_ClearsAllClanFields()
    {
        await using var database = await TestDatabase.CreateAsync();
        var db = database.Context;
        var leader = await AddMemberAsync(db, "Alice");
        var clan = await AddClanAsync(db, leader, "Iron Wolves");
        var militia = await AddMemberAsync(db, "Bob");
        JoinMember(db, militia, clan, ClanRoles.Militia);
        await db.SaveChangesAsync();

        var service = new ClanService(db);
        await service.KickMemberAsync(leader.Id, clan.Id, militia.Id);

        db.ChangeTracker.Clear();
        var stored = await db.Members.SingleAsync(m => m.Id == militia.Id);
        Assert.Null(stored.ClanId);
        Assert.Null(stored.ClanName);
        Assert.Equal(string.Empty, stored.ClanRole);
    }

    [Fact]
    public async Task LeaveAsync_AsLeader_ThrowsBadRequest()
    {
        await using var database = await TestDatabase.CreateAsync();
        var db = database.Context;
        var leader = await AddMemberAsync(db, "Alice");
        var clan = await AddClanAsync(db, leader, "Iron Wolves");

        var service = new ClanService(db);

        var exception = await Assert.ThrowsAsync<BadRequestException>(
            () => service.LeaveAsync(leader.Id, clan.Id));

        Assert.Contains("leader", exception.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task LeaveAsync_AsMilitia_ClearsAllClanFields()
    {
        await using var database = await TestDatabase.CreateAsync();
        var db = database.Context;
        var leader = await AddMemberAsync(db, "Alice");
        var clan = await AddClanAsync(db, leader, "Iron Wolves");
        var militia = await AddMemberAsync(db, "Bob");
        JoinMember(db, militia, clan, ClanRoles.Militia);
        await db.SaveChangesAsync();

        var service = new ClanService(db);
        await service.LeaveAsync(militia.Id, clan.Id);

        db.ChangeTracker.Clear();
        var stored = await db.Members.SingleAsync(m => m.Id == militia.Id);
        Assert.Null(stored.ClanId);
        Assert.Null(stored.ClanName);
        Assert.Equal(string.Empty, stored.ClanRole);
    }

    [Fact]
    public async Task TransferLeadershipAsync_SwapsRolesAndUpdatesLeaderId()
    {
        await using var database = await TestDatabase.CreateAsync();
        var db = database.Context;
        var leader = await AddMemberAsync(db, "Alice");
        var clan = await AddClanAsync(db, leader, "Iron Wolves");
        var militia = await AddMemberAsync(db, "Bob");
        JoinMember(db, militia, clan, ClanRoles.Militia);
        await db.SaveChangesAsync();

        var service = new ClanService(db);
        await service.TransferLeadershipAsync(leader.Id, clan.Id, militia.Id);

        db.ChangeTracker.Clear();
        var storedClan = await db.Clans.SingleAsync(c => c.Id == clan.Id);
        var formerLeader = await db.Members.SingleAsync(m => m.Id == leader.Id);
        var newLeader = await db.Members.SingleAsync(m => m.Id == militia.Id);

        Assert.Equal(militia.Id, storedClan.LeaderId);
        Assert.Equal(ClanRoles.Militia, formerLeader.ClanRole);
        Assert.Equal(ClanRoles.Leader, newLeader.ClanRole);
    }

    [Fact]
    public async Task DisbandAsync_ClearsMembersAndRemovesRequestsAndClan()
    {
        await using var database = await TestDatabase.CreateAsync();
        var db = database.Context;
        var leader = await AddMemberAsync(db, "Alice");
        var clan = await AddClanAsync(db, leader, "Iron Wolves");
        var militia = await AddMemberAsync(db, "Bob");
        JoinMember(db, militia, clan, ClanRoles.Militia);
        var applicant = await AddMemberAsync(db, "Carol");
        db.JoinClanRequests.Add(new JoinClanRequest { ClanId = clan.Id, MemberId = applicant.Id });
        await db.SaveChangesAsync();

        var service = new ClanService(db);
        await service.DisbandAsync(leader.Id, clan.Id);

        db.ChangeTracker.Clear();
        Assert.False(await db.Clans.AnyAsync(c => c.Id == clan.Id));
        Assert.False(await db.JoinClanRequests.AnyAsync(j => j.ClanId == clan.Id));

        var members = await db.Members.Where(m => m.Id == leader.Id || m.Id == militia.Id).ToListAsync();
        Assert.All(members, member =>
        {
            Assert.Null(member.ClanId);
            Assert.Null(member.ClanName);
            Assert.Equal(string.Empty, member.ClanRole);
        });
    }

    [Fact]
    public async Task GetPendingJoinRequestsAsync_ReturnsOnlyPendingForLeader()
    {
        await using var database = await TestDatabase.CreateAsync();
        var db = database.Context;
        var leader = await AddMemberAsync(db, "Alice");
        var clan = await AddClanAsync(db, leader, "Iron Wolves");
        var pending = await AddMemberAsync(db, "Bob");
        var rejected = await AddMemberAsync(db, "Carol");

        db.JoinClanRequests.AddRange(
            new JoinClanRequest { ClanId = clan.Id, MemberId = pending.Id },
            new JoinClanRequest
            {
                ClanId = clan.Id,
                MemberId = rejected.Id,
                Status = JoinRequestStatuses.Rejected,
            });
        await db.SaveChangesAsync();

        var service = new ClanService(db);
        var requests = await service.GetPendingJoinRequestsAsync(leader.Id, clan.Id);

        var request = Assert.Single(requests);
        Assert.Equal(pending.Id, request.MemberId);
        Assert.Equal("Bob", request.MemberName);
    }

    [Fact]
    public async Task GetPendingJoinRequestsAsync_AsNonLeader_ThrowsForbidden()
    {
        await using var database = await TestDatabase.CreateAsync();
        var db = database.Context;
        var leader = await AddMemberAsync(db, "Alice");
        var clan = await AddClanAsync(db, leader, "Iron Wolves");
        var militia = await AddMemberAsync(db, "Bob");
        JoinMember(db, militia, clan, ClanRoles.Militia);
        await db.SaveChangesAsync();

        var service = new ClanService(db);

        await Assert.ThrowsAsync<ForbiddenException>(
            () => service.GetPendingJoinRequestsAsync(militia.Id, clan.Id));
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

    private static void JoinMember(AppDbContext db, Member member, Clan clan, string role)
    {
        ClanMembership.Join(member, clan, role);
    }
}

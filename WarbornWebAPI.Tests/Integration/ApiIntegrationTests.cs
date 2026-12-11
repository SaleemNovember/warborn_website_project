using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using WarbornWebAPI.Common;
using WarbornWebAPI.Data;
using WarbornWebAPI.Models;
using WarbornWebAPI.Tests.Infrastructure;

namespace WarbornWebAPI.Tests.Integration;

public class ApiIntegrationTests : IClassFixture<ApiFactory>
{
    private readonly ApiFactory _factory;

    public ApiIntegrationTests(ApiFactory factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task Register_ValidPayload_ReturnsOkAndStoresBcryptHash()
    {
        await _factory.ResetDatabaseAsync();
        using var client = _factory.CreateClient();

        var response = await client.PostAsJsonAsync("/api/auth/register", new
        {
            name = "Alice",
            email = "  ALICE@Example.Test ",
            password = "Password1!",
        });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        await using var scope = _factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var member = await db.Members.SingleAsync();

        Assert.Equal("alice@example.test", member.Email);
        Assert.NotEqual("Password1!", member.Password);
        Assert.True(BCrypt.Net.BCrypt.Verify("Password1!", member.Password));
    }

    [Fact]
    public async Task Register_DuplicateDetails_ReturnsConflictProblemDetails()
    {
        await _factory.ResetDatabaseAsync();
        using var client = _factory.CreateClient();

        var first = await client.PostAsJsonAsync("/api/auth/register", new
        {
            name = "Dupe",
            email = "dupe@example.test",
            password = "Password1!",
        });
        var duplicateName = await client.PostAsJsonAsync("/api/auth/register", new
        {
            name = "Dupe",
            email = "other@example.test",
            password = "Password1!",
        });
        var duplicateEmail = await client.PostAsJsonAsync("/api/auth/register", new
        {
            name = "Someone else",
            email = "  DUPE@Example.Test ",
            password = "Password1!",
        });

        Assert.Equal(HttpStatusCode.OK, first.StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, duplicateName.StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, duplicateEmail.StatusCode);
        Assert.Contains("application/problem+json", duplicateName.Content.Headers.ContentType?.MediaType ?? "");
        Assert.Contains("application/problem+json", duplicateEmail.Content.Headers.ContentType?.MediaType ?? "");

        using var nameBody = JsonDocument.Parse(await duplicateName.Content.ReadAsStringAsync());
        using var emailBody = JsonDocument.Parse(await duplicateEmail.Content.ReadAsStringAsync());
        var nameDetail = nameBody.RootElement.GetProperty("detail").GetString();
        var emailDetail = emailBody.RootElement.GetProperty("detail").GetString();

        Assert.Equal("An account with these details already exists.", nameDetail);
        Assert.Equal(nameDetail, emailDetail);
    }

    [Fact]
    public async Task Register_WeakPassword_ReturnsValidationProblem()
    {
        await _factory.ResetDatabaseAsync();
        using var client = _factory.CreateClient();

        var response = await client.PostAsJsonAsync("/api/auth/register", new
        {
            name = "Weak",
            email = "weak@example.test",
            password = "short",
        });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Contains("application/problem+json", response.Content.Headers.ContentType?.MediaType ?? "");

        var body = await response.Content.ReadAsStringAsync();
        Assert.Contains("Password", body, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task Login_ValidCredentials_ReturnsToken_AndWrongPasswordReturnsUnauthorized()
    {
        await _factory.ResetDatabaseAsync();
        await _factory.AddMemberAsync("Alice");
        using var client = _factory.CreateClient();

        var valid = await client.PostAsJsonAsync("/api/auth/login", new
        {
            email = "alice@example.test",
            password = "Password1!",
        });
        var invalid = await client.PostAsJsonAsync("/api/auth/login", new
        {
            email = "alice@example.test",
            password = "WrongPassword1!",
        });

        Assert.Equal(HttpStatusCode.OK, valid.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, invalid.StatusCode);

        using var body = JsonDocument.Parse(await valid.Content.ReadAsStringAsync());
        var token = body.RootElement.GetProperty("token").GetString();
        Assert.False(string.IsNullOrWhiteSpace(token));
        Assert.Equal(3, token!.Split('.').Length);
    }

    [Fact]
    public async Task CurrentUser_RequiresAuthentication_AndReturnsProfileWithToken()
    {
        await _factory.ResetDatabaseAsync();
        var member = await _factory.AddMemberAsync("Alice");

        using var anonymous = _factory.CreateClient();
        using var authenticated = _factory.CreateClientFor(member);

        var unauthorized = await anonymous.GetAsync("/api/auth/me");
        var authorized = await authenticated.GetAsync("/api/auth/me");

        Assert.Equal(HttpStatusCode.Unauthorized, unauthorized.StatusCode);
        Assert.Equal(HttpStatusCode.OK, authorized.StatusCode);

        using var body = JsonDocument.Parse(await authorized.Content.ReadAsStringAsync());
        Assert.Equal(member.Id, body.RootElement.GetProperty("id").GetInt32());
        Assert.Equal("Alice", body.RootElement.GetProperty("name").GetString());
        Assert.Equal(MemberRoles.User, body.RootElement.GetProperty("role").GetString());
    }

    [Fact]
    public async Task MemberUpdate_IsForbiddenForOtherUsers_AndAllowedForSelfAndAdmins()
    {
        await _factory.ResetDatabaseAsync();
        var alice = await _factory.AddMemberAsync("Alice");
        var bob = await _factory.AddMemberAsync("Bob");
        var admin = await _factory.AddMemberAsync("Root", MemberRoles.Admin);

        using var aliceClient = _factory.CreateClientFor(alice);
        using var adminClient = _factory.CreateClientFor(admin);

        var crossUser = await aliceClient.PutAsJsonAsync($"/api/members/{bob.Id}", new { duelRank = "Veteran" });
        var self = await aliceClient.PutAsJsonAsync($"/api/members/{alice.Id}", new { duelRank = "Veteran" });
        var byAdmin = await adminClient.PutAsJsonAsync($"/api/members/{bob.Id}", new { duelRank = "Champion" });

        Assert.Equal(HttpStatusCode.Forbidden, crossUser.StatusCode);
        Assert.Equal(HttpStatusCode.OK, self.StatusCode);
        Assert.Equal(HttpStatusCode.OK, byAdmin.StatusCode);

        await using var scope = _factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        Assert.Equal("Veteran", (await db.Members.SingleAsync(m => m.Id == alice.Id)).DuelRank);
        Assert.Equal("Champion", (await db.Members.SingleAsync(m => m.Id == bob.Id)).DuelRank);
    }

    [Fact]
    public async Task JoinRequests_AreOnlyVisibleToTheClanLeader()
    {
        await _factory.ResetDatabaseAsync();
        var leader = await _factory.AddMemberAsync("Alice");
        var applicant = await _factory.AddMemberAsync("Bob");

        using var leaderClient = _factory.CreateClientFor(leader);
        using var applicantClient = _factory.CreateClientFor(applicant);

        var create = await leaderClient.PostAsJsonAsync("/api/clans/create", new
        {
            name = "Iron Wolves",
            description = "Test clan",
        });
        var clanId = await ReadIdAsync(create);

        await applicantClient.PostAsync($"/api/clans/{clanId}/join", null);

        var asApplicant = await applicantClient.GetAsync($"/api/clans/{clanId}/join-requests");
        var asLeader = await leaderClient.GetAsync($"/api/clans/{clanId}/join-requests");

        Assert.Equal(HttpStatusCode.Forbidden, asApplicant.StatusCode);
        Assert.Equal(HttpStatusCode.OK, asLeader.StatusCode);

        using var body = JsonDocument.Parse(await asLeader.Content.ReadAsStringAsync());
        var request = Assert.Single(body.RootElement.EnumerateArray().ToList());
        Assert.Equal(applicant.Id, request.GetProperty("memberId").GetInt32());
        Assert.Equal("Bob", request.GetProperty("memberName").GetString());
    }

    [Fact]
    public async Task ClanLifecycle_CreateJoinAcceptListAndDisband()
    {
        await _factory.ResetDatabaseAsync();
        var leader = await _factory.AddMemberAsync("Alice");
        var applicant = await _factory.AddMemberAsync("Bob");

        using var leaderClient = _factory.CreateClientFor(leader);
        using var applicantClient = _factory.CreateClientFor(applicant);
        using var anonymous = _factory.CreateClient();

        var create = await leaderClient.PostAsJsonAsync("/api/clans/create", new
        {
            name = "Iron Wolves",
            description = "Test clan",
        });
        Assert.Equal(HttpStatusCode.OK, create.StatusCode);
        var clanId = await ReadIdAsync(create);

        var join = await applicantClient.PostAsync($"/api/clans/{clanId}/join", null);
        var duplicateJoin = await applicantClient.PostAsync($"/api/clans/{clanId}/join", null);
        Assert.Equal(HttpStatusCode.OK, join.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, duplicateJoin.StatusCode);

        var accept = await leaderClient.PostAsync($"/api/clans/{clanId}/accept/{applicant.Id}", null);
        Assert.Equal(HttpStatusCode.OK, accept.StatusCode);

        var members = await anonymous.GetAsync($"/api/clans/{clanId}/members");
        Assert.Equal(HttpStatusCode.OK, members.StatusCode);

        using (var body = JsonDocument.Parse(await members.Content.ReadAsStringAsync()))
        {
            var membersArray = body.RootElement.EnumerateArray().ToList();
            Assert.Equal(2, membersArray.Count);

            var applicantRow = membersArray.Single(m => m.GetProperty("name").GetString() == "Bob");
            Assert.Equal("Militia", applicantRow.GetProperty("clanRole").GetString());
        }

        var disband = await leaderClient.DeleteAsync($"/api/clans/{clanId}");
        Assert.Equal(HttpStatusCode.OK, disband.StatusCode);

        await using var scope = _factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        Assert.False(await db.Clans.AnyAsync(c => c.Id == clanId));
        Assert.False(await db.JoinClanRequests.AnyAsync(j => j.ClanId == clanId));

        var storedApplicant = await db.Members.SingleAsync(m => m.Id == applicant.Id);
        Assert.Null(storedApplicant.ClanId);
        Assert.Null(storedApplicant.ClanName);
        Assert.Equal(string.Empty, storedApplicant.ClanRole);
    }

    [Fact]
    public async Task AuthEndpoints_RateLimitTheSixthAttempt()
    {
        await _factory.ResetDatabaseAsync();
        using var client = _factory.CreateClient();

        var email = $"rate-limit-{Guid.NewGuid():N}@example.test";
        HttpResponseMessage? response = null;

        for (var attempt = 0; attempt < 5; attempt++)
        {
            response = await client.PostAsJsonAsync("/api/auth/login", new
            {
                email,
                password = "WrongPassword1!",
            });
            Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        }

        var limited = await client.PostAsJsonAsync("/api/auth/login", new
        {
            email,
            password = "WrongPassword1!",
        });

        Assert.Equal(HttpStatusCode.TooManyRequests, limited.StatusCode);
        Assert.True(limited.Headers.TryGetValues("Retry-After", out var retryAfter));
        Assert.False(string.IsNullOrWhiteSpace(retryAfter!.Single()));
    }

    [Fact]
    public async Task ExpiredToken_IsRejectedAsUnauthorized()
    {
        await _factory.ResetDatabaseAsync();
        var member = await _factory.AddMemberAsync("Alice");

        using var client = _factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue(
            "Bearer",
            ApiFactory.CreateToken(member, TimeSpan.FromMinutes(-10)));

        var response = await client.GetAsync("/api/auth/me");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task ClanMutations_RejectMembersWithoutTheRequiredRole()
    {
        await _factory.ResetDatabaseAsync();
        var leader = await _factory.AddMemberAsync("Alice");
        var militia = await _factory.AddMemberAsync("Bob");

        using var leaderClient = _factory.CreateClientFor(leader);
        using var militiaClient = _factory.CreateClientFor(militia);

        var create = await leaderClient.PostAsJsonAsync("/api/clans/create", new
        {
            name = "Iron Wolves",
        });
        var clanId = await ReadIdAsync(create);

        await militiaClient.PostAsync($"/api/clans/{clanId}/join", null);
        await leaderClient.PostAsync($"/api/clans/{clanId}/accept/{militia.Id}", null);

        var accept = await militiaClient.PostAsync($"/api/clans/{clanId}/accept/{militia.Id}", null);
        var reject = await militiaClient.PostAsync($"/api/clans/{clanId}/reject/{militia.Id}", null);
        var kick = await militiaClient.PostAsync($"/api/clans/{clanId}/kick/{militia.Id}", null);
        var transfer = await militiaClient.PostAsync($"/api/clans/{clanId}/transfer/{militia.Id}", null);
        var disband = await militiaClient.DeleteAsync($"/api/clans/{clanId}");
        var leaderLeave = await leaderClient.PostAsync($"/api/clans/{clanId}/leave", null);

        Assert.Equal(HttpStatusCode.Forbidden, accept.StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, reject.StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, kick.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, transfer.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, disband.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, leaderLeave.StatusCode);

        await using var scope = _factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        Assert.True(await db.Clans.AnyAsync(c => c.Id == clanId));

        var storedMilitia = await db.Members.SingleAsync(m => m.Id == militia.Id);
        Assert.Equal(clanId, storedMilitia.ClanId);
        Assert.Equal("Iron Wolves", storedMilitia.ClanName);
        Assert.Equal(ClanRoles.Militia, storedMilitia.ClanRole);
    }

    private static async Task<int> ReadIdAsync(HttpResponseMessage response)
    {
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        using var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        return body.RootElement.GetProperty("id").GetInt32();
    }
}

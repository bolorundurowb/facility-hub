using System.Net.Http.Headers;
using FacilityHub.DataContext;
using FacilityHub.Enums;
using FacilityHub.Models.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace FacilityHub.IntegrationTests.Infrastructure;

public abstract class IntegrationTest(ApiFixture api)
{
    protected const string Password = "correct-password";

    protected ApiFixture Api { get; } = api;

    protected static string NewEmailAddress() => $"{Guid.NewGuid():N}@example.com";

    /// <summary>Runs an action against services from a fresh scope, as a separate request would.</summary>
    protected async Task<T> WithService<TService, T>(Func<TService, Task<T>> action) where TService : notnull
    {
        await using var scope = Api.CreateScope();
        return await action(scope.ServiceProvider.GetRequiredService<TService>());
    }

    protected Task<T> WithDatabase<T>(Func<FacilityHubDbContext, Task<T>> action) => WithService(action);

    protected async Task<ApiUser> RegisterAsync(string? firstName = "Ada", string? lastName = "Lovelace",
        string? emailAddress = null)
    {
        emailAddress ??= NewEmailAddress();
        var client = Api.CreateClient();
        var body = await client.SendJsonAsync(HttpMethod.Post, "/api/auth/register",
            new { firstName, lastName, emailAddress, password = Password }).JsonAsync(201);

        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", body.Text("token"));
        return new ApiUser(body.GetProperty("user").Id(), emailAddress, Password, client);
    }

    /// <summary>Registers an account and then deletes it, which leaves a valid token for a missing user.</summary>
    protected async Task<ApiUser> RegisterDeletedUserAsync()
    {
        var user = await RegisterAsync();
        await WithDatabase(db => db.Users.Where(x => x.Id == user.Id).ExecuteDeleteAsync());
        return user;
    }

    protected static async Task<Guid> CreateFacilityAsync(ApiUser manager, string name = "Palm Court") =>
        (await manager.PostAsync("/api/facilities", new { name, address = "1 Marina Road" }).JsonAsync(201)).Id();

    protected static object TenantRequest(Guid facilityId, string emailAddress, string name = "Grace Hopper") => new
    {
        facilityId,
        name,
        emailAddress,
        phoneNumber = "0800",
        startsAt = new DateOnly(2024, 1, 1),
        endsAt = new DateOnly(2024, 12, 31),
        paidAt = new DateOnly(2023, 12, 20)
    };

    protected static Task SetTenantAsync(ApiUser manager, Guid facilityId, string emailAddress) =>
        manager.PostAsync("/api/invitations/tenant", TenantRequest(facilityId, emailAddress)).StatusAsync(201);

    protected Task<FacilityInvitation> FindInvitationAsync(Guid facilityId, string emailAddress) =>
        WithDatabase(db => db.FacilityInvitations.AsNoTracking()
            .SingleAsync(x => x.Facility.Id == facilityId && x.EmailAddress == emailAddress));

    protected static Task<HttpResponseMessage> ClaimAsync(ApiUser user, FacilityInvitation invitation) =>
        user.PostAsync($"/api/invitations/{invitation.Id}/claim", new { claimToken = invitation.ClaimToken });

    protected async Task AddOwnerAsync(ApiUser manager, Guid facilityId, ApiUser owner)
    {
        await manager.PostAsync("/api/invitations/owner", new { facilityId, emailAddress = owner.EmailAddress })
            .StatusAsync(204);
        await ClaimAsync(owner, await FindInvitationAsync(facilityId, owner.EmailAddress)).StatusAsync(204);
    }

    protected async Task AddManagerAsync(ApiUser manager, Guid facilityId, ApiUser invitee)
    {
        await manager.PostAsync("/api/invitations/manager", new { facilityId, emailAddress = invitee.EmailAddress })
            .StatusAsync(204);
        await ClaimAsync(invitee, await FindInvitationAsync(facilityId, invitee.EmailAddress)).StatusAsync(204);
    }

    protected static async Task<Guid> ReportIssueAsync(ApiUser tenant, Guid facilityId) =>
        (await tenant.PostAsync("/api/issues/report", IssueRequest(facilityId)).JsonAsync(201)).Id();

    protected static object IssueRequest(Guid facilityId) => new
    {
        facilityId,
        occurredAt = new DateTimeOffset(2024, 3, 1, 9, 30, 0, TimeSpan.FromHours(1)),
        description = "The tap leaks",
        location = "Kitchen",
        remedialAction = "Closed the valve",
        category = "Plumbing"
    };

    protected async Task<Scenario> CreateScenarioAsync()
    {
        var manager = await RegisterAsync("Mary", "Manager");
        var owner = await RegisterAsync("Olu", "Owner");
        var tenant = await RegisterAsync("Tara", "Tenant");
        var stranger = await RegisterAsync("Sam", "Stranger");

        var facilityId = await CreateFacilityAsync(manager);
        await AddOwnerAsync(manager, facilityId, owner);
        await SetTenantAsync(manager, facilityId, tenant.EmailAddress);

        return new Scenario(facilityId, manager, owner, tenant, stranger);
    }

    protected Task<IssueStatus> IssueStatusAsync(Guid issueId) =>
        WithDatabase(db => db.Issues.Where(x => x.Id == issueId).Select(x => x.Status).SingleAsync());
}

/// <summary>A facility with one person in each role, and one person with no connection to it.</summary>
public sealed record Scenario(Guid FacilityId, ApiUser Manager, ApiUser Owner, ApiUser Tenant, ApiUser Stranger)
{
    public ApiUser this[string role] => role switch
    {
        "manager" => Manager,
        "owner" => Owner,
        "tenant" => Tenant,
        "stranger" => Stranger,
        _ => throw new ArgumentOutOfRangeException(nameof(role))
    };
}

using System.ComponentModel.DataAnnotations;
using FacilityHub.Enums;
using FacilityHub.Models.DTOs;
using NetTopologySuite.Geometries;

namespace FacilityHub.Models.Data;

public class Facility : Entity
{
    [StringLength(256)]
    public string Name { get; private set; }

    [StringLength(1024)]
    public string Address { get; private set; }

    public Point? Location { get; private set; }

    public List<User> Managers { get; private set; }

    public List<User> Owners { get; private set; } = [];

    public Tenant? Tenant { get; private set; }

    public List<Tenant> PreviousTenants { get; private set; } = [];

    public List<Document> Documents { get; private set; } = [];

    public List<Issue> Issues { get; private set; } = [];

    public DateTimeOffset CreatedAt { get; private set; }

    public bool IsArchived { get; private set; }

    public bool IsBuilding { get; private set; }
    public Guid? ParentId { get; private set; }
    public Facility? Parent { get; private set; }
    public List<Facility> Units { get; private set; } = [];

    public bool IsOwnedBy(Guid userId) =>
        Owners.Any(x => x.Id == userId) || Parent?.Owners.Any(x => x.Id == userId) == true;

    public bool IsManagedBy(Guid userId) =>
        Managers.Any(x => x.Id == userId) || Parent?.Managers.Any(x => x.Id == userId) == true;

    public IEnumerable<User> EffectiveManagers() => Managers.Concat(Parent?.Managers ?? []).DistinctBy(x => x.Id);
    public IEnumerable<User> EffectiveOwners() => Owners.Concat(Parent?.Owners ?? []).DistinctBy(x => x.Id);

    public Facility AddUnit(string name, string? address, LocationDto? location)
    {
        if (ParentId != null || IsArchived || Tenant != null)
            throw new InvalidOperationException("Only a vacant, active top-level facility can contain units.");

        IsBuilding = true;
        var unit = new Facility
        {
            Name = name,
            Address = string.IsNullOrWhiteSpace(address) ? Address : address,
            Location = location is null ? (Point?)Location?.Copy() : new Point(location.Longitude, location.Latitude),
            CreatedAt = DateTimeOffset.Now,
            Parent = this,
            ParentId = Id,
            Managers = []
        };
        Units.Add(unit);
        return unit;
    }

#pragma warning disable CS8618
    private Facility() { }
#pragma warning restore CS8618

    public Facility(string name, User creator, string address, LocationDto? location)
    {
        Name = name;
        Address = address;
        CreatedAt = DateTimeOffset.Now;
        Managers = [creator];

        SetLocation(location);
    }

    public void UpdateDetails(string name, string address, LocationDto? location)
    {
        Name = name;
        Address = address;
        SetLocation(location);
    }

    public void Archive()
    {
        if (IsArchived)
            throw new InvalidOperationException("This facility is already archived");

        IsArchived = true;
    }

    public void AddManager(User user)
    {
        // if the user is an owner, they don't need to be a manager
        var isOwner = Owners.Any(x => x.Id == user.Id);
        var isAlreadyManager = Managers.Any(x => x.Id == user.Id);

        if (!isOwner && !isAlreadyManager)
            Managers.Add(user);
    }

    public void AddOwner(User user)
    {
        // if the user is a manager, then promote
        var isAlreadyOwner = Owners.Any(x => x.Id == user.Id);

        Managers.RemoveAll(x => x.Id == user.Id);

        if (!isAlreadyOwner)
            Owners.Add(user);
    }

    public bool RemoveManager(Guid userId) => Managers.RemoveAll(x => x.Id == userId) > 0;

    public bool RemoveOwner(Guid userId)
    {
        if (Owners.All(x => x.Id != userId))
            return false;

        EnsureAnotherOwnerRemains();
        Owners.RemoveAll(x => x.Id == userId);
        return true;
    }

    public bool DemoteOwner(Guid userId)
    {
        var owner = Owners.FirstOrDefault(x => x.Id == userId);
        if (owner is null)
            return false;

        EnsureAnotherOwnerRemains();
        Owners.RemoveAll(x => x.Id == userId);
        AddManager(owner);
        return true;
    }

    public Tenant SetTenant(User inviter, User? user, string name, string emailAddress, string? phoneNumber,
        DateOnly startsAt,
        DateOnly endsAt, DateOnly paidAt)
    {
        if (IsBuilding)
            throw new InvalidOperationException("Tenancies must be assigned to individual units.");

        if (Tenant != null)
            EndTenancy();

        return Tenant = new Tenant(inviter, name, emailAddress, phoneNumber, startsAt, endsAt, paidAt, user);
    }

    public void EndTenancy()
    {
        if (Tenant == null)
            throw new InvalidOperationException("There is no current tenancy");

        Tenant.End();
        PreviousTenants.Add(Tenant);
        Tenant = null;
    }

    public void AddDocument(Document document) => Documents.Add(document);

    public void DeleteDocument(Document document) => Documents.Remove(document);

    public Issue ReportIssue(User filer, DateTimeOffset occurredAt, string description, string location,
        string? remedialAction, IssuePriority priority, IssueCategory category)
    {
        var issue = new Issue(this, filer, occurredAt, description, location, remedialAction, priority, category);
        Issues.Add(issue);

        return issue;
    }

    private void SetLocation(LocationDto? location) =>
        Location = location is null ? null : new Point(location.Longitude, location.Latitude);

    private void EnsureAnotherOwnerRemains()
    {
        if (Owners.Count == 1 && (Parent?.Owners.Count ?? 0) == 0)
            throw new InvalidOperationException("A facility must have at least one owner");
    }
}

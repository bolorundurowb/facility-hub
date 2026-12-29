using System.ComponentModel.DataAnnotations;

namespace FacilityHub.Models.Data;

public class Contractor : Entity
{
    public Guid OwnerId { get; private set; }
    public User Owner { get; private set; }
    [StringLength(256)] public string Name { get; private set; }
    [StringLength(25)] public string PhoneNumber { get; private set; }
    [StringLength(256)] public string? EmailAddress { get; private set; }
    [StringLength(100)] public string Trade { get; private set; }
    [StringLength(2048)] public string? Notes { get; private set; }
    public bool Archived { get; private set; }

#pragma warning disable CS8618
    private Contractor() { }

    public Contractor(Guid ownerId, string name, string phoneNumber, string? emailAddress, string trade, string? notes)
    {
        OwnerId = ownerId;
        Update(name, phoneNumber, emailAddress, trade, notes);
    }
#pragma warning restore CS8618

    public void Update(string name, string phoneNumber, string? emailAddress, string trade, string? notes)
    {
        Name = name.Trim();
        PhoneNumber = phoneNumber.Trim();
        EmailAddress = string.IsNullOrWhiteSpace(emailAddress) ? null : emailAddress.Trim().ToLowerInvariant();
        Trade = trade.Trim();
        Notes = string.IsNullOrWhiteSpace(notes) ? null : notes.Trim();
    }

    public void Archive() => Archived = true;
}

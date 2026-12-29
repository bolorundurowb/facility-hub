namespace FacilityHub.Models.Data;

public class ContactInformation
{
    public Guid? ContractorId { get; private set; }
    public string? EmailAddress { get; private set; }
    public string? Trade { get; private set; }
    public string? Name { get; private set; }

    public string? PhoneNumber { get; private set; }

#pragma warning disable CS8618
    private ContactInformation() { }
#pragma warning restore CS8618

    public ContactInformation(string? name, string? phoneNumber, Guid? contractorId = null,
        string? emailAddress = null, string? trade = null)
    {
        ContractorId = contractorId;
        EmailAddress = emailAddress;
        Trade = trade;
        Name = name;
        PhoneNumber = phoneNumber;
    }
}

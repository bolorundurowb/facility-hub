using FacilityHub.DataContext;
using FacilityHub.Models.Data;
using FacilityHub.Models.Request;
using FacilityHub.Services.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace FacilityHub.Services.Implementations;

public class ContractorService(FacilityHubDbContext dbContext) : IContractorService
{
    public Task<List<Contractor>> GetAll(Guid ownerId) =>
        dbContext.Contractors.Where(x => x.OwnerId == ownerId)
            .OrderBy(x => x.Name).ThenBy(x => x.Id).ToListAsync();

    public Task<Contractor?> FindActive(Guid ownerId, Guid contractorId) =>
        dbContext.Contractors.FirstOrDefaultAsync(x => x.OwnerId == ownerId && x.Id == contractorId && !x.Archived);

    public async Task<Contractor> Create(Guid ownerId, ContractorReq req)
    {
        var contractor = new Contractor(ownerId, req.Name, req.PhoneNumber, req.EmailAddress, req.Trade, req.Notes);
        dbContext.Contractors.Add(contractor);
        await dbContext.SaveChangesAsync();
        return contractor;
    }

    public async Task<Contractor?> Update(Guid ownerId, Guid contractorId, ContractorReq req)
    {
        var contractor = await FindActive(ownerId, contractorId);
        if (contractor == null)
            return null;

        contractor.Update(req.Name, req.PhoneNumber, req.EmailAddress, req.Trade, req.Notes);
        await dbContext.SaveChangesAsync();
        return contractor;
    }

    public async Task<bool> Archive(Guid ownerId, Guid contractorId)
    {
        var contractor = await FindActive(ownerId, contractorId);
        if (contractor == null)
            return false;

        contractor.Archive();
        await dbContext.SaveChangesAsync();
        return true;
    }
}

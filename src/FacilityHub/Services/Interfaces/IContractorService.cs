using FacilityHub.Models.Data;
using FacilityHub.Models.Request;

namespace FacilityHub.Services.Interfaces;

public interface IContractorService
{
    Task<List<Contractor>> GetAll(Guid ownerId);
    Task<Contractor?> FindActive(Guid ownerId, Guid contractorId);
    Task<Contractor> Create(Guid ownerId, ContractorReq req);
    Task<Contractor?> Update(Guid ownerId, Guid contractorId, ContractorReq req);
    Task<bool> Archive(Guid ownerId, Guid contractorId);
}

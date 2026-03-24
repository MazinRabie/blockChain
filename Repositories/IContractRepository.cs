using EContract_blockChain_demo.Models;

namespace EContract_blockChain_demo.Repositories;

public interface IContractRepository
{
    Task<IEnumerable<ContractRecord>> GetAllAsync();
    Task<ContractRecord?> GetByIdAsync(Guid contractId);
    Task<IEnumerable<ContractRecord>> GetPendingContractsAsync();
    Task AddAsync(ContractRecord contract);
    Task UpdateAsync(ContractRecord contract);
}

using EContract_blockChain_demo.Data;
using EContract_blockChain_demo.Models;
using Microsoft.EntityFrameworkCore;

namespace EContract_blockChain_demo.Repositories;

public class ContractRepository : IContractRepository
{
    private readonly AppDbContext _context;

    public ContractRepository(AppDbContext context)
    {
        _context = context;
    }

    public async Task<IEnumerable<ContractRecord>> GetAllAsync()
    {
        // Ordering by newest first
        return await _context.ContractRecords.OrderByDescending(r => r.SubmittedAt).ToListAsync();
    }

    public async Task<ContractRecord?> GetByIdAsync(Guid contractId)
    {
        return await _context.ContractRecords.FindAsync(contractId);
    }

    public async Task<IEnumerable<ContractRecord>> GetPendingContractsAsync()
    {
        return await _context.ContractRecords.Where(r => r.Status == "pending").ToListAsync();
    }

    public async Task AddAsync(ContractRecord contract)
    {
        _context.ContractRecords.Add(contract);
        await _context.SaveChangesAsync();
    }

    public async Task UpdateAsync(ContractRecord contract)
    {
        _context.ContractRecords.Update(contract);
        await _context.SaveChangesAsync();
    }
}

using EContract_blockChain_demo.Models;
using EContract_blockChain_demo.Repositories;

namespace EContract_blockChain_demo.Services;

public class ContractService : IContractService
{
    private readonly IContractRepository _repository;
    private readonly HashingService _hashingService;
    private readonly OpenTimestampsService _otsService;

    public ContractService(IContractRepository repository, HashingService hashingService, OpenTimestampsService otsService)
    {
        _repository = repository;
        _hashingService = hashingService;
        _otsService = otsService;
    }

    public async Task<IEnumerable<ContractRecord>> GetAllContractsAsync()
    {
        return await _repository.GetAllAsync();
    }

    public async Task<string> HashContractAsync(IFormFile file)
    {
        using var stream = file.OpenReadStream();
        return await _hashingService.ComputeSha256HashAsync(stream);
    }

    public async Task<ContractRecord> SubmitContractAsync(IFormFile file)
    {
        using var stream = file.OpenReadStream();
        var hash = await _hashingService.ComputeSha256HashAsync(stream);

        var otsFileBytes = await _otsService.SubmitHashAsync(hash);

        var record = new ContractRecord
        {
            ContractId = Guid.NewGuid(),
            FileName = file.FileName,
            Hash = hash,
            Status = "pending",
            SubmittedAt = DateTime.UtcNow,
            OtsFileBytes = otsFileBytes
        };

        await _repository.AddAsync(record);
        return record;
    }

    public async Task<(bool match, string message, ContractRecord? record)> VerifyContractAsync(IFormFile file, Guid contractId)
    {
        var record = await _repository.GetByIdAsync(contractId);
        if (record == null) return (false, "Contract not found", null);

        using var stream = file.OpenReadStream();
        var hash = await _hashingService.ComputeSha256HashAsync(stream);

        if (record.Hash != hash)
        {
            return (false, "Contract has been tampered with ❌", record);
        }

        var message = record.Status == "pending" 
            ? "Original ✅ — anchoring still in progress" 
            : "Original ✅ — anchored on Bitcoin";

        return (true, message, record);
    }

    public async Task<ContractRecord?> GetContractByIdAsync(Guid contractId)
    {
        return await _repository.GetByIdAsync(contractId);
    }
}

using EContract_blockChain_demo.Models;

namespace EContract_blockChain_demo.Services;

public interface IContractService
{
    Task<IEnumerable<ContractRecord>> GetAllContractsAsync();
    Task<string> HashContractAsync(IFormFile file);
    Task<ContractRecord> SubmitContractAsync(IFormFile file);
    Task<(bool match, string message, ContractRecord? record)> VerifyContractAsync(IFormFile file, Guid contractId);
    Task<ContractRecord?> GetContractByIdAsync(Guid contractId);
    Task<OpenTimestampsProofReader.OpenTimestampsProofExtractionResult> ExtractProofDataAsync(IFormFile anchoredOtsFile, IFormFile? originalFile);
}

using EContract_blockChain_demo.Services;
using Microsoft.AspNetCore.Mvc;

namespace EContract_blockChain_demo.Controllers;

[ApiController]
[Route("api/contracts")]
public class ContractController : ControllerBase
{
    private readonly IContractService _contractService;

    public ContractController(IContractService contractService)
    {
        _contractService = contractService;
    }

    /// <summary>
    /// Gets all contract records from the database.
    /// </summary>
    /// <returns>A list of all contracts.</returns>
    [HttpGet]
    public async Task<IActionResult> GetAllContracts()
    {
        var records = await _contractService.GetAllContractsAsync();
        return Ok(records);
    }

    /// <summary>
    /// Emergency Recovery: Reads the old OTS files and restores the database.
    /// </summary>
    [HttpPost("recover-old-ots")]
    public async Task<IActionResult> RecoverOldOts([FromServices] EContract_blockChain_demo.Data.AppDbContext dbContext)
    {
        var rootDir = @"c:\Users\hp\source\repos\EContract_blockChain_demo\EContract_blockChain_demo\ots_files\old ots files";
        if (!System.IO.Directory.Exists(rootDir)) return NotFound("Backup directory not found.");
        
        var files = System.IO.Directory.GetFiles(rootDir, "*.ots");
        int recovered = 0;

        foreach (var file in files)
        {
            var bytes = await System.IO.File.ReadAllBytesAsync(file);
            if (bytes.Length > 65)
            {
                var hashBytes = new byte[32];
                Buffer.BlockCopy(bytes, 33, hashBytes, 0, 32);
                var hashHex = Convert.ToHexString(hashBytes).ToLowerInvariant();

                var record = await Microsoft.EntityFrameworkCore.EntityFrameworkQueryableExtensions.FirstOrDefaultAsync(dbContext.ContractRecords, r => r.Hash == hashHex);
                if (record != null)
                {
                    record.OtsFileBytes = bytes;
                    record.Status = "pending";
                    recovered++;
                }
            }
        }
        await dbContext.SaveChangesAsync();
        return Ok(new { message = $"Successfully recovered {recovered} records back to pending status!" });
    }

    /// <summary>
    /// Computes the SHA-256 hash of a PDF file.
    /// </summary>
    [HttpPost("hash")]
    public async Task<IActionResult> HashContract(IFormFile file)
    {
        if (file == null || file.Length == 0) return BadRequest(new ProblemDetails { Title = "No file uploaded.", Status = 400 });

        var hash = await _contractService.HashContractAsync(file);
        return Ok(new { hash });
    }

    /// <summary>
    /// Submits a contract PDF for blockchain anchoring via OpenTimestamps.
    /// </summary>
    [HttpPost("submit")]
    public async Task<IActionResult> SubmitContract(IFormFile file)
    {
        if (file == null || file.Length == 0) return BadRequest(new ProblemDetails { Title = "No file uploaded.", Status = 400 });

        try
        {
            var record = await _contractService.SubmitContractAsync(file);
            return Ok(record);
        }
        catch (Exception ex)
        {
            return StatusCode(500, new ProblemDetails { Title = "Internal Server Error", Detail = ex.Message, Status = 500 });
        }
    }

    /// <summary>
    /// Verifies if a submitted contract has been tampered with.
    /// </summary>
    [HttpPost("verify")]
    public async Task<IActionResult> VerifyContract(IFormFile file, [FromQuery] Guid contractId)
    {
        if (file == null || file.Length == 0) return BadRequest(new ProblemDetails { Title = "No file uploaded.", Status = 400 });

        var (match, message, record) = await _contractService.VerifyContractAsync(file, contractId);
        
        if (record == null) return NotFound(new ProblemDetails { Title = message, Status = 404 });

        if (!match)
        {
            return Ok(new { message, match });
        }

        return Ok(new { message, match, status = record.Status, anchoredAt = record.AnchoredAt });
    }

    /// <summary>
    /// Extracts Bitcoin proof details such as transaction IDs and merkle roots from an anchored `.ots` file.
    /// </summary>
    [HttpPost("extract-proof-data")]
    public async Task<IActionResult> ExtractProofData(IFormFile anchoredOtsFile, IFormFile? originalFile = null)
    {
        if (anchoredOtsFile == null || anchoredOtsFile.Length == 0)
        {
            return BadRequest(new ProblemDetails { Title = "No anchored .ots file uploaded.", Status = 400 });
        }

        try
        {
            var result = await _contractService.ExtractProofDataAsync(anchoredOtsFile, originalFile);
            return Ok(result);
        }
        catch (Exception ex)
        {
            return BadRequest(new ProblemDetails
            {
                Title = "Could not extract proof data from the supplied .ots file.",
                Detail = ex.Message,
                Status = 400
            });
        }
    }

    /// <summary>
    /// Gets a specific contract record by ID.
    /// </summary>
    [HttpGet("{contractId}")]
    public async Task<IActionResult> GetContract(Guid contractId)
    {
        var record = await _contractService.GetContractByIdAsync(contractId);
        if (record == null) return NotFound(new ProblemDetails { Title = "Contract not found", Status = 404 });

        return Ok(record);
    }
    
    /// <summary>
    /// Downloads the `.ots` proof file for independent blockchain verification.
    /// </summary>
    [HttpGet("{contractId}/proof")]
    public async Task<IActionResult> DownloadOtsProof(Guid contractId)
    {
        var record = await _contractService.GetContractByIdAsync(contractId);
        if (record == null || record.OtsFileBytes == null) return NotFound(new ProblemDetails { Title = "Proof not found", Status = 404 });

        return File(record.OtsFileBytes, "application/octet-stream", $"{record.FileName}.ots");
    }
}

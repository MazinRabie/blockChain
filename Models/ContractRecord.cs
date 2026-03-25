namespace EContract_blockChain_demo.Models;

public class ContractRecord
{
    public Guid ContractId { get; set; }
    public required string FileName { get; set; }
    public required string Hash { get; set; }
    public DateTime SubmittedAt { get; set; }
    public DateTime? AnchoredAt { get; set; }
    
    // OpenTimestamps specific fields
    public byte[]? OtsFileBytes { get; set; }
    public string? TransactionId { get; set; }
    public string? MerkleRoot { get; set; }
    
    public required string Status { get; set; } // "pending" or "anchored"
}

using System.Net.Http.Headers;

namespace EContract_blockChain_demo.Services;

public class OpenTimestampsService
{
    private readonly HttpClient _httpClient;
    private readonly IConfiguration _configuration;
    private readonly ILogger<OpenTimestampsService> _logger;

    public OpenTimestampsService(HttpClient httpClient, IConfiguration configuration, ILogger<OpenTimestampsService> logger)
    {
        _httpClient = httpClient;
        _configuration = configuration;
        _logger = logger;
    }

    public class OtsDetails
    {
        public string MerkleRoot { get; set; } = string.Empty;
        public string TransactionId { get; set; } = string.Empty;
        public int BlockHeight { get; set; }
    }

    private string[] GetCalendarServers()
    {
        return _configuration.GetSection("OpenTimestamps:CalendarServers").Get<string[]>() 
               ?? new[] 
               { 
                   "https://alice.btc.calendar.opentimestamps.org", 
                   "https://bob.btc.calendar.opentimestamps.org", 
                   "https://finney.calendar.eternitywall.com" 
               };
    }

    private byte[] ConvertHexStringToByteArray(string hex)
    {
        if (hex.Length % 2 != 0) throw new ArgumentException("Invalid hex string length.");
        var bytes = new byte[hex.Length / 2];
        for (int i = 0; i < bytes.Length; i++)
        {
            bytes[i] = Convert.ToByte(hex.Substring(i * 2, 2), 16);
        }
        return bytes;
    }

    private static readonly byte[] OtsHeaderPrefix = new byte[] 
    {
        // Magic bytes: \x00OpenTimestamps\x00\x00Proof\x00\xbf\x89\xe2\xe8\x84\xe8\x92\x94
        0x00, 0x4f, 0x70, 0x65, 0x6e, 0x54, 0x69, 0x6d, 0x65, 0x73, 0x74, 0x61, 0x6d, 0x70, 0x73, 0x00,
        0x00, 0x50, 0x72, 0x6f, 0x6f, 0x66, 0x00, 0xbf, 0x89, 0xe2, 0xe8, 0x84, 0xe8, 0x92, 0x94,
        0x01, // Major version
        0x08  // Opcode for SHA256
    };

    public byte[] BuildDetachedOtsFile(string hashHex, byte[] serverAttestation)
    {
        var hashBytes = ConvertHexStringToByteArray(hashHex);
        var otsFile = new byte[OtsHeaderPrefix.Length + hashBytes.Length + serverAttestation.Length];
        
        Buffer.BlockCopy(OtsHeaderPrefix, 0, otsFile, 0, OtsHeaderPrefix.Length);
        Buffer.BlockCopy(hashBytes, 0, otsFile, OtsHeaderPrefix.Length, hashBytes.Length);
        Buffer.BlockCopy(serverAttestation, 0, otsFile, OtsHeaderPrefix.Length + hashBytes.Length, serverAttestation.Length);
        
        return otsFile;
    }

    public string CalculateCommitmentHash(byte[] otsFile)
    {
        if (otsFile.Length < 65) throw new Exception("Invalid OTS file format.");

        var currentState = new byte[32];
        Buffer.BlockCopy(otsFile, 33, currentState, 0, 32);

        int ptr = 65;
        while (ptr < otsFile.Length)
        {
            byte op = otsFile[ptr++];
            if (op == 0x00) // Calendar Server Attestation Tag
                break;

            if (op == 0x08) // SHA256
            {
                using var sha256 = System.Security.Cryptography.SHA256.Create();
                currentState = sha256.ComputeHash(currentState);
            }
            else if (op == 0xf0) // Append
            {
                int len = otsFile[ptr++];
                var newState = new byte[currentState.Length + len];
                Buffer.BlockCopy(currentState, 0, newState, 0, currentState.Length);
                Buffer.BlockCopy(otsFile, ptr, newState, currentState.Length, len);
                ptr += len;
                currentState = newState;
            }
            else if (op == 0xf1) // Prepend
            {
                int len = otsFile[ptr++];
                var newState = new byte[len + currentState.Length];
                Buffer.BlockCopy(otsFile, ptr, newState, 0, len);
                Buffer.BlockCopy(currentState, 0, newState, len, currentState.Length);
                ptr += len;
                currentState = newState;
            }
            else
            {
                break;
            }
        }
        
        return Convert.ToHexString(currentState).ToLowerInvariant();
    }

    public byte[] MergeOtsUpgrade(byte[] pendingOtsBytes, byte[] upgradeAttestation)
    {
        // To correctly upgrade, we must retain all operations between the original File Hash
        // and the point where the Calendar Server Attestation node began.
        int ptr = 65;
        while (ptr < pendingOtsBytes.Length)
        {
            byte op = pendingOtsBytes[ptr++];
            if (op == 0x00) // Calendar Server Attestation Tag
            {
                int prefixLength = ptr - 1; // Everything right up to the 0x00 tag
                
                var merged = new byte[prefixLength + upgradeAttestation.Length];
                Buffer.BlockCopy(pendingOtsBytes, 0, merged, 0, prefixLength);
                Buffer.BlockCopy(upgradeAttestation, 0, merged, prefixLength, upgradeAttestation.Length);
                
                return merged;
            }

            if (op == 0x08) { } // SHA256 (no extra bytes to skip)
            else if (op == 0xf0 || op == 0xf1) // Append or Prepend
            {
                int len = pendingOtsBytes[ptr++];
                ptr += len; // skip data bytes
            }
            else
            {
                break;
            }
        }
        
        return pendingOtsBytes; // Fallback if 0x00 not found
    }

    public async Task<byte[]> SubmitHashAsync(string hashHex)
    {
        var hashBytes = ConvertHexStringToByteArray(hashHex);
        var servers = GetCalendarServers();
        
        foreach (var server in servers)
        {
            try
            {
                using var request = new HttpRequestMessage(HttpMethod.Post, $"{server.TrimEnd('/')}/digest");
                request.Content = new ByteArrayContent(hashBytes);
                request.Content.Headers.ContentType = new MediaTypeHeaderValue("application/octet-stream");

                var response = await _httpClient.SendAsync(request);
                if (response.IsSuccessStatusCode)
                {
                    var attestation = await response.Content.ReadAsByteArrayAsync();
                    return BuildDetachedOtsFile(hashHex, attestation); // Creates pending proof
                }
                
                _logger.LogWarning("Calendar server {Server} returned status {Status}.", server, response.StatusCode);
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Failed to submit to calendar server {Server}.", server);
            }
        }

        throw new Exception("All OpenTimestamps calendar servers failed to process the request.");
    }

    public OtsDetails ExtractOtsDetails(byte[] otsFile)
    {
        if (otsFile.Length < 65) throw new Exception("Invalid OTS file format.");

        var details = new OtsDetails();
        var currentState = new byte[32];
        Buffer.BlockCopy(otsFile, 33, currentState, 0, 32);

        int ptr = 65;
        // Search for Bitcoin attestation and transaction patterns
        while (ptr < otsFile.Length)
        {
            byte op = otsFile[ptr++];

            if (op == 0x08) // SHA256
            {
                using var sha256 = System.Security.Cryptography.SHA256.Create();
                var hash1 = sha256.ComputeHash(currentState);

                // Detect Double SHA256 (common for TXID)
                if (ptr < otsFile.Length && otsFile[ptr] == 0x08)
                {
                    ptr++;
                    var hash2 = sha256.ComputeHash(hash1);
                    var txid = Convert.ToHexString(hash2.Reverse().ToArray()).ToLowerInvariant();
                    
                    // If we haven't found a TXID yet, or this looks like a valid Bitcoin TX hash
                    // (Bitcoin TXIDs in OTS are usually the result of double-hashing a constructed transaction)
                    if (string.IsNullOrEmpty(details.TransactionId))
                    {
                        details.TransactionId = txid;
                        // The Merkle Root (Commitment) is typically found INSIDE the transaction bytes
                        // just before the double-hash. Let's look for OP_RETURN sequence (6a 20) in currentState.
                        int opReturnIdx = -1;
                        for (int i = 0; i < currentState.Length - 1; i++)
                        {
                            if (currentState[i] == 0x6a && currentState[i+1] == 0x20)
                            {
                                opReturnIdx = i;
                                break;
                            }
                        }

                        if (opReturnIdx != -1 && opReturnIdx + 34 <= currentState.Length)
                        {
                            var mrBytes = new byte[32];
                            Buffer.BlockCopy(currentState, opReturnIdx + 2, mrBytes, 0, 32);
                            details.MerkleRoot = Convert.ToHexString(mrBytes).ToLowerInvariant();
                        }
                    }
                }
                currentState = hash1;
            }
            else if (op == 0xf0 || op == 0xf1) // Append or Prepend
            {
                int len = (int)ReadVarInt(otsFile, ref ptr);
                var newState = new byte[currentState.Length + len];
                if (op == 0xf0)
                {
                    Buffer.BlockCopy(currentState, 0, newState, 0, currentState.Length);
                    Buffer.BlockCopy(otsFile, ptr, newState, currentState.Length, len);
                }
                else
                {
                    Buffer.BlockCopy(otsFile, ptr, newState, 0, len);
                    Buffer.BlockCopy(currentState, 0, newState, len, currentState.Length);
                }
                ptr += len;
                currentState = newState;
            }
            else if (op == 0x05) // Bitcoin Block Attestation
            {
                details.BlockHeight = (int)ReadVarInt(otsFile, ref ptr);
            }
            else if (op == 0x00) // Calendar Attestation
            {
                // If we found a commitment to a calendar but no MR yet, use it
                if (string.IsNullOrEmpty(details.MerkleRoot))
                {
                    details.MerkleRoot = Convert.ToHexString(currentState.Length == 32 ? currentState : System.Security.Cryptography.SHA256.HashData(currentState)).ToLowerInvariant();
                }
                int uidLen = (int)ReadVarInt(otsFile, ref ptr);
                ptr += uidLen;
            }
            else if (op == 0xff) // Operation Extension
            {
                continue;
            }
        }

        return details;
    }

    private long ReadVarInt(byte[] bytes, ref int ptr)
    {
        long result = 0;
        int shift = 0;
        while (true)
        {
            byte b = bytes[ptr++];
            result |= (long)(b & 0x7F) << shift;
            if ((b & 0x80) == 0) break;
            shift += 7;
        }
        return result;
    }

    public async Task<byte[]?> UpgradeOtsAsync(byte[] pendingOtsBytes)
    {
        var commitmentHashHex = CalculateCommitmentHash(pendingOtsBytes);
        var servers = GetCalendarServers();

        foreach (var server in servers)
        {
            try
            {
                var response = await _httpClient.GetAsync($"{server.TrimEnd('/')}/timestamp/{commitmentHashHex}");
                if (response.IsSuccessStatusCode)
                {
                    var attestation = await response.Content.ReadAsByteArrayAsync();
                    // Merge perfectly instead of rewriting a detached file from scratch!
                    return MergeOtsUpgrade(pendingOtsBytes, attestation); 
                }
                
                if (response.StatusCode == System.Net.HttpStatusCode.NotFound)
                {
                    continue; 
                }
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Failed to check upgrade from calendar server {Server}.", server);
            }
        }
        
        return null; 
    }
}

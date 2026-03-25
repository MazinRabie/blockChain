using EContract_blockChain_demo.Repositories;

namespace EContract_blockChain_demo.Services;

public class OtsUpgradeBackgroundService : BackgroundService
{
    private readonly IServiceProvider _serviceProvider;
    private readonly ILogger<OtsUpgradeBackgroundService> _logger;

    public OtsUpgradeBackgroundService(IServiceProvider serviceProvider, ILogger<OtsUpgradeBackgroundService> logger)
    {
        _serviceProvider = serviceProvider;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var interval = TimeSpan.FromHours(1);

        while (!stoppingToken.IsCancellationRequested)
        {
            _logger.LogInformation("OtsUpgradeBackgroundService running.");

            try
            {
                using var scope = _serviceProvider.CreateScope();
                var repository = scope.ServiceProvider.GetRequiredService<IContractRepository>();
                var otsService = scope.ServiceProvider.GetRequiredService<OpenTimestampsService>();

                var pendingRecords = await repository.GetPendingContractsAsync();

                foreach (var record in pendingRecords)
                {
                    try
                    {
                        var updatedOtsBytes = await otsService.UpgradeOtsAsync(record.OtsFileBytes);
                        if (updatedOtsBytes != null)
                        {
                            record.OtsFileBytes = updatedOtsBytes;
                            record.Status = "anchored";
                            record.AnchoredAt = DateTime.UtcNow;

                            // Extract and persist OTS details (TXID and Merkle Root)
                            try
                            {
                                var details = otsService.ExtractOtsDetails(updatedOtsBytes);
                                record.TransactionId = details.TransactionId;
                                record.MerkleRoot = details.MerkleRoot;
                            }
                            catch (Exception ex)
                            {
                                _logger.LogWarning(ex, "Failed to extract OTS details for Contract {ContractId} after upgrade.", record.ContractId);
                            }
                            
                            await repository.UpdateAsync(record);
                            
                            _logger.LogInformation("Successfully upgraded OTS proof for Contract {ContractId}. TXID: {Txid}", record.ContractId, record.TransactionId);
                        }
                    }
                    catch (Exception innerEx)
                    {
                        _logger.LogError(innerEx, "Error upgrading OTS proof for Contract {ContractId}", record.ContractId);
                    }
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error occurred in OtsUpgradeBackgroundService.");
            }

            // Wait for next cycle
            await Task.Delay(interval, stoppingToken);
        }
    }
}

namespace Wallet.Services;

public sealed class ReconciliationWorker(
    IServiceScopeFactory scopeFactory,
    ILogger<ReconciliationWorker> logger) : BackgroundService
{
    private const int ReconciliationIntervalMinutes = 60;

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await using var scope = scopeFactory.CreateAsyncScope();
                var reconciliationService = scope.ServiceProvider
                    .GetRequiredService<IReconciliationService>();
                var report = await reconciliationService.RunAsync(stoppingToken);

                if (report.IsHealthy)
                {
                    logger.LogInformation("Ledger reconciliation completed successfully.");
                }
                else
                {
                    foreach (var problem in report.Problems)
                    {
                        logger.LogError("Ledger reconciliation problem: {Problem}", problem);
                    }
                }
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception exception)
            {
                logger.LogError(exception, "Ledger reconciliation run failed; the worker will retry.");
            }

            try
            {
                await Task.Delay(TimeSpan.FromMinutes(ReconciliationIntervalMinutes), stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
        }
    }
}

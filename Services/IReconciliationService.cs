namespace Wallet.Services;

public interface IReconciliationService
{
    Task<ReconciliationReport> RunAsync(CancellationToken cancellationToken);
}

public sealed record ReconciliationReport(bool IsHealthy, IReadOnlyList<string> Problems);

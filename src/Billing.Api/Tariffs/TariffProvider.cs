using Grpc.Core;
using VoltBill.Customers.Grpc;

namespace Billing.Api.Tariffs;

// Asks Customers which plan a customer is on, over gRPC (section 6).
public sealed class TariffProvider(
    CustomerLookup.CustomerLookupClient client,
    ILogger<TariffProvider> logger)
{
    public async Task<TariffReply?> GetPlanAsync(Guid customerId, CancellationToken ct = default)
    {
        // Always set a deadline. Without one, a slow Customers blocks the bill run.
        var deadline = TimeSpan.FromSeconds(2);

        try
        {
            return await client.GetTariffAsync(
                new GetTariffRequest { CustomerId = customerId.ToString() },
                deadline: DateTime.UtcNow.Add(deadline),
                cancellationToken: ct);
        }
        catch (RpcException ex) when (ex.StatusCode == StatusCode.NotFound)
        {
            // Our mistake, not a network problem: do not retry.
            logger.LogWarning("Customer {CustomerId} not found in Customers", customerId);
            return null;
        }
        // DeadlineExceeded and Unavailable bubble up: the bill stays a draft
        // and the next bill run tries again.
    }
}

using Customers.Api.Data;
using Grpc.Core;
using VoltBill.Customers.Grpc;

namespace Customers.Api.Grpc;

public sealed class CustomerLookupService(CustomersDbContext db)
    : CustomerLookup.CustomerLookupBase
{
    public override async Task<TariffReply> GetTariff(
        GetTariffRequest request, ServerCallContext ctx)
    {
        if (!Guid.TryParse(request.CustomerId, out var id))
            throw new RpcException(new(StatusCode.InvalidArgument, "customer_id must be a GUID"));

        var c = await db.Customers.FindAsync([id], ctx.CancellationToken);
        if (c is null) throw new RpcException(
            new(StatusCode.NotFound, "No such customer"));

        return new() { PlanId = c.PlanId, Currency = c.Currency };
    }
}

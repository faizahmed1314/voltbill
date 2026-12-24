namespace VoltBill.Messaging.Contracts;

// The events VoltBill services publish. They are the contract between
// services, so we only ever ADD optional fields (lecture 7.5).

public sealed record CustomerRegistered(
    Guid CustomerId, string Name, string Email, string MeterNumber) : IIntegrationEvent
{
    public static string RoutingKey => "customers.customer-registered";
}

// Kwh is the energy used since the meter's previous reading.
public sealed record ReadingRecorded(
    Guid ReadingId, string MeterId, decimal Kwh, DateOnly TakenOn) : IIntegrationEvent
{
    public static string RoutingKey => "metering.reading-recorded";
}

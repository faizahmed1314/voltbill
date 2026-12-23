namespace VoltBill.Messaging;

// Every event we publish says which routing key it travels with.
public interface IIntegrationEvent
{
    static abstract string RoutingKey { get; }
}

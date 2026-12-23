using System.Text.Json;

namespace VoltBill.Messaging;

public static class EventJson
{
    // camelCase JSON, the same shape the slides show.
    public static readonly JsonSerializerOptions Options = new(JsonSerializerDefaults.Web);
}

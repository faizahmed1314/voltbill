namespace Metering.Api.Data;

public sealed class Reading
{
    public Guid Id { get; set; }
    public required string MeterId { get; set; }
    public decimal Value { get; set; }      // the number on the meter, it only goes up
    public decimal Usage { get; set; }      // kWh used since the previous reading
    public DateOnly TakenOn { get; set; }
    public bool Flagged { get; set; }       // unusually high: a person should check it
    public DateTimeOffset RecordedAt { get; set; }
}

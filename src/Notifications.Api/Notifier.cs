using StackExchange.Redis;

namespace Notifications.Api;

// Sends a message to a customer. In the course we only log it; a real
// version would call an email or SMS provider here.
// Notifications has no database, so Redis remembers which messages we already sent.
public sealed class Notifier(IConnectionMultiplexer redis, ILogger<Notifier> logger)
{
    public async Task SendOnceAsync(string messageId, string to, string subject, string body)
    {
        var db = redis.GetDatabase();
        var key = $"notify:{messageId}";

        // SET NX: only the first copy of a message gets through.
        if (!await db.StringSetAsync(key, "sent", TimeSpan.FromDays(7), When.NotExists))
        {
            logger.LogInformation("Message {MessageId} already sent, skipping", messageId);
            return;
        }

        try
        {
            logger.LogInformation("Email to {To}: {Subject}. {Body}", to, subject, body);
            await Task.CompletedTask;
        }
        catch
        {
            await db.KeyDeleteAsync(key);   // sending failed: let the retry try again
            throw;
        }
    }
}

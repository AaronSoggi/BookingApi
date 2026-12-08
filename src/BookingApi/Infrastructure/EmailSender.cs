namespace BookingApi.Infrastructure;

public interface IEmailSender
{
    Task SendAsync(string to, string subject, string body, CancellationToken cancellationToken = default);
}

/// <summary>
/// Writes emails to the log instead of sending them. Swap for a real sender
/// (SendGrid, Azure Communication Services, SMTP) by registering a different implementation.
/// </summary>
public class LoggingEmailSender(ILogger<LoggingEmailSender> logger) : IEmailSender
{
    public Task SendAsync(string to, string subject, string body, CancellationToken cancellationToken = default)
    {
        logger.LogInformation("Email to {To} | {Subject}\n{Body}", to, subject, body);
        return Task.CompletedTask;
    }
}

namespace Task5.Services;

public class EmailWorker(EmailQueue queue, ILogger<EmailWorker> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await foreach (var message in queue.ReadAllAsync(stoppingToken))
        {
            logger.LogWarning("Confirmation link for {Email}: {Link}", message.To, message.Link);
        }
    }
}
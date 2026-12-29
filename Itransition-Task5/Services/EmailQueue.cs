using System.Threading.Channels;

namespace Task5.Services;

public record EmailMessage(string To, string Name, string Link);

public class EmailQueue
{
    private readonly Channel<EmailMessage> channel = Channel.CreateUnbounded<EmailMessage>();

    public void Add(EmailMessage message) => channel.Writer.TryWrite(message);

    public IAsyncEnumerable<EmailMessage> ReadAllAsync(CancellationToken token) =>
        channel.Reader.ReadAllAsync(token);
}
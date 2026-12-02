using System.Threading.Channels;
using Hotel.Core.Models.Email;

namespace Hotel.Services.Email;

public sealed class EmailQueue
{
    private readonly Channel<EmailMessage> _channel;

    public EmailQueue()
    {
        _channel = Channel.CreateUnbounded<EmailMessage>(new UnboundedChannelOptions
        {
            SingleReader = true,
            SingleWriter = false
        });
    }

    public ValueTask WriteAsync(EmailMessage message, CancellationToken ct = default) =>
        _channel.Writer.WriteAsync(message, ct);

    public IAsyncEnumerable<EmailMessage> ReadAllAsync(CancellationToken ct = default) =>
        _channel.Reader.ReadAllAsync(ct);
}

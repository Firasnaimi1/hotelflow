using Hotel.Core.Abstractions;
using Hotel.Core.Models.Email;
using Microsoft.Extensions.Logging;

namespace Hotel.Services.Email;

public class EmailService : IEmailService
{
    private readonly EmailQueue _queue;
    private readonly ILogger<EmailService> _logger;

    public EmailService(EmailQueue queue, ILogger<EmailService> logger)
    {
        _queue = queue;
        _logger = logger;
    }

    public Task SendAsync(string to, string subject, string body, EmailAttachment? attachment = null, CancellationToken ct = default)
    {
        ct.ThrowIfCancellationRequested();
        EmailMessage message = new(to, subject, body, attachment);
        return _queue.WriteAsync(message, ct).AsTask();
    }
}

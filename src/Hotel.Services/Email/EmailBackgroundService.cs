using Hotel.Core.Models.Email;
using MailKit.Net.Smtp;
using MailKit.Security;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using MimeKit;

namespace Hotel.Services.Email;

public class EmailBackgroundService : BackgroundService
{
    private readonly EmailQueue _queue;
    private readonly IConfiguration _configuration;
    private readonly ILogger<EmailBackgroundService> _logger;

    public EmailBackgroundService(EmailQueue queue, IConfiguration configuration, ILogger<EmailBackgroundService> logger)
    {
        _queue = queue;
        _configuration = configuration;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        try
        {
            await foreach (EmailMessage message in _queue.ReadAllAsync(stoppingToken))
            {
                try
                {
                    MimeMessage mimeMessage = BuildMimeMessage(message);
                    await SendMessageAsync(mimeMessage, stoppingToken);
                    _logger.LogInformation("Email sent to {To} with subject {Subject}", message.To, message.Subject);
                }
                catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
                {
                    break;
                }
                catch (Exception)
                {
                    _logger.LogError("Email to {To} failed", message.To);
                }
            }
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
        }
    }

    private MimeMessage BuildMimeMessage(EmailMessage message)
    {
        MimeMessage mimeMessage = new();
        string sender = _configuration["Smtp:SenderEmail"] ?? "no-reply@hotelflow.local";
        mimeMessage.From.Add(MailboxAddress.Parse(sender));
        mimeMessage.To.Add(MailboxAddress.Parse(message.To));
        mimeMessage.Subject = message.Subject;
        mimeMessage.Body = new TextPart("plain") { Text = message.Body };

        if (message.Attachment is not null)
        {
            MimePart attachmentPart = new(message.Attachment.ContentType)
            {
                Content = new MimeContent(new MemoryStream(message.Attachment.Content)),
                ContentDisposition = new ContentDisposition(ContentDisposition.Attachment),
                ContentTransferEncoding = ContentEncoding.Base64,
                FileName = message.Attachment.FileName
            };
            mimeMessage.Body = new Multipart("mixed")
            {
                mimeMessage.Body,
                attachmentPart
            };
        }

        return mimeMessage;
    }

    protected virtual async Task SendMessageAsync(MimeMessage message, CancellationToken ct)
    {
        string host = _configuration["Smtp:Host"] ?? throw new InvalidOperationException("Smtp host is not configured");
        int port = int.TryParse(_configuration["Smtp:Port"], out int parsedPort) ? parsedPort : 587;
        using SmtpClient client = new();
        await client.ConnectAsync(host, port, SecureSocketOptions.StartTls, ct);
        await client.SendAsync(message, ct);
        await client.DisconnectAsync(true, ct);
    }
}

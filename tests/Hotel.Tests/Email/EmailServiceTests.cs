using System.Collections.Generic;
using Hotel.Core.Models.Email;
using Hotel.Services.Email;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Primitives;
using MimeKit;

namespace Hotel.Tests.Email;

public sealed class EmailServiceTests
{
    [Fact]
    public async Task SendAsync_ValidMessage_WritesToChannel()
    {
        EmailQueue queue = new();
        EmailService service = new(queue, new CapturingLogger<EmailService>());
        EmailAttachment attachment = new("invoice.pdf", new byte[] { 1, 2, 3 }, "application/pdf");

        await service.SendAsync("guest@example.com", "Confirmation", "Hello", attachment);
        EmailMessage message = await ReadSingleAsync(queue);

        Assert.Equal("guest@example.com", message.To);
        Assert.Equal("Confirmation", message.Subject);
        Assert.Equal("Hello", message.Body);
        Assert.NotNull(message.Attachment);
        Assert.Equal("invoice.pdf", message.Attachment!.FileName);
        Assert.Equal("application/pdf", message.Attachment.ContentType);
        Assert.Equal(new byte[] { 1, 2, 3 }, message.Attachment.Content);
    }

    [Fact]
    public async Task SendAsync_NullAttachment_WritesMessage()
    {
        EmailQueue queue = new();
        EmailService service = new(queue, new CapturingLogger<EmailService>());

        await service.SendAsync("guest@example.com", "Sans pièce jointe", "Hello", null);
        EmailMessage message = await ReadSingleAsync(queue);

        Assert.Equal("guest@example.com", message.To);
        Assert.Null(message.Attachment);
    }

    [Fact]
    public async Task SendAsync_CancelledToken_DoesNotEnqueue()
    {
        EmailQueue queue = new();
        EmailService service = new(queue, new CapturingLogger<EmailService>());
        using CancellationTokenSource cancelled = new();
        cancelled.Cancel();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(
            () => service.SendAsync("first@example.com", "First", "Body", null, cancelled.Token));

        await service.SendAsync("second@example.com", "Second", "Body", null);
        EmailMessage message = await ReadSingleAsync(queue);

        Assert.Equal("second@example.com", message.To);
    }

    [Fact]
    public async Task EmailBackgroundService_SmtpFailure_LogsAndContinues()
    {
        EmailQueue queue = new();
        CapturingLogger<EmailBackgroundService> logger = new();
        FailingOnceService service = new(queue, CreateConfiguration(), logger);
        await queue.WriteAsync(new EmailMessage("first@example.com", "First", "Body", null));
        await queue.WriteAsync(new EmailMessage("second@example.com", "Second", "Body", null));
        using CancellationTokenSource cts = new();

        Task run = service.RunAsync(cts.Token);
        await WaitUntilAsync(() => logger.Entries.Count >= 2);
        cts.Cancel();
        await run;

        Assert.Contains(logger.Entries, entry =>
            entry.Level == LogLevel.Error && entry.Message == "Email to first@example.com failed");
        Assert.Contains(logger.Entries, entry =>
            entry.Message == "Email sent to second@example.com with subject Second");
    }

    [Fact]
    public async Task EmailBackgroundService_MessageSent_LogsTemplate()
    {
        EmailQueue queue = new();
        CapturingLogger<EmailBackgroundService> logger = new();
        SucceedingService service = new(queue, CreateConfiguration(), logger);
        await queue.WriteAsync(new EmailMessage("guest@example.com", "Confirmation", "Body", null));
        using CancellationTokenSource cts = new();

        Task run = service.RunAsync(cts.Token);
        await WaitUntilAsync(() => logger.Entries.Count >= 1);
        cts.Cancel();
        await run;

        LogEntry entry = Assert.Single(logger.Entries);
        Assert.Equal(LogLevel.Information, entry.Level);
        Assert.Equal("Email sent to guest@example.com with subject Confirmation", entry.Message);
    }

    private static TestConfiguration CreateConfiguration() => new(new Dictionary<string, string?>
    {
        ["Smtp:Host"] = "localhost",
        ["Smtp:Port"] = "25",
        ["Smtp:SenderEmail"] = "no-reply@hotelflow.local"
    });

    private static async Task<EmailMessage> ReadSingleAsync(EmailQueue queue)
    {
        using CancellationTokenSource cts = new(TimeSpan.FromSeconds(5));
        await foreach (EmailMessage message in queue.ReadAllAsync(cts.Token))
        {
            return message;
        }

        throw new InvalidOperationException("No message was written to the queue.");
    }

    private static async Task WaitUntilAsync(Func<bool> condition)
    {
        DateTime deadline = DateTime.UtcNow.AddSeconds(5);
        while (!condition())
        {
            if (DateTime.UtcNow > deadline)
            {
                throw new TimeoutException("The expected logs were not produced in time.");
            }

            await Task.Delay(10);
        }
    }

    private sealed class SucceedingService : EmailBackgroundService
    {
        public SucceedingService(EmailQueue queue, IConfiguration configuration, ILogger<EmailBackgroundService> logger)
            : base(queue, configuration, logger)
        {
        }

        public Task RunAsync(CancellationToken ct) => ExecuteAsync(ct);

        protected override Task SendMessageAsync(MimeMessage message, CancellationToken ct) => Task.CompletedTask;
    }

    private sealed class FailingOnceService : EmailBackgroundService
    {
        private int _calls;

        public FailingOnceService(EmailQueue queue, IConfiguration configuration, ILogger<EmailBackgroundService> logger)
            : base(queue, configuration, logger)
        {
        }

        public Task RunAsync(CancellationToken ct) => ExecuteAsync(ct);

        protected override Task SendMessageAsync(MimeMessage message, CancellationToken ct)
        {
            _calls++;
            return _calls == 1
                ? Task.FromException(new InvalidOperationException("SMTP failure"))
                : Task.CompletedTask;
        }
    }

    private sealed class CapturingLogger<T> : ILogger<T>
    {
        public List<LogEntry> Entries { get; } = new();

        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;

        public bool IsEnabled(LogLevel logLevel) => true;

        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception,
            Func<TState, Exception?, string> formatter)
        {
            Entries.Add(new LogEntry(logLevel, formatter(state, exception)));
        }
    }

    private sealed record LogEntry(LogLevel Level, string Message);

    private sealed class TestConfiguration : IConfiguration
    {
        private readonly Dictionary<string, string?> _values;

        public TestConfiguration(Dictionary<string, string?> values)
        {
            _values = values;
        }

        public string? this[string key]
        {
            get => _values.TryGetValue(key, out string? value) ? value : null;
            set => _values[key] = value;
        }

        public IEnumerable<IConfigurationSection> GetChildren() => Array.Empty<IConfigurationSection>();

        public IChangeToken GetReloadToken() => new CancellationChangeToken(CancellationToken.None);

        public IConfigurationSection GetSection(string key) => throw new NotSupportedException();
    }
}

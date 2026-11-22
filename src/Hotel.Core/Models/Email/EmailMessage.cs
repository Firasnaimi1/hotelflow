#nullable enable

namespace Hotel.Core.Models.Email;

public sealed record EmailMessage(string To, string Subject, string Body, EmailAttachment? Attachment);

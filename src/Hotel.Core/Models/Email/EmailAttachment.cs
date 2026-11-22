#nullable enable

namespace Hotel.Core.Models.Email;

public sealed record EmailAttachment(string FileName, byte[] Content, string ContentType);

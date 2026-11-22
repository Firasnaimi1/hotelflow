#nullable enable

using System.Threading;
using System.Threading.Tasks;
using Hotel.Core.Models.Email;

namespace Hotel.Core.Abstractions;

public interface IEmailService
{
    Task SendAsync(string to, string subject, string body, EmailAttachment? attachment = null, CancellationToken ct = default);
}

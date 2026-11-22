#nullable enable

using System.Threading;
using System.Threading.Tasks;
using Hotel.Core.Models.Auth;

namespace Hotel.Core.Abstractions;

public interface IAuthService
{
    Task<AuthResult> LoginAsync(string email, string password, CancellationToken ct = default);
}

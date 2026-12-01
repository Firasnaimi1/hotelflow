using Hotel.Core.Abstractions;
using Microsoft.Extensions.Logging;

namespace Hotel.Services.Auth;

public sealed class BcryptPasswordService : IPasswordService
{
    private readonly ILogger<BcryptPasswordService> _logger;

    public BcryptPasswordService(ILogger<BcryptPasswordService> logger)
    {
        _logger = logger;
    }

    public string Hash(string plain)
    {
        return BCrypt.Net.BCrypt.HashPassword(plain);
    }

    public bool Verify(string plain, string hash)
    {
        if (string.IsNullOrWhiteSpace(hash))
        {
            return false;
        }

        try
        {
            return BCrypt.Net.BCrypt.Verify(plain, hash);
        }
        catch (BCrypt.Net.SaltParseException)
        {
            return false;
        }
    }
}

using Hotel.Core.Abstractions;

namespace Hotel.Services.Auth;

public sealed class BcryptPasswordService : IPasswordService
{
    public BcryptPasswordService()
    {
    }

    public string Hash(string plain) => throw new NotImplementedException();

    public bool Verify(string plain, string hash) => throw new NotImplementedException();
}

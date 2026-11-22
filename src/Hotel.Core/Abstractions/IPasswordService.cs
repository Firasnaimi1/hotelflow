#nullable enable

namespace Hotel.Core.Abstractions;

public interface IPasswordService
{
    string Hash(string plain);
    bool Verify(string plain, string hash);
}

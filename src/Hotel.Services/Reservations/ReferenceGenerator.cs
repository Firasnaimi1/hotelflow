namespace Hotel.Services.Reservations;

public sealed class ReferenceGenerator
{
    private readonly string _alphabet = "ABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789";

    public string Generate(DateOnly date)
    {
        Span<char> suffix = stackalloc char[6];
        for (int index = 0; index < suffix.Length; index++)
        {
            suffix[index] = _alphabet[Random.Shared.Next(_alphabet.Length)];
        }

        return $"HF-{date:yyyyMMdd}-{new string(suffix)}";
    }
}

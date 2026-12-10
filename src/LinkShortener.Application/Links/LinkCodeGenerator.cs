using System.Security.Cryptography;

namespace LinkShortener.Application.Links;

public sealed class LinkCodeGenerator : ILinkCodeGenerator
{
    private const string AllowedAlphabet = "23456789ABCDEFGHJKMNPQRSTUVWXYZ";

    public string Generate()
    {
        return string.Create(
            7,
            AllowedAlphabet,
            static (code, alphabet) =>
            {
                for (var index = 0; index < code.Length; index++)
                {
                    code[index] = alphabet[RandomNumberGenerator.GetInt32(alphabet.Length)];
                }
            });
    }
}

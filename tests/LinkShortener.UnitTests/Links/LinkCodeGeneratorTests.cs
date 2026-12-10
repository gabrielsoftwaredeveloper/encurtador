using LinkShortener.Application.Links;

namespace LinkShortener.UnitTests.Links;

public sealed class LinkCodeGeneratorTests
{
    private const string AllowedAlphabet = "23456789ABCDEFGHJKMNPQRSTUVWXYZ";

    [Fact]
    public void Generate_returns_seven_characters_from_the_allowed_alphabet()
    {
        var generator = new LinkCodeGenerator();

        for (var index = 0; index < 1000; index++)
        {
            var code = generator.Generate();

            Assert.Equal(7, code.Length);
            Assert.All(code, character => Assert.Contains(character, AllowedAlphabet));
        }
    }
}

using Resonance.Services.Broadcast;

namespace Resonance.Tests;

public class BotSecretTests
{
    [Fact]
    public void Parse_TrimsPastedText()
    {
        Assert.Equal("abc.def", BotSecret.Parse(" abc.def\r\n")?.Reveal());
        Assert.Null(BotSecret.Parse(null));
        Assert.Null(BotSecret.Parse(""));
        Assert.Null(BotSecret.Parse("  "));
    }

    [Fact]
    public void ToString_HidesTheSecret()
    {
        var secret = BotSecret.Parse("abc.def");

        Assert.Equal("***", $"{secret}");
    }

    [Fact]
    public void Redact_RemovesAProtectedSecret()
    {
        SecretRedactor.Protect(BotSecret.Parse("abc.def")!);

        Assert.Equal("token *** refused", SecretRedactor.Redact("token abc.def refused"));
        Assert.Equal("scene loaded", SecretRedactor.Redact("scene loaded"));
    }

    [Fact]
    public void Redact_RemovesEverySecretProtectedSoFar()
    {
        SecretRedactor.Protect(BotSecret.Parse("old.code")!);
        SecretRedactor.Protect(BotSecret.Parse("old.code.renewed")!);

        Assert.Equal("*** then ***", SecretRedactor.Redact("old.code then old.code.renewed"));
    }
}

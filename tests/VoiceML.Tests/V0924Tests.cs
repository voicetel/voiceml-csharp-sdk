using System;
using System.IO;
using System.Security.Cryptography;
using System.Text.Json;
using Xunit;

namespace VoiceML.Tests;

public sealed class V0924Tests
{
    [Fact]
    public void FixtureIsNormalizedCanonicalSnapshot()
    {
        var path = Path.Combine(AppContext.BaseDirectory, "Fixtures", "voiceml-openapi.json");
        using var document = JsonDocument.Parse(File.ReadAllText(path));

        Assert.Equal("0.9.25", document.RootElement.GetProperty("info").GetProperty("version").GetString());
        Assert.Equal("8bbf111270a6b96bef207a575af55cb628ae8202ba4e83ef6baa8f373e0970fc",
            Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(path))).ToLowerInvariant());
    }

    [Fact]
    public void BalanceDescriptionsUseLiveValuesAndFallbackStubs()
    {
        using var document = JsonDocument.Parse(File.ReadAllText(Path.Combine(
            AppContext.BaseDirectory, "Fixtures", "voiceml-openapi.json")));
        var properties = document.RootElement.GetProperty("paths")
            .GetProperty("/2010-04-01/Accounts/{AccountSid}/Balance.json")
            .GetProperty("get").GetProperty("responses").GetProperty("200")
            .GetProperty("content").GetProperty("application/json").GetProperty("schema")
            .GetProperty("properties");

        Assert.Equal(
            "The balance of the Account, in units specified by the currency. Live from carrier billing when the billing bridge answers; otherwise the fallback stub value 0.00.",
            properties.GetProperty("balance").GetProperty("description").GetString());
        Assert.Equal(
            "The units of currency for the account balance. Live from carrier billing when the billing bridge answers; otherwise the fallback stub value USD.",
            properties.GetProperty("currency").GetProperty("description").GetString());
    }
}

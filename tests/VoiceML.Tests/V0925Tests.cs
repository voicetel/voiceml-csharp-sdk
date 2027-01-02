using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Security.Cryptography;
using System.Text.Json;
using VoiceML;
using VoiceML.Models;
using Xunit;

namespace VoiceML.Tests;

public sealed class V0925Tests
{
    [Fact]
    public void FixtureIsNormalizedCanonicalSnapshot()
    {
        var path = Path.Combine(AppContext.BaseDirectory, "Fixtures", "voiceml-openapi.json");
        using var document = JsonDocument.Parse(File.ReadAllText(path));
        var root = document.RootElement;

        Assert.Equal("0.9.25", root.GetProperty("info").GetProperty("version").GetString());
        Assert.Equal("https://voiceml.voicetel.com",
            root.GetProperty("info").GetProperty("contact").GetProperty("url").GetString());
        Assert.Equal("https://voiceml.voicetel.com", root.GetProperty("servers")[0].GetProperty("url").GetString());
        Assert.Equal("8bbf111270a6b96bef207a575af55cb628ae8202ba4e83ef6baa8f373e0970fc",
            Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(path))).ToLowerInvariant());
    }

    [Fact]
    public void WebhookMethodSchemaAndModelAcceptNull()
    {
        using var document = JsonDocument.Parse(File.ReadAllText(Path.Combine(
            AppContext.BaseDirectory, "Fixtures", "voiceml-openapi.json")));
        var method = document.RootElement.GetProperty("components").GetProperty("schemas")
            .GetProperty("ConversationsV1ServiceWebhookConfiguration").GetProperty("properties")
            .GetProperty("method");

        Assert.Equal(new[] { "string", "null" },
            method.GetProperty("type").EnumerateArray().Select(value => value.GetString()!).ToArray());
        var enumValues = method.GetProperty("enum").EnumerateArray().ToArray();
        Assert.Equal(3, enumValues.Length);
        Assert.Equal("GET", enumValues[0].GetString());
        Assert.Equal("POST", enumValues[1].GetString());
        Assert.Equal(JsonValueKind.Null, enumValues[2].ValueKind);

        var configuration = JsonSerializer.Deserialize<ConversationsV1ServiceWebhookConfiguration>(
            "{\"method\":null}", Transport.JsonOptions);
        Assert.NotNull(configuration);
        Assert.Null(configuration!.Method);

        var property = typeof(ConversationsV1ServiceWebhookConfiguration).GetProperty(
            nameof(ConversationsV1ServiceWebhookConfiguration.Method));
        Assert.NotNull(property);
        Assert.Equal(NullabilityState.Nullable, new NullabilityInfoContext().Create(property!).ReadState);
    }
}

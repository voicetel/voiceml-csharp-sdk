using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace VoiceML.Models;

/// <summary>A SIP Domain's recording setting.</summary>
public sealed record SipDomainRecording
{
    /// <summary>Recording mode.</summary>
    [JsonPropertyName("mode")] public string Mode { get; init; } = "";

    /// <summary>Silence-trimming mode.</summary>
    [JsonPropertyName("trim")] public string Trim { get; init; } = "";
}

/// <summary>Body for updating a SIP Domain's recording setting.</summary>
public sealed record UpdateSipDomainRecordingRequest : IFormSerializable
{
    /// <summary>New recording mode.</summary>
    public string? Mode { get; init; }

    /// <summary>New silence-trimming mode.</summary>
    public string? Trim { get; init; }

    /// <inheritdoc/>
    public IEnumerable<KeyValuePair<string, string?>> ToForm()
    {
        yield return new("Mode", Mode);
        yield return new("Trim", Trim);
    }
}

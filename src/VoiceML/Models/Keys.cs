using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace VoiceML.Models;

/// <summary>An API key's public metadata. The secret is returned only by <see cref="NewKey"/>.</summary>
public record Key
{
    /// <summary>Key SID (<c>SK</c> + 32 hex).</summary>
    [JsonPropertyName("sid")] public string? Sid { get; init; }

    /// <summary>Human-readable name for the key.</summary>
    [JsonPropertyName("friendly_name")] public string? FriendlyName { get; init; }

    /// <summary>RFC 2822 creation timestamp.</summary>
    [JsonPropertyName("date_created")] public string? DateCreated { get; init; }

    /// <summary>RFC 2822 last-modification timestamp.</summary>
    [JsonPropertyName("date_updated")] public string? DateUpdated { get; init; }
}

/// <summary>A newly created API key, including its one-time secret.</summary>
public sealed record NewKey : Key
{
    /// <summary>The key secret, shown only in the create response.</summary>
    [JsonPropertyName("secret")] public string? Secret { get; init; }
}

/// <summary>Page of API key metadata.</summary>
public sealed record KeyList : Page
{
    /// <summary>The keys in this page.</summary>
    [JsonPropertyName("keys")] public List<Key> Keys { get; init; } = new();
}

/// <summary>Query parameters for <c>GET /Keys</c>.</summary>
public sealed record ListKeysParams
{
    /// <summary>Zero-based page index.</summary>
    public int? Page { get; init; }

    /// <summary>Requested page size.</summary>
    public int? PageSize { get; init; }

    /// <summary>Opaque continuation token supplied by the API.</summary>
    public string? PageToken { get; init; }

    /// <summary>Render the declared filters as query pairs.</summary>
    public IEnumerable<KeyValuePair<string, string?>> ToQuery()
    {
        yield return new("Page", Page?.ToString());
        yield return new("PageSize", PageSize?.ToString());
        yield return new("PageToken", PageToken);
    }
}

/// <summary>Body for <c>POST /Keys</c>.</summary>
public sealed record CreateKeyRequest : IFormSerializable
{
    /// <summary>Human-readable name for the new key.</summary>
    public string? FriendlyName { get; init; }

    /// <inheritdoc/>
    public IEnumerable<KeyValuePair<string, string?>> ToForm()
    {
        yield return new("FriendlyName", FriendlyName);
    }
}

/// <summary>Body for <c>POST /Keys/{Sid}</c>.</summary>
public sealed record UpdateKeyRequest : IFormSerializable
{
    /// <summary>New human-readable name for the key.</summary>
    public string? FriendlyName { get; init; }

    /// <inheritdoc/>
    public IEnumerable<KeyValuePair<string, string?>> ToForm()
    {
        yield return new("FriendlyName", FriendlyName);
    }
}

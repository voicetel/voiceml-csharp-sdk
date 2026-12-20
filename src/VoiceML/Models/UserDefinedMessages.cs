using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace VoiceML.Models;

/// <summary>A user-defined message delivered to a Voice SDK client on a live call.</summary>
public sealed record UserDefinedMessage
{
    /// <summary>Unique message SID (<c>KX</c> + 32 hex).</summary>
    [JsonPropertyName("sid")] public string Sid { get; init; } = "";

    /// <summary>Owning account SID.</summary>
    [JsonPropertyName("account_sid")] public string AccountSid { get; init; } = "";

    /// <summary>Call leg on which the message was delivered.</summary>
    [JsonPropertyName("call_sid")] public string CallSid { get; init; } = "";

    /// <summary>Creation timestamp.</summary>
    [JsonPropertyName("date_created")] public string DateCreated { get; init; } = "";
}

/// <summary>Body for <c>POST /Calls/{CallSid}/UserDefinedMessages.json</c>.</summary>
public sealed record CreateUserDefinedMessageRequest : IFormSerializable
{
    /// <summary>Required stringified JSON object delivered to the client.</summary>
    public required string Content { get; init; }

    /// <summary>Optional per-request deduplication token.</summary>
    public string? IdempotencyKey { get; init; }

    /// <inheritdoc/>
    public IEnumerable<KeyValuePair<string, string?>> ToForm()
    {
        yield return new("Content", Content);
        yield return new("IdempotencyKey", IdempotencyKey);
    }
}

/// <summary>A subscription to user-defined messages sent from a Voice SDK client during a call.</summary>
public sealed record UserDefinedMessageSubscription
{
    /// <summary>Subscription SID (<c>ZY</c> + 32 hex).</summary>
    [JsonPropertyName("sid")] public string? Sid { get; init; }

    /// <summary>Owning account SID.</summary>
    [JsonPropertyName("account_sid")] public string? AccountSid { get; init; }

    /// <summary>Call to which the subscription belongs.</summary>
    [JsonPropertyName("call_sid")] public string? CallSid { get; init; }

    /// <summary>Creation timestamp.</summary>
    [JsonPropertyName("date_created")] public string? DateCreated { get; init; }

    /// <summary>URI of this subscription.</summary>
    [JsonPropertyName("uri")] public string? Uri { get; init; }
}

/// <summary>Body for creating a user-defined-message subscription.</summary>
public sealed record CreateUserDefinedMessageSubscriptionRequest : IFormSerializable
{
    /// <summary>Webhook URL that receives user-defined-message events.</summary>
    public required string Callback { get; init; }

    /// <summary>Optional per-request deduplication token sent in the form body.</summary>
    public string? IdempotencyKey { get; init; }

    /// <summary>HTTP method for the callback: <c>GET</c> or <c>POST</c>.</summary>
    public string? Method { get; init; }

    /// <inheritdoc/>
    public IEnumerable<KeyValuePair<string, string?>> ToForm()
    {
        yield return new("Callback", Callback);
        yield return new("IdempotencyKey", IdempotencyKey);
        yield return new("Method", Method);
    }
}

using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace VoiceML.Models;

/// <summary>Per-channel capability flags on an <see cref="IncomingPhoneNumber"/>. VoiceML
/// is voice-only: <c>Voice = true</c>, the rest <c>false</c>.</summary>
public sealed record IncomingPhoneNumberCapabilities
{
    /// <summary>Whether voice is supported on this number.</summary>
    [JsonPropertyName("voice")] public bool Voice { get; init; }

    /// <summary>Whether SMS is supported. VoiceML always emits <c>false</c>.</summary>
    [JsonPropertyName("sms")] public bool Sms { get; init; }

    /// <summary>Whether MMS is supported. VoiceML always emits <c>false</c>.</summary>
    [JsonPropertyName("mms")] public bool Mms { get; init; }

    /// <summary>Whether fax is supported. VoiceML always emits <c>false</c>.</summary>
    [JsonPropertyName("fax")] public bool Fax { get; init; }
}

/// <summary>A Twilio-compatible IncomingPhoneNumber resource — a DID assigned to the tenant.
/// <para>The canonical identifier is <see cref="Sid"/> (<c>PN</c> + 32 hex). <see cref="PhoneNumber"/>
/// carries the E.164 form. Twilio-compat fields VoiceML doesn't track (SMS, regulatory,
/// emergency, trunking) emit safe defaults so strict-binding deserializers don't throw.</para></summary>
public sealed record IncomingPhoneNumber
{
    /// <summary>Twilio-format Phone Number SID (<c>PN</c> + 32 hex).</summary>
    [JsonPropertyName("sid")] public string? Sid { get; init; }

    /// <summary>Owning Account SID.</summary>
    [JsonPropertyName("account_sid")] public string? AccountSid { get; init; }

    /// <summary>E.164 phone number (leading <c>+</c>, 7-15 digits).</summary>
    [JsonPropertyName("phone_number")] public string? PhoneNumber { get; init; }

    /// <summary>Display name. Empty by default in v0.5.x.</summary>
    [JsonPropertyName("friendly_name")] public string? FriendlyName { get; init; }

    /// <summary>Twilio API version label (always <c>2010-04-01</c> for this surface).</summary>
    [JsonPropertyName("api_version")] public string? ApiVersion { get; init; }

    /// <summary>Resource URI under <c>/2010-04-01/Accounts/{AccountSid}/IncomingPhoneNumbers/{Sid}.json</c>.</summary>
    [JsonPropertyName("uri")] public string? Uri { get; init; }

    /// <summary>Twilio-compat origin: <c>twilio</c>, <c>hosted</c>, or empty.
    /// VoiceML emits empty (operator-managed provisioning model).</summary>
    [JsonPropertyName("origin")] public string? Origin { get; init; }

    /// <summary>Twilio-compat beta-inventory flag. VoiceML always emits <c>false</c>.</summary>
    [JsonPropertyName("beta")] public bool? Beta { get; init; }

    /// <summary>Per-channel capability flags.</summary>
    [JsonPropertyName("capabilities")] public IncomingPhoneNumberCapabilities? Capabilities { get; init; }

    /// <summary>Primary voice-URL — fetched on inbound calls.</summary>
    [JsonPropertyName("voice_url")] public string? VoiceUrl { get; init; }

    /// <summary>HTTP method for the voice URL (<c>GET</c> or <c>POST</c>).</summary>
    [JsonPropertyName("voice_method")] public string? VoiceMethod { get; init; }

    /// <summary>Voice fallback URL — fetched when the primary URL errors.</summary>
    [JsonPropertyName("voice_fallback_url")] public string? VoiceFallbackUrl { get; init; }

    /// <summary>HTTP method for the voice fallback URL.</summary>
    [JsonPropertyName("voice_fallback_method")] public string? VoiceFallbackMethod { get; init; }

    /// <summary>Twilio-compat linked Application SID. VoiceML emits empty.</summary>
    [JsonPropertyName("voice_application_sid")] public string? VoiceApplicationSid { get; init; }

    /// <summary>Twilio-compat CNAM lookup flag. VoiceML always emits <c>false</c>.</summary>
    [JsonPropertyName("voice_caller_id_lookup")] public bool? VoiceCallerIdLookup { get; init; }

    /// <summary>Twilio-compat: VoiceML routes inbound as <c>voice</c> only.</summary>
    [JsonPropertyName("voice_receive_mode")] public string? VoiceReceiveMode { get; init; }

    /// <summary>Webhook URL for inbound SMS routed through this number.</summary>
    [JsonPropertyName("sms_url")] public string? SmsUrl { get; init; }

    /// <summary>HTTP method used for the inbound SMS webhook.</summary>
    [JsonPropertyName("sms_method")] public string? SmsMethod { get; init; }

    /// <summary>Fallback SMS webhook used when the primary webhook fails.</summary>
    [JsonPropertyName("sms_fallback_url")] public string? SmsFallbackUrl { get; init; }

    /// <summary>HTTP method used for the fallback SMS webhook.</summary>
    [JsonPropertyName("sms_fallback_method")] public string? SmsFallbackMethod { get; init; }

    /// <summary>Linked Application SID supplying this number's SMS routing configuration.</summary>
    [JsonPropertyName("sms_application_sid")] public string? SmsApplicationSid { get; init; }

    /// <summary>Twilio-compat lifecycle webhook. VoiceML emits empty.</summary>
    [JsonPropertyName("status_callback")] public string? StatusCallback { get; init; }

    /// <summary>Twilio-compat: empty.</summary>
    [JsonPropertyName("status_callback_method")] public string? StatusCallbackMethod { get; init; }

    /// <summary>Twilio-compat SIP trunk SID. VoiceML emits empty.</summary>
    [JsonPropertyName("trunk_sid")] public string? TrunkSid { get; init; }

    /// <summary>Twilio-compat regulatory address SID. Not tracked.</summary>
    [JsonPropertyName("address_sid")] public string? AddressSid { get; init; }

    /// <summary>Twilio-compat address requirements: VoiceML emits <c>none</c>.</summary>
    [JsonPropertyName("address_requirements")] public string? AddressRequirements { get; init; }

    /// <summary>Twilio-compat business-identity SID. Not tracked.</summary>
    [JsonPropertyName("identity_sid")] public string? IdentitySid { get; init; }

    /// <summary>Twilio-compat regulatory bundle SID. Not tracked.</summary>
    [JsonPropertyName("bundle_sid")] public string? BundleSid { get; init; }

    /// <summary>Twilio-compat E911 registration. Not handled.</summary>
    [JsonPropertyName("emergency_status")] public string? EmergencyStatus { get; init; }

    /// <summary>Twilio-compat E911 address SID. Not tracked.</summary>
    [JsonPropertyName("emergency_address_sid")] public string? EmergencyAddressSid { get; init; }

    /// <summary>Twilio-compat E911 registration state. Not tracked.</summary>
    [JsonPropertyName("emergency_address_status")] public string? EmergencyAddressStatus { get; init; }

    /// <summary>Twilio-compat provisioning status. Empty (not modelled).</summary>
    [JsonPropertyName("status")] public string? Status { get; init; }

    /// <summary>Twilio-compat number type (<c>local</c>, <c>toll-free</c>, <c>mobile</c>, etc.).
    /// Added in spec v0.6.2 (D6). VoiceML emits the operator-declared classification or empty.</summary>
    [JsonPropertyName("type")] public string? Type { get; init; }

    /// <summary>Twilio-compat subresource map (e.g. <c>assigned_add_ons</c>).</summary>
    [JsonPropertyName("subresource_uris")] public Dictionary<string, string>? SubresourceUris { get; init; }

    /// <summary>RFC 3339 creation timestamp.</summary>
    [JsonPropertyName("date_created")] public string? DateCreated { get; init; }

    /// <summary>RFC 3339 last-modification timestamp.</summary>
    [JsonPropertyName("date_updated")] public string? DateUpdated { get; init; }
}

/// <summary>List response for <c>GET /IncomingPhoneNumbers.json</c>.</summary>
public sealed record IncomingPhoneNumberList : Page
{
    /// <summary>The page of <see cref="IncomingPhoneNumber"/> resources.</summary>
    [JsonPropertyName("incoming_phone_numbers")]
    public List<IncomingPhoneNumber> IncomingPhoneNumbers { get; init; } = new();
}

/// <summary>Query-string params for <c>GET /IncomingPhoneNumbers.json</c>.</summary>
public sealed record ListIncomingPhoneNumbersOptions
{
    /// <summary>Filter on the number: a partial number where <c>*</c> stands for any one
    /// digit, matched anywhere in the number's digits.</summary>
    public string? PhoneNumber { get; init; }

    /// <summary>Filter on the whole friendly name (the formatted number), matched
    /// case-insensitively.</summary>
    public string? FriendlyName { get; init; }

    /// <summary>Beta-inventory filter. VoiceML has no beta numbers, so this excludes nothing.</summary>
    public bool? Beta { get; init; }

    /// <summary>Origin filter: <c>twilio</c> passes every number; <c>hosted</c> passes none.</summary>
    public string? Origin { get; init; }

    /// <summary>Zero-based page index.</summary>
    public int? Page { get; init; }

    /// <summary>Page size.</summary>
    public int? PageSize { get; init; }

    /// <summary>Opaque cursor for the next page (spec v0.6.4).</summary>
    public string? PageToken { get; init; }

    /// <summary>Render as a query-parameter sequence.</summary>
    public IEnumerable<KeyValuePair<string, string?>> ToQuery()
    {
        yield return new("PhoneNumber", PhoneNumber);
        yield return new("FriendlyName", FriendlyName);
        yield return new("Beta", FormHelpers.BoolStr(Beta));
        yield return new("Origin", Origin);
        yield return new("Page", Page?.ToString());
        yield return new("PageSize", PageSize?.ToString());
        yield return new("PageToken", PageToken);
    }
}

/// <summary>Query params for type-specific <c>/IncomingPhoneNumbers/{Local,Mobile,TollFree}</c> list endpoints.</summary>
public sealed record ListTypedIncomingPhoneNumbersOptions
{
    /// <summary>Exact-match E.164 filter.</summary>
    public string? PhoneNumber { get; init; }

    /// <summary>Friendly name filter.</summary>
    public string? FriendlyName { get; init; }

    /// <summary>Beta filter.</summary>
    public bool? Beta { get; init; }

    /// <summary>Origin filter.</summary>
    public string? Origin { get; init; }

    /// <summary>Zero-based page index.</summary>
    public int? Page { get; init; }

    /// <summary>Page size.</summary>
    public int? PageSize { get; init; }

    /// <summary>Opaque cursor for the next page.</summary>
    public string? PageToken { get; init; }

    /// <summary>Render as a query-parameter sequence.</summary>
    public IEnumerable<KeyValuePair<string, string?>> ToQuery()
    {
        yield return new("PhoneNumber", PhoneNumber);
        yield return new("FriendlyName", FriendlyName);
        yield return new("Beta", FormHelpers.BoolStr(Beta));
        yield return new("Origin", Origin);
        yield return new("Page", Page?.ToString());
        yield return new("PageSize", PageSize?.ToString());
        yield return new("PageToken", PageToken);
    }
}

/// <summary>Body for <c>POST /IncomingPhoneNumbers.json</c>. <see cref="PhoneNumber"/> is
/// required; voice routing fields are optional. Re-POSTing the same number from the same
/// tenant rebinds voice routing (idempotent).</summary>
public sealed record CreateIncomingPhoneNumberOptions : IFormSerializable
{
    /// <summary>E.164 phone number to claim/rebind.</summary>
    public required string PhoneNumber { get; init; }

    /// <summary>Primary voice URL.</summary>
    public string? VoiceUrl { get; init; }

    /// <summary>HTTP method for the voice URL.</summary>
    public string? VoiceMethod { get; init; }

    /// <summary>Voice fallback URL.</summary>
    public string? VoiceFallbackUrl { get; init; }

    /// <summary>HTTP method for the voice fallback URL.</summary>
    public string? VoiceFallbackMethod { get; init; }

    /// <summary>Inbound-SMS webhook URL for this number.</summary>
    public string? SmsUrl { get; init; }

    /// <summary>HTTP method for <see cref="SmsUrl"/> (<c>GET</c> or <c>POST</c>).</summary>
    public string? SmsMethod { get; init; }

    /// <summary>Called when requesting or executing the TwiML at <see cref="SmsUrl"/> fails.</summary>
    public string? SmsFallbackUrl { get; init; }

    /// <summary>HTTP method for <see cref="SmsFallbackUrl"/>.</summary>
    public string? SmsFallbackMethod { get; init; }

    /// <summary>Linked <c>AP…</c> Application SID that supplies the SMS webhook configuration
    /// for this number.</summary>
    public string? SmsApplicationSid { get; init; }

    /// <summary>Linked <c>AP…</c> Application SID whose voice configuration wins outright
    /// over this number's own <c>Voice…</c> fields.</summary>
    public string? VoiceApplicationSid { get; init; }

    /// <summary>Number-level lifecycle webhook for inbound calls to this number.</summary>
    public string? StatusCallback { get; init; }

    /// <summary>HTTP method for <see cref="StatusCallback"/> (<c>GET</c> or <c>POST</c>).</summary>
    public string? StatusCallbackMethod { get; init; }

    /// <summary>Whether inbound calls to this number look up the caller's CNAM name.</summary>
    public bool? VoiceCallerIdLookup { get; init; }

    /// <inheritdoc/>
    public IEnumerable<KeyValuePair<string, string?>> ToForm()
    {
        yield return new("PhoneNumber", PhoneNumber);
        yield return new("VoiceUrl", VoiceUrl);
        yield return new("VoiceMethod", VoiceMethod);
        yield return new("VoiceFallbackUrl", VoiceFallbackUrl);
        yield return new("VoiceFallbackMethod", VoiceFallbackMethod);
        yield return new("SmsUrl", SmsUrl);
        yield return new("SmsMethod", SmsMethod);
        yield return new("SmsFallbackUrl", SmsFallbackUrl);
        yield return new("SmsFallbackMethod", SmsFallbackMethod);
        yield return new("SmsApplicationSid", SmsApplicationSid);
        yield return new("VoiceApplicationSid", VoiceApplicationSid);
        yield return new("StatusCallback", StatusCallback);
        yield return new("StatusCallbackMethod", StatusCallbackMethod);
        yield return new("VoiceCallerIdLookup", FormHelpers.BoolStr(VoiceCallerIdLookup));
    }
}

/// <summary>Body for <c>POST /IncomingPhoneNumbers/{Sid}.json</c>. Only-set-fields-touched.</summary>
public sealed record UpdateIncomingPhoneNumberOptions : IFormSerializable
{
    /// <summary>Primary voice URL.</summary>
    public string? VoiceUrl { get; init; }

    /// <summary>HTTP method for the voice URL.</summary>
    public string? VoiceMethod { get; init; }

    /// <summary>Voice fallback URL.</summary>
    public string? VoiceFallbackUrl { get; init; }

    /// <summary>HTTP method for the voice fallback URL.</summary>
    public string? VoiceFallbackMethod { get; init; }

    /// <summary>Inbound-SMS webhook URL for this number.</summary>
    public string? SmsUrl { get; init; }

    /// <summary>HTTP method for <see cref="SmsUrl"/> (<c>GET</c> or <c>POST</c>).</summary>
    public string? SmsMethod { get; init; }

    /// <summary>Called when requesting or executing the TwiML at <see cref="SmsUrl"/> fails.</summary>
    public string? SmsFallbackUrl { get; init; }

    /// <summary>HTTP method for <see cref="SmsFallbackUrl"/>.</summary>
    public string? SmsFallbackMethod { get; init; }

    /// <summary>Linked <c>AP…</c> Application SID that supplies the SMS webhook configuration
    /// for this number.</summary>
    public string? SmsApplicationSid { get; init; }

    /// <summary>Linked <c>AP…</c> Application SID whose voice configuration wins outright
    /// over this number's own <c>Voice…</c> fields.</summary>
    public string? VoiceApplicationSid { get; init; }

    /// <summary>Number-level lifecycle webhook for inbound calls to this number.</summary>
    public string? StatusCallback { get; init; }

    /// <summary>HTTP method for <see cref="StatusCallback"/> (<c>GET</c> or <c>POST</c>).</summary>
    public string? StatusCallbackMethod { get; init; }

    /// <summary>Whether inbound calls to this number look up the caller's CNAM name.</summary>
    public bool? VoiceCallerIdLookup { get; init; }

    /// <inheritdoc/>
    public IEnumerable<KeyValuePair<string, string?>> ToForm()
    {
        yield return new("VoiceUrl", VoiceUrl);
        yield return new("VoiceMethod", VoiceMethod);
        yield return new("VoiceFallbackUrl", VoiceFallbackUrl);
        yield return new("VoiceFallbackMethod", VoiceFallbackMethod);
        yield return new("SmsUrl", SmsUrl);
        yield return new("SmsMethod", SmsMethod);
        yield return new("SmsFallbackUrl", SmsFallbackUrl);
        yield return new("SmsFallbackMethod", SmsFallbackMethod);
        yield return new("SmsApplicationSid", SmsApplicationSid);
        yield return new("VoiceApplicationSid", VoiceApplicationSid);
        yield return new("StatusCallback", StatusCallback);
        yield return new("StatusCallbackMethod", StatusCallbackMethod);
        yield return new("VoiceCallerIdLookup", FormHelpers.BoolStr(VoiceCallerIdLookup));
    }
}

/// <summary>Body for the type-specific <c>POST /IncomingPhoneNumbers/{Local,Mobile,TollFree}</c>
/// endpoints. They accept the same routing fields as the untyped
/// <see cref="CreateIncomingPhoneNumberOptions"/>; only <see cref="PhoneNumber"/> is required.</summary>
public sealed record CreateTypedIncomingPhoneNumberOptions : IFormSerializable
{
    /// <summary>E.164 phone number to claim.</summary>
    public required string PhoneNumber { get; init; }

    /// <summary>Primary voice URL.</summary>
    public string? VoiceUrl { get; init; }

    /// <summary>HTTP method for the voice URL.</summary>
    public string? VoiceMethod { get; init; }

    /// <summary>Voice fallback URL.</summary>
    public string? VoiceFallbackUrl { get; init; }

    /// <summary>HTTP method for the voice fallback URL.</summary>
    public string? VoiceFallbackMethod { get; init; }

    /// <summary>Inbound-SMS webhook URL for this number.</summary>
    public string? SmsUrl { get; init; }

    /// <summary>HTTP method for <see cref="SmsUrl"/> (<c>GET</c> or <c>POST</c>).</summary>
    public string? SmsMethod { get; init; }

    /// <summary>Called when requesting or executing the TwiML at <see cref="SmsUrl"/> fails.</summary>
    public string? SmsFallbackUrl { get; init; }

    /// <summary>HTTP method for <see cref="SmsFallbackUrl"/>.</summary>
    public string? SmsFallbackMethod { get; init; }

    /// <summary>Linked <c>AP…</c> Application SID that supplies the SMS webhook configuration
    /// for this number.</summary>
    public string? SmsApplicationSid { get; init; }

    /// <summary>Linked <c>AP…</c> Application SID whose voice configuration wins outright
    /// over this number's own <c>Voice…</c> fields.</summary>
    public string? VoiceApplicationSid { get; init; }

    /// <summary>Number-level lifecycle webhook for inbound calls to this number.</summary>
    public string? StatusCallback { get; init; }

    /// <summary>HTTP method for <see cref="StatusCallback"/> (<c>GET</c> or <c>POST</c>).</summary>
    public string? StatusCallbackMethod { get; init; }

    /// <summary>Whether inbound calls to this number look up the caller's CNAM name.</summary>
    public bool? VoiceCallerIdLookup { get; init; }

    /// <inheritdoc/>
    public IEnumerable<KeyValuePair<string, string?>> ToForm()
    {
        yield return new("PhoneNumber", PhoneNumber);
        yield return new("VoiceUrl", VoiceUrl);
        yield return new("VoiceMethod", VoiceMethod);
        yield return new("VoiceFallbackUrl", VoiceFallbackUrl);
        yield return new("VoiceFallbackMethod", VoiceFallbackMethod);
        yield return new("SmsUrl", SmsUrl);
        yield return new("SmsMethod", SmsMethod);
        yield return new("SmsFallbackUrl", SmsFallbackUrl);
        yield return new("SmsFallbackMethod", SmsFallbackMethod);
        yield return new("SmsApplicationSid", SmsApplicationSid);
        yield return new("VoiceApplicationSid", VoiceApplicationSid);
        yield return new("StatusCallback", StatusCallback);
        yield return new("StatusCallbackMethod", StatusCallbackMethod);
        yield return new("VoiceCallerIdLookup", FormHelpers.BoolStr(VoiceCallerIdLookup));
    }
}

using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace VoiceML.Models;

/// <summary>Status callback block inside a Voice v2 Recording Configuration.</summary>
public sealed class VoiceV2RecordingStatusCallback
{
    /// <summary>Events that trigger a callback (in-progress, completed, absent, failed).</summary>
    [JsonPropertyName("events")] public List<string>? Events { get; set; }

    /// <summary>HTTP method for the callback (GET or POST).</summary>
    [JsonPropertyName("method")] public string? Method { get; set; }

    /// <summary>Callback URL.</summary>
    [JsonPropertyName("url")] public string? Url { get; set; }
}

/// <summary>Composition policy (channels, track, trim) of a Recording Configuration.</summary>
public sealed class VoiceV2RecordingCompositionPolicy
{
    /// <summary>Audio channels (dual or mono).</summary>
    [JsonPropertyName("channels")] public string? Channels { get; set; }

    /// <summary>Track (inbound, outbound, or both).</summary>
    [JsonPropertyName("track")] public string? Track { get; set; }

    /// <summary>Silence trimming (trim-silence or do-not-trim).</summary>
    [JsonPropertyName("trim")] public string? Trim { get; set; }
}

/// <summary>One <c>features</c> entry of a Voice v2 Recording Configuration.</summary>
public sealed class VoiceV2RecordingFeature
{
    /// <summary>Optional description.</summary>
    [JsonPropertyName("description")] public string? Description { get; set; }

    /// <summary>Feature identifier.</summary>
    [JsonPropertyName("featureId")] public string? FeatureId { get; set; }

    /// <summary>Feature type (transcriptionConfiguration).</summary>
    [JsonPropertyName("type")] public string? Type { get; set; }
}

/// <summary>One <c>mediaTransformations</c> entry of a Voice v2 Recording Configuration.</summary>
public sealed class VoiceV2RecordingMediaTransformation
{
    /// <summary>Optional description.</summary>
    [JsonPropertyName("description")] public string? Description { get; set; }

    /// <summary>Media transformation identifier.</summary>
    [JsonPropertyName("mediaTransformationId")] public string? MediaTransformationId { get; set; }

    /// <summary>Transformation type (redactionConfiguration).</summary>
    [JsonPropertyName("type")] public string? Type { get; set; }
}

/// <summary>Configuration object inside a Voice v2 Recording Configuration (camelCase wire keys).</summary>
public sealed class VoiceV2RecordingConfigurationObject
{
    /// <summary>Optional callback for call recordings.</summary>
    [JsonPropertyName("callRecordingStatusCallback")] public VoiceV2RecordingStatusCallback? CallRecordingStatusCallback { get; set; }

    /// <summary>Optional composition policy.</summary>
    [JsonPropertyName("compositionPolicy")] public VoiceV2RecordingCompositionPolicy? CompositionPolicy { get; set; }

    /// <summary>Optional callback for conference recordings.</summary>
    [JsonPropertyName("conferenceRecordingStatusCallback")] public VoiceV2RecordingStatusCallback? ConferenceRecordingStatusCallback { get; set; }

    /// <summary>Configuration type (<c>Recording</c>).</summary>
    [JsonPropertyName("configurationType")] public string? ConfigurationType { get; set; }

    /// <summary>Optional feature list.</summary>
    [JsonPropertyName("features")] public List<VoiceV2RecordingFeature>? Features { get; set; }

    /// <summary>Optional media transformations.</summary>
    [JsonPropertyName("mediaTransformations")] public List<VoiceV2RecordingMediaTransformation>? MediaTransformations { get; set; }
}

/// <summary>JSON request body for creating or full-replacing a Voice v2 Recording Configuration.</summary>
public sealed class VoiceV2RecordingConfigurationRequest
{
    /// <summary>Configuration object (required; <c>configurationType</c> Recording).</summary>
    [JsonPropertyName("configuration")] public VoiceV2RecordingConfigurationObject Configuration { get; set; } = new();

    /// <summary>Optional human-readable description.</summary>
    [JsonPropertyName("description")] public string? Description { get; set; }

    /// <summary>Optional unique name (reserved for account namespace; wire key <c>unique_name</c>).</summary>
    [JsonPropertyName("unique_name")] public string? UniqueName { get; set; }
}

/// <summary>Meta block of a Voice v2 Recording Configurations list page.</summary>
public sealed class VoiceV2RecordingListMeta
{
    /// <summary>Whether the page uses a direct token.</summary>
    [JsonPropertyName("direct_token")] public bool? DirectToken { get; set; }

    /// <summary>List key of the envelope.</summary>
    [JsonPropertyName("list_key")] public string? ListKey { get; set; }

    /// <summary>Opaque token for the next page, or null when on the last page.</summary>
    [JsonPropertyName("next_token")] public string? NextToken { get; set; }

    /// <summary>Page size of this page.</summary>
    [JsonPropertyName("page_size")] public int? PageSize { get; set; }

    /// <summary>Opaque token for the previous page, or null when on the first page.</summary>
    [JsonPropertyName("previous_token")] public string? PreviousToken { get; set; }
}

/// <summary>A Voice v2 Recording Configuration resource.</summary>
public sealed class VoiceV2RecordingConfiguration
{
    /// <summary>Owning account SID.</summary>
    [JsonPropertyName("account_sid")] public string? AccountSid { get; set; }

    /// <summary>Configuration settings object.</summary>
    [JsonPropertyName("configuration")] public VoiceV2RecordingConfigurationObject? Configuration { get; set; }

    /// <summary>Creation timestamp (RFC 3339).</summary>
    [JsonPropertyName("date_created")] public string? DateCreated { get; set; }

    /// <summary>Last update timestamp (RFC 3339).</summary>
    [JsonPropertyName("date_updated")] public string? DateUpdated { get; set; }

    /// <summary>Optional description.</summary>
    [JsonPropertyName("description")] public string? Description { get; set; }

    /// <summary>Configuration identifier (<c>voice_recordingconfiguration_…</c>).</summary>
    [JsonPropertyName("id")] public string? Id { get; set; }

    /// <summary>Optional unique name.</summary>
    [JsonPropertyName("unique_name")] public string? UniqueName { get; set; }
}

/// <summary>One <c>content</c>/<c>meta</c> page of Voice v2 Recording Configurations.</summary>
public sealed class VoiceV2RecordingConfigurationList
{
    /// <summary>Configurations on this page.</summary>
    [JsonPropertyName("content")] public List<VoiceV2RecordingConfiguration> Content { get; set; } = new();

    /// <summary>Pagination meta block.</summary>
    [JsonPropertyName("meta")] public VoiceV2RecordingListMeta? Meta { get; set; }
}

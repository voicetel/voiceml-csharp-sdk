using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace VoiceML.Models;

/// <summary>A country and its dialing-permission flags.</summary>
public sealed record VoiceV1DialingPermissionsCountry
{
    /// <summary>Continent containing the country.</summary>
    [JsonPropertyName("continent")] public string? Continent { get; init; }

    /// <summary>Telephone country codes assigned to the country.</summary>
    [JsonPropertyName("country_codes")] public List<string>? CountryCodes { get; init; }

    /// <summary>Whether high-risk special numbers are enabled.</summary>
    [JsonPropertyName("high_risk_special_numbers_enabled")] public bool? HighRiskSpecialNumbersEnabled { get; init; }

    /// <summary>Whether high-risk toll-fraud numbers are enabled.</summary>
    [JsonPropertyName("high_risk_tollfraud_numbers_enabled")] public bool? HighRiskTollfraudNumbersEnabled { get; init; }

    /// <summary>ISO country code.</summary>
    [JsonPropertyName("iso_code")] public string? IsoCode { get; init; }

    /// <summary>Related resource URLs.</summary>
    [JsonPropertyName("links")] public Dictionary<string, string>? Links { get; init; }

    /// <summary>Whether low-risk numbers are enabled.</summary>
    [JsonPropertyName("low_risk_numbers_enabled")] public bool? LowRiskNumbersEnabled { get; init; }

    /// <summary>Country name.</summary>
    [JsonPropertyName("name")] public string? Name { get; init; }

    /// <summary>Absolute URL of this country resource.</summary>
    [JsonPropertyName("url")] public string? Url { get; init; }
}

/// <summary>Page of dialing-permission countries.</summary>
public sealed record VoiceV1DialingPermissionsCountryList : IV1PagedList
{
    /// <summary>Countries in this page.</summary>
    [JsonPropertyName("content")] public List<VoiceV1DialingPermissionsCountry> Content { get; init; } = new();

    /// <summary>Pagination metadata.</summary>
    [JsonPropertyName("meta")] public VoiceV1Meta Meta { get; init; } = new();
}

/// <summary>Result of a bulk country dialing-permission update.</summary>
public sealed record VoiceV1DialingPermissionsCountryBulkUpdate
{
    /// <summary>Number of countries updated.</summary>
    [JsonPropertyName("update_count")] public int UpdateCount { get; init; }

    /// <summary>Update request echoed by the API.</summary>
    [JsonPropertyName("update_request")] public string? UpdateRequest { get; init; }
}

/// <summary>A high-risk special-number prefix.</summary>
public sealed record VoiceV1DialingPermissionsHrsPrefix
{
    /// <summary>Telephone number prefix.</summary>
    [JsonPropertyName("prefix")] public string? Prefix { get; init; }
}

/// <summary>Page of high-risk special-number prefixes.</summary>
public sealed record VoiceV1DialingPermissionsHrsPrefixList : IV1PagedList
{
    /// <summary>Prefixes in this page.</summary>
    [JsonPropertyName("content")] public List<VoiceV1DialingPermissionsHrsPrefix> Content { get; init; } = new();

    /// <summary>Pagination metadata.</summary>
    [JsonPropertyName("meta")] public VoiceV1Meta Meta { get; init; } = new();
}

/// <summary>Query parameters for listing dialing-permission countries.</summary>
public sealed record ListVoiceV1DialingPermissionsCountriesParams
{
    /// <summary>Filter by ISO country code.</summary>
    public string? IsoCode { get; init; }

    /// <summary>Filter by continent.</summary>
    public string? Continent { get; init; }

    /// <summary>Filter by telephone country code.</summary>
    public string? CountryCode { get; init; }

    /// <summary>Filter by the low-risk-numbers flag.</summary>
    public string? LowRiskNumbersEnabled { get; init; }

    /// <summary>Filter by the high-risk-special-numbers flag.</summary>
    public string? HighRiskSpecialNumbersEnabled { get; init; }

    /// <summary>Filter by the high-risk-toll-fraud-numbers flag.</summary>
    public string? HighRiskTollfraudNumbersEnabled { get; init; }

    /// <summary>Requested page size.</summary>
    public int? PageSize { get; init; }

    /// <summary>Zero-based page index.</summary>
    public int? Page { get; init; }

    /// <summary>Opaque continuation token supplied by the API.</summary>
    public string? PageToken { get; init; }

    /// <summary>Render the declared filters as query pairs.</summary>
    public IEnumerable<KeyValuePair<string, string?>> ToQuery()
    {
        yield return new("IsoCode", IsoCode);
        yield return new("Continent", Continent);
        yield return new("CountryCode", CountryCode);
        yield return new("LowRiskNumbersEnabled", LowRiskNumbersEnabled);
        yield return new("HighRiskSpecialNumbersEnabled", HighRiskSpecialNumbersEnabled);
        yield return new("HighRiskTollfraudNumbersEnabled", HighRiskTollfraudNumbersEnabled);
        yield return new("PageSize", PageSize?.ToString());
        yield return new("Page", Page?.ToString());
        yield return new("PageToken", PageToken);
    }
}

/// <summary>Query parameters for listing high-risk special-number prefixes.</summary>
public sealed record ListVoiceV1DialingPermissionsHrsPrefixesParams
{
    /// <summary>Requested page size.</summary>
    public int? PageSize { get; init; }

    /// <summary>Zero-based page index.</summary>
    public int? Page { get; init; }

    /// <summary>Opaque continuation token supplied by the API.</summary>
    public string? PageToken { get; init; }

    /// <summary>Render the declared filters as query pairs.</summary>
    public IEnumerable<KeyValuePair<string, string?>> ToQuery()
    {
        yield return new("PageSize", PageSize?.ToString());
        yield return new("Page", Page?.ToString());
        yield return new("PageToken", PageToken);
    }
}

/// <summary>Body for a bulk country dialing-permission update.</summary>
public sealed record CreateVoiceV1DialingPermissionsCountryBulkUpdateRequest : IFormSerializable
{
    /// <summary>JSON array of country updates, with every field required by the API.</summary>
    public required string UpdateRequest { get; init; }

    /// <inheritdoc/>
    public IEnumerable<KeyValuePair<string, string?>> ToForm()
    {
        yield return new("UpdateRequest", UpdateRequest);
    }
}

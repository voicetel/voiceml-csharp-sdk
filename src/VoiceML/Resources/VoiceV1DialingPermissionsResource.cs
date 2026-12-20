using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using VoiceML.Exceptions;
using VoiceML.Models;

namespace VoiceML.Resources;

/// <summary>Operations on <c>/v1/DialingPermissions</c>.</summary>
public sealed class VoiceV1DialingPermissionsResource
{
    /// <summary>List and fetch countries and their high-risk special prefixes.</summary>
    public VoiceV1DialingPermissionsCountriesResource Countries { get; }

    /// <summary>Apply dialing-permission updates to multiple countries.</summary>
    public VoiceV1DialingPermissionsBulkCountryUpdatesResource BulkCountryUpdates { get; }

    internal VoiceV1DialingPermissionsResource(Transport transport)
    {
        Countries = new VoiceV1DialingPermissionsCountriesResource(transport);
        BulkCountryUpdates = new VoiceV1DialingPermissionsBulkCountryUpdatesResource(transport);
    }
}

/// <summary>Operations on <c>/v1/DialingPermissions/Countries</c>.</summary>
public sealed class VoiceV1DialingPermissionsCountriesResource
{
    private readonly Transport _transport;

    internal VoiceV1DialingPermissionsCountriesResource(Transport transport) { _transport = transport; }

    /// <summary>Fetch a linked page, refusing foreign origins before credentials are sent.</summary>
    public Task<T?> NextPageAsync<T>(T page, CancellationToken ct = default) where T : class, IV1PagedList
        => string.IsNullOrEmpty(page.Meta?.NextPageUrl)
            ? Task.FromResult<T?>(null)
            : _transport.SendV1NextPageAsync<T>(page.Meta!.NextPageUrl!, ct);

    /// <summary>List countries and their dialing-permission flags.</summary>
    public async Task<VoiceV1DialingPermissionsCountryList> ListAsync(
        ListVoiceV1DialingPermissionsCountriesParams? filter = null,
        CancellationToken ct = default)
    {
        var p = filter ?? new ListVoiceV1DialingPermissionsCountriesParams();
        return await _transport.SendAsync<VoiceV1DialingPermissionsCountryList>(
            HttpMethod.Get,
            "/v1/DialingPermissions/Countries",
            queryParams: p.ToQuery(),
            ct: ct).ConfigureAwait(false) ?? new VoiceV1DialingPermissionsCountryList();
    }

    /// <summary>Fetch one country by ISO country code.</summary>
    public async Task<VoiceV1DialingPermissionsCountry> GetAsync(string isoCode, CancellationToken ct = default)
    {
        var result = await _transport.SendAsync<VoiceV1DialingPermissionsCountry>(
            HttpMethod.Get,
            $"/v1/DialingPermissions/Countries/{PathSegment.Encode(isoCode)}",
            ct: ct).ConfigureAwait(false);
        return result ?? throw new ApiException("empty body on GET /v1/DialingPermissions/Countries/{isoCode}", 200);
    }

    /// <summary>Scope to a country's high-risk special-number prefixes.</summary>
    public VoiceV1DialingPermissionsHrsPrefixesScope HighRiskSpecialPrefixes(string isoCode) => new(_transport, isoCode);
}

/// <summary>Operations on a country's <c>HighRiskSpecialPrefixes</c> collection.</summary>
public sealed class VoiceV1DialingPermissionsHrsPrefixesScope
{
    private readonly Transport _transport;
    private readonly string _isoCode;

    internal VoiceV1DialingPermissionsHrsPrefixesScope(Transport transport, string isoCode)
    {
        _transport = transport;
        _isoCode = isoCode;
    }

    private string BasePath => $"/v1/DialingPermissions/Countries/{PathSegment.Encode(_isoCode)}/HighRiskSpecialPrefixes";

    /// <summary>Fetch a linked page, refusing foreign origins before credentials are sent.</summary>
    public Task<T?> NextPageAsync<T>(T page, CancellationToken ct = default) where T : class, IV1PagedList
        => string.IsNullOrEmpty(page.Meta?.NextPageUrl)
            ? Task.FromResult<T?>(null)
            : _transport.SendV1NextPageAsync<T>(page.Meta!.NextPageUrl!, ct);

    /// <summary>List high-risk special-number prefixes for the country.</summary>
    public async Task<VoiceV1DialingPermissionsHrsPrefixList> ListAsync(
        ListVoiceV1DialingPermissionsHrsPrefixesParams? filter = null,
        CancellationToken ct = default)
    {
        var p = filter ?? new ListVoiceV1DialingPermissionsHrsPrefixesParams();
        return await _transport.SendAsync<VoiceV1DialingPermissionsHrsPrefixList>(
            HttpMethod.Get,
            BasePath,
            queryParams: p.ToQuery(),
            ct: ct).ConfigureAwait(false) ?? new VoiceV1DialingPermissionsHrsPrefixList();
    }
}

/// <summary>Operations on <c>/v1/DialingPermissions/BulkCountryUpdates</c>.</summary>
public sealed class VoiceV1DialingPermissionsBulkCountryUpdatesResource
{
    private readonly Transport _transport;

    internal VoiceV1DialingPermissionsBulkCountryUpdatesResource(Transport transport) { _transport = transport; }

    /// <summary>Apply a bulk country dialing-permission update.</summary>
    public async Task<VoiceV1DialingPermissionsCountryBulkUpdate> CreateAsync(
        CreateVoiceV1DialingPermissionsCountryBulkUpdateRequest request,
        CancellationToken ct = default)
    {
        var result = await _transport.SendAsync<VoiceV1DialingPermissionsCountryBulkUpdate>(
            HttpMethod.Post,
            "/v1/DialingPermissions/BulkCountryUpdates",
            formBody: request.ToForm(),
            ct: ct).ConfigureAwait(false);
        return result ?? throw new ApiException("empty body on POST /v1/DialingPermissions/BulkCountryUpdates", 201);
    }
}

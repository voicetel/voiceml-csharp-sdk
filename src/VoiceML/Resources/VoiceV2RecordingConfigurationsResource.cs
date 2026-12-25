using System.Collections.Generic;
using System.Globalization;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using VoiceML.Exceptions;
using VoiceML.Models;

namespace VoiceML.Resources;

/// <summary>Voice v2 Recording Configurations CRUD on <c>/v2/Configurations/Recording</c>
/// and <c>/v2/Configurations/Recording/{IdOrUniqueName}</c> on the default host.
/// Requests use <c>application/json</c> bodies (no <c>.json</c> suffix). Fetch accepts a
/// configuration id or unique name; update and delete by unique name are refused by the API.</summary>
public sealed class VoiceV2RecordingConfigurationsResource
{
    private const string BasePath = "/v2/Configurations/Recording";
    private readonly Transport _transport;

    internal VoiceV2RecordingConfigurationsResource(Transport transport)
    {
        _transport = transport;
    }

    /// <summary>Create a Recording Configuration (POST returning 201).</summary>
    /// <param name="request">Configuration body (required <see cref="VoiceV2RecordingConfigurationRequest.Configuration"/>, optional description and unique name).</param>
    /// <param name="ct">Cancellation token.</param>
    public async Task<VoiceV2RecordingConfiguration> CreateAsync(VoiceV2RecordingConfigurationRequest request, CancellationToken ct = default)
    {
        var r = await _transport.SendAsync<VoiceV2RecordingConfiguration>(HttpMethod.Post,
            BasePath, jsonBody: request, ct: ct).ConfigureAwait(false);
        return r ?? throw new ApiException("empty body on POST /v2/Configurations/Recording", 201);
    }

    /// <summary>Fetch a Recording Configuration by id or unique name (GET returning 200).</summary>
    /// <param name="idOrUniqueName">Configuration id (<c>voice_recordingconfiguration_…</c>) or unique name.</param>
    /// <param name="ct">Cancellation token.</param>
    public async Task<VoiceV2RecordingConfiguration> FetchAsync(string idOrUniqueName, CancellationToken ct = default)
    {
        var r = await _transport.SendAsync<VoiceV2RecordingConfiguration>(HttpMethod.Get,
            $"{BasePath}/{PathSegment.Encode(idOrUniqueName)}", ct: ct).ConfigureAwait(false);
        return r ?? throw new ApiException("empty body on GET /v2/Configurations/Recording/{IdOrUniqueName}", 200);
    }

    /// <summary>List Recording Configurations oldest first (GET returning 200, <c>content</c>/<c>meta</c> envelope).</summary>
    /// <param name="pageSize">Optional page size (1 to 1000).</param>
    /// <param name="pageToken">Optional opaque page token from a previous page.</param>
    /// <param name="ct">Cancellation token.</param>
    public async Task<VoiceV2RecordingConfigurationList> ListAsync(int? pageSize = null, string? pageToken = null, CancellationToken ct = default)
    {
        var query = new List<KeyValuePair<string, string?>>();
        if (pageSize.HasValue)
        {
            query.Add(new KeyValuePair<string, string?>("pageSize", pageSize.Value.ToString(CultureInfo.InvariantCulture)));
        }
        if (pageToken is not null)
        {
            query.Add(new KeyValuePair<string, string?>("pageToken", pageToken));
        }
        var r = await _transport.SendAsync<VoiceV2RecordingConfigurationList>(HttpMethod.Get,
            BasePath, queryParams: query.Count > 0 ? query : null, ct: ct).ConfigureAwait(false);
        return r ?? throw new ApiException("empty body on GET /v2/Configurations/Recording", 200);
    }

    /// <summary>Full-replace a Recording Configuration by id (PUT returning 200). Requires the configuration id.</summary>
    /// <param name="id">Configuration id (<c>voice_recordingconfiguration_…</c>).</param>
    /// <param name="request">Full replacement configuration body.</param>
    /// <param name="ct">Cancellation token.</param>
    public async Task<VoiceV2RecordingConfiguration> UpdateAsync(string id, VoiceV2RecordingConfigurationRequest request, CancellationToken ct = default)
    {
        var r = await _transport.SendAsync<VoiceV2RecordingConfiguration>(HttpMethod.Put,
            $"{BasePath}/{PathSegment.Encode(id)}", jsonBody: request, ct: ct).ConfigureAwait(false);
        return r ?? throw new ApiException("empty body on PUT /v2/Configurations/Recording/{IdOrUniqueName}", 200);
    }

    /// <summary>Delete a Recording Configuration by id (bodyless DELETE returning 204).</summary>
    /// <param name="id">Configuration id (<c>voice_recordingconfiguration_…</c>).</param>
    /// <param name="ct">Cancellation token.</param>
    public Task DeleteAsync(string id, CancellationToken ct = default) =>
        _transport.SendNoContentAsync(HttpMethod.Delete, $"{BasePath}/{PathSegment.Encode(id)}", ct: ct);
}

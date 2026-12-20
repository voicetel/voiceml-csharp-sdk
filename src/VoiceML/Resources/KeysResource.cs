using System.Collections.Generic;
using System.Net.Http;
using System.Runtime.CompilerServices;
using System.Threading;
using System.Threading.Tasks;
using VoiceML.Exceptions;
using VoiceML.Models;

namespace VoiceML.Resources;

/// <summary>Operations on <c>/Keys</c> — API key metadata and one-time secret creation.</summary>
public sealed class KeysResource : ResourceBase
{
    internal KeysResource(Transport transport) : base(transport) { }

    /// <summary>List API key metadata.</summary>
    public async Task<KeyList> ListAsync(ListKeysParams? filter = null, CancellationToken ct = default)
    {
        var p = filter ?? new ListKeysParams();
        return await Transport.SendAsync<KeyList>(
            HttpMethod.Get,
            Path("Keys"),
            queryParams: p.ToQuery(),
            ct: ct).ConfigureAwait(false) ?? new KeyList();
    }

    /// <summary>Fetch the next page linked by a list response, or null on the last page.</summary>
    public Task<KeyList?> NextPageAsync(KeyList page, CancellationToken ct = default)
        => string.IsNullOrEmpty(page.NextPageUri)
            ? Task.FromResult<KeyList?>(null)
            : Transport.SendPageUriAsync<KeyList>(page.NextPageUri!, ct);

    /// <summary>Iterate through all API key metadata across pages.</summary>
    public async IAsyncEnumerable<Key> IterateAsync(
        ListKeysParams? filter = null,
        [EnumeratorCancellation] CancellationToken ct = default)
    {
        var page = await ListAsync(filter, ct).ConfigureAwait(false);
        while (true)
        {
            foreach (var item in page.Keys)
            {
                yield return item;
            }
            if (string.IsNullOrEmpty(page.NextPageUri))
            {
                yield break;
            }
            page = await NextPageAsync(page, ct).ConfigureAwait(false)
                ?? throw new VoiceMLException("empty page while following next_page_uri");
        }
    }

    /// <summary>Create an API key and return its one-time secret.</summary>
    public async Task<NewKey> CreateAsync(CreateKeyRequest request, CancellationToken ct = default)
    {
        var result = await Transport.SendAsync<NewKey>(
            HttpMethod.Post,
            Path("Keys"),
            formBody: request.ToForm(),
            idempotencyKey: true, ct: ct).ConfigureAwait(false);
        return result ?? throw new ApiException("empty body on POST /Keys", 201);
    }

    /// <summary>Fetch API key metadata by SID.</summary>
    public async Task<Key> GetAsync(string sid, CancellationToken ct = default)
    {
        var result = await Transport.SendAsync<Key>(
            HttpMethod.Get,
            Path("Keys", sid),
            ct: ct).ConfigureAwait(false);
        return result ?? throw new ApiException("empty body on GET /Keys/{sid}", 200);
    }

    /// <summary>Update API key metadata.</summary>
    public async Task<Key> UpdateAsync(string sid, UpdateKeyRequest request, CancellationToken ct = default)
    {
        var result = await Transport.SendAsync<Key>(
            HttpMethod.Post,
            Path("Keys", sid),
            formBody: request.ToForm(),
            idempotencyKey: true, ct: ct).ConfigureAwait(false);
        return result ?? throw new ApiException("empty body on POST /Keys/{sid}", 200);
    }

    /// <summary>Delete an API key.</summary>
    public Task DeleteAsync(string sid, CancellationToken ct = default)
        => Transport.SendNoContentAsync(HttpMethod.Delete, Path("Keys", sid), ct: ct);
}

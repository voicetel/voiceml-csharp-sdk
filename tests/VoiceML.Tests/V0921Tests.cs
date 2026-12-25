using System;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;
using VoiceML;
using VoiceML.Exceptions;
using VoiceML.Models;
using Xunit;

namespace VoiceML.Tests;

/// <summary>Wire-shape tests for canonical OpenAPI 0.9.21 Voice v2 Recording Configurations CRUD.</summary>
public sealed class V0921Tests
{
    private const string Account = "AC" + "0123456789abcdef0123456789abcdef";
    private const string Id = "voice_recordingconfiguration_01manqhpqnfa38k84en03gqd4b";
    private const string Root = "/v2/Configurations/Recording";

    private static string PayloadJson() => "{"
        + "\"account_sid\":\"" + Account + "\","
        + "\"configuration\":{"
        + "\"callRecordingStatusCallback\":{\"events\":[\"completed\"],\"method\":\"POST\",\"url\":\"https://example.com/cb\"},"
        + "\"compositionPolicy\":{\"channels\":\"mono\",\"track\":null,\"trim\":\"do-not-trim\"},"
        + "\"conferenceRecordingStatusCallback\":null,\"configurationType\":\"Recording\","
        + "\"features\":null,\"mediaTransformations\":null},"
        + "\"date_created\":\"2026-12-25T04:32:00Z\",\"date_updated\":\"2026-12-25T04:32:00Z\","
        + "\"description\":\"desc\",\"id\":\"" + Id + "\",\"unique_name\":\"my_cfg\"}";

    private static HttpResponseMessage Reply(int status, string body) => new((HttpStatusCode)status)
    {
        Content = body.Length == 0 ? null : new StringContent(body, Encoding.UTF8, "application/json"),
    };

    private static VoiceMLClient Client(HttpClient http) => new(new ClientOptions
    {
        AccountSid = Account,
        ApiKey = "test-api-key",
        HttpClient = http,
        MaxRetries = 0,
    });

    [Fact]
    public async Task CreatePostsJsonBodyWithoutSuffixAndDecodesModels()
    {
        HttpRequestMessage? captured = null;
        string? body = null;
        using var http = new HttpClient(new SpecContractTests.Handler(async r =>
        {
            captured = r;
            body = r.Content is null ? null : await r.Content.ReadAsStringAsync();
            return Reply(201, PayloadJson());
        }));
        using var client = Client(http);
        using var keyed = client.WithIdempotencyKey("not-declared-on-v2");

        var outModel = await keyed.VoiceV2RecordingConfigurations.CreateAsync(new VoiceV2RecordingConfigurationRequest
        {
            Configuration = new VoiceV2RecordingConfigurationObject
            {
                ConfigurationType = "Recording",
                CompositionPolicy = new VoiceV2RecordingCompositionPolicy { Channels = "mono" },
            },
            Description = "desc",
            UniqueName = "my_cfg",
        }, TestContext.Current.CancellationToken);

        Assert.Equal(HttpMethod.Post, captured!.Method);
        Assert.Equal("https://voiceml.voicetel.com" + Root, captured.RequestUri!.ToString());
        Assert.Equal("application/json", captured.Content!.Headers.ContentType!.MediaType);
        Assert.False(captured.Headers.Contains("Idempotency-Key"));

        using var sent = JsonDocument.Parse(body!);
        var keys = sent.RootElement.EnumerateObject().Select(p => p.Name).OrderBy(x => x, StringComparer.Ordinal).ToArray();
        Assert.Equal(new[] { "configuration", "description", "unique_name" }, keys);
        Assert.Equal("my_cfg", sent.RootElement.GetProperty("unique_name").GetString());
        Assert.Equal("Recording", sent.RootElement.GetProperty("configuration").GetProperty("configurationType").GetString());

        Assert.Equal(Id, outModel.Id);
        Assert.Equal("my_cfg", outModel.UniqueName);
        Assert.NotNull(outModel.Configuration);
        Assert.Equal("Recording", outModel.Configuration!.ConfigurationType);
        Assert.Equal("mono", outModel.Configuration.CompositionPolicy!.Channels);
        Assert.Equal("POST", outModel.Configuration.CallRecordingStatusCallback!.Method);
    }

    [Fact]
    public async Task FetchUsesExactItemPathForIdAndUniqueName()
    {
        var uris = new System.Collections.Generic.List<string>();
        using var http = new HttpClient(new SpecContractTests.Handler(r =>
        {
            uris.Add(r.RequestUri!.ToString());
            return Task.FromResult(Reply(200, PayloadJson()));
        }));
        using var client = Client(http);

        await client.VoiceV2RecordingConfigurations.FetchAsync(Id, TestContext.Current.CancellationToken);
        await client.VoiceV2RecordingConfigurations.FetchAsync("my_cfg", TestContext.Current.CancellationToken);
        Assert.Equal("https://voiceml.voicetel.com" + Root + "/" + Id, uris[0]);
        Assert.Equal("https://voiceml.voicetel.com" + Root + "/my_cfg", uris[1]);
    }

    [Fact]
    public async Task ListSendsCamelCaseQueryParamsAndDecodesContentMeta()
    {
        string? query = null;
        var page = "{\"content\":[" + PayloadJson() + "],\"meta\":{\"direct_token\":true,"
            + "\"list_key\":\"content\",\"next_token\":\"tok2\",\"page_size\":1,\"previous_token\":\"\"}}";
        using var http = new HttpClient(new SpecContractTests.Handler(r =>
        {
            query = r.RequestUri!.Query;
            return Task.FromResult(Reply(200, page));
        }));
        using var client = Client(http);

        var list = await client.VoiceV2RecordingConfigurations.ListAsync(1, "tok 1", TestContext.Current.CancellationToken);
        Assert.Equal("?pageSize=1&pageToken=tok%201", query);
        Assert.Single(list.Content);
        Assert.Equal(Id, list.Content[0].Id);
        Assert.NotNull(list.Meta);
        Assert.True(list.Meta!.DirectToken);
        Assert.Equal("tok2", list.Meta.NextToken);
        Assert.Equal(1, list.Meta.PageSize);

        await client.VoiceV2RecordingConfigurations.ListAsync(ct: TestContext.Current.CancellationToken);
        Assert.Equal("", query);
    }

    [Fact]
    public async Task UpdatePutsFullBodyAndDeleteSendsBodylessDelete()
    {
        HttpRequestMessage? put = null;
        HttpRequestMessage? del = null;
        using var http = new HttpClient(new SpecContractTests.Handler(r =>
        {
            if (r.Method == HttpMethod.Put) put = r;
            if (r.Method == HttpMethod.Delete) del = r;
            return Task.FromResult(r.Method == HttpMethod.Delete ? Reply(204, "") : Reply(200, PayloadJson()));
        }));
        using var client = Client(http);

        var updated = await client.VoiceV2RecordingConfigurations.UpdateAsync(Id,
            new VoiceV2RecordingConfigurationRequest { Configuration = new VoiceV2RecordingConfigurationObject { ConfigurationType = "Recording" } },
            TestContext.Current.CancellationToken);
        Assert.Equal(Id, updated.Id);
        Assert.Equal(HttpMethod.Put, put!.Method);
        Assert.EndsWith(Root + "/" + Id, put.RequestUri!.AbsolutePath);

        await client.VoiceV2RecordingConfigurations.DeleteAsync(Id, TestContext.Current.CancellationToken);
        Assert.Equal(HttpMethod.Delete, del!.Method);
        Assert.EndsWith(Root + "/" + Id, del.RequestUri!.AbsolutePath);
        Assert.Null(del.Content);
    }

    [Fact]
    public async Task UnknownIdSurfacesCanonical46004Error()
    {
        using var http = new HttpClient(new SpecContractTests.Handler(_ => Task.FromResult(Reply(404,
            "{\"code\":46004,\"message\":\"Recording: Configuration not found in account\","
            + "\"more_info\":\"https://www.twilio.com/docs/errors/46004\",\"status\":404}"))));
        using var client = Client(http);

        var error = await Assert.ThrowsAsync<NotFoundException>(() =>
            client.VoiceV2RecordingConfigurations.FetchAsync("missing", TestContext.Current.CancellationToken));
        Assert.Equal(404, error.StatusCode);
        Assert.Equal(46004, error.Code);
    }

    [Fact]
    public void FixtureDeclaresAllFiveRecordingConfigurationOperations()
    {
        using var document = JsonDocument.Parse(File.ReadAllText(Path.Combine(
            AppContext.BaseDirectory, "Fixtures", "voiceml-openapi.json")));
        var root = document.RootElement;
        Assert.Equal("0.9.21", root.GetProperty("info").GetProperty("version").GetString());
        Assert.Equal(204, root.GetProperty("paths").EnumerateObject().Count());
        Assert.Equal("dc90b51a09f7e524ef03901327b356a29221bc6bad7427c14e0e2e88228a5c69",
            Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(
                File.ReadAllBytes(Path.Combine(AppContext.BaseDirectory, "Fixtures", "voiceml-openapi.json"))))
                .ToLowerInvariant());

        var col = root.GetProperty("paths").GetProperty(Root);
        Assert.Equal("voice.v2.recordingConfigurations.list", col.GetProperty("get").GetProperty("operationId").GetString());
        Assert.Equal("voice.v2.recordingConfigurations.create", col.GetProperty("post").GetProperty("operationId").GetString());
        Assert.Equal("application/json", col.GetProperty("post").GetProperty("requestBody").GetProperty("content")
            .EnumerateObject().First().Name);

        var item = root.GetProperty("paths").GetProperty(Root + "/{IdOrUniqueName}");
        Assert.Equal("voice.v2.recordingConfigurations.fetch", item.GetProperty("get").GetProperty("operationId").GetString());
        Assert.Equal("voice.v2.recordingConfigurations.update", item.GetProperty("put").GetProperty("operationId").GetString());
        Assert.Equal("voice.v2.recordingConfigurations.delete", item.GetProperty("delete").GetProperty("operationId").GetString());
    }
}

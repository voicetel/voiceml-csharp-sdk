using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Text.Json;
using System.Threading.Tasks;
using VoiceML;
using Xunit;

namespace VoiceML.Tests;

/// <summary>Wire-shape tests for the canonical 0.9.12 archived-call deletion surface.</summary>
public sealed class V0912Tests
{
    private const string Account = "AC" + "0123456789abcdef0123456789abcdef";
    private const string CallSid = "CA" + "0123456789abcdef0123456789abcdef";

    [Fact]
    public async Task ArchivedCallsDeleteUsesCanonicalRouteAndNoContent()
    {
        HttpMethod? method = null;
        Uri? uri = null;
        string? body = null;
        using var http = new HttpClient(new SpecContractTests.Handler(request =>
        {
            method = request.Method;
            uri = request.RequestUri;
            body = request.Content is null
                ? null
                : request.Content.ReadAsStringAsync().GetAwaiter().GetResult();
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.NoContent));
        }));
        using var client = new VoiceMLClient(new ClientOptions
        {
            AccountSid = Account,
            ApiKey = "test-api-key",
            HttpClient = http,
            MaxRetries = 0,
        });

        await client.VoiceV1.ArchivedCalls.DeleteAsync(
            "2026-06-19", CallSid, TestContext.Current.CancellationToken);

        Assert.Equal(HttpMethod.Delete, method);
        Assert.Equal(
            $"https://voiceml.voicetel.com/v1/Archives/2026-06-19/Calls/{CallSid}",
            uri!.ToString());
        Assert.Null(body);
    }

    [Fact]
    public void FixtureContainsArchivedCallOperationTagGroupAndSubstitutedUrls()
    {
        using var document = JsonDocument.Parse(File.ReadAllText(Path.Combine(
            AppContext.BaseDirectory, "Fixtures", "voiceml-openapi.json")));
        var root = document.RootElement;

        Assert.Equal("0.9.19", root.GetProperty("info").GetProperty("version").GetString());
        Assert.Equal("https://voiceml.voicetel.com",
            root.GetProperty("info").GetProperty("contact").GetProperty("url").GetString());
        Assert.Equal("https://voiceml.voicetel.com",
            root.GetProperty("servers")[0].GetProperty("url").GetString());

        var delete = root.GetProperty("paths")
            .GetProperty("/v1/Archives/{Date}/Calls/{Sid}")
            .GetProperty("delete");
        Assert.Equal("voice.v1.archives.delete", delete.GetProperty("operationId").GetString());
        Assert.Equal(1, delete.GetProperty("tags").GetArrayLength());
        Assert.Equal("VoiceV1ArchivedCall", delete.GetProperty("tags")[0].GetString());

        var group = root.GetProperty("x-tagGroups").EnumerateArray()
            .Single(item => item.GetProperty("name").GetString() == "Voice v1 — Archived Calls");
        Assert.Equal(2, group.GetProperty("tags").GetArrayLength());
        Assert.Equal("VoiceV1ArchivedCall", group.GetProperty("tags")[0].GetString());
        Assert.Equal("VoiceV1ExportDay", group.GetProperty("tags")[1].GetString());
    }

    [Fact]
    public void FixtureContainsCallsDayOperationsAndTag()
    {
        using var document = JsonDocument.Parse(File.ReadAllText(Path.Combine(
            AppContext.BaseDirectory, "Fixtures", "voiceml-openapi.json")));
        var root = document.RootElement;

        var list = root.GetProperty("paths").GetProperty("/v1/Exports/Calls/Days").GetProperty("get");
        Assert.Equal("voice.v1.exportDays.list", list.GetProperty("operationId").GetString());
        Assert.Equal("VoiceV1ExportDay", list.GetProperty("tags")[0].GetString());
        var fetch = root.GetProperty("paths").GetProperty("/v1/Exports/Calls/Days/{Day}").GetProperty("get");
        Assert.Equal("voice.v1.exportDays.fetch", fetch.GetProperty("operationId").GetString());
        Assert.Equal("VoiceV1ExportDay", fetch.GetProperty("tags")[0].GetString());
        var tag = root.GetProperty("tags").EnumerateArray()
            .Single(item => item.GetProperty("name").GetString() == "VoiceV1ExportDay");
        Assert.Equal("Voice v1 / Export Days", tag.GetProperty("x-displayName").GetString());
    }

    [Fact]
    public async Task ExportDaysListUsesCanonicalRouteAndModel()
    {
        HttpMethod? method = null;
        Uri? uri = null;
        using var http = new HttpClient(new SpecContractTests.Handler(request =>
        {
            method = request.Method;
            uri = request.RequestUri;
            const string json = "{\"days\":[{\"day\":\"2026-06-19\",\"size\":123," +
                "\"create_date\":null,\"friendly_name\":null,\"resource_type\":\"Calls\"," +
                "\"redirect_to\":null}],\"meta\":{\"next_page_url\":null}}";
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent(json, System.Text.Encoding.UTF8, "application/json"),
            });
        }));
        using var client = new VoiceMLClient(new ClientOptions
        {
            AccountSid = Account,
            ApiKey = "test-api-key",
            HttpClient = http,
            MaxRetries = 0,
        });

        var page = await client.VoiceV1.ExportDays.ListAsync(TestContext.Current.CancellationToken);

        Assert.Equal(HttpMethod.Get, method);
        Assert.Equal("https://voiceml.voicetel.com/v1/Exports/Calls/Days", uri!.ToString());
        var day = Assert.Single(page.Days);
        Assert.Equal("2026-06-19", day.Day);
        Assert.Equal(123, day.Size);
        Assert.Equal("Calls", day.ResourceType);
        Assert.Null(day.CreateDate);
    }

    [Fact]
    public async Task ExportDaysFetchFollowsPresignedRedirectAndReturnsArchive()
    {
        var requests = new List<Uri>();
        using var http = new HttpClient(new SpecContractTests.Handler(request =>
        {
            requests.Add(request.RequestUri!);
            if (requests.Count == 1)
            {
                var redirect = new HttpResponseMessage(HttpStatusCode.Found);
                redirect.Headers.Location = new Uri("https://example.com/day.json.gz");
                return Task.FromResult(redirect);
            }
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new ByteArrayContent(new byte[] { 1, 2, 3 }),
            });
        }));
        using var client = new VoiceMLClient(new ClientOptions
        {
            AccountSid = Account,
            ApiKey = "test-api-key",
            HttpClient = http,
            MaxRetries = 0,
        });

        var archive = await client.VoiceV1.ExportDays.FetchAsync(
            "2026-06-19", TestContext.Current.CancellationToken);

        Assert.Equal(2, requests.Count);
        Assert.Equal("https://voiceml.voicetel.com/v1/Exports/Calls/Days/2026-06-19",
            requests[0].ToString());
        Assert.Equal("https://example.com/day.json.gz", requests[1].ToString());
        Assert.Equal("2026-06-19", archive.Date);
        Assert.Equal(new byte[] { 1, 2, 3 }, archive.Content);
        Assert.True(archive.ViaRedirect);
    }
}

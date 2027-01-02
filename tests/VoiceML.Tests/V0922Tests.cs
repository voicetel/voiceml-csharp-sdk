using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using VoiceML;
using VoiceML.Exceptions;
using VoiceML.Models;
using Xunit;

namespace VoiceML.Tests;

/// <summary>Wire-shape tests for canonical OpenAPI 0.9.22 SIP Domain MessageWaiting.</summary>
public sealed class V0922Tests
{
    private const string Account = "AC" + "0123456789abcdef0123456789abcdef";
    private const string DomainSid = "SD" + "11111111111111111111111111111111";
    private const string Username = "alice.1";

    private static string PayloadJson(string username = Username)
        => "{\"account_sid\":\"" + Account + "\",\"domain_sid\":\"" + DomainSid + "\","
           + "\"username\":\"" + username + "\",\"new_messages\":3,\"old_messages\":1,"
           + "\"messages_waiting\":true,\"date_updated\":\"Sat, 26 Dec 2026 12:00:00 +0000\","
           + "\"uri\":\"/2010-04-01/Accounts/" + Account + "/SIP/Domains/" + DomainSid
           + "/MessageWaiting/" + username + ".json\"}";

    private static string ExpectedPath(string username = Username)
        => "/2010-04-01/Accounts/" + Account + "/SIP/Domains/" + DomainSid
           + "/MessageWaiting/" + Uri.EscapeDataString(username) + ".json";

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
    public async Task GetDecodesCountsAndUsesExactRoute()
    {
        HttpRequestMessage? captured = null;
        using var http = new HttpClient(new SpecContractTests.Handler(r =>
        {
            captured = r;
            return Task.FromResult(Reply(200, PayloadJson()));
        }));
        using var client = Client(http);
        var outModel = await client.Sip.Domains.GetMessageWaitingAsync(DomainSid, Username, TestContext.Current.CancellationToken);
        Assert.Equal(Username, outModel.Username);
        Assert.Equal(3, outModel.NewMessages);
        Assert.Equal(1, outModel.OldMessages);
        Assert.True(outModel.MessagesWaiting);
        Assert.Equal(HttpMethod.Get, captured!.Method);
        Assert.Equal("https://voiceml.voicetel.com" + ExpectedPath(), captured.RequestUri!.ToString());
    }

    [Fact]
    public async Task UpdatePostsFormCountsAndOmitsUnsetFields()
    {
        var requests = new List<HttpRequestMessage>();
        var bodies = new List<string>();
        using var http = new HttpClient(new SpecContractTests.Handler(async r =>
        {
            requests.Add(r);
            bodies.Add(await r.Content!.ReadAsStringAsync());
            return Reply(r.Method == HttpMethod.Post ? 201 : 200, PayloadJson());
        }));
        using var client = Client(http);
        using var keyed = client.WithIdempotencyKey("not-declared-on-message-waiting");

        var created = await keyed.Sip.Domains.UpdateMessageWaitingAsync(DomainSid, Username,
            new UpdateSipMessageWaitingRequest { NewMessages = 4, OldMessages = 2 }, TestContext.Current.CancellationToken);
        var updated = await keyed.Sip.Domains.UpdateMessageWaitingAsync(DomainSid, Username,
            new UpdateSipMessageWaitingRequest { OldMessages = 0 }, TestContext.Current.CancellationToken);

        Assert.Equal(3, created.NewMessages);
        Assert.Equal(3, updated.NewMessages);
        Assert.All(requests, r => Assert.Equal(HttpMethod.Post, r.Method));
        Assert.All(requests, r => Assert.Equal("https://voiceml.voicetel.com" + ExpectedPath(), r.RequestUri!.ToString()));
        Assert.Equal("NewMessages=4&OldMessages=2", bodies[0]);
        Assert.Equal("OldMessages=0", bodies[1]);
        Assert.All(requests, r => Assert.False(r.Headers.Contains("Idempotency-Key")));
    }

    [Fact]
    public async Task DeleteSendsBodylessDelete()
    {
        HttpRequestMessage? captured = null;
        using var http = new HttpClient(new SpecContractTests.Handler(r =>
        {
            captured = r;
            return Task.FromResult(Reply(204, ""));
        }));
        using var client = Client(http);
        await client.Sip.Domains.DeleteMessageWaitingAsync(DomainSid, Username, TestContext.Current.CancellationToken);
        Assert.Equal(HttpMethod.Delete, captured!.Method);
        Assert.Equal("https://voiceml.voicetel.com" + ExpectedPath(), captured.RequestUri!.ToString());
        Assert.Null(captured.Content);
    }

    [Fact]
    public async Task UsernameWithPlusIsPercentEncoded()
    {
        var expected = "/2010-04-01/Accounts/" + Account + "/SIP/Domains/" + DomainSid
                       + "/MessageWaiting/alice%2B1.json";
        HttpRequestMessage? captured = null;
        using var http = new HttpClient(new SpecContractTests.Handler(r =>
        {
            captured = r;
            return Task.FromResult(Reply(200, PayloadJson("alice+1")));
        }));
        using var client = Client(http);
        var outModel = await client.Sip.Domains.GetMessageWaitingAsync(DomainSid, "alice+1", TestContext.Current.CancellationToken);
        Assert.Equal("alice+1", outModel.Username);
        Assert.Equal(expected, captured!.RequestUri!.AbsolutePath);
    }

    [Fact]
    public async Task UnknownUserSurfacesCanonical20404Error()
    {
        using var http = new HttpClient(new SpecContractTests.Handler(_ => Task.FromResult(Reply(404,
            "{\"code\":20404,\"message\":\"The requested resource was not found\","
            + "\"more_info\":\"https://www.twilio.com/docs/errors/20404\",\"status\":404}"))));
        using var client = Client(http);
        var error = await Assert.ThrowsAsync<NotFoundException>(() =>
            client.Sip.Domains.GetMessageWaitingAsync(DomainSid, Username, TestContext.Current.CancellationToken));
        Assert.Equal(404, error.StatusCode);
        Assert.Equal(20404, error.Code);
    }

    [Fact]
    public void FixtureDeclaresMessageWaitingOperations()
    {
        using var document = JsonDocument.Parse(File.ReadAllText(Path.Combine(
            AppContext.BaseDirectory, "Fixtures", "voiceml-openapi.json")));
        var root = document.RootElement;
        Assert.Equal("0.9.25", root.GetProperty("info").GetProperty("version").GetString());
        Assert.Equal(207, root.GetProperty("paths").EnumerateObject().Count());
        Assert.Equal("8bbf111270a6b96bef207a575af55cb628ae8202ba4e83ef6baa8f373e0970fc",
            Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(Path.Combine(
                AppContext.BaseDirectory, "Fixtures", "voiceml-openapi.json")))).ToLowerInvariant());

        var path = root.GetProperty("paths").GetProperty(
            "/2010-04-01/Accounts/{AccountSid}/SIP/Domains/{DomainSid}/MessageWaiting/{Username}.json");
        Assert.Equal("sip_message_waiting.fetch", path.GetProperty("get").GetProperty("operationId").GetString());
        Assert.Equal("sip_message_waiting.update", path.GetProperty("post").GetProperty("operationId").GetString());
        Assert.Equal("sip_message_waiting.delete", path.GetProperty("delete").GetProperty("operationId").GetString());
        Assert.Equal("application/x-www-form-urlencoded",
            path.GetProperty("post").GetProperty("requestBody").GetProperty("content").EnumerateObject().First().Name);
        Assert.Equal(new[] { "NewMessages", "OldMessages" },
            path.GetProperty("post").GetProperty("requestBody").GetProperty("content")
                .GetProperty("application/x-www-form-urlencoded").GetProperty("schema").GetProperty("properties")
                .EnumerateObject().Select(p => p.Name));
        Assert.Equal(new[] { "account_sid", "domain_sid", "username", "new_messages", "old_messages", "messages_waiting", "date_updated", "uri" },
            root.GetProperty("components").GetProperty("schemas").GetProperty("SipMessageWaiting").GetProperty("required")
                .EnumerateArray().Select(x => x.GetString()));
    }
}

using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Text;
using System.Threading.Tasks;
using VoiceML;
using VoiceML.Models;
using Xunit;

namespace VoiceML.Tests;

/// <summary>Wire-shape tests for the canonical 0.9.9 surface: the new <c>Trim</c> request
/// field on the REST recording-create surface.</summary>
public class V099Tests
{
    private const string AccSid = "AC" + "eeeeeeeeeeeeeeeeeeeeeeeeeeeeeeee";
    private const string ApiKey = "secret-key";

    private sealed class Captured
    {
        public HttpRequestMessage? Request;
        public string? Body;
    }

    private static (VoiceMLClient Client, Captured Seen, HttpClient Http) Make(string response = "{\"sid\":\"RE1\"}", HttpStatusCode status = HttpStatusCode.Created)
    {
        var seen = new Captured();
        var http = new HttpClient(new SpecContractTests.Handler(async request =>
        {
            seen.Request = request;
            seen.Body = request.Content is null ? null : await request.Content.ReadAsStringAsync();
            return new HttpResponseMessage(status) { Content = new StringContent(response, Encoding.UTF8, "application/json") };
        }));
        var client = new VoiceMLClient(new ClientOptions { AccountSid = AccSid, ApiKey = ApiKey, HttpClient = http, MaxRetries = 0 });
        return (client, seen, http);
    }

    private static Dictionary<string, string> Form(Captured seen) =>
        SpecContractTests.ParsePairs(seen.Body ?? "").ToDictionary(p => p.Key, p => p.Value);

    [Fact]
    public async Task StartRecordingSendsTrim()
    {
        var (client, seen, http) = Make();
        using var _ = http;
        using var __ = client;
        await client.Calls.StartRecordingAsync("CA1", new StartRecordingRequest { Trim = "trim-silence" }, TestContext.Current.CancellationToken);
        Assert.EndsWith("/Calls/CA1/Recordings.json", seen.Request!.RequestUri!.AbsolutePath);
        Assert.Equal(HttpMethod.Post, seen.Request.Method);
        Assert.Equal("trim-silence", Form(seen)["Trim"]);
    }

    [Fact]
    public async Task StartRecordingOmitsTrimWhenUnset()
    {
        var (client, seen, http) = Make();
        using var _ = http;
        using var __ = client;
        await client.Calls.StartRecordingAsync("CA1", new StartRecordingRequest { RecordingChannels = "dual" }, TestContext.Current.CancellationToken);
        var form = Form(seen);
        Assert.Equal("dual", form["RecordingChannels"]);
        Assert.DoesNotContain("Trim", form.Keys);
    }
}

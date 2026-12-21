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

/// <summary>Wire-shape tests for the canonical 0.9.11 request fields.</summary>
public class V0911Tests
{
    private const string AccSid = "AC" + "eeeeeeeeeeeeeeeeeeeeeeeeeeeeeeee";
    private const string ApiKey = "secret-key";

    private sealed class Captured
    {
        public HttpRequestMessage? Request;
        public string? Body;
    }

    private static (VoiceMLClient Client, Captured Seen, HttpClient Http) Make(string response = "{}", HttpStatusCode status = HttpStatusCode.OK)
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
    public async Task UpdateCallSendsTimeLimit()
    {
        var (client, seen, http) = Make("{\"sid\":\"CA1\",\"account_sid\":\"" + AccSid + "\",\"status\":\"in-progress\"}");
        using var _ = http;
        using var __ = client;
        await client.Calls.UpdateAsync("CA1", new UpdateCallRequest { TimeLimit = 90 }, TestContext.Current.CancellationToken);
        Assert.EndsWith("/Calls/CA1.json", seen.Request!.RequestUri!.AbsolutePath);
        Assert.Equal(HttpMethod.Post, seen.Request.Method);
        Assert.Equal("90", Form(seen)["TimeLimit"]);
    }

    [Fact]
    public async Task CreateParticipantSendsByoc()
    {
        var (client, seen, http) = Make("{\"call_sid\":\"CA1\",\"conference_sid\":\"CF1\"}", HttpStatusCode.Created);
        using var _ = http;
        using var __ = client;
        await client.Conferences.CreateParticipantAsync("CF1", new CreateParticipantRequest
        {
            From = "+12025550102",
            To = "+12025550101",
            Byoc = "BY0123456789abcdef0123456789abcdef",
        }, TestContext.Current.CancellationToken);
        Assert.EndsWith("/Conferences/CF1/Participants.json", seen.Request!.RequestUri!.AbsolutePath);
        var form = Form(seen);
        Assert.Equal("+12025550102", form["From"]);
        Assert.Equal("+12025550101", form["To"]);
        Assert.Equal("BY0123456789abcdef0123456789abcdef", form["Byoc"]);
    }

    [Fact]
    public async Task CreateFeedbackRequiresAndSendsOutcome()
    {
        var (client, seen, http) = Make("{\"account_sid\":\"" + AccSid + "\",\"message_sid\":\"SM1\","
            + "\"outcome\":\"unconfirmed\",\"date_created\":\"Fri, 17 Oct 2026 12:00:00 +0000\","
            + "\"date_updated\":\"Fri, 17 Oct 2026 12:00:00 +0000\","
            + "\"uri\":\"/2010-04-01/Accounts/" + AccSid + "/Messages/SM1/Feedback.json\"}");
        using var _ = http;
        using var __ = client;
        var feedback = await client.Messages.CreateFeedbackAsync("SM1",
            new CreateMessageFeedbackRequest { Outcome = MessageFeedbackOutcome.Unconfirmed },
            TestContext.Current.CancellationToken);
        Assert.EndsWith("/Messages/SM1/Feedback.json", seen.Request!.RequestUri!.AbsolutePath);
        Assert.Equal("unconfirmed", Form(seen)["Outcome"]);
        Assert.Equal(MessageFeedbackOutcome.Unconfirmed, feedback.Outcome);
    }
}

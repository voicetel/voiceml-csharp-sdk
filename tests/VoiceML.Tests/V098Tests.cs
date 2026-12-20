using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using VoiceML;
using VoiceML.Models;
using Xunit;

namespace VoiceML.Tests;

/// <summary>Wire-shape tests for the canonical 0.9.8 surface: the optional Idempotency-Key
/// header, the new participant/conference/number/account/messaging request fields, Page and
/// PageToken on the /v1 lists, RequestedChannels, NotificationFetch and the nullable
/// pricing country body.</summary>
public class V098Tests
{
    private const string AccSid = "AC" + "eeeeeeeeeeeeeeeeeeeeeeeeeeeeeeee";
    private const string ApiKey = "secret-key";

    private sealed class Captured
    {
        public HttpRequestMessage? Request;
        public string? Body;
        public readonly List<HttpRequestMessage> All = new();
    }

    private static (VoiceMLClient Client, Captured Seen, HttpClient Http) Make(string response = "{}", HttpStatusCode status = HttpStatusCode.OK, string contentType = "application/json")
    {
        var seen = new Captured();
        var http = new HttpClient(new SpecContractTests.Handler(async request =>
        {
            seen.Request = request;
            seen.All.Add(request);
            seen.Body = request.Content is null ? null : await request.Content.ReadAsStringAsync();
            return new HttpResponseMessage(status) { Content = new StringContent(response, Encoding.UTF8, contentType) };
        }));
        var client = new VoiceMLClient(new ClientOptions { AccountSid = AccSid, ApiKey = ApiKey, HttpClient = http, MaxRetries = 0 });
        return (client, seen, http);
    }

    private static List<KeyValuePair<string, string>> Form(Captured seen) => SpecContractTests.ParsePairs(seen.Body ?? "");

    private static string? Header(HttpRequestMessage request, string name) =>
        request.Headers.TryGetValues(name, out var values) ? string.Join(",", values) : null;

    // ---- Idempotency-Key ----------------------------------------------------

    [Fact]
    public async Task IdempotencyKeyViewSendsTheHeaderOnDeclaringPosts()
    {
        var (root, seen, http) = Make("{\"sid\":\"CA1\"}", HttpStatusCode.Created);
        using var _ = http;
        using var __ = root;
        var keyed = root.WithIdempotencyKey("order-42");
        await keyed.Calls.CreateAsync(new CreateCallRequest { To = "+12025550101", From = "+12025550102", Url = "https://example.com/twiml" }, TestContext.Current.CancellationToken);
        Assert.Equal("order-42", Header(seen.Request!, "Idempotency-Key"));
        Assert.Equal(HttpMethod.Post, seen.Request!.Method);

        // The root client is unchanged by the view.
        await root.Calls.CreateAsync(new CreateCallRequest { To = "+12025550101", From = "+12025550102", Url = "https://example.com/twiml" }, TestContext.Current.CancellationToken);
        Assert.Null(Header(seen.Request!, "Idempotency-Key"));
    }

    [Fact]
    public async Task IdempotencyKeyIsNeverSentOnReadsDeletesOrUndeclaredPosts()
    {
        var (root, seen, http) = Make("{}");
        using var _ = http;
        using var __ = root;
        var keyed = root.WithIdempotencyKey("k1");
        await keyed.Calls.GetAsync("CA1", TestContext.Current.CancellationToken);
        Assert.Null(Header(seen.Request!, "Idempotency-Key"));
        await keyed.Calls.DeleteAsync("CA1", TestContext.Current.CancellationToken);
        Assert.Null(Header(seen.Request!, "Idempotency-Key"));
        // /v1 Conversations create does not declare the header.
        await keyed.ConversationsV1.Conversations.CreateAsync(new CreateConversationRequest { FriendlyName = "x" }, TestContext.Current.CancellationToken);
        Assert.Equal(HttpMethod.Post, seen.Request!.Method);
        Assert.Null(Header(seen.Request!, "Idempotency-Key"));
        // SIP Domain Recording update is the one /2010-04-01 POST that does not declare it.
        await keyed.Sip.Domains.UpdateRecordingAsync("SD1", new UpdateSipDomainRecordingRequest { Mode = "do-not-record" }, TestContext.Current.CancellationToken);
        Assert.Equal(HttpMethod.Post, seen.Request!.Method);
        Assert.Null(Header(seen.Request!, "Idempotency-Key"));
    }

    [Fact]
    public async Task IdempotencyKeyViewKeepsProductHostsAndCredentials()
    {
        var (root, seen, http) = Make("{\"sid\":\"MG1\"}");
        using var _ = http;
        using var __ = root;
        var keyed = root.WithIdempotencyKey("k2");
        await keyed.MessagingV1.Services.GetAsync("MG1", TestContext.Current.CancellationToken);
        Assert.Equal("messaging.voicetel.com", seen.Request!.RequestUri!.Host);
        await keyed.ConversationsV1.Conversations.GetAsync("CH1", TestContext.Current.CancellationToken);
        Assert.Equal("conversations.voicetel.com", seen.Request!.RequestUri!.Host);
        Assert.Equal("Basic " + Convert.ToBase64String(Encoding.UTF8.GetBytes(AccSid + ":" + ApiKey)), seen.Request!.Headers.Authorization!.ToString());
        Assert.Equal(root.AccountSid, keyed.AccountSid);
        Assert.Equal(root.BaseUrl, keyed.BaseUrl);
    }

    [Fact]
    public async Task DisposingAKeyedViewLeavesTheSharedConnectionUsable()
    {
        var (root, seen, http) = Make("{\"sid\":\"CA1\"}");
        using var _ = http;
        using var __ = root;
        using (var keyed = root.WithIdempotencyKey("k3"))
        {
            await keyed.Calls.UpdateAsync("CA1", new UpdateCallRequest { Status = "completed" }, TestContext.Current.CancellationToken);
            Assert.Equal("k3", Header(seen.Request!, "Idempotency-Key"));
        }
        await root.Calls.GetAsync("CA1", TestContext.Current.CancellationToken);
        Assert.Equal(HttpMethod.Get, seen.Request!.Method);
    }

    [Fact]
    public async Task ARetriedKeyedPostCarriesTheSameKeyOnEveryAttempt()
    {
        var attempts = new List<string?>();
        using var http = new HttpClient(new SpecContractTests.Handler(request =>
        {
            attempts.Add(Header(request, "Idempotency-Key"));
            var status = attempts.Count == 1 ? HttpStatusCode.TooManyRequests : HttpStatusCode.Created;
            return Task.FromResult(new HttpResponseMessage(status) { Content = new StringContent("{\"sid\":\"SM1\"}", Encoding.UTF8, "application/json") });
        }));
        var previous = Transport.DelayOverride;
        Transport.DelayOverride = (_, _) => Task.CompletedTask;
        try
        {
            using var client = new VoiceMLClient(new ClientOptions { AccountSid = AccSid, ApiKey = ApiKey, HttpClient = http, MaxRetries = 2 });
            await client.WithIdempotencyKey("retry-key").Messages.CreateAsync(new CreateMessageRequest { To = "+12025550101", From = "+12025550102", Body = "hi" }, TestContext.Current.CancellationToken);
        }
        finally { Transport.DelayOverride = previous; }
        Assert.Equal(new[] { "retry-key", "retry-key" }, attempts);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("line\nbreak")]
    [InlineData("tab\tkey")]
    [InlineData("caf\u00e9")]
    [InlineData("del\u007f")]
    public void InvalidIdempotencyKeysAreRefused(string? key)
    {
        var (client, _, http) = Make();
        using var _h = http;
        using var _c = client;
        var error = Assert.Throws<ArgumentException>(() => client.WithIdempotencyKey(key!));
        Assert.Equal("idempotencyKey", error.ParamName);
    }

    [Fact]
    public void PrintableAsciiIdempotencyKeysAreAccepted()
    {
        var (client, _, http) = Make();
        using var _h = http;
        using var _c = client;
        using var keyed = client.WithIdempotencyKey(" !~ 0123 abc-XYZ_./");
        Assert.NotSame(client, keyed);
    }

    // ---- Conferences and participants ----------------------------------------

    [Fact]
    public async Task ConferenceUpdateSendsOnlyTheFieldsSet()
    {
        var (client, seen, http) = Make("{\"sid\":\"CF1\"}");
        using var _ = http;
        using var __ = client;
        await client.Conferences.UpdateAsync("CF1", new UpdateConferenceRequest { AnnounceUrl = "https://example.com/a.xml", AnnounceMethod = "GET" }, TestContext.Current.CancellationToken);
        Assert.EndsWith("/Conferences/CF1.json", seen.Request!.RequestUri!.AbsolutePath);
        Assert.Equal(new[] { "AnnounceUrl=https://example.com/a.xml", "AnnounceMethod=GET" }, Form(seen).Select(p => p.Key + "=" + p.Value));

        await client.Conferences.UpdateAsync("CF1", new UpdateConferenceRequest { Status = "completed" }, TestContext.Current.CancellationToken);
        Assert.Equal(new[] { "Status=completed" }, Form(seen).Select(p => p.Key + "=" + p.Value));

        await client.Conferences.EndAsync("CF1", ct: TestContext.Current.CancellationToken);
        Assert.Equal(new[] { "Status=completed" }, Form(seen).Select(p => p.Key + "=" + p.Value));
    }

    [Fact]
    public async Task ParticipantCreateCarriesRecordingDetectionAndWaitFields()
    {
        var (client, seen, http) = Make("{\"call_sid\":\"CA1\"}", HttpStatusCode.Created);
        using var _ = http;
        using var __ = client;
        await client.Conferences.CreateParticipantAsync("CF1", new CreateParticipantRequest
        {
            From = "+12025550102",
            To = "+12025550101",
            WaitUrl = "",
            WaitMethod = "GET",
            Beep = "onEnter",
            MaxParticipants = 10,
            Record = true,
            RecordingChannels = "dual",
            RecordingTrack = "inbound",
            RecordingStatusCallback = "https://example.com/rec",
            RecordingStatusCallbackMethod = "GET",
            Trim = "do-not-trim",
            ConferenceRecord = "record-from-start",
            ConferenceTrim = "trim-silence",
            ConferenceRecordingStatusCallback = "https://example.com/confrec",
            ConferenceRecordingStatusCallbackMethod = "POST",
            ConferenceRecordingStatusCallbackEvent = new List<string> { "in-progress", "completed" },
            MachineDetection = "DetectMessageEnd",
            MachineDetectionTimeout = 30,
            MachineDetectionSpeechThreshold = 2400,
            MachineDetectionSpeechEndThreshold = 1200,
            MachineDetectionSilenceTimeout = 5000,
            AmdStatusCallback = "https://example.com/amd",
            AmdStatusCallbackMethod = "POST",
        }, TestContext.Current.CancellationToken);
        var form = Form(seen);
        string One(string key) => Assert.Single(form, p => p.Key == key).Value;
        Assert.Equal("", One("WaitUrl"));
        Assert.Equal("GET", One("WaitMethod"));
        Assert.Equal("onEnter", One("Beep"));
        Assert.Equal("10", One("MaxParticipants"));
        Assert.Equal("true", One("Record"));
        Assert.Equal("dual", One("RecordingChannels"));
        Assert.Equal("inbound", One("RecordingTrack"));
        Assert.Equal("do-not-trim", One("Trim"));
        Assert.Equal("record-from-start", One("ConferenceRecord"));
        Assert.Equal("trim-silence", One("ConferenceTrim"));
        Assert.Equal(new[] { "in-progress", "completed" }, form.Where(p => p.Key == "ConferenceRecordingStatusCallbackEvent").Select(p => p.Value));
        Assert.Equal("DetectMessageEnd", One("MachineDetection"));
        Assert.Equal("30", One("MachineDetectionTimeout"));
        Assert.Equal("2400", One("MachineDetectionSpeechThreshold"));
        Assert.Equal("1200", One("MachineDetectionSpeechEndThreshold"));
        Assert.Equal("5000", One("MachineDetectionSilenceTimeout"));
        Assert.Equal("https://example.com/amd", One("AmdStatusCallback"));
        Assert.Equal("POST", One("AmdStatusCallbackMethod"));
    }

    [Fact]
    public async Task ParticipantCreateOmitsUnsetNewFields()
    {
        var (client, seen, http) = Make("{\"call_sid\":\"CA1\"}", HttpStatusCode.Created);
        using var _ = http;
        using var __ = client;
        await client.Conferences.CreateParticipantAsync("CF1", new CreateParticipantRequest { From = "+12025550102", To = "+12025550101" }, TestContext.Current.CancellationToken);
        Assert.Equal(new[] { "From", "To" }, Form(seen).Select(p => p.Key));
    }

    [Fact]
    public async Task ParticipantUpdateCarriesAnnounceHoldAndExitFields()
    {
        var (client, seen, http) = Make("{\"call_sid\":\"CA1\"}");
        using var _ = http;
        using var __ = client;
        await client.Conferences.UpdateParticipantAsync("CF1", "CA1", new UpdateParticipantRequest
        {
            AnnounceUrl = "https://example.com/announce",
            AnnounceMethod = "GET",
            HoldUrl = "https://example.com/hold",
            HoldMethod = "POST",
            BeepOnExit = false,
            EndConferenceOnExit = true,
        }, TestContext.Current.CancellationToken);
        Assert.Equal(new[]
        {
            "AnnounceUrl=https://example.com/announce", "AnnounceMethod=GET",
            "HoldUrl=https://example.com/hold", "HoldMethod=POST",
            "BeepOnExit=false", "EndConferenceOnExit=true",
        }, Form(seen).Select(p => p.Key + "=" + p.Value));
    }

    // ---- Incoming phone numbers, accounts, messaging services -----------------

    [Theory]
    [InlineData("Local")]
    [InlineData("Mobile")]
    [InlineData("TollFree")]
    public async Task TypedNumberCreateAcceptsTheFullRoutingBody(string kind)
    {
        var (client, seen, http) = Make("{\"sid\":\"PN1\"}", HttpStatusCode.Created);
        using var _ = http;
        using var __ = client;
        var options = new CreateTypedIncomingPhoneNumberOptions
        {
            PhoneNumber = "+12025550101",
            VoiceUrl = "https://example.com/v",
            VoiceMethod = "GET",
            VoiceFallbackUrl = "https://example.com/vf",
            VoiceFallbackMethod = "POST",
            VoiceApplicationSid = "AP" + new string('a', 32),
            VoiceCallerIdLookup = true,
            SmsUrl = "https://example.com/s",
            SmsMethod = "POST",
            SmsFallbackUrl = "https://example.com/sf",
            SmsFallbackMethod = "GET",
            SmsApplicationSid = "AP" + new string('b', 32),
            StatusCallback = "https://example.com/cb",
            StatusCallbackMethod = "POST",
        };
        var created = kind switch
        {
            "Local" => await client.IncomingPhoneNumbers.CreateLocalAsync(options, TestContext.Current.CancellationToken),
            "Mobile" => await client.IncomingPhoneNumbers.CreateMobileAsync(options, TestContext.Current.CancellationToken),
            _ => await client.IncomingPhoneNumbers.CreateTollFreeAsync(options, TestContext.Current.CancellationToken),
        };
        Assert.Equal("PN1", created.Sid);
        Assert.EndsWith($"/IncomingPhoneNumbers/{kind}.json", seen.Request!.RequestUri!.AbsolutePath);
        Assert.Equal(new[]
        {
            "PhoneNumber", "VoiceUrl", "VoiceMethod", "VoiceFallbackUrl", "VoiceFallbackMethod",
            "SmsUrl", "SmsMethod", "SmsFallbackUrl", "SmsFallbackMethod", "SmsApplicationSid",
            "VoiceApplicationSid", "StatusCallback", "StatusCallbackMethod", "VoiceCallerIdLookup",
        }, Form(seen).Select(p => p.Key));
        Assert.Equal("true", Form(seen).Single(p => p.Key == "VoiceCallerIdLookup").Value);
    }

    [Fact]
    public async Task VoiceCallerIdLookupRidesNumberCreateAndUpdate()
    {
        var (client, seen, http) = Make("{\"sid\":\"PN1\"}");
        using var _ = http;
        using var __ = client;
        await client.IncomingPhoneNumbers.CreateAsync(new CreateIncomingPhoneNumberOptions { PhoneNumber = "+12025550101", VoiceCallerIdLookup = false }, TestContext.Current.CancellationToken);
        Assert.Equal("false", Form(seen).Single(p => p.Key == "VoiceCallerIdLookup").Value);
        await client.IncomingPhoneNumbers.UpdateAsync("PN1", new UpdateIncomingPhoneNumberOptions { VoiceCallerIdLookup = true }, TestContext.Current.CancellationToken);
        Assert.Equal(new[] { "VoiceCallerIdLookup=true" }, Form(seen).Select(p => p.Key + "=" + p.Value));
    }

    [Fact]
    public async Task AccountUpdateCarriesRetentionBackupEnabled()
    {
        var (client, seen, http) = Make("{\"sid\":\"" + AccSid + "\"}");
        using var _ = http;
        using var __ = client;
        await client.Accounts.UpdateAsync(AccSid, new UpdateAccountRequest { RetentionBackupEnabled = true }, TestContext.Current.CancellationToken);
        Assert.Equal(new[] { "RetentionBackupEnabled=true" }, Form(seen).Select(p => p.Key + "=" + p.Value));
    }

    [Fact]
    public async Task MessagingServiceCreateAndUpdateCarryAdvancedOptOut()
    {
        var (client, seen, http) = Make("{\"sid\":\"MG1\"}", HttpStatusCode.Created);
        using var _ = http;
        using var __ = client;
        await client.MessagingV1.Services.CreateAsync(new CreateMessagingServiceRequest { FriendlyName = "svc", AdvancedOptOut = true }, TestContext.Current.CancellationToken);
        Assert.Equal("messaging.voicetel.com", seen.Request!.RequestUri!.Host);
        Assert.Equal("true", Form(seen).Single(p => p.Key == "AdvancedOptOut").Value);
        await client.MessagingV1.Services.UpdateAsync("MG1", new UpdateMessagingServiceRequest { AdvancedOptOut = false }, TestContext.Current.CancellationToken);
        Assert.Equal(new[] { "AdvancedOptOut=false" }, Form(seen).Select(p => p.Key + "=" + p.Value));
    }

    // ---- Paging -------------------------------------------------------------

    [Fact]
    public async Task V1ListsSendPageAndPageToken()
    {
        var (client, seen, http) = Make("{\"meta\":{}}");
        using var _ = http;
        using var __ = client;
        var paging = new ListV1PageParams { PageSize = 5, Page = 2, PageToken = "PT123" };
        await client.ConversationsV1.Conversations.ListAsync(paging, TestContext.Current.CancellationToken);
        Assert.Equal("?PageSize=5&Page=2&PageToken=PT123", seen.Request!.RequestUri!.Query);
        await client.VoiceV1.ByocTrunks.ListAsync(paging, TestContext.Current.CancellationToken);
        Assert.Equal("?PageSize=5&Page=2&PageToken=PT123", seen.Request!.RequestUri!.Query);
        await client.Pricing.V2.Voice.Countries.ListAsync(paging, TestContext.Current.CancellationToken);
        Assert.Equal("/v2/Voice/Countries", seen.Request!.RequestUri!.AbsolutePath);
        Assert.Equal("?PageSize=5&Page=2&PageToken=PT123", seen.Request!.RequestUri!.Query);
        await client.MessagingV1.Services.ListAsync(paging, TestContext.Current.CancellationToken);
        Assert.Equal("messaging.voicetel.com", seen.Request!.RequestUri!.Host);
        Assert.Equal("?PageSize=5&Page=2&PageToken=PT123", seen.Request!.RequestUri!.Query);
        await client.MonitorAlerts.ListAsync(new ListMonitorAlertsParams { Page = 1, PageToken = "PTabc" }, TestContext.Current.CancellationToken);
        Assert.Equal("?Page=1&PageToken=PTabc", seen.Request!.RequestUri!.Query);
        await client.ConversationsV1.ParticipantConversations.ListAsync(new ListParticipantConversationsParams { Identity = "alice", Page = 0, PageToken = "PT0" }, TestContext.Current.CancellationToken);
        Assert.Equal("?Identity=alice&Page=0&PageToken=PT0", seen.Request!.RequestUri!.Query);
    }

    [Fact]
    public async Task PricingAndMessagingPageSizeOnlyListsAreUnchanged()
    {
        var (client, seen, http) = Make("{\"meta\":{}}");
        using var _ = http;
        using var __ = client;
        await client.Pricing.V1.Voice.Countries.ListAsync(7, TestContext.Current.CancellationToken);
        Assert.Equal("?PageSize=7", seen.Request!.RequestUri!.Query);
        await client.MessagingV1.Services.ListAsync(ct: TestContext.Current.CancellationToken);
        Assert.Equal("", seen.Request!.RequestUri!.Query);
    }

    [Fact]
    public async Task PagingOverloadsRefuseANullFilter()
    {
        var (client, _, http) = Make("{\"meta\":{}}");
        using var _h = http;
        using var _c = client;
        await Assert.ThrowsAsync<ArgumentNullException>(() => client.Pricing.V1.Voice.Countries.ListAsync((ListV1PageParams)null!, TestContext.Current.CancellationToken));
        await Assert.ThrowsAsync<ArgumentNullException>(() => client.MessagingV1.Services.ListAsync((ListV1PageParams)null!, TestContext.Current.CancellationToken));
    }

    // ---- Recording audio ----------------------------------------------------

    [Fact]
    public async Task RecordingAudioSendsRequestedChannelsOnlyWhenAsked()
    {
        var (client, seen, http) = Make("RIFF", contentType: "audio/x-wav");
        using var _ = http;
        using var __ = client;
        var mono = await client.Recordings.GetAudioAsync("RE1", 1, TestContext.Current.CancellationToken);
        Assert.EndsWith("/Recordings/RE1.wav", seen.Request!.RequestUri!.AbsolutePath);
        Assert.Equal("?RequestedChannels=1", seen.Request!.RequestUri!.Query);
        Assert.Equal("audio/x-wav", mono.ContentType);
        await client.Recordings.GetAudioAsync("RE1", TestContext.Current.CancellationToken);
        Assert.Equal("", seen.Request!.RequestUri!.Query);
    }

    // ---- Responses ----------------------------------------------------------

    [Fact]
    public async Task NotificationFetchCarriesStoredRequestAndResponseDetails()
    {
        const string body = "{\"sid\":\"NO1\",\"error_code\":\"11200\",\"request_variables\":\"A=1\",\"response_body\":\"<x/>\",\"response_headers\":null}";
        var (client, _, http) = Make(body);
        using var _h = http;
        using var _c = client;
        NotificationFetch account = await client.Notifications.GetAsync("NO1", TestContext.Current.CancellationToken);
        Assert.Equal("NO1", account.Sid);
        Assert.Equal("11200", account.ErrorCode);
        Assert.Equal("A=1", account.RequestVariables);
        Assert.Equal("<x/>", account.ResponseBody);
        Assert.Null(account.ResponseHeaders);
        Notification asBase = await client.Calls.GetNotificationAsync("CA1", "NO1", TestContext.Current.CancellationToken);
        Assert.IsType<NotificationFetch>(asBase);
    }

    [Fact]
    public async Task PricingPhoneNumberCountryAcceptsTheAllNullBody()
    {
        const string body = "{\"country\":null,\"iso_country\":null,\"phone_number_prices\":null,\"price_unit\":null,\"url\":null}";
        var (client, _, http) = Make(body);
        using var _h = http;
        using var _c = client;
        var country = await client.Pricing.V1.PhoneNumbers.Countries.FetchAsync("ZZ", TestContext.Current.CancellationToken);
        Assert.Null(country.Country);
        Assert.Null(country.IsoCountry);
        Assert.Null(country.PhoneNumberPrices);
        Assert.Null(country.PriceUnit);
        Assert.Null(country.Url);
    }

    [Fact]
    public void ApplicationCarriesPublicApplicationConnectEnabled()
    {
        var app = JsonSerializer.Deserialize<Application>("{\"sid\":\"AP1\",\"public_application_connect_enabled\":true}", Transport.JsonOptions)!;
        Assert.True(app.PublicApplicationConnectEnabled);
        var unset = JsonSerializer.Deserialize<Application>("{\"public_application_connect_enabled\":null}", Transport.JsonOptions)!;
        Assert.Null(unset.PublicApplicationConnectEnabled);
    }

    [Fact]
    public void RecordingTranscriptionIdentifiersMayBeNull()
    {
        var transcription = JsonSerializer.Deserialize<RecordingTranscription>("{\"sid\":null,\"account_sid\":null}", Transport.JsonOptions)!;
        Assert.Null(transcription.Sid);
        Assert.Null(transcription.AccountSid);
    }
}

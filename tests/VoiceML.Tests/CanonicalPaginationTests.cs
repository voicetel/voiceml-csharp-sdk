using System;
using System.Collections.Generic;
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

public sealed class CanonicalPaginationTests
{
    private const string Account = "ACXXXXXXXXXXXXXXXXXXXXXXXXXXXXXXXX";
    private const string Key = "test-api-key-0123456789";

    [Theory]
    [InlineData("voice", "voice.twilio.com", "/v1/IpRecords", "https://voiceml.voicetel.com", "IL1", "IL2")]
    [InlineData("monitor", "monitor.twilio.com", "/v1/Alerts", "https://voiceml.voicetel.com", "NO1", "NO2")]
    [InlineData("pricing", "pricing.twilio.com", "/v1/Voice/Countries", "https://voiceml.voicetel.com", "US", "CA")]
    [InlineData("messaging", "messaging.twilio.com", "/v1/Services", "https://messaging.voicetel.com", "MG1", "MG2")]
    [InlineData("conversations", "conversations.twilio.com", "/v1/Conversations", "https://conversations.voicetel.com", "CH1", "CH2")]
    public async Task CanonicalContinuationFetchesPageTwoOnTheConfiguredProductOrigin(
        string product,
        string canonicalHost,
        string path,
        string productOrigin,
        string firstId,
        string secondId)
    {
        var continuation = path + "?PageToken=PT%2Bnext%2F%3D&Page=1&PageSize=1";
        var requests = new List<ObservedRequest>();
        using var http = new HttpClient(new SpecContractTests.Handler(request =>
        {
            requests.Add(new ObservedRequest(request.RequestUri!, request.Headers.Authorization?.ToString()));
            var first = requests.Count == 1;
            var next = first ? $"https://{canonicalHost}{continuation}" : null;
            return Task.FromResult(Reply(PageJson(product, first ? firstId : secondId, next)));
        }));
        using var client = Client(http);

        var (first, second) = await ReadTwoPages(client, product);

        Assert.Equal(firstId, first);
        Assert.Equal(secondId, second);
        Assert.Equal(2, requests.Count);
        Assert.Equal(productOrigin + path, requests[0].Uri.AbsoluteUri);
        Assert.Equal(productOrigin + continuation, requests[1].Uri.AbsoluteUri);
        Assert.All(requests, request => Assert.Equal("Basic", request.Authorization?.Split(' ')[0]));
    }

    [Theory]
    [InlineData("voice", "voice.twilio.com", "/v1/IpRecords", "conversations.twilio.com")]
    [InlineData("monitor", "monitor.twilio.com", "/v1/Alerts", "voice.twilio.com")]
    [InlineData("pricing", "pricing.twilio.com", "/v1/Voice/Countries", "voice.twilio.com")]
    [InlineData("messaging", "messaging.twilio.com", "/v1/Services", "conversations.twilio.com")]
    [InlineData("conversations", "conversations.twilio.com", "/v1/Conversations", "messaging.twilio.com")]
    public async Task ForeignAndWrongProductContinuationsAreRefusedBeforeDispatch(
        string product,
        string canonicalHost,
        string path,
        string otherProductHost)
    {
        var requests = 0;
        using var http = new HttpClient(new SpecContractTests.Handler(_ =>
        {
            requests++;
            return Task.FromResult(Reply("{}"));
        }));
        using var client = Client(http);
        var invalid = new[]
        {
            "https://evil.example" + path + "?PageToken=PT1",
            "http://" + canonicalHost + path + "?PageToken=PT1",
            "https://" + canonicalHost + ":8443" + path + "?PageToken=PT1",
            "https://user:pass@" + canonicalHost + path + "?PageToken=PT1",
            "https://" + otherProductHost + path + "?PageToken=PT1",
        };

        foreach (var url in invalid)
        {
            await Assert.ThrowsAsync<VoiceMLException>(() => FollowLink(client, product, url));
        }

        Assert.Equal(0, requests);
    }

    private static VoiceMLClient Client(HttpClient http) => new(new ClientOptions
    {
        AccountSid = Account,
        ApiKey = Key,
        HttpClient = http,
        MaxRetries = 0,
    });

    private static async Task<(string? First, string? Second)> ReadTwoPages(VoiceMLClient client, string product)
    {
        switch (product)
        {
            case "voice":
                {
                    var first = await client.VoiceV1.IpRecords.ListAsync();
                    var second = await client.VoiceV1.IpRecords.NextPageAsync(first);
                    return (first.IpRecords.Single().Sid, second!.IpRecords.Single().Sid);
                }
            case "monitor":
                {
                    var first = await client.MonitorAlerts.ListAsync();
                    var second = await client.MonitorAlerts.NextPageAsync(first);
                    return (first.Alerts.Single().Sid, second!.Alerts.Single().Sid);
                }
            case "pricing":
                {
                    var first = await client.Pricing.V1.Voice.Countries.ListAsync();
                    var second = await client.Pricing.V1.Voice.Countries.NextPageAsync(first);
                    return (first.Countries.Single().IsoCountry, second!.Countries.Single().IsoCountry);
                }
            case "messaging":
                {
                    var first = await client.MessagingV1.Services.ListAsync();
                    var second = await client.MessagingV1.Services.NextPageAsync(first);
                    return (first.Services.Single().Sid, second!.Services.Single().Sid);
                }
            case "conversations":
                {
                    var first = await client.ConversationsV1.Conversations.ListAsync();
                    var second = await client.ConversationsV1.Conversations.NextPageAsync(first);
                    return (first.Conversations.Single().Sid, second!.Conversations.Single().Sid);
                }
            default:
                throw new ArgumentOutOfRangeException(nameof(product));
        }
    }

    private static Task FollowLink(VoiceMLClient client, string product, string url)
    {
        var meta = new VoiceV1Meta { NextPageUrl = url };
        return product switch
        {
            "voice" => client.VoiceV1.IpRecords.NextPageAsync(new VoiceV1IpRecordList { Meta = meta }),
            "monitor" => client.MonitorAlerts.NextPageAsync(new MonitorAlertList { Meta = meta }),
            "pricing" => client.Pricing.V1.Voice.Countries.NextPageAsync(new PricingCountriesList { Meta = meta }),
            "messaging" => client.MessagingV1.Services.NextPageAsync(new MessagingServiceList { Meta = meta }),
            "conversations" => client.ConversationsV1.Conversations.NextPageAsync(new ConversationsV1ConversationList { Meta = meta }),
            _ => throw new ArgumentOutOfRangeException(nameof(product)),
        };
    }

    private static string PageJson(string product, string id, string? next)
    {
        var key = product switch
        {
            "voice" => "ip_records",
            "monitor" => "alerts",
            "pricing" => "countries",
            "messaging" => "services",
            "conversations" => "conversations",
            _ => throw new ArgumentOutOfRangeException(nameof(product)),
        };
        var item = product == "pricing"
            ? "{\"iso_country\":" + JsonSerializer.Serialize(id) + "}"
            : "{\"sid\":" + JsonSerializer.Serialize(id) + "}";
        return "{\"" + key + "\":[" + item + "],\"meta\":{\"next_page_url\":"
            + JsonSerializer.Serialize(next) + "}}";
    }

    private static HttpResponseMessage Reply(string json) =>
        new(HttpStatusCode.OK) { Content = new StringContent(json, Encoding.UTF8, "application/json") };

    private sealed record ObservedRequest(Uri Uri, string? Authorization);
}

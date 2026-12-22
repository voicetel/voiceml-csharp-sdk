using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Reflection;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Threading.Tasks;
using VoiceML;
using VoiceML.Models;
using Xunit;

namespace VoiceML.Tests;

/// <summary>Wire and response-shape tests for the OpenAPI 0.9.14-0.9.16 Conversation updates.</summary>
public sealed class V0916Tests
{
    private const string Account = "AC" + "0123456789abcdef0123456789abcdef";
    private const string ServiceSid = "IS" + "11111111111111111111111111111111";
    private const string ConversationSid = "CH" + "22222222222222222222222222222222";
    private const string MessageSid = "IM" + "33333333333333333333333333333333";
    private const string UserSid = "US" + "44444444444444444444444444444444";

    [Fact]
    public async Task ChannelMetadataFetchUsesAccountAndServiceRoutesAndTypedModels()
    {
        var requests = new List<ObservedRequest>();
        var responses = new Queue<string>(new[]
        {
            "{\"conversation_sid\":\"" + ConversationSid + "\",\"message_sid\":\"" + MessageSid + "\"," +
                "\"type\":\"whatsapp\",\"data\":{\"channel\":\"whatsapp\"}," +
                "\"url\":\"https://conversations.voicetel.com/v1/Conversations/" + ConversationSid +
                "/Messages/" + MessageSid + "/ChannelMetadata\"}",
            "{\"conversation_sid\":\"" + ConversationSid + "\",\"message_sid\":\"" + MessageSid + "\"," +
                "\"type\":null,\"data\":null,\"url\":null}",
        });
        using var client = Client(new SpecContractTests.Handler(request =>
        {
            requests.Add(Observe(request));
            return Task.FromResult(Json(HttpStatusCode.OK, responses.Dequeue()));
        }));

        var account = await client.ConversationsV1.Conversations.Messages(ConversationSid)
            .GetChannelMetadataAsync(MessageSid, TestContext.Current.CancellationToken);
        var service = await client.ConversationsV1.Services.Scope(ServiceSid).Conversations.Messages(ConversationSid)
            .GetChannelMetadataAsync(MessageSid, TestContext.Current.CancellationToken);

        Assert.Equal(ConversationSid, account.ConversationSid);
        Assert.Equal(MessageSid, account.MessageSid);
        Assert.Equal("whatsapp", account.Type);
        Assert.Equal("whatsapp", account.Data!.Value.GetProperty("channel").GetString());
        Assert.EndsWith("/ChannelMetadata", account.Url!);
        Assert.Null(service.Type);
        Assert.Null(service.Data);
        Assert.Null(service.Url);
        Assert.All(requests, request => Assert.Equal(HttpMethod.Get, request.Method));
        Assert.Equal(
            $"/v1/Conversations/{ConversationSid}/Messages/{MessageSid}/ChannelMetadata",
            requests[0].Uri.AbsolutePath);
        Assert.Equal(
            $"/v1/Services/{ServiceSid}/Conversations/{ConversationSid}/Messages/{MessageSid}/ChannelMetadata",
            requests[1].Uri.AbsolutePath);
        Assert.All(requests, request => Assert.Equal("conversations.voicetel.com", request.Uri.Host));
    }

    [Fact]
    public async Task ServiceUserConversationFetchUpdateDeleteUsesTypedResponseAndOptionalForm()
    {
        var requests = new List<ObservedRequest>();
        var responses = new Queue<HttpResponseMessage>(new[]
        {
            Json(HttpStatusCode.OK, UserConversationJson("default", 2)),
            Json(HttpStatusCode.OK, UserConversationJson("muted", 7)),
            new HttpResponseMessage(HttpStatusCode.NoContent),
        });
        using var client = Client(new SpecContractTests.Handler(request =>
        {
            requests.Add(Observe(request));
            return Task.FromResult(responses.Dequeue());
        }));
        var conversations = client.ConversationsV1.Services.Scope(ServiceSid).Users.Conversations(UserSid);

        ConversationsV1ServiceUserConversation fetched = await conversations.GetAsync(
            ConversationSid, TestContext.Current.CancellationToken);
        var updated = await conversations.UpdateAsync(ConversationSid, new UpdateServiceUserConversationRequest
        {
            LastReadMessageIndex = 7,
            LastReadTimestamp = "2026-12-22T10:11:12Z",
            NotificationLevel = "muted",
        }, TestContext.Current.CancellationToken);
        await conversations.DeleteAsync(ConversationSid, TestContext.Current.CancellationToken);

        Assert.Equal("default", fetched.NotificationLevel);
        Assert.Equal(2, fetched.LastReadMessageIndex);
        Assert.Equal("muted", updated.NotificationLevel);
        Assert.Equal(7, updated.LastReadMessageIndex);
        Assert.Equal(ServiceSid, updated.ChatServiceSid);
        Assert.Equal(new[] { HttpMethod.Get, HttpMethod.Post, HttpMethod.Delete }, requests.Select(request => request.Method));
        Assert.All(requests, request => Assert.Equal(
            $"/v1/Services/{ServiceSid}/Users/{UserSid}/Conversations/{ConversationSid}", request.Uri.AbsolutePath));
        Assert.Equal("7", Value(requests[1], "LastReadMessageIndex"));
        Assert.Equal("2026-12-22T10:11:12Z", Value(requests[1], "LastReadTimestamp"));
        Assert.Equal("muted", Value(requests[1], "NotificationLevel"));
        Assert.Equal(3, requests[1].Pairs.Count);
        Assert.Null(requests[2].Body);
    }

    [Fact]
    public async Task AccountAndServiceWebhookCreateUpdateEncodeAllConfigurationFields()
    {
        var requests = new List<ObservedRequest>();
        using var client = Client(new SpecContractTests.Handler(request =>
        {
            requests.Add(Observe(request));
            return Task.FromResult(Json(requests.Count == 1 || requests.Count == 3 ? HttpStatusCode.Created : HttpStatusCode.OK, "{}"));
        }));
        var account = client.ConversationsV1.Conversations.Webhooks(ConversationSid);
        var service = client.ConversationsV1.Services.Scope(ServiceSid).Conversations.Webhooks(ConversationSid);

        await account.CreateAsync(new CreateConversationScopedWebhookRequest
        {
            Target = "webhook",
            ConfigurationUrl = "https://example.com/account-create",
            ConfigurationFilters = new[] { "onMessageAdded", "onConversationUpdated" },
            ConfigurationTriggers = new[] { "hello", "help" },
            ConfigurationReplayAfter = 41,
        }, TestContext.Current.CancellationToken);
        await account.UpdateAsync("WH1", new UpdateConversationScopedWebhookRequest
        {
            ConfigurationUrl = "https://example.com/account-update",
            ConfigurationFilters = new[] { "onMessageAdded", "onConversationUpdated" },
            ConfigurationTriggers = new[] { "hello", "help" },
            ConfigurationReplayAfter = 42,
        }, TestContext.Current.CancellationToken);
        await service.CreateAsync(new CreateServiceConversationScopedWebhookRequest
        {
            Target = "webhook",
            ConfigurationUrl = "https://example.com/service-create",
            ConfigurationFilters = new[] { "onMessageAdded", "onConversationUpdated" },
            ConfigurationTriggers = new[] { "hello", "help" },
            ConfigurationReplayAfter = 43,
        }, TestContext.Current.CancellationToken);
        await service.UpdateAsync("WH1", new UpdateServiceConversationScopedWebhookRequest
        {
            ConfigurationUrl = "https://example.com/service-update",
            ConfigurationFilters = new[] { "onMessageAdded", "onConversationUpdated" },
            ConfigurationTriggers = new[] { "hello", "help" },
            ConfigurationReplayAfter = 44,
        }, TestContext.Current.CancellationToken);

        Assert.Equal(4, requests.Count);
        for (var index = 0; index < requests.Count; index++)
        {
            Assert.Equal(new[] { "onMessageAdded", "onConversationUpdated" }, Values(requests[index], "Configuration.Filters"));
            Assert.Equal(new[] { "hello", "help" }, Values(requests[index], "Configuration.Triggers"));
            Assert.Equal((41 + index).ToString(), Value(requests[index], "Configuration.ReplayAfter"));
        }
        Assert.Equal("webhook", Value(requests[0], "Target"));
        Assert.Equal("webhook", Value(requests[2], "Target"));
        Assert.DoesNotContain(requests[1].Pairs, pair => pair.Key == "Target");
        Assert.DoesNotContain(requests[3].Pairs, pair => pair.Key == "Target");
        Assert.Equal($"/v1/Conversations/{ConversationSid}/Webhooks", requests[0].Uri.AbsolutePath);
        Assert.Equal($"/v1/Conversations/{ConversationSid}/Webhooks/WH1", requests[1].Uri.AbsolutePath);
        Assert.Equal($"/v1/Services/{ServiceSid}/Conversations/{ConversationSid}/Webhooks", requests[2].Uri.AbsolutePath);
        Assert.Equal($"/v1/Services/{ServiceSid}/Conversations/{ConversationSid}/Webhooks/WH1", requests[3].Uri.AbsolutePath);
    }

    [Fact]
    public void ReceiptStatusesAndAddressConfigurationsMatchNullabilityAndWireNames()
    {
        var account = JsonSerializer.Deserialize<ConversationsV1ConversationMessageReceipt>("{\"status\":null}");
        var service = JsonSerializer.Deserialize<ConversationsV1ServiceConversationMessageReceipt>("{\"status\":null}");
        Assert.Null(account!.Status);
        Assert.Null(service!.Status);

        var nullability = new NullabilityInfoContext();
        Assert.Equal(NullabilityState.Nullable, nullability.Create(
            typeof(ConversationsV1ConversationMessageReceipt).GetProperty("Status")!).ReadState);
        Assert.Equal(NullabilityState.Nullable, nullability.Create(
            typeof(ConversationsV1ServiceConversationMessageReceipt).GetProperty("Status")!).ReadState);

        var property = typeof(ConversationsV1ConfigAddressList).GetProperty("AddressConfigurations");
        Assert.NotNull(property);
        Assert.Equal("address_configurations", property!.GetCustomAttribute<JsonPropertyNameAttribute>()!.Name);
        Assert.Equal(typeof(List<ConversationsV1ConfigAddress>), property.PropertyType);
        Assert.Equal(NullabilityState.NotNull, nullability.Create(property).ReadState);
        Assert.Null(typeof(ConversationsV1ConfigAddressList).GetProperty("Addresses"));
        Assert.Empty(new ConversationsV1ConfigAddressList().AddressConfigurations);

        var page = JsonSerializer.Deserialize<ConversationsV1ConfigAddressList>(
            "{\"address_configurations\":[{\"sid\":\"IG1\"}],\"meta\":{}}");
        Assert.Equal("IG1", Assert.Single(page!.AddressConfigurations).Sid);
    }

    [Fact]
    public void FixtureDeclaresAllConversationOperationsFieldsAndNullableShapes()
    {
        using var document = JsonDocument.Parse(File.ReadAllText(Path.Combine(
            AppContext.BaseDirectory, "Fixtures", "voiceml-openapi.json")));
        var root = document.RootElement;
        Assert.Equal("0.9.16", root.GetProperty("info").GetProperty("version").GetString());
        Assert.Equal(201, root.GetProperty("paths").EnumerateObject().Count());
        var operations = root.GetProperty("paths").EnumerateObject()
            .SelectMany(path => path.Value.EnumerateObject())
            .Where(operation => operation.Value.ValueKind == JsonValueKind.Object &&
                operation.Value.TryGetProperty("operationId", out _))
            .Select(operation => operation.Value)
            .ToDictionary(operation => operation.GetProperty("operationId").GetString()!);
        Assert.Equal(355, operations.Count);

        foreach (var id in new[]
        {
            "conversations.v1.conversations.messages.channelMetadata.fetch",
            "conversations.v1.services.conversations.messages.channelMetadata.fetch",
            "conversations.v1.services.users.userConversations.fetch",
            "conversations.v1.services.users.userConversations.update",
            "conversations.v1.services.users.userConversations.delete",
        })
        {
            Assert.Contains(id, operations.Keys);
        }

        var metadata = root.GetProperty("components").GetProperty("schemas")
            .GetProperty("ConversationsV1ConversationMessageChannelMetadata");
        Assert.Equal(new[] { "conversation_sid", "message_sid", "type", "data", "url" },
            metadata.GetProperty("required").EnumerateArray().Select(value => value.GetString()));
        foreach (var property in metadata.GetProperty("properties").EnumerateObject()) Assert.True(IsNullable(property.Value));

        foreach (var name in new[]
        {
            "ConversationsV1ConversationMessageReceipt",
            "ConversationsV1ServiceConversationMessageReceipt",
        })
        {
            var status = root.GetProperty("components").GetProperty("schemas").GetProperty(name)
                .GetProperty("properties").GetProperty("status");
            Assert.True(IsNullable(status));
            Assert.True(status.GetProperty("enum").EnumerateArray().Any(value => value.ValueKind == JsonValueKind.Null));
        }

        var addresses = root.GetProperty("components").GetProperty("schemas").GetProperty("ConversationsV1ConfigAddressList");
        Assert.Contains("address_configurations", addresses.GetProperty("required").EnumerateArray().Select(value => value.GetString()));
        Assert.True(addresses.GetProperty("properties").TryGetProperty("address_configurations", out _));
        Assert.False(addresses.GetProperty("properties").TryGetProperty("addresses", out _));

        var update = operations["conversations.v1.services.users.userConversations.update"]
            .GetProperty("requestBody").GetProperty("content").GetProperty("application/x-www-form-urlencoded")
            .GetProperty("schema");
        Assert.False(update.TryGetProperty("required", out _));
        var updateProperties = update.GetProperty("properties");
        Assert.Equal("integer", updateProperties.GetProperty("LastReadMessageIndex").GetProperty("type").GetString());
        Assert.Equal("string", updateProperties.GetProperty("LastReadTimestamp").GetProperty("type").GetString());
        Assert.Equal(new[] { "default", "muted" }, updateProperties.GetProperty("NotificationLevel")
            .GetProperty("enum").EnumerateArray().Select(value => value.GetString()));

        foreach (var id in new[]
        {
            "conversations.v1.conversations.webhooks.create",
            "conversations.v1.conversations.webhooks.update",
            "conversations.v1.services.conversations.webhooks.create",
            "conversations.v1.services.conversations.webhooks.update",
        })
        {
            var properties = operations[id].GetProperty("requestBody").GetProperty("content")
                .GetProperty("application/x-www-form-urlencoded").GetProperty("schema").GetProperty("properties");
            Assert.Equal("array", properties.GetProperty("Configuration.Filters").GetProperty("type").GetString());
            Assert.Equal("array", properties.GetProperty("Configuration.Triggers").GetProperty("type").GetString());
            Assert.Equal("integer", properties.GetProperty("Configuration.ReplayAfter").GetProperty("type").GetString());
        }
    }

    private static bool IsNullable(JsonElement schema) =>
        schema.TryGetProperty("type", out var type) && type.ValueKind == JsonValueKind.Array &&
        type.EnumerateArray().Any(value => value.GetString() == "null");

    private static string UserConversationJson(string notificationLevel, int lastReadMessageIndex) =>
        "{\"account_sid\":\"" + Account + "\",\"chat_service_sid\":\"" + ServiceSid + "\"," +
        "\"conversation_sid\":\"" + ConversationSid + "\",\"user_sid\":\"" + UserSid + "\"," +
        "\"conversation_state\":\"active\",\"notification_level\":\"" + notificationLevel + "\"," +
        "\"last_read_message_index\":" + lastReadMessageIndex + "," +
        "\"date_created\":\"2026-12-22T10:00:00Z\",\"date_updated\":\"2026-12-22T10:00:00Z\",\"url\":\"/user-conversation\"}";

    private static VoiceMLClient Client(HttpMessageHandler handler) => new(new ClientOptions
    {
        AccountSid = Account,
        ApiKey = "test-api-key",
        HttpClient = new HttpClient(handler),
        MaxRetries = 0,
    });

    private static HttpResponseMessage Json(HttpStatusCode status, string body) =>
        new(status) { Content = new StringContent(body, Encoding.UTF8, "application/json") };

    private static ObservedRequest Observe(HttpRequestMessage request)
    {
        var body = request.Content?.ReadAsStringAsync().GetAwaiter().GetResult();
        return new ObservedRequest(request.Method, request.RequestUri!, body,
            request.Content?.Headers.ContentType?.MediaType, SpecContractTests.ParsePairs(body ?? string.Empty));
    }

    private static string Value(ObservedRequest request, string key) =>
        Assert.Single(request.Pairs.Where(pair => pair.Key == key)).Value;

    private static string[] Values(ObservedRequest request, string key) =>
        request.Pairs.Where(pair => pair.Key == key).Select(pair => pair.Value).ToArray();

    private sealed record ObservedRequest(
        HttpMethod Method,
        Uri Uri,
        string? Body,
        string? ContentType,
        IReadOnlyList<KeyValuePair<string, string>> Pairs);
}

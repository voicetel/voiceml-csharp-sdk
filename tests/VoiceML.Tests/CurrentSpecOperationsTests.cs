using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Threading.Tasks;
using VoiceML;
using VoiceML.Models;
using VoiceML.Resources;
using Xunit;

namespace VoiceML.Tests;

public sealed class CurrentSpecOperationsTests
{
    private const string Account = "ACXXXXXXXXXXXXXXXXXXXXXXXXXXXXXXXX";
    private const string AccountPrefix = "/2010-04-01/Accounts/" + Account;

    [Fact]
    public async Task KeysCrudUsesCanonicalRoutesBodiesAndModels()
    {
        var requests = new List<ObservedRequest>();
        var responses = new Queue<HttpResponseMessage>(new[]
        {
            Json(HttpStatusCode.OK, "{\"keys\":[{\"sid\":\"SK1\",\"friendly_name\":\"first\"}],\"uri\":\"/keys\"}"),
            Json(HttpStatusCode.Created, "{\"sid\":\"SK2\",\"friendly_name\":\"signing\",\"secret\":\"only-once\"}"),
            Json(HttpStatusCode.OK, "{\"sid\":\"SK2\",\"friendly_name\":\"signing\"}"),
            Json(HttpStatusCode.OK, "{\"sid\":\"SK2\",\"friendly_name\":\"renamed\"}"),
            new HttpResponseMessage(HttpStatusCode.NoContent),
        });
        using var client = Client(new SpecContractTests.Handler(request =>
        {
            requests.Add(Observe(request));
            return Task.FromResult(responses.Dequeue());
        }));

        var listed = await client.Keys.ListAsync(new ListKeysParams { Page = 2, PageSize = 1, PageToken = "PT+/" }, TestContext.Current.CancellationToken);
        var created = await client.Keys.CreateAsync(new CreateKeyRequest { FriendlyName = "signing" }, TestContext.Current.CancellationToken);
        var fetched = await client.Keys.GetAsync("SK2", TestContext.Current.CancellationToken);
        var updated = await client.Keys.UpdateAsync("SK2", new UpdateKeyRequest { FriendlyName = "renamed" }, TestContext.Current.CancellationToken);
        await client.Keys.DeleteAsync("SK2", TestContext.Current.CancellationToken);

        Assert.Equal("SK1", listed.Keys.Single().Sid);
        Assert.Equal("only-once", created.Secret);
        Assert.Equal("signing", fetched.FriendlyName);
        Assert.Equal("renamed", updated.FriendlyName);
        Assert.Equal(new[] { HttpMethod.Get, HttpMethod.Post, HttpMethod.Get, HttpMethod.Post, HttpMethod.Delete },
            requests.Select(request => request.Method));
        Assert.Equal(AccountPrefix + "/Keys.json", requests[0].Uri.AbsolutePath);
        Assert.Equal(AccountPrefix + "/Keys.json", requests[1].Uri.AbsolutePath);
        Assert.All(requests.Skip(2), request => Assert.Equal(AccountPrefix + "/Keys/SK2.json", request.Uri.AbsolutePath));
        Assert.Equal("Page=2&PageSize=1&PageToken=PT%2B%2F", requests[0].Uri.Query.TrimStart('?'));
        Assert.Equal("FriendlyName=signing", requests[1].Body);
        Assert.Equal("FriendlyName=renamed", requests[3].Body);
        Assert.Equal("application/x-www-form-urlencoded", requests[1].ContentType);
        Assert.Equal("application/x-www-form-urlencoded", requests[3].ContentType);
    }

    [Fact]
    public async Task UserDefinedMessagesAndSubscriptionsUseRequiredFormsAndTypedResponses()
    {
        var requests = new List<ObservedRequest>();
        var responses = new Queue<HttpResponseMessage>(new[]
        {
            Json(HttpStatusCode.Created, "{\"sid\":\"KX1\",\"account_sid\":\"" + Account + "\",\"call_sid\":\"CA1\",\"date_created\":\"now\"}"),
            Json(HttpStatusCode.Created, "{\"sid\":\"ZY1\",\"account_sid\":\"" + Account + "\",\"call_sid\":\"CA1\",\"date_created\":\"now\",\"uri\":\"/subscription\"}"),
            new HttpResponseMessage(HttpStatusCode.NoContent),
        });
        using var client = Client(new SpecContractTests.Handler(request =>
        {
            requests.Add(Observe(request));
            return Task.FromResult(responses.Dequeue());
        }));

        var message = await client.Calls.SendUserDefinedMessageAsync("CA1", new CreateUserDefinedMessageRequest
        {
            Content = "{\"answer\":42}",
            IdempotencyKey = "idem-message",
        }, TestContext.Current.CancellationToken);
        var subscription = await client.Calls.CreateUserDefinedMessageSubscriptionAsync("CA1", new CreateUserDefinedMessageSubscriptionRequest
        {
            Callback = "https://example.com/messages",
            Method = "POST",
            IdempotencyKey = "idem-subscription",
        }, TestContext.Current.CancellationToken);
        await client.Calls.DeleteUserDefinedMessageSubscriptionAsync("CA1", "ZY1", TestContext.Current.CancellationToken);

        Assert.Equal("KX1", message.Sid);
        Assert.Equal("CA1", message.CallSid);
        Assert.Equal("ZY1", subscription.Sid);
        Assert.Equal("/subscription", subscription.Uri);
        Assert.Equal(AccountPrefix + "/Calls/CA1/UserDefinedMessages.json", requests[0].Uri.AbsolutePath);
        Assert.Equal(AccountPrefix + "/Calls/CA1/UserDefinedMessageSubscriptions.json", requests[1].Uri.AbsolutePath);
        Assert.Equal(AccountPrefix + "/Calls/CA1/UserDefinedMessageSubscriptions/ZY1.json", requests[2].Uri.AbsolutePath);
        Assert.Equal(HttpMethod.Delete, requests[2].Method);
        Assert.Equal("{\"answer\":42}", Form(requests[0])["Content"]);
        Assert.Equal("idem-message", Form(requests[0])["IdempotencyKey"]);
        Assert.Equal("https://example.com/messages", Form(requests[1])["Callback"]);
        Assert.Equal("POST", Form(requests[1])["Method"]);
        Assert.Equal("idem-subscription", Form(requests[1])["IdempotencyKey"]);
    }

    [Fact]
    public async Task SipDomainRecordingFetchAndUpdateUseTypedModels()
    {
        var requests = new List<ObservedRequest>();
        var responses = new Queue<HttpResponseMessage>(new[]
        {
            Json(HttpStatusCode.OK, "{\"mode\":\"do-not-record\",\"trim\":\"do-not-trim\"}"),
            Json(HttpStatusCode.OK, "{\"mode\":\"record-from-answer-dual\",\"trim\":\"trim-silence\"}"),
            Json(HttpStatusCode.OK, "{\"mode\":\"do-not-record\",\"trim\":\"do-not-trim\"}"),
        });
        using var client = Client(new SpecContractTests.Handler(request =>
        {
            requests.Add(Observe(request));
            return Task.FromResult(responses.Dequeue());
        }));

        var initial = await client.Sip.Domains.GetRecordingAsync("SD1", TestContext.Current.CancellationToken);
        var updated = await client.Sip.Domains.UpdateRecordingAsync("SD1", new UpdateSipDomainRecordingRequest
        {
            Mode = "record-from-answer-dual",
            Trim = "trim-silence",
        }, TestContext.Current.CancellationToken);
        var unchanged = await client.Sip.Domains.UpdateRecordingAsync("SD1", new UpdateSipDomainRecordingRequest(), TestContext.Current.CancellationToken);

        Assert.Equal("do-not-record", initial.Mode);
        Assert.Equal("record-from-answer-dual", updated.Mode);
        Assert.Equal("trim-silence", updated.Trim);
        Assert.Equal("do-not-record", unchanged.Mode);
        Assert.All(requests, request => Assert.Equal(AccountPrefix + "/SIP/Domains/SD1/Recording.json", request.Uri.AbsolutePath));
        Assert.Equal("record-from-answer-dual", Form(requests[1])["Mode"]);
        Assert.Equal("trim-silence", Form(requests[1])["Trim"]);
        Assert.Equal(string.Empty, requests[2].Body);
        Assert.Equal("application/x-www-form-urlencoded", requests[2].ContentType);
    }

    [Fact]
    public async Task DialingPermissionsOperationsCoverFiltersBodiesAndModels()
    {
        const string update = "[{\"iso_code\":\"US\",\"low_risk_numbers_enabled\":true,\"high_risk_special_numbers_enabled\":false,\"high_risk_tollfraud_numbers_enabled\":false}]";
        var requests = new List<ObservedRequest>();
        var responses = new Queue<HttpResponseMessage>(new[]
        {
            Json(HttpStatusCode.OK, "{\"content\":[{\"continent\":\"North America\",\"country_codes\":[\"1\"],\"high_risk_special_numbers_enabled\":false,\"high_risk_tollfraud_numbers_enabled\":false,\"iso_code\":\"US\",\"links\":{\"high_risk_special_prefixes\":\"/prefixes\"},\"low_risk_numbers_enabled\":true,\"name\":\"United States\",\"url\":\"/US\"}],\"meta\":{}}"),
            Json(HttpStatusCode.OK, "{\"iso_code\":\"US\",\"name\":\"United States\"}"),
            Json(HttpStatusCode.OK, "{\"content\":[{\"prefix\":\"900\"}],\"meta\":{}}"),
            Json(HttpStatusCode.Created, "{\"update_count\":1,\"update_request\":" + JsonSerializer.Serialize(update) + "}"),
        });
        using var client = Client(new SpecContractTests.Handler(request =>
        {
            requests.Add(Observe(request));
            return Task.FromResult(responses.Dequeue());
        }));

        var countries = await client.VoiceV1.DialingPermissions.Countries.ListAsync(new ListVoiceV1DialingPermissionsCountriesParams
        {
            IsoCode = "us",
            Continent = "North America",
            CountryCode = "+1",
            LowRiskNumbersEnabled = "true",
            HighRiskSpecialNumbersEnabled = "false",
            HighRiskTollfraudNumbersEnabled = "false",
            PageSize = 25,
            Page = 1,
            PageToken = "PT1",
        }, TestContext.Current.CancellationToken);
        var country = await client.VoiceV1.DialingPermissions.Countries.GetAsync("us", TestContext.Current.CancellationToken);
        var prefixes = await client.VoiceV1.DialingPermissions.Countries.HighRiskSpecialPrefixes("us").ListAsync(new ListVoiceV1DialingPermissionsHrsPrefixesParams
        {
            PageSize = 10,
            Page = 2,
            PageToken = "PT2",
        }, TestContext.Current.CancellationToken);
        var bulk = await client.VoiceV1.DialingPermissions.BulkCountryUpdates.CreateAsync(new CreateVoiceV1DialingPermissionsCountryBulkUpdateRequest { UpdateRequest = update }, TestContext.Current.CancellationToken);

        var listed = countries.Content.Single();
        Assert.Equal("US", listed.IsoCode);
        Assert.Equal("1", listed.CountryCodes!.Single());
        Assert.Equal("/prefixes", listed.Links!["high_risk_special_prefixes"]);
        Assert.Equal(true, listed.LowRiskNumbersEnabled);
        Assert.Equal("United States", country.Name);
        Assert.Equal("900", prefixes.Content.Single().Prefix);
        Assert.Equal(1, bulk.UpdateCount);
        Assert.Equal(update, bulk.UpdateRequest);

        Assert.Equal("/v1/DialingPermissions/Countries", requests[0].Uri.AbsolutePath);
        Assert.Equal("/v1/DialingPermissions/Countries/us", requests[1].Uri.AbsolutePath);
        Assert.Equal("/v1/DialingPermissions/Countries/us/HighRiskSpecialPrefixes", requests[2].Uri.AbsolutePath);
        Assert.Equal("/v1/DialingPermissions/BulkCountryUpdates", requests[3].Uri.AbsolutePath);
        Assert.Equal(HttpMethod.Post, requests[3].Method);
        var countryQuery = Query(requests[0]);
        Assert.Equal(9, countryQuery.Count);
        Assert.Equal("us", countryQuery["IsoCode"]);
        Assert.Equal("North America", countryQuery["Continent"]);
        Assert.Equal("+1", countryQuery["CountryCode"]);
        Assert.Equal("true", countryQuery["LowRiskNumbersEnabled"]);
        Assert.Equal("false", countryQuery["HighRiskSpecialNumbersEnabled"]);
        Assert.Equal("false", countryQuery["HighRiskTollfraudNumbersEnabled"]);
        Assert.Equal("25", countryQuery["PageSize"]);
        Assert.Equal("1", countryQuery["Page"]);
        Assert.Equal("PT1", countryQuery["PageToken"]);
        Assert.Equal("10", Query(requests[2])["PageSize"]);
        Assert.Equal("2", Query(requests[2])["Page"]);
        Assert.Equal("PT2", Query(requests[2])["PageToken"]);
        Assert.Equal(update, Form(requests[3])["UpdateRequest"]);
    }

    [Fact]
    public void CurrentResponseModelsMatchTheFixture()
    {
        using var document = JsonDocument.Parse(File.ReadAllText(Path.Combine(
            AppContext.BaseDirectory, "Fixtures", "voiceml-openapi.json")));
        var schemas = document.RootElement.GetProperty("components").GetProperty("schemas");

        AssertModelProperties<Call>(schemas.GetProperty("Call"));
        AssertModelProperties<CallPayment>(schemas.GetProperty("CallPayment"));
        AssertModelProperties<SipDomainMapping>(schemas.GetProperty("SipDomainMapping"));
        AssertModelProperties<SipAuthDomainMapping>(schemas.GetProperty("SipAuthDomainMapping"));
        AssertModelProperties<SipAuthDomainMappingList>(schemas.GetProperty("SipAuthDomainMappingList"));
        AssertModelProperties<SipCredentialListMappingList>(schemas.GetProperty("SipCredentialListMappingList"));
        AssertModelProperties<SipIpAccessControlListMappingList>(schemas.GetProperty("SipIpAccessControlListMappingList"));
        Assert.Equal(typeof(List<SipAuthDomainMapping>),
            typeof(SipAuthDomainMappingList).GetProperty("Contents")!.PropertyType);

        var messageSchema = document.RootElement.GetProperty("paths")
            .GetProperty("/2010-04-01/Accounts/{AccountSid}/Calls/{CallSid}/UserDefinedMessages.json")
            .GetProperty("post").GetProperty("responses").GetProperty("201")
            .GetProperty("content").GetProperty("application/json").GetProperty("schema");
        AssertModelProperties<UserDefinedMessage>(messageSchema);
        var nullability = new NullabilityInfoContext();
        Assert.All(typeof(UserDefinedMessage).GetProperties(), property =>
            Assert.Equal(NullabilityState.NotNull, nullability.Create(property).ReadState));

        var call = JsonSerializer.Deserialize<Call>("{\"stir_verstat\":\"TN-Validation-Passed\"}");
        Assert.Equal("TN-Validation-Passed", call!.StirVerstat);
    }

    [Fact]
    public void CurrentRequiredRequestFieldsAreRequiredByTheModels()
    {
        AssertRequired<StartPaymentRequest>("IdempotencyKey", "StatusCallback");
        AssertRequired<UpdatePaymentRequest>("IdempotencyKey", "StatusCallback");
        AssertRequired<CreateUserDefinedMessageRequest>("Content");
        AssertRequired<CreateUserDefinedMessageSubscriptionRequest>("Callback");
        AssertRequired<CreateVoiceV1DialingPermissionsCountryBulkUpdateRequest>("UpdateRequest");
    }

    [Fact]
    public void SipAuthMappingOperationsUseCanonicalResponseTypes()
    {
        AssertReturnType<SipAuthDomainMappingList>(nameof(SipDomainsResource.ListAuthCallsCredentialListMappingsAsync));
        AssertReturnType<SipAuthDomainMapping>(nameof(SipDomainsResource.CreateAuthCallsCredentialListMappingAsync));
        AssertReturnType<SipAuthDomainMapping>(nameof(SipDomainsResource.GetAuthCallsCredentialListMappingAsync));
        AssertReturnType<SipAuthDomainMappingList>(nameof(SipDomainsResource.ListAuthCallsIpAccessControlListMappingsAsync));
        AssertReturnType<SipAuthDomainMapping>(nameof(SipDomainsResource.CreateAuthCallsIpAccessControlListMappingAsync));
        AssertReturnType<SipAuthDomainMapping>(nameof(SipDomainsResource.GetAuthCallsIpAccessControlListMappingAsync));
        AssertReturnType<SipAuthDomainMappingList>(nameof(SipDomainsResource.ListAuthRegistrationsCredentialListMappingsAsync));
        AssertReturnType<SipAuthDomainMapping>(nameof(SipDomainsResource.CreateAuthRegistrationsCredentialListMappingAsync));
        AssertReturnType<SipAuthDomainMapping>(nameof(SipDomainsResource.GetAuthRegistrationsCredentialListMappingAsync));
    }

    private static void AssertReturnType<T>(string methodName)
    {
        var method = typeof(SipDomainsResource).GetMethod(methodName);
        Assert.NotNull(method);
        Assert.Equal(typeof(Task<T>), method!.ReturnType);
    }

    private static void AssertModelProperties<T>(JsonElement schema)
    {
        var expected = schema.GetProperty("properties").EnumerateObject().Select(property => property.Name).ToHashSet();
        var actual = typeof(T).GetProperties(BindingFlags.Public | BindingFlags.Instance)
            .Select(property => property.GetCustomAttribute<JsonPropertyNameAttribute>()?.Name)
            .Where(name => name is not null)
            .Select(name => name!)
            .ToHashSet();
        Assert.True(expected.SetEquals(actual),
            $"{typeof(T).Name}: missing={string.Join(",", expected.Except(actual))}; extra={string.Join(",", actual.Except(expected))}");
    }

    private static void AssertRequired<T>(params string[] names)
    {
        foreach (var name in names)
        {
            var property = typeof(T).GetProperty(name);
            Assert.NotNull(property);
            Assert.NotNull(property!.GetCustomAttribute<RequiredMemberAttribute>());
        }
    }

    private static VoiceMLClient Client(HttpMessageHandler handler) => new(new ClientOptions
    {
        AccountSid = Account,
        ApiKey = "test-api-key",
        HttpClient = new HttpClient(handler),
        MaxRetries = 0,
    });

    private static HttpResponseMessage Json(HttpStatusCode status, string body) =>
        new(status) { Content = new StringContent(body, Encoding.UTF8, "application/json") };

    private static ObservedRequest Observe(HttpRequestMessage request) => new(
        request.Method,
        request.RequestUri!,
        request.Content?.ReadAsStringAsync().GetAwaiter().GetResult(),
        request.Content?.Headers.ContentType?.MediaType);

    private static Dictionary<string, string> Form(ObservedRequest request) =>
        SpecContractTests.ParsePairs(request.Body ?? string.Empty).ToDictionary(pair => pair.Key, pair => pair.Value);

    private static Dictionary<string, string> Query(ObservedRequest request) =>
        SpecContractTests.ParsePairs(request.Uri.Query.TrimStart('?')).ToDictionary(pair => pair.Key, pair => pair.Value);

    private sealed record ObservedRequest(HttpMethod Method, Uri Uri, string? Body, string? ContentType);
}

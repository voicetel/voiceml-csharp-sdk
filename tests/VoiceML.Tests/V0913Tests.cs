using System;
using System.IO;
using System.Net;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;
using VoiceML;
using VoiceML.Models;
using Xunit;

namespace VoiceML.Tests;

/// <summary>Wire-shape tests for the canonical 0.9.13 SIP provisioning-code surface.</summary>
public sealed class V0913Tests
{
    private const string Account = "AC" + "0123456789abcdef0123456789abcdef";
    private const string CredentialListSid = "CL" + "22222222222222222222222222222222";
    private const string CredentialSid = "CR" + "33333333333333333333333333333333";
    private const string ProvisionSid = "PG" + "77777777777777777777777777777777";

    [Fact]
    public async Task ProvisionCodeUsesCanonicalRouteFormIdempotencyAndResponse()
    {
        HttpMethod? method = null;
        Uri? uri = null;
        string? body = null;
        string? idempotencyKey = null;
        using var http = new HttpClient(new SpecContractTests.Handler(request =>
        {
            method = request.Method;
            uri = request.RequestUri;
            body = request.Content?.ReadAsStringAsync().GetAwaiter().GetResult();
            idempotencyKey = request.Headers.TryGetValues("Idempotency-Key", out var values)
                ? string.Join(",", values)
                : null;
            var json = $"{{\"sid\":\"{ProvisionSid}\",\"code\":\"AB23-CDEF\"," +
                "\"expires_at\":\"2027-01-21T10:00:00Z\"}";
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.Created)
            {
                Content = new StringContent(json, Encoding.UTF8, "application/json"),
            });
        }));
        using var client = new VoiceMLClient(new ClientOptions
        {
            AccountSid = Account,
            ApiKey = "test-api-key",
            HttpClient = http,
            MaxRetries = 0,
        });
        using var keyed = client.WithIdempotencyKey("mint-1");

        var code = await keyed.Sip.CredentialLists.CreateProvisionCodeAsync(
            CredentialListSid,
            CredentialSid,
            new CreateSipProvisionCodeRequest { Domain = "acme" },
            TestContext.Current.CancellationToken);

        Assert.Equal(HttpMethod.Post, method);
        Assert.Equal(
            $"https://voiceml.voicetel.com/2010-04-01/Accounts/{Account}/SIP/CredentialLists/" +
            $"{CredentialListSid}/Credentials/{CredentialSid}/ProvisionCodes.json",
            uri!.ToString());
        var form = SpecContractTests.ParsePairs(body!);
        Assert.Equal("Domain", Assert.Single(form).Key);
        Assert.Equal("acme", form[0].Value);
        Assert.Equal("mint-1", idempotencyKey);
        Assert.Equal(ProvisionSid, code.Sid);
        Assert.Equal("AB23-CDEF", code.Code);
        Assert.Equal("2027-01-21T10:00:00Z", code.ExpiresAt);
    }

    [Fact]
    public void FixtureDeclaresProvisionCodeOperationAndSchema()
    {
        using var document = JsonDocument.Parse(File.ReadAllText(Path.Combine(
            AppContext.BaseDirectory, "Fixtures", "voiceml-openapi.json")));
        var root = document.RootElement;
        Assert.Equal("0.9.16", root.GetProperty("info").GetProperty("version").GetString());

        var post = root.GetProperty("paths")
            .GetProperty("/2010-04-01/Accounts/{AccountSid}/SIP/CredentialLists/{CredentialListSid}/Credentials/{Sid}/ProvisionCodes.json")
            .GetProperty("post");
        Assert.Equal("sip_credentials.provision_codes.create", post.GetProperty("operationId").GetString());
        Assert.True(post.GetProperty("requestBody").GetProperty("required").GetBoolean());
        Assert.Equal("string", post.GetProperty("requestBody").GetProperty("content")
            .GetProperty("application/x-www-form-urlencoded").GetProperty("schema")
            .GetProperty("properties").GetProperty("Domain").GetProperty("type").GetString());
        Assert.Equal("#/components/parameters/IdempotencyKey",
            post.GetProperty("parameters")[0].GetProperty("$ref").GetString());
        Assert.Equal("#/components/schemas/SipProvisionCode", post.GetProperty("responses")
            .GetProperty("201").GetProperty("content").GetProperty("application/json")
            .GetProperty("schema").GetProperty("$ref").GetString());

        var schema = root.GetProperty("components").GetProperty("schemas").GetProperty("SipProvisionCode");
        Assert.Equal("^PG[0-9a-f]{32}$", schema.GetProperty("properties").GetProperty("sid")
            .GetProperty("pattern").GetString());
        var code = schema.GetProperty("properties").GetProperty("code");
        Assert.Equal("AB23-CDEF", code.GetProperty("example").GetString());
        Assert.Equal("^[A-HJ-NP-Z2-9]{4}-[A-HJ-NP-Z2-9]{4}$", code.GetProperty("pattern").GetString());
        Assert.Equal(9, code.GetProperty("minLength").GetInt32());
        Assert.Equal(9, code.GetProperty("maxLength").GetInt32());
        Assert.Equal("date-time", schema.GetProperty("properties").GetProperty("expires_at")
            .GetProperty("format").GetString());
    }
}

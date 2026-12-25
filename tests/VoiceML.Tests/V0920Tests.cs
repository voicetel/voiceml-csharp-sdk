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
using Xunit;

namespace VoiceML.Tests;

/// <summary>Wire-shape tests for the canonical 0.9.20 provisioning-code revocation surface.</summary>
public sealed class V0920Tests
{
    private const string Account = "AC" + "0123456789abcdef0123456789abcdef";
    private const string CredentialListSid = "CL" + "22222222222222222222222222222222";
    private const string CredentialSid = "CR" + "33333333333333333333333333333333";
    private const string ProvisionSid = "PG" + "77777777777777777777777777777777";
    private const string ProvisionCodePath = "/2010-04-01/Accounts/{AccountSid}/SIP/CredentialLists/{CredentialListSid}/Credentials/{Sid}/ProvisionCodes/{ProvisionCodeSid}.json";

    [Fact]
    public async Task ProvisionCodeDeleteUsesCanonicalRouteAndNoContent()
    {
        HttpMethod? method = null;
        Uri? uri = null;
        HttpContent? content = null;
        string? idempotencyKey = null;
        using var http = new HttpClient(new SpecContractTests.Handler(request =>
        {
            method = request.Method;
            uri = request.RequestUri;
            content = request.Content;
            idempotencyKey = request.Headers.TryGetValues("Idempotency-Key", out var values)
                ? string.Join(",", values)
                : null;
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.NoContent));
        }));
        using var client = new VoiceMLClient(new ClientOptions
        {
            AccountSid = Account,
            ApiKey = "test-api-key",
            HttpClient = http,
            MaxRetries = 0,
        });
        using var keyed = client.WithIdempotencyKey("revoke-1");

        await keyed.Sip.CredentialLists.DeleteProvisionCodeAsync(
            CredentialListSid,
            CredentialSid,
            ProvisionSid,
            TestContext.Current.CancellationToken);

        Assert.Equal(HttpMethod.Delete, method);
        Assert.Equal(
            $"https://voiceml.voicetel.com/2010-04-01/Accounts/{Account}/SIP/CredentialLists/" +
            $"{CredentialListSid}/Credentials/{CredentialSid}/ProvisionCodes/{ProvisionSid}.json",
            uri!.ToString());
        Assert.Null(content);
        Assert.Null(idempotencyKey);
    }

    [Fact]
    public async Task ProvisionCodeDeleteMapsCanonicalNotFound()
    {
        using var http = new HttpClient(new SpecContractTests.Handler(_ =>
        {
            const string json = "{\"code\":20404,\"message\":\"The requested resource was not found\"," +
                "\"more_info\":\"https://www.twilio.com/docs/errors/20404\",\"status\":404}";
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.NotFound)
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

        var error = await Assert.ThrowsAsync<NotFoundException>(() =>
            client.Sip.CredentialLists.DeleteProvisionCodeAsync(
                CredentialListSid,
                CredentialSid,
                ProvisionSid,
                TestContext.Current.CancellationToken));

        Assert.Equal(404, error.StatusCode);
        Assert.Equal(20404, error.Code);
        Assert.Equal(404, error.Status);
        Assert.Equal("The requested resource was not found", error.Message);
        Assert.Equal("https://www.twilio.com/docs/errors/20404", error.MoreInfo);
    }

    [Fact]
    public void FixtureDeclaresProvisionCodeDeleteOperationAndErrors()
    {
        using var document = JsonDocument.Parse(File.ReadAllText(Path.Combine(
            AppContext.BaseDirectory, "Fixtures", "voiceml-openapi.json")));
        var root = document.RootElement;
        Assert.Equal("0.9.21", root.GetProperty("info").GetProperty("version").GetString());
        Assert.Equal(204, root.GetProperty("paths").EnumerateObject().Count());

        var path = root.GetProperty("paths").GetProperty(ProvisionCodePath);
        var parameters = path.GetProperty("parameters");
        Assert.Equal(4, parameters.GetArrayLength());
        Assert.Equal("#/components/parameters/AccountSid", parameters[0].GetProperty("$ref").GetString());
        Assert.Equal("#/components/parameters/SipParentCredentialListSid", parameters[1].GetProperty("$ref").GetString());
        Assert.Equal("#/components/parameters/SipCredentialSid", parameters[2].GetProperty("$ref").GetString());
        Assert.Equal("#/components/parameters/SipProvisionCodeSid", parameters[3].GetProperty("$ref").GetString());

        var delete = path.GetProperty("delete");
        Assert.Equal("sip_credentials.provision_codes.delete", delete.GetProperty("operationId").GetString());
        Assert.False(delete.TryGetProperty("requestBody", out _));
        var responses = delete.GetProperty("responses");
        Assert.Equal("Provisioning activation code revoked.", responses.GetProperty("204")
            .GetProperty("description").GetString());
        Assert.False(responses.GetProperty("204").TryGetProperty("content", out _));
        Assert.Equal("#/components/responses/Unauthorized", responses.GetProperty("401").GetProperty("$ref").GetString());
        Assert.Equal("#/components/responses/NotFound", responses.GetProperty("404").GetProperty("$ref").GetString());
        Assert.Equal("#/components/responses/TooManyRequests", responses.GetProperty("429").GetProperty("$ref").GetString());
        Assert.Equal("#/components/responses/InternalServerError", responses.GetProperty("500").GetProperty("$ref").GetString());
        Assert.Equal("#/components/schemas/Error", responses.GetProperty("503").GetProperty("content")
            .GetProperty("application/json").GetProperty("schema").GetProperty("$ref").GetString());

        var sid = root.GetProperty("components").GetProperty("parameters").GetProperty("SipProvisionCodeSid");
        Assert.Equal("ProvisionCodeSid", sid.GetProperty("name").GetString());
        Assert.Equal("path", sid.GetProperty("in").GetString());
        Assert.True(sid.GetProperty("required").GetBoolean());
        Assert.Equal("^PG[0-9a-f]{32}$", sid.GetProperty("schema").GetProperty("pattern").GetString());
    }
}

// Twilio response-shape conformance tests (#330 Phase C). Mirrors the
// Go (voiceml-go-sdk@d6ac75c), Python (voiceml-python-sdk), TypeScript
// (voiceml-node-sdk@a11b0a1), and Java (voiceml-java-sdk@9178659)
// harnesses: load 229 canonical Twilio response examples from
// callBroadcast's cmd/twilio-conformance-fixtures, deserialise each
// into the matching SDK model via System.Text.Json, assert key fields.
// SKIPPED unless VOICEML_CONFORMANCE_FIXTURES env points at the corpus.
//
// System.Text.Json rejects incompatible wire types. Status fields use open
// strings and accept future values; required-field checks follow decoding.
//
// Run:
//   VOICEML_CONFORMANCE_FIXTURES=/path/to/callBroadcast/cmd/twilio-conformance-fixtures/fixtures \
//     dotnet test --filter "FullyQualifiedName~ConformanceTests"

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Security.Cryptography;
using System.Text.Json;
using System.Text.Json.Serialization;
using VoiceML.Models;
using Xunit;

// Disambiguate against System.IO.Stream.
using Stream = VoiceML.Models.Stream;

namespace VoiceML.Tests;

public class ConformanceTests
{
    private const string FixturesEnv = "VOICEML_CONFORMANCE_FIXTURES";
    // Pins the exact 229-entry index, including operation/example keys and file paths.
    private const string ExpectedIndexSha256 = "4489e21c948b876fd48205b27355b29668f2ffc1d3cfd83d490be5f4fe6edc61";

    private static readonly JsonSerializerOptions JsonOpts = new()
    {
        PropertyNameCaseInsensitive = false,
        ReadCommentHandling = JsonCommentHandling.Skip,
    };

    public sealed record ConformanceEntry(
        [property: JsonPropertyName("resource")] string Resource,
        [property: JsonPropertyName("method")] string Method,
        [property: JsonPropertyName("status")] string Status,
        [property: JsonPropertyName("operation_id")] string OperationId,
        [property: JsonPropertyName("example_name")] string ExampleName,
        [property: JsonPropertyName("path")] string Path,
        [property: JsonPropertyName("file")] string File,
        [property: JsonPropertyName("headers")] Dictionary<string, string>? Headers);

    private sealed record ErrorExpectation(
        int Status,
        int Code,
        string Message,
        string MoreInfo,
        Dictionary<string, string> Headers);

    // Every canonical error response has an explicit expectation. Unknown
    // errors fail closed instead of entering the successful-model switch.
    private static readonly Dictionary<string, ErrorExpectation> ErrorFixtures = new()
    {
        ["ListCall/validationAfterSid"] = new(400, 20001,
            "The CallSid you supplied for AfterSid is invalid: garbage",
            "https://www.twilio.com/docs/errors/20001",
            new() { { "Content-Type", "application/json;charset=utf-8" } }),
        ["ListCall/authenticationMissing"] = new(401, 20003,
            "Authentication Error - No credentials provided",
            "https://www.twilio.com/docs/errors/20003",
            new()
            {
                { "Content-Type", "application/json" },
                { "WWW-Authenticate", "Basic realm=\"Twilio API\"" },
                { "X-Twilio-Error-Code", "20003" },
            }),
        ["CreateParticipant/conflictWhisperParticipantMissing"] = new(409, 16028,
            "Participant to be whispered is not present in the conference",
            "https://www.twilio.com/docs/errors/16028",
            new() { { "Content-Type", "application/json;charset=utf-8" } }),
        ["voice.v1.ipRecords.create/authorizationClaimRefused"] = new(403, 20003,
            "Not authorized to claim the specified IP address or CIDR block",
            "https://www.twilio.com/docs/errors/20003",
            new() { { "Content-Type", "application/json;charset=utf-8" } }),
        ["FetchRecording/notFound"] = new(404, 20404,
            "The requested resource /2010-04-01/Accounts/<account>/Recordings/<RE#1>.json was not found",
            "https://www.twilio.com/docs/errors/20404",
            new() { { "Content-Type", "application/json;charset=utf-8" } }),
    };

    // Keep discovery data non-empty when the private corpus is absent.
    // CorpusTheoryAttribute reports an explicit skip in that case; the
    // sentinel is never treated as a passing fixture.
    private const string FixturesUnsetSentinel = "__fixtures_unset__";

    public static IEnumerable<object[]> LoadEntries()
    {
        var root = Environment.GetEnvironmentVariable(FixturesEnv);
        if (string.IsNullOrEmpty(root))
        {
            yield return new object[] { FixturesUnsetSentinel, "", "", null! };
            yield break;
        }
        var indexPath = Path.Combine(root, "index.json");
        if (!File.Exists(indexPath))
        {
            yield return new object[] { FixturesUnsetSentinel, "", "", null! };
            yield break;
        }
        var indexSha256 = Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(indexPath)));
        if (!indexSha256.Equals(ExpectedIndexSha256, StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException(
                $"conformance index SHA-256 = {indexSha256}, want {ExpectedIndexSha256}; " +
                "review the exact fixture additions/removals and update the explicit expectations");
        }
        var json = File.ReadAllText(indexPath);
        var entries = JsonSerializer.Deserialize<List<ConformanceEntry>>(json, JsonOpts)
                      ?? new List<ConformanceEntry>();
        var errorCount = entries.Count(e => int.Parse(e.Status) >= 400);
        if (errorCount != 5)
        {
            throw new InvalidOperationException(
                $"error fixture count = {errorCount}, want 5 explicit expectations");
        }
        var successEntries = entries.Where(e => int.Parse(e.Status) < 400).ToList();
        var successOperationCount = successEntries.Select(e => e.OperationId).Distinct().Count();
        if (successEntries.Count != 224 || successOperationCount != 122)
        {
            throw new InvalidOperationException(
                $"success fixture coverage = {successEntries.Count} fixtures across {successOperationCount} operations, " +
                "want 224 fixtures across 122 operations");
        }
        var unexpectedSuccess = successEntries.FirstOrDefault(e => e.Status is not ("200" or "201" or "202"));
        if (unexpectedSuccess is not null)
        {
            throw new InvalidOperationException(
                $"success fixture {unexpectedSuccess.OperationId}/{unexpectedSuccess.ExampleName} has status {unexpectedSuccess.Status}");
        }
        var duplicateKey = entries.GroupBy(e => e.OperationId + "/" + e.ExampleName)
            .Where(group => group.Count() > 1).Select(group => group.Key).FirstOrDefault();
        if (duplicateKey is not null)
        {
            throw new InvalidOperationException($"duplicate fixture key: {duplicateKey}");
        }
        foreach (var e in entries)
        {
            yield return new object[] { e.OperationId, e.ExampleName, Path.Combine(root, e.File), e };
        }
    }

    private static void AssertError(ConformanceEntry entry, string fixturePath)
    {
        var key = $"{entry.OperationId}/{entry.ExampleName}";
        if (!ErrorFixtures.TryGetValue(key, out var expected))
        {
            throw new InvalidOperationException($"no error expectation mapped for {key}");
        }

        Assert.Equal(expected.Status, int.Parse(entry.Status));
        var actualHeaders = entry.Headers ?? new Dictionary<string, string>();
        Assert.Equal(expected.Headers.Count, actualHeaders.Count);
        foreach (var pair in expected.Headers)
        {
            Assert.True(actualHeaders.TryGetValue(pair.Key, out var value), $"{key}: missing header {pair.Key}");
            Assert.Equal(pair.Value, value);
        }

        using var body = JsonDocument.Parse(File.ReadAllText(fixturePath));
        var root = body.RootElement;
        Assert.Equal(4, root.EnumerateObject().Count());
        Assert.Equal(expected.Status, root.GetProperty("status").GetInt32());
        Assert.Equal(expected.Code, root.GetProperty("code").GetInt32());
        Assert.Equal(expected.Message, root.GetProperty("message").GetString());
        Assert.Equal(expected.MoreInfo, root.GetProperty("more_info").GetString());
    }

    private static void AssertKey(Key value)
    {
        Assert.Equal("SKaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa", value.Sid);
        Assert.Equal("foo", value.FriendlyName);
        Assert.Equal("Mon, 13 Jun 2016 22:50:08 +0000", value.DateCreated);
        Assert.Equal("Mon, 13 Jun 2016 22:50:08 +0000", value.DateUpdated);
    }

    [CorpusTheory]
    [MemberData(nameof(LoadEntries))]
    public void TwilioFixtureConforms(string opId, string exampleName, string fixturePath,
        ConformanceEntry? entry)
    {
        if (opId == FixturesUnsetSentinel || entry is null)
        {
            throw new InvalidOperationException("Private fixture corpus is not mounted.");
        }
        if (int.Parse(entry.Status) >= 400)
        {
            AssertError(entry, fixturePath);
            return;
        }
        var body = File.ReadAllText(fixturePath);
        switch (opId)
        {
            case "CreateUserDefinedMessageSubscription":
                {
                    var v = JsonSerializer.Deserialize<UserDefinedMessageSubscription>(body, JsonOpts)!;
                    Assert.Equal("ZYaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa", v.Sid);
                    Assert.Equal("ACaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa", v.AccountSid);
                    Assert.Equal("CAaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa", v.CallSid);
                    Assert.Equal("Wed, 18 Dec 2019 20:02:01 +0000", v.DateCreated);
                    Assert.Equal("/2010-04-01/Accounts/ACaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa/Calls/CAaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa/UserDefinedMessageSubscriptions/ZYaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa.json", v.Uri);
                    break;
                }
            case "CreateNewKey":
                {
                    var v = JsonSerializer.Deserialize<NewKey>(body, JsonOpts)!;
                    AssertKey(v);
                    Assert.Equal("foobar", v.Secret);
                    break;
                }
            case "FetchKey":
            case "UpdateKey":
                {
                    var v = JsonSerializer.Deserialize<Key>(body, JsonOpts)!;
                    AssertKey(v);
                    break;
                }
            case "ListKey":
                {
                    var v = JsonSerializer.Deserialize<KeyList>(body, JsonOpts)!;
                    const string pageUri = "/2010-04-01/Accounts/ACaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa/Keys.json?PageSize=50&Page=0";
                    Assert.Equal(0, v.PageNumber);
                    Assert.Equal(50, v.PageSize);
                    Assert.Equal(0, v.Start);
                    Assert.Equal(0, v.End);
                    Assert.Equal(pageUri, v.FirstPageUri);
                    Assert.Equal(pageUri, v.Uri);
                    Assert.Null(v.NextPageUri);
                    Assert.Null(v.PreviousPageUri);
                    Assert.NotNull(v.Keys);
                    if (exampleName == "readEmpty")
                    {
                        Assert.Empty(v.Keys);
                    }
                    else if (exampleName == "readFull")
                    {
                        AssertKey(Assert.Single(v.Keys));
                    }
                    else
                    {
                        throw new InvalidOperationException($"unknown ListKey example: {exampleName}");
                    }
                    break;
                }
            case "CreateMessageFeedback":
                {
                    var v = JsonSerializer.Deserialize<MessageFeedback>(body, JsonOpts)!;
                    Assert.Equal("ACaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa", v.AccountSid);
                    Assert.Equal("MMaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa", v.MessageSid);
                    Assert.Equal("Thu, 30 Jul 2015 20:00:00 +0000", v.DateCreated);
                    Assert.Equal("Thu, 30 Jul 2015 20:00:00 +0000", v.DateUpdated);
                    Assert.Equal("/2010-04-01/Accounts/ACaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa/Messages/MMaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa/Feedback.json", v.Uri);
                    Assert.Equal(MessageFeedbackOutcome.Confirmed, v.Outcome);
                    break;
                }
            case "CreateCall":
            case "FetchCall":
            case "UpdateCall":
                {
                    var v = JsonSerializer.Deserialize<Call>(body, JsonOpts)!;
                    Assert.False(string.IsNullOrEmpty(v.Sid), "Call.sid");
                    Assert.False(string.IsNullOrEmpty(v.AccountSid), "Call.account_sid");
                    break;
                }
            case "ListCall":
                {
                    var v = JsonSerializer.Deserialize<CallList>(body, JsonOpts)!;
                    Assert.False(string.IsNullOrEmpty(v.Uri), "CallList.uri");
                    break;
                }
            case "FetchConference":
            case "UpdateConference":
                {
                    var v = JsonSerializer.Deserialize<Conference>(body, JsonOpts)!;
                    Assert.False(string.IsNullOrEmpty(v.Sid), "Conference.sid");
                    Assert.False(string.IsNullOrEmpty(v.AccountSid), "Conference.account_sid");
                    break;
                }
            case "ListConference":
                {
                    var v = JsonSerializer.Deserialize<ConferenceList>(body, JsonOpts)!;
                    Assert.False(string.IsNullOrEmpty(v.Uri), "ConferenceList.uri");
                    break;
                }
            case "CreateParticipant":
            case "FetchParticipant":
            case "UpdateParticipant":
                {
                    var v = JsonSerializer.Deserialize<Participant>(body, JsonOpts)!;
                    Assert.False(string.IsNullOrEmpty(v.CallSid), "Participant.call_sid");
                    Assert.False(string.IsNullOrEmpty(v.ConferenceSid), "Participant.conference_sid");
                    break;
                }
            case "ListParticipant":
                {
                    var v = JsonSerializer.Deserialize<ParticipantList>(body, JsonOpts)!;
                    Assert.False(string.IsNullOrEmpty(v.Uri), "ParticipantList.uri");
                    break;
                }
            case "CreateQueue":
            case "FetchQueue":
            case "UpdateQueue":
                {
                    var v = JsonSerializer.Deserialize<Queue>(body, JsonOpts)!;
                    Assert.False(string.IsNullOrEmpty(v.Sid), "Queue.sid");
                    Assert.False(string.IsNullOrEmpty(v.AccountSid), "Queue.account_sid");
                    break;
                }
            case "ListQueue":
                {
                    var v = JsonSerializer.Deserialize<QueueList>(body, JsonOpts)!;
                    Assert.False(string.IsNullOrEmpty(v.Uri), "QueueList.uri");
                    break;
                }
            case "FetchMember":
            case "UpdateMember":
                {
                    var v = JsonSerializer.Deserialize<QueueMember>(body, JsonOpts)!;
                    Assert.False(string.IsNullOrEmpty(v.CallSid), "QueueMember.call_sid");
                    break;
                }
            case "ListMember":
                {
                    var v = JsonSerializer.Deserialize<QueueMemberList>(body, JsonOpts)!;
                    Assert.False(string.IsNullOrEmpty(v.Uri), "QueueMemberList.uri");
                    break;
                }
            case "CreateApplication":
            case "FetchApplication":
            case "UpdateApplication":
                {
                    var v = JsonSerializer.Deserialize<Application>(body, JsonOpts)!;
                    Assert.False(string.IsNullOrEmpty(v.Sid), "Application.sid");
                    Assert.False(string.IsNullOrEmpty(v.AccountSid), "Application.account_sid");
                    break;
                }
            case "ListApplication":
                {
                    var v = JsonSerializer.Deserialize<ApplicationList>(body, JsonOpts)!;
                    Assert.False(string.IsNullOrEmpty(v.Uri), "ApplicationList.uri");
                    break;
                }
            case "CreateCallRecording":
            case "FetchCallRecording":
            case "UpdateCallRecording":
            case "FetchRecording":
            case "FetchConferenceRecording":
            case "UpdateConferenceRecording":
                {
                    var v = JsonSerializer.Deserialize<Recording>(body, JsonOpts)!;
                    Assert.False(string.IsNullOrEmpty(v.Sid), "Recording.sid");
                    Assert.False(string.IsNullOrEmpty(v.AccountSid), "Recording.account_sid");
                    break;
                }
            case "ListCallRecording":
            case "ListRecording":
            case "ListConferenceRecording":
                {
                    var v = JsonSerializer.Deserialize<RecordingList>(body, JsonOpts)!;
                    Assert.False(string.IsNullOrEmpty(v.Uri), "RecordingList.uri");
                    break;
                }
            case "CreateIncomingPhoneNumber":
            case "CreateIncomingPhoneNumberLocal":
            case "CreateIncomingPhoneNumberMobile":
            case "CreateIncomingPhoneNumberTollFree":
            case "FetchIncomingPhoneNumber":
            case "UpdateIncomingPhoneNumber":
                {
                    var v = JsonSerializer.Deserialize<IncomingPhoneNumber>(body, JsonOpts)!;
                    Assert.False(string.IsNullOrEmpty(v.Sid), "IncomingPhoneNumber.sid");
                    Assert.False(string.IsNullOrEmpty(v.AccountSid), "IncomingPhoneNumber.account_sid");
                    break;
                }
            case "ListIncomingPhoneNumber":
            case "ListIncomingPhoneNumberLocal":
            case "ListIncomingPhoneNumberMobile":
            case "ListIncomingPhoneNumberTollFree":
                {
                    var v = JsonSerializer.Deserialize<IncomingPhoneNumberList>(body, JsonOpts)!;
                    Assert.False(string.IsNullOrEmpty(v.Uri), "IncomingPhoneNumberList.uri");
                    break;
                }
            // Stream / SiprecSession / CallTranscription Create/Update responses don't
            // emit api_version in Twilio's documented examples — same drift the TS
            // harness fixed-forward by relaxing api_version to optional. Sid/AccountSid/
            // CallSid asserted; api_version not.
            case "CreateStream":
            case "UpdateStream":
                {
                    var v = JsonSerializer.Deserialize<Stream>(body, JsonOpts)!;
                    Assert.False(string.IsNullOrEmpty(v.Sid), "Stream.sid");
                    Assert.False(string.IsNullOrEmpty(v.AccountSid), "Stream.account_sid");
                    Assert.False(string.IsNullOrEmpty(v.CallSid), "Stream.call_sid");
                    break;
                }
            case "CreateSiprec":
            case "UpdateSiprec":
                {
                    var v = JsonSerializer.Deserialize<SiprecSession>(body, JsonOpts)!;
                    Assert.False(string.IsNullOrEmpty(v.Sid), "SiprecSession.sid");
                    Assert.False(string.IsNullOrEmpty(v.AccountSid), "SiprecSession.account_sid");
                    Assert.False(string.IsNullOrEmpty(v.CallSid), "SiprecSession.call_sid");
                    break;
                }
            case "CreateRealtimeTranscription":
            case "UpdateRealtimeTranscription":
                {
                    var v = JsonSerializer.Deserialize<CallTranscription>(body, JsonOpts)!;
                    Assert.False(string.IsNullOrEmpty(v.Sid), "CallTranscription.sid");
                    Assert.False(string.IsNullOrEmpty(v.AccountSid), "CallTranscription.account_sid");
                    Assert.False(string.IsNullOrEmpty(v.CallSid), "CallTranscription.call_sid");
                    break;
                }
            // ----------------------------------------------------------------
            // Accounts / Balance
            // ----------------------------------------------------------------
            case "FetchAccount":
            case "UpdateAccount":
                {
                    var v = JsonSerializer.Deserialize<Account>(body, JsonOpts)!;
                    // Account responses use sid (the AC… itself) as the identity field.
                    // There is no separate account_sid on the account resource.
                    Assert.False(string.IsNullOrEmpty(v.Sid), "Account.sid");
                    break;
                }
            case "FetchBalance":
                {
                    var v = JsonSerializer.Deserialize<Balance>(body, JsonOpts)!;
                    Assert.False(string.IsNullOrEmpty(v.AccountSid), "Balance.account_sid");
                    break;
                }
            // ----------------------------------------------------------------
            // OutgoingCallerIds + Validation
            // ----------------------------------------------------------------
            case "FetchOutgoingCallerId":
            case "UpdateOutgoingCallerId":
                {
                    var v = JsonSerializer.Deserialize<OutgoingCallerId>(body, JsonOpts)!;
                    Assert.False(string.IsNullOrEmpty(v.Sid), "OutgoingCallerId.sid");
                    Assert.False(string.IsNullOrEmpty(v.AccountSid), "OutgoingCallerId.account_sid");
                    break;
                }
            case "ListOutgoingCallerId":
                {
                    var v = JsonSerializer.Deserialize<OutgoingCallerIdList>(body, JsonOpts)!;
                    Assert.False(string.IsNullOrEmpty(v.Uri), "OutgoingCallerIdList.uri");
                    break;
                }
            case "CreateValidationRequest":
                {
                    var v = JsonSerializer.Deserialize<ValidationRequest>(body, JsonOpts)!;
                    // ValidationRequest is a synthetic response with no sid — Twilio
                    // dispatches a call (call_sid) and returns the read-back code.
                    Assert.False(string.IsNullOrEmpty(v.AccountSid), "ValidationRequest.account_sid");
                    break;
                }
            // ----------------------------------------------------------------
            // Recording-derived (offline) Transcriptions — distinct from the
            // realtime CallTranscription handled above.
            // ----------------------------------------------------------------
            case "FetchTranscription":
            case "FetchRecordingTranscription":
                {
                    var v = JsonSerializer.Deserialize<RecordingTranscription>(body, JsonOpts)!;
                    Assert.False(string.IsNullOrEmpty(v.Sid), "RecordingTranscription.sid");
                    Assert.False(string.IsNullOrEmpty(v.AccountSid), "RecordingTranscription.account_sid");
                    break;
                }
            case "ListTranscription":
            case "ListRecordingTranscription":
                {
                    var v = JsonSerializer.Deserialize<RecordingTranscriptionList>(body, JsonOpts)!;
                    Assert.False(string.IsNullOrEmpty(v.Uri), "RecordingTranscriptionList.uri");
                    break;
                }
            // ----------------------------------------------------------------
            // Message Media
            // ----------------------------------------------------------------
            case "FetchMedia":
                {
                    var v = JsonSerializer.Deserialize<Media>(body, JsonOpts)!;
                    Assert.False(string.IsNullOrEmpty(v.Sid), "Media.sid");
                    Assert.False(string.IsNullOrEmpty(v.AccountSid), "Media.account_sid");
                    break;
                }
            case "ListMedia":
                {
                    var v = JsonSerializer.Deserialize<MediaList>(body, JsonOpts)!;
                    Assert.False(string.IsNullOrEmpty(v.Uri), "MediaList.uri");
                    break;
                }
            // ----------------------------------------------------------------
            // Payments (Pay verb REST companion)
            // ----------------------------------------------------------------
            case "CreatePayments":
            case "UpdatePayments":
                {
                    var v = JsonSerializer.Deserialize<CallPayment>(body, JsonOpts)!;
                    Assert.False(string.IsNullOrEmpty(v.Sid), "CallPayment.sid");
                    Assert.False(string.IsNullOrEmpty(v.AccountSid), "CallPayment.account_sid");
                    Assert.False(string.IsNullOrEmpty(v.CallSid), "CallPayment.call_sid");
                    break;
                }
            // ----------------------------------------------------------------
            // SIP Domains
            // ----------------------------------------------------------------
            case "CreateSipDomain":
            case "FetchSipDomain":
            case "UpdateSipDomain":
                {
                    var v = JsonSerializer.Deserialize<SipDomain>(body, JsonOpts)!;
                    Assert.False(string.IsNullOrEmpty(v.Sid), "SipDomain.sid");
                    Assert.False(string.IsNullOrEmpty(v.AccountSid), "SipDomain.account_sid");
                    break;
                }
            case "ListSipDomain":
                {
                    var v = JsonSerializer.Deserialize<SipDomainList>(body, JsonOpts)!;
                    Assert.False(string.IsNullOrEmpty(v.Uri), "SipDomainList.uri");
                    break;
                }
            // ----------------------------------------------------------------
            // SIP CredentialLists
            // ----------------------------------------------------------------
            case "CreateSipCredentialList":
            case "FetchSipCredentialList":
            case "UpdateSipCredentialList":
                {
                    var v = JsonSerializer.Deserialize<SipCredentialList>(body, JsonOpts)!;
                    Assert.False(string.IsNullOrEmpty(v.Sid), "SipCredentialList.sid");
                    Assert.False(string.IsNullOrEmpty(v.AccountSid), "SipCredentialList.account_sid");
                    break;
                }
            case "ListSipCredentialList":
                {
                    var v = JsonSerializer.Deserialize<SipCredentialListList>(body, JsonOpts)!;
                    Assert.False(string.IsNullOrEmpty(v.Uri), "SipCredentialListList.uri");
                    break;
                }
            // ----------------------------------------------------------------
            // SIP Credentials (the individual username/password rows)
            // ----------------------------------------------------------------
            case "CreateSipCredential":
            case "FetchSipCredential":
            case "UpdateSipCredential":
                {
                    var v = JsonSerializer.Deserialize<SipCredential>(body, JsonOpts)!;
                    Assert.False(string.IsNullOrEmpty(v.Sid), "SipCredential.sid");
                    Assert.False(string.IsNullOrEmpty(v.AccountSid), "SipCredential.account_sid");
                    break;
                }
            case "ListSipCredential":
                {
                    var v = JsonSerializer.Deserialize<SipCredentialListPage>(body, JsonOpts)!;
                    Assert.False(string.IsNullOrEmpty(v.Uri), "SipCredentialListPage.uri");
                    break;
                }
            // ----------------------------------------------------------------
            // SIP IpAccessControlLists
            // ----------------------------------------------------------------
            case "CreateSipIpAccessControlList":
            case "FetchSipIpAccessControlList":
            case "UpdateSipIpAccessControlList":
                {
                    var v = JsonSerializer.Deserialize<SipIpAccessControlList>(body, JsonOpts)!;
                    Assert.False(string.IsNullOrEmpty(v.Sid), "SipIpAccessControlList.sid");
                    Assert.False(string.IsNullOrEmpty(v.AccountSid), "SipIpAccessControlList.account_sid");
                    break;
                }
            case "ListSipIpAccessControlList":
                {
                    var v = JsonSerializer.Deserialize<SipIpAccessControlListList>(body, JsonOpts)!;
                    Assert.False(string.IsNullOrEmpty(v.Uri), "SipIpAccessControlListList.uri");
                    break;
                }
            // ----------------------------------------------------------------
            // SIP IpAddresses (the individual CIDR rows)
            // ----------------------------------------------------------------
            case "CreateSipIpAddress":
            case "FetchSipIpAddress":
            case "UpdateSipIpAddress":
                {
                    var v = JsonSerializer.Deserialize<SipIpAddress>(body, JsonOpts)!;
                    Assert.False(string.IsNullOrEmpty(v.Sid), "SipIpAddress.sid");
                    Assert.False(string.IsNullOrEmpty(v.AccountSid), "SipIpAddress.account_sid");
                    break;
                }
            case "ListSipIpAddress":
                {
                    var v = JsonSerializer.Deserialize<SipIpAddressList>(body, JsonOpts)!;
                    Assert.False(string.IsNullOrEmpty(v.Uri), "SipIpAddressList.uri");
                    break;
                }
            // ----------------------------------------------------------------
            // SIP Domain Mappings (legacy non-Auth namespace)
            // ----------------------------------------------------------------
            case "CreateSipCredentialListMapping":
            case "FetchSipCredentialListMapping":
            case "CreateSipIpAccessControlListMapping":
            case "FetchSipIpAccessControlListMapping":
                {
                    var v = JsonSerializer.Deserialize<SipDomainMapping>(body, JsonOpts)!;
                    Assert.False(string.IsNullOrEmpty(v.Sid), "SipDomainMapping.sid");
                    Assert.False(string.IsNullOrEmpty(v.AccountSid), "SipDomainMapping.account_sid");
                    break;
                }
            case "ListSipCredentialListMapping":
                {
                    var v = JsonSerializer.Deserialize<SipCredentialListMappingList>(body, JsonOpts)!;
                    Assert.False(string.IsNullOrEmpty(v.Uri), "SipCredentialListMappingList.uri");
                    break;
                }
            case "ListSipIpAccessControlListMapping":
                {
                    var v = JsonSerializer.Deserialize<SipIpAccessControlListMappingList>(body, JsonOpts)!;
                    Assert.False(string.IsNullOrEmpty(v.Uri), "SipIpAccessControlListMappingList.uri");
                    break;
                }
            // ----------------------------------------------------------------
            // SIP Auth Mappings (Calls + Registrations × Credential/IpAcl).
            // Auth items use SipAuthDomainMapping and list envelopes use contents.
            // ----------------------------------------------------------------
            case "CreateSipAuthCallsCredentialListMapping":
            case "FetchSipAuthCallsCredentialListMapping":
            case "CreateSipAuthCallsIpAccessControlListMapping":
            case "FetchSipAuthCallsIpAccessControlListMapping":
            case "CreateSipAuthRegistrationsCredentialListMapping":
            case "FetchSipAuthRegistrationsCredentialListMapping":
                {
                    var v = JsonSerializer.Deserialize<SipAuthDomainMapping>(body, JsonOpts)!;
                    Assert.False(string.IsNullOrEmpty(v.Sid), "SipAuthDomainMapping.sid");
                    Assert.False(string.IsNullOrEmpty(v.AccountSid), "SipAuthDomainMapping.account_sid");
                    break;
                }
            case "ListSipAuthCallsCredentialListMapping":
            case "ListSipAuthCallsIpAccessControlListMapping":
            case "ListSipAuthRegistrationsCredentialListMapping":
                {
                    var v = JsonSerializer.Deserialize<SipAuthDomainMappingList>(body, JsonOpts)!;
                    Assert.False(string.IsNullOrEmpty(v.Uri), "SipAuthDomainMappingList.uri");
                    if (entry.ExampleName == "readFull")
                    {
                        var item = Assert.Single(v.Contents);
                        Assert.False(string.IsNullOrEmpty(item.Sid), "SipAuthDomainMappingList.contents.sid");
                        Assert.False(string.IsNullOrEmpty(item.AccountSid), "SipAuthDomainMappingList.contents.account_sid");
                    }
                    else
                    {
                        Assert.Empty(v.Contents);
                    }
                    break;
                }
            // Messages, notifications, events and user-defined messages use their
            // declared models too; every current corpus operation is explicit.
            case "CreateMessage":
            case "FetchMessage":
            case "UpdateMessage":
                {
                    var v = JsonSerializer.Deserialize<Message>(body, JsonOpts)!;
                    Assert.False(string.IsNullOrEmpty(v.Sid), "Message.sid");
                    Assert.False(string.IsNullOrEmpty(v.AccountSid), "Message.account_sid");
                    break;
                }
            case "ListMessage":
                {
                    var v = JsonSerializer.Deserialize<MessageList>(body, JsonOpts)!;
                    Assert.False(string.IsNullOrEmpty(v.Uri), "MessageList.uri");
                    break;
                }
            case "FetchCallNotification":
            case "FetchNotification":
                {
                    var v = JsonSerializer.Deserialize<Notification>(body, JsonOpts)!;
                    Assert.False(string.IsNullOrEmpty(v.Sid), "Notification.sid");
                    Assert.False(string.IsNullOrEmpty(v.AccountSid), "Notification.account_sid");
                    break;
                }
            case "ListCallNotification":
            case "ListNotification":
                {
                    var v = JsonSerializer.Deserialize<NotificationsList>(body, JsonOpts)!;
                    Assert.False(string.IsNullOrEmpty(v.Uri), "NotificationsList.uri");
                    break;
                }
            case "ListCallEvent":
                {
                    var v = JsonSerializer.Deserialize<EventsList>(body, JsonOpts)!;
                    Assert.False(string.IsNullOrEmpty(v.Uri), "EventsList.uri");
                    break;
                }
            case "CreateUserDefinedMessage":
                {
                    var v = JsonSerializer.Deserialize<UserDefinedMessage>(body, JsonOpts)!;
                    Assert.False(string.IsNullOrEmpty(v.Sid), "UserDefinedMessage.sid");
                    Assert.False(string.IsNullOrEmpty(v.CallSid), "UserDefinedMessage.call_sid");
                    break;
                }
            case "ListUsageRecord":
            case "ListUsageRecordAllTime":
            case "ListUsageRecordDaily":
            case "ListUsageRecordLastMonth":
            case "ListUsageRecordMonthly":
            case "ListUsageRecordThisMonth":
            case "ListUsageRecordToday":
            case "ListUsageRecordYearly":
            case "ListUsageRecordYesterday":
                {
                    var v = JsonSerializer.Deserialize<UsageRecordList>(body, JsonOpts)!;
                    Assert.NotNull(v.UsageRecords);
                    Assert.False(string.IsNullOrEmpty(v.Uri), "UsageRecordList.uri");
                    if (entry.ExampleName == "readFull")
                    {
                        var expectedCategory = opId == "ListUsageRecord"
                            ? "calleridlookups"
                            : "sms-inbound-shortcode";
                        Assert.Contains(v.UsageRecords, r => r.Category == expectedCategory);
                    }
                    break;
                }
            default:
                throw new InvalidOperationException(
                    $"conformance harness: no mapping for operation_id={opId} (fixture={fixturePath}). " +
                    "Add an explicit model case; unmapped operations are failures.");
        }
    }
}

public sealed class CorpusTheoryAttribute : TheoryAttribute
{
    public CorpusTheoryAttribute(
        [CallerFilePath] string? sourceFilePath = null,
        [CallerLineNumber] int sourceLineNumber = -1)
        : base(sourceFilePath, sourceLineNumber)
    {
        var root = Environment.GetEnvironmentVariable("VOICEML_CONFORMANCE_FIXTURES");
        if (string.IsNullOrEmpty(root) || !File.Exists(Path.Combine(root, "index.json")))
            Skip = "Private fixture corpus unavailable; set VOICEML_CONFORMANCE_FIXTURES. Public spec contract tests always run.";
    }
}

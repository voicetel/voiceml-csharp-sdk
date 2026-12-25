using System;
using VoiceML.Resources;

namespace VoiceML;

/// <summary>The main VoiceML SDK client. Holds the HTTP transport and exposes one resource
/// property per top-level API surface.
/// <para>Usage:</para>
/// <code>
/// using var client = new VoiceMLClient(new ClientOptions {
///     AccountSid = "AC…",
///     ApiKey     = "…",
/// });
/// var call = await client.Calls.CreateAsync(new CreateCallRequest {
///     To = "+1…", From = "+1…", Url = "https://example.com/twiml.xml",
/// });
/// </code>
/// </summary>
public sealed class VoiceMLClient : IDisposable
{
    private readonly Transport _transport;

    /// <summary>Operations on calls and call-scoped sub-resources.</summary>
    public CallsResource Calls { get; }

    /// <summary>Operations on conferences and participants.</summary>
    public ConferencesResource Conferences { get; }

    /// <summary>Operations on queues and queue members.</summary>
    public QueuesResource Queues { get; }

    /// <summary>Operations on application bundles.</summary>
    public ApplicationsResource Applications { get; }

    /// <summary>Account-scoped recording operations.</summary>
    public RecordingsResource Recordings { get; }

    /// <summary>Tenant-self-serve DID management.</summary>
    public IncomingPhoneNumbersResource IncomingPhoneNumbers { get; }

    /// <summary>Account-scoped notification compat stubs.</summary>
    public NotificationsResource Notifications { get; }

    /// <summary>Outbound SMS via the Twilio-compatible <c>/Messages</c> surface.</summary>
    public MessagesResource Messages { get; }

    /// <summary>SIP Trunking — Domains, CredentialLists, IpAccessControlLists, plus the four
    /// domain mapping namespaces (historical + Auth/Calls + Auth/Registrations).</summary>
    public SipResource Sip { get; }

    /// <summary>Twilio routes/v2 Inbound Processing Region API (SIP domains + phone numbers).</summary>
    public RoutesV2Resource RoutesV2 { get; }

    /// <summary>Voice v2 Recording Configurations CRUD on <c>/v2/Configurations/Recording</c>.</summary>
    public VoiceV2RecordingConfigurationsResource VoiceV2RecordingConfigurations { get; }

    /// <summary>Twilio Voice v1 — BYOC trunks, connection policies + targets, IpRecords,
    /// SourceIpMappings, DialingPermissions Settings, archived-call deletion, and Calls Day exports.</summary>
    public VoiceV1Resource VoiceV1 { get; }

    /// <summary>Twilio Conversations v1 — Conversations, Messages, Participants, Webhooks,
    /// Roles, Users, Credentials, Configuration (+ Webhooks, Addresses), ParticipantConversations,
    /// ConversationWithParticipants, Services.</summary>
    public ConversationsV1Resource ConversationsV1 { get; }

    /// <summary>Twilio-compatible Assistants v1 — Assistants, Tools, Knowledge (+ Status,
    /// Chunks), Sessions (+ Messages), Policies, plus per-Assistant attach/detach scopes
    /// for Tools and Knowledge and the send-message endpoint.</summary>
    public AssistantsV1Resource AssistantsV1 { get; }

    /// <summary>Messaging Service (<c>MG…</c>) — <c>/v1/Services</c> CRUD. Routed at the messaging
    /// host (<c>messaging.voicetel.com</c>), which is what disambiguates it from a Conversation
    /// Service (<c>IS…</c>) on the shared path shape.</summary>
    public MessagingV1Resource MessagingV1 { get; }

    /// <summary>Twilio-compatible Pricing v1/v2 — read-only Voice / Messaging / PhoneNumbers /
    /// Trunking country + number rates. Served on the default host (VoiceML has no pricing
    /// subdomain).</summary>
    public PricingResource Pricing { get; }

    /// <summary>Monitor v1 alerts (<c>/v1/Alerts</c>) — failure events (call-scoped errors
    /// and messaging delivery failures) rendered in the Alert shape, on the base host.</summary>
    public MonitorAlertsResource MonitorAlerts { get; }

    /// <summary>Operations on the authenticated account itself (self-serve fetch/update).</summary>
    public AccountsResource Accounts { get; }

    /// <summary>API key metadata and one-time secret creation.</summary>
    public KeysResource Keys { get; }

    /// <summary>The account balance (a static zero — VoiceML is operator-billed).</summary>
    public BalanceResource Balance { get; }

    /// <summary>Verified caller-ID management.</summary>
    public OutgoingCallerIdsResource OutgoingCallerIds { get; }

    /// <summary>Account-wide recording-derived transcriptions.</summary>
    public TranscriptionsResource Transcriptions { get; }

    /// <summary>Daily event-log archives (VoiceML extension): list and download.</summary>
    public ExportsResource Exports { get; }

    /// <summary>Usage Records: the bare window plus the eight named windows.</summary>
    public UsageRecordsResource UsageRecords { get; }

    /// <summary>Diagnostic endpoints: <c>/health</c> and <c>/openapi.json|.yaml|.yml</c>.
    /// No credentials are sent on these paths; see also the credential-less static
    /// <see cref="VoiceMLDiagnostics"/> helper.</summary>
    public DiagnosticsResource Diagnostics { get; }

    /// <summary>The configured AccountSid (from <see cref="ClientOptions.AccountSid"/>).</summary>
    public string AccountSid => _transport.AccountSid;

    /// <summary>The configured server base URL (no trailing slash).</summary>
    public string BaseUrl => _transport.BaseUrl;

    /// <summary>Construct the client from <see cref="ClientOptions"/>. Validation runs during
    /// construction and will throw
    /// <see cref="VoiceML.Exceptions.ConfigurationException"/> on missing or conflicting
    /// fields.</summary>
    public VoiceMLClient(ClientOptions options)
        : this(new Transport(options), ResolveHosts(options))
    {
    }

    private readonly ProductBaseUrls _hosts;

    private sealed record ProductBaseUrls(string Voice, string Messaging, string Conversations);

    private static ProductBaseUrls ResolveHosts(ClientOptions options)
    {
        var (_, messagingBaseUrl, conversationsBaseUrl) = ProductHosts.Resolve(
            options.BaseUrl, options.MessagingBaseUrl, options.ConversationsBaseUrl);
        return new ProductBaseUrls(options.BaseUrl, messagingBaseUrl, conversationsBaseUrl);
    }

    private VoiceMLClient(Transport transport, ProductBaseUrls hosts)
    {
        _transport = transport;
        _hosts = hosts;

        // Per-product host routing: Conversations and Messaging Service answer on their own
        // subdomains. The scoped transports share the main transport's HTTP client + credentials
        // but pin the product base URL so those groups land on the right host.
        var conversationsTransport = _transport.WithBaseUrl(hosts.Conversations, "conversations");
        var messagingTransport = _transport.WithBaseUrl(hosts.Messaging, "messaging");
        var voiceTransport = _transport.WithBaseUrl(hosts.Voice, "voice");
        var pricingTransport = _transport.WithBaseUrl(hosts.Voice, "pricing");
        var monitorTransport = _transport.WithBaseUrl(hosts.Voice, "monitor");

        Calls = new CallsResource(_transport);
        Accounts = new AccountsResource(_transport);
        Keys = new KeysResource(_transport);
        Balance = new BalanceResource(_transport);
        OutgoingCallerIds = new OutgoingCallerIdsResource(_transport);
        Transcriptions = new TranscriptionsResource(_transport);
        Exports = new ExportsResource(_transport);
        UsageRecords = new UsageRecordsResource(_transport);
        Conferences = new ConferencesResource(_transport);
        Queues = new QueuesResource(_transport);
        Applications = new ApplicationsResource(_transport);
        Recordings = new RecordingsResource(_transport);
        IncomingPhoneNumbers = new IncomingPhoneNumbersResource(_transport);
        Notifications = new NotificationsResource(_transport);
        Messages = new MessagesResource(_transport);
        Sip = new SipResource(_transport);
        RoutesV2 = new RoutesV2Resource(_transport);
        VoiceV2RecordingConfigurations = new VoiceV2RecordingConfigurationsResource(_transport);
        VoiceV1 = new VoiceV1Resource(voiceTransport);
        ConversationsV1 = new ConversationsV1Resource(conversationsTransport);
        AssistantsV1 = new AssistantsV1Resource(_transport);
        MessagingV1 = new MessagingV1Resource(messagingTransport);
        Pricing = new PricingResource(pricingTransport);
        MonitorAlerts = new MonitorAlertsResource(monitorTransport);
        Diagnostics = new DiagnosticsResource(_transport);
    }

    /// <summary>Return a view of this client that sends the optional
    /// <c>Idempotency-Key: <paramref name="idempotencyKey"/></c> request header on every
    /// <c>POST</c> operation that declares it (the <c>/2010-04-01</c> create and update
    /// operations). The view shares this client's HTTP connection pool, credentials, hosts
    /// and retry policy; disposing it never disposes the shared connection.
    /// <para>A completed request that returned a 2xx, 3xx or 4xx can be replayed for up to
    /// 24 hours by a request with the same key and identical body bytes; reusing a key with a
    /// different body answers 409 (error 20040). Keys are scoped to the account, not the URL,
    /// so use a distinct key per logical operation:</para>
    /// <code>
    /// var call = await client.WithIdempotencyKey(orderId).Calls.CreateAsync(request);
    /// </code>
    /// <para>The header alone does not make a request safe to retry: the SDK's retry policy
    /// for <c>POST</c> is unchanged.</para></summary>
    /// <exception cref="ArgumentException">The key is null, empty, or contains a character
    /// outside printable ASCII (an HTTP header value).</exception>
    public VoiceMLClient WithIdempotencyKey(string idempotencyKey)
    {
        if (string.IsNullOrEmpty(idempotencyKey))
        {
            throw new ArgumentException("An idempotency key must be a non-empty string.", nameof(idempotencyKey));
        }
        foreach (var c in idempotencyKey)
        {
            if (c < '\u0020' || c > '\u007e')
            {
                throw new ArgumentException("An idempotency key must be printable ASCII (U+0020 to U+007E).", nameof(idempotencyKey));
            }
        }
        return new VoiceMLClient(_transport.WithIdempotencyKey(idempotencyKey), _hosts);
    }

    /// <summary>Dispose the underlying transport. If the caller supplied their own
    /// <see cref="System.Net.Http.HttpClient"/> via <see cref="ClientOptions.HttpClient"/>,
    /// it is NOT disposed here — the caller retains lifetime ownership.</summary>
    public void Dispose()
    {
        _transport.Dispose();
    }
}

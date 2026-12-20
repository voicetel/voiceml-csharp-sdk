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

    /// <summary>Twilio Voice v1 — BYOC trunks, connection policies + targets, IpRecords,
    /// SourceIpMappings, and DialingPermissions Settings.</summary>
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
    {
        _transport = new Transport(options);

        // Per-product host routing: Conversations and Messaging Service answer on their own
        // subdomains. The scoped transports share the main transport's HTTP client + credentials
        // but pin the product base URL so those groups land on the right host.
        var (_, messagingBaseUrl, conversationsBaseUrl) = ProductHosts.Resolve(
            options.BaseUrl, options.MessagingBaseUrl, options.ConversationsBaseUrl);
        var conversationsTransport = _transport.WithBaseUrl(conversationsBaseUrl, "conversations");
        var messagingTransport = _transport.WithBaseUrl(messagingBaseUrl, "messaging");
        var voiceTransport = _transport.WithBaseUrl(options.BaseUrl, "voice");
        var pricingTransport = _transport.WithBaseUrl(options.BaseUrl, "pricing");
        var monitorTransport = _transport.WithBaseUrl(options.BaseUrl, "monitor");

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
        VoiceV1 = new VoiceV1Resource(voiceTransport);
        ConversationsV1 = new ConversationsV1Resource(conversationsTransport);
        AssistantsV1 = new AssistantsV1Resource(_transport);
        MessagingV1 = new MessagingV1Resource(messagingTransport);
        Pricing = new PricingResource(pricingTransport);
        MonitorAlerts = new MonitorAlertsResource(monitorTransport);
        Diagnostics = new DiagnosticsResource(_transport);
    }

    /// <summary>Dispose the underlying transport. If the caller supplied their own
    /// <see cref="System.Net.Http.HttpClient"/> via <see cref="ClientOptions.HttpClient"/>,
    /// it is NOT disposed here — the caller retains lifetime ownership.</summary>
    public void Dispose()
    {
        _transport.Dispose();
    }
}

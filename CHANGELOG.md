# Changelog

All notable changes are recorded here in Keep a Changelog format.

## [0.9.25] - 2027-01-02

This release includes the canonical 0.9.25 nullable webhook method metadata.

### Changed

- Synchronized the vendored public OpenAPI fixture with the canonical 0.9.25
  snapshot (canonical JSON SHA-256 `39ff1d105e50da0d04ead719b9fb1c06e90fe6fb63c8c2287df3b3fff280881e`;
  canonical YAML SHA-256 `891d787202e4bfec363cc5353dc397c304063b9d56ad7afdcfd72d9721fc02b1`;
  normalized vendored fixture SHA-256 `8bbf111270a6b96bef207a575af55cb628ae8202ba4e83ef6baa8f373e0970fc`),
  covering 207 paths and 366 operations. The fixture preserves the public-base-URL
  substitution and ASCII escaping.
- Made `ConversationsV1ServiceWebhookConfiguration.method` nullable in the
  contract (`type` `string`/`null` and enum `GET`/`POST`/null). The existing
  nullable C# model already accepts JSON null; no runtime operation changed.
- Kept contract coverage at the existing 364 SDK-supported operations; the
  canonical snapshot's provider reads and SIP Domain rename field remain
  snapshot-only.

## [0.9.24] - 2027-01-01

This release includes the canonical 0.9.24 API metadata and Balance description corrections.

### Changed

- Synchronized the vendored public OpenAPI fixture with the exact canonical 0.9.24
  snapshot (JSON and vendored fixture SHA-256 `1b13ef740d5339fbc88f347c3b9e45e3645651fa9f03b093f019736fdc95472d`;
  canonical YAML SHA-256 `aef2d9858456381e726ab8d5f24386ab0671039efdc06a263770b272042bbe9b`),
  covering 207 paths and 366 operations.
- Updated the Balance response descriptions for live carrier-billing values and the
  `0.00`/`USD` fallback stubs. SDK operations and runtime behavior are unchanged.
- Kept contract coverage at the existing 364 SDK-supported operations; the canonical
  snapshot's provider reads and SIP Domain rename field remain snapshot-only.

## [0.9.22] - 2026-12-26

This release includes the canonical 0.9.22 API changes.

### Added

- SIP Domain message-waiting counts on `client.Sip.Domains`: `GetMessageWaitingAsync`,
  `UpdateMessageWaitingAsync` (typed `UpdateSipMessageWaitingRequest` with
  `NewMessages`/`OldMessages`, 0-99999, at least one) and
  `DeleteMessageWaitingAsync`, with the `SipMessageWaiting` model, for
  `/2010-04-01/Accounts/{AccountSid}/SIP/Domains/{DomainSid}/MessageWaiting/{Username}.json`
  (`sip_message_waiting.*`).

### Changed

- Synchronized the vendored public OpenAPI fixture with canonical 0.9.22
  (canonical snapshot SHA-256 `3c3a1f2c93ff9c1ac8c3fd2fec95cdf1da0bf1ed0627dbb9bba347ac02886266`;
  vendored fixture SHA-256 `2475aaa684b36d134e0a7fec817b881ef3a1d55ff48561fa0ebdf1d6db12624b`),
  covering 205 paths and 364 operations.

## [0.9.21] - 2026-12-25

This release includes the canonical 0.9.21 API changes.

### Added

- `client.VoiceV2RecordingConfigurations` (`CreateAsync`, `FetchAsync` by id or
  unique name, `ListAsync` with `pageSize`/`pageToken` and `content`/`meta` page,
  `UpdateAsync` full replace, and `DeleteAsync` 204 no-content) for
  `/v2/Configurations/Recording` and `/v2/Configurations/Recording/{IdOrUniqueName}`
  on the default host with JSON request bodies, plus typed models.

### Changed

- Synchronized the vendored public OpenAPI fixture with canonical 0.9.21
  (canonical snapshot SHA-256 `08a01232fad6d3ee6d64f2e942b57b9b8e1de25ea8f6cac6e9dbee6640c07018`;
  vendored fixture SHA-256 `dc90b51a09f7e524ef03901327b356a29221bc6bad7427c14e0e2e88228a5c69`),
  covering 204 paths and 361 operations.

## [0.9.20] - 2026-12-24

This release includes the canonical 0.9.20 API changes.

### Added

- `Sip.CredentialLists.DeleteProvisionCodeAsync(...)` revokes an unused or
  previously redeemed provisioning activation code with
  `DELETE /2010-04-01/Accounts/{AccountSid}/SIP/CredentialLists/{CredentialListSid}/Credentials/{Sid}/ProvisionCodes/{ProvisionCodeSid}.json`.
  The operation sends no request body, accepts a 204 response and preserves the
  canonical 401, 404, 429, 500 and 503 error behavior. Revocation does not rotate
  the SIP password or disconnect a device that already redeemed the code.

### Changed

- Synchronized the vendored public OpenAPI fixture with canonical 0.9.20
  (canonical snapshot SHA-256 `7f67ea08224056f2c0c42935ed27a88c308690185a56cbe253c75d6408599dda`;
  vendored fixture SHA-256 `d1db8af1c775f0d4820dc42275024baf17533f60e616cb04aa92a5752fbf0260`),
  covering 202 paths and 356 operations.

## [0.9.19] - 2026-12-23

This release includes the canonical 0.9.19 API changes.

### Changed

- Service-scoped Bindings list now accepts repeatable `BindingType` and `Identity`
  query parameters, encoded as repeated form fields.
- Conversations error and 202 responses are documented more precisely.
- Synchronized the vendored public OpenAPI fixture with canonical 0.9.19
  (canonical snapshot SHA-256 `a6522c9861e87cfa445d066b4669bf15bcba15aa58a0580cdf0ec21740771406`;
  vendored fixture SHA-256 `c205ab88f6a5c0c87e91be1a92cfa1873145963c22f244277c674f076030ea00`),
  covering 201 paths and 355 operations.

## [0.9.18] - 2026-12-23

This release includes the canonical 0.9.18 API changes.

### Changed

- Messaging Service `inbound_request_url`, `fallback_url`, and `status_callback`
  are nullable until a request names them.
- Messaging Service responses now include `links` and
  `us_app_to_person_registered`.
- Synchronized the vendored public OpenAPI fixture with canonical 0.9.18
  (canonical snapshot SHA-256 `fc6d20a8236c8d7811d8d9248cab55c6265654582e135c7bdc02adbe6cd5a47c`;
  vendored fixture SHA-256 `ef341c7028efe37568ae24e171aec9a6c1df06e9ef29768dad10357c26084eb1`),
  covering 201 paths and 355 operations.

## [0.9.17] - 2026-12-22

Built against canonical OpenAPI 0.9.17 (201 paths, 355 operations).

### Changed

- Archive deletion (`DELETE /v1/Archives/{Date}/Calls/{Sid}`) is documented as
  asynchronous: a 204 acknowledges the deletion and the archive files are
  rewritten asynchronously. The operation also documents a 503 response when
  archive deletion is not configured on the deployment.
- `GET /v1/Exports/Calls/Days` documents a 404 response when the deployment has
  no exported-day store.

## [0.9.16] - 2026-12-22

Targets API spec 0.9.16 (canonical snapshot SHA-256 `7c12f4e936b6905174dfcddd998a8d61d9882e025eb0220715269d88f8e8eff1`, 201 paths, 355 operations; vendored fixture SHA-256 `83f186d65a77fd566070c725fceb89ac23855bd47ebb48d4918a760928cefd2e`). Idempotency-key coverage remains 55 operations.

### Added

- Account- and service-scoped Conversation webhook create/update requests accept repeated `Configuration.Filters` and `Configuration.Triggers` values and integer `Configuration.ReplayAfter`, using their dotted form keys.

### Breaking changes

- `ConversationsV1ConfigAddressList.Addresses` is renamed to `AddressConfigurations`, decoded from the required `address_configurations` response array.

### Changed

- Account and service Conversation Message Receipt `Status` fields accept null, matching the response contract.
- The SIP provisioning-code example is now the valid nine-character `AB23-CDEF`; contract tests also assert its pattern and exact minimum/maximum length.

## [0.9.15] - 2026-12-22

Targets API spec 0.9.15 (201 paths, 355 operations).

### Added

- `ConversationsV1.Services.Scope(serviceSid).Users.Conversations(userSid)` now supports `GetAsync`, `UpdateAsync` and `DeleteAsync` for an individual service User Conversation. `UpdateServiceUserConversationRequest` exposes optional `LastReadMessageIndex`, `LastReadTimestamp` and `NotificationLevel` (`default` or `muted`) form fields.

## [0.9.14] - 2026-12-22

Targets API spec 0.9.14 (200 paths, 352 operations).

### Added

- Account- and service-scoped Conversation Messages expose `GetChannelMetadataAsync(messageSid)`, returning the typed `ConversationsV1ConversationMessageChannelMetadata` response with nullable channel type, data and resource identifiers.

## [0.9.13] - 2026-12-22

Targets API spec 0.9.13 (canonical snapshot SHA-256 `ea1344b9994190cd4c3047341c7a217283b16978b6412d8f56030abd24395612`, 350 operations; vendored fixture SHA-256 `79b6c6271105f9f098c0a331694043863eadebcf0de548618be04c15b71aba82`).

### Added

- `Sip.CredentialLists.CreateProvisionCodeAsync(...)` with `CreateSipProvisionCodeRequest` and `SipProvisionCode` for `POST /2010-04-01/Accounts/{AccountSid}/SIP/CredentialLists/{CredentialListSid}/Credentials/{Sid}/ProvisionCodes.json`. The required `Domain` accepts a bare label or full `<label>.vml.voice.tel` name; the 201 response decodes the single-use code's `PG...` SID, `XXXX-XXXX` value and RFC 3339 expiry. `VoiceMLClient.WithIdempotencyKey(key)` supplies the optional `Idempotency-Key` header.

## [0.9.12] - 2026-12-21

Targets API spec 0.9.12 (final canonical snapshot SHA-256 `3cb336e0cd924800f115af7d96371df3162a150b580ff4475e35befb3206d139`, 349 operations; vendored fixture SHA-256 `d299809f96895bc2a831743a2c59c25be10fb8401fc56da37ed0ef303f539117`).

### Added

- `VoiceV1.ArchivedCalls.DeleteAsync(date, sid)` for `DELETE /v1/Archives/{Date}/Calls/{Sid}`. It deletes an archived call from Bulk Export without deleting the live Voice API call record; unknown calls and repeated deletion return 204.
- `VoiceV1.ExportDays.ListAsync()` and `FetchAsync(day)` for listing and downloading Calls Day gzip JSON-lines files from Bulk Export.

## [0.9.11] - 2026-12-21

Targets API spec 0.9.11 (fixture SHA-256 `0798892b7ac90024f68c43adc7adc6c8dd978e2b44e5ef2cd51d76491e1dc3c0`, 346 operations), including the 0.9.10 Message Feedback contract update.

### Added

- `UpdateCallRequest.TimeLimit`: re-arms the call's maximum duration from answer; `-1` removes the cap.
- `CreateParticipantRequest.Byoc`: BYOC trunk SID used when `To` is a telephone number.

### Changed

- `CreateMessageFeedbackRequest.Outcome` is now a required property (was optional). Message Feedback create answers 200; a missing or invalid outcome is rejected by the API (400/70002 or 400/20001), and an unknown message is 400/code 0.
- Documentation updates for Call `Byoc`/`AsyncAmd` and Stream/Siprec/Transcription `Track`.

## [0.9.9] - 2026-12-20

Targets API spec 0.9.9 (canonical fixture SHA-256 `436308bed369364bf8deba787242193a29ca9fb3d9ad7893f2cc342f031d0194`, 346 operations). The only SDK-visible change from 0.9.8 is a new `Trim` request field on the REST recording-create surface.

### Added

- `StartRecordingRequest.Trim`: `trim-silence` trims leading and trailing silence from the finished recording (the REST default is `do-not-trim`, unlike the `<Record>` verb); any other value trims nothing.

### Changed

- **Dropped the `net8.0` target.** .NET 8 is past end of support (2026-11-10), and SourceLink 11 / System.IO.Hashing 11 support only .NET 10 and later. The SDK now targets .NET 10 only; this removes the System.IO.Hashing net8.0 build warning by upgrading the target framework rather than suppressing it.

## [0.9.8] - 2026-12-20

Targets API spec 0.9.8 (canonical fixture SHA-256 `fb28d1cd363954d85cfb46583a750806ecd475acfcad58f484e4f41aba2e9e1f`, 346 operations). Versions 0.9.6 and 0.9.7 were never published; their changes are included here.

### Added

- `VoiceMLClient.WithIdempotencyKey(key)`: a client view that sends the optional `Idempotency-Key` header on the 54 POST operations that declare it, and on no other request.
- Keys CRUD and list, user-defined-message subscription create/delete, typed user-defined-message create, SIP Domain Recording fetch/update, and Voice v1 DialingPermissions country list/fetch, high-risk special prefixes and bulk country updates.
- Conference participant create accepts `WaitUrl`, `WaitMethod`, `Beep`, `MaxParticipants`, `Record`, `RecordingChannels`, `RecordingTrack`, `RecordingStatusCallback`, `RecordingStatusCallbackMethod`, `Trim`, `ConferenceRecord`, `ConferenceTrim`, `ConferenceRecordingStatusCallback`, `ConferenceRecordingStatusCallbackMethod`, `ConferenceRecordingStatusCallbackEvent` (repeated keys), `MachineDetection` with its four thresholds, `AmdStatusCallback` and `AmdStatusCallbackMethod`.
- Conference participant update accepts `AnnounceUrl`, `AnnounceMethod`, `HoldUrl`, `HoldMethod`, `BeepOnExit` and `EndConferenceOnExit`.
- `Conferences.UpdateAsync` with `UpdateConferenceRequest` (`Status`, `AnnounceUrl`, `AnnounceMethod`); `Status` is optional, so an announcement no longer has to end the conference. `EndAsync` is unchanged.
- IncomingPhoneNumbers create and update accept `VoiceCallerIdLookup`. The Local, Mobile and TollFree creates accept the full routing body: voice and SMS URLs, methods and fallbacks, both application SIDs, `StatusCallback`, `StatusCallbackMethod` and `VoiceCallerIdLookup`.
- `Recordings.GetAudioAsync(sid, requestedChannels)` sends `RequestedChannels`.
- Account update accepts the VoiceML `RetentionBackupEnabled` extension; Messaging Service create and update accept the VoiceML `AdvancedOptOut` extension.
- `Page` and `PageToken` on every `/v1` and `/v2` list that declares them: `ListV1PageParams`, the participant-conversation and binding list parameters, `ListMonitorAlertsParams`, and `ListAsync(ListV1PageParams)` overloads on the Pricing country lists and the Messaging Service list.
- `Application.PublicApplicationConnectEnabled` (nullable) and `Call.StirVerstat`.
- `NotificationFetch`, the fetch shape of a notification, with nullable `RequestVariables`, `ResponseBody` and `ResponseHeaders`.

### Changed

- `Notifications.GetAsync` and `Calls.GetNotificationAsync` return `NotificationFetch`, which derives from `Notification`.
- Nullability now matches every `[T, "null"]` response field in the spec: among others `RecordingTranscription.Sid` and `AccountSid`, `MessageFeedback.AccountSid`, and every field of `PricingPhoneNumberCountry` (an ISO country without pricing data answers 200 with an all-null body, so `PhoneNumberPrices` can be null). The contract test walks each operation's response schema against the method's return type.
- `UsageRecord.Category` and the usage `Category` filter are open strings.
- Queue `MaxSize` documentation: 1 to 5000, server default 1000 when omitted.
- Package, assembly and file versions are 0.9.8 / 0.9.8.0; they had remained 0.9.5 while `VoiceMLVersion.Version` moved on.

### Build

- The net8.0 build references SourceLink 10.0.403 and the net10.0 build SourceLink 11.0.101, removing the System.IO.Hashing "doesn't support net8.0" build warning without suppressing it.

## [0.9.5] - 2026-10-21

### Added

- Calls create accepts `TimeLimit` — max call duration in seconds. An explicit `0` or a value above `14400` is rejected (error 13216); a negative value disables the limit.
- Conference participant create accepts `ConferenceStatusCallback`, `ConferenceStatusCallbackMethod` and `ConferenceStatusCallbackEvent` for the participant's conference lifecycle webhook.
- Conference-recording updates accept `PauseBehavior` (`skip`/`silence`), mirroring call-recording updates.
- Application create and update accept `SmsUrl`, `SmsMethod`, `SmsFallbackUrl`, `SmsFallbackMethod` and `PublicApplicationConnectEnabled`.
- Message create accepts `SendAt` (RFC 3339 UTC) and `ScheduleType` (only `fixed` is accepted; both require a `MessagingServiceSid`) for scheduled sends.
- Call-transcription start accepts `SpeechModel` (engine-specific model hint), `EnableAutomaticPunctuation` and `IntelligenceService` (accepted for compatibility; VoiceML has no Conversation Intelligence, so a set value logs a 32655 Notification and transcription proceeds).

### Changed

- `StartTranscriptionRequest.StatusCallback` is renamed to `StatusCallbackUrl`, matching the wire name the server reads (the old wire name was never honored). `StatusCallbackMethod` and `StatusCallbackEvents` are unchanged.

## [0.9.4] - 2026-10-21

### Added

- IncomingPhoneNumbers create and update accept `VoiceApplicationSid`, `StatusCallback` and `StatusCallbackMethod`; OutgoingCallerIds create accepts `CallDelay`, `Extension`, `StatusCallback` and `StatusCallbackMethod`.

### Docs

- `VoiceML` 0.9.3 is now on nuget.org (published 2026-10-19 by the `voicetel` organization through trusted publishing). README, `docs/installation.md` and SECURITY.md now give `dotnet add package VoiceML` as the install path and keep source builds for unreleased changes. The README version line now reads SDK 0.9.3 (API spec 0.9.2).

### CI

- The local-feed smoke test reads the package version from the project file instead of a hard-coded version.

## [0.9.3] - 2026-10-18

### Breaking changes

- Remove GET `/2010-04-01/Accounts/{AccountSid}/Calls/{CallSid}/Streams.json` and `/Streams/{Sid}.json`, `/Siprec.json` and `/Siprec/{Sid}.json`, and `/Transcriptions.json` and `/Transcriptions/{Sid}.json`. The server returns 405 / error 20004 for these six endpoints. POST start/stop operations remain available; remove their obsolete list models.
- Remove `StartTimeGte` and `StartTimeLte` from calls-list parameters. Use the declared `StartTime`, `StartTimeLt`, `StartTimeGt` and EndTime equivalents.
- Call-recording lists take `ListCallRecordingsParams`; account-only CallSid/ConferenceSid/IncludeSoftDeleted filters are not sent to `/Calls/{CallSid}/Recordings.json`.
- Local/Mobile/TollFree incoming-number creates take `CreateTypedIncomingPhoneNumberOptions`; those endpoints do not declare VoiceFallbackUrl/VoiceFallbackMethod. Six Assistant list endpoints now take PageSize-only parameters.
- Conference-recording updates take `UpdateConferenceRecordingRequest`; PauseBehavior belongs only to call-recording updates.
- Remove blocking IncomingPhoneNumbers List/Create/Get/Update/Delete wrappers. Use the asynchronous methods and cancellation tokens.
- Iterators accept pagination settings through their initial filter and follow continuation links thereafter. Remove total/num_pages envelope fields; RecordingList and notification/event lists use the common Page envelope.
- Make Transport and resolved credentials internal. Normalize ApiException.Code to nullable integer; expose CodeRaw and body Status. Remove the unused ErrorBody model. Notification and event endpoints return typed models.
- Mark spec-nullable fields nullable, including Participant/Application booleans. Retain unsupported legacy response fields only as optional compatibility data.

### Fixed

- Follow server-provided PageToken links verbatim; validate `/v1` continuation origins and preserve lazy enumeration.
- Restrict POST/PATCH retries to rate limits and provable connection-establishment failures. Add HTTP-date Retry-After support, a 60-second no-wait cap, and full-jitter backoff.
- Wrap timeouts and decode failures in SDK exceptions with their causes; preserve caller cancellation and account optimistic-lock conflict details.
- Encode every caller-controlled path segment and query name, retaining route-defined `.json` suffixes.
- Add MMS parameters, number SMS routing, Application delivery callbacks, RecordingTrack/PauseBehavior and missing list filters.
- Recycle pooled HTTP connections and dispose requests/responses on each attempt. Apply authenticated, credential-stripping redirects to binary downloads.

### Added

- Account fetch/update, balance, outgoing caller IDs, message media, account/recording transcriptions, archive exports, conference recording start and OpenAPI YAML/YML operations.
- Nine Usage Records windows, SIP registrations and Messaging Service sender-pool operations.
- Monitor v1 alerts: list `GET /v1/Alerts` with `LogLevel`/`StartDate`/`EndDate`/`PageSize` filters and fetch `GET /v1/Alerts/{Sid}`, both on the base host with the `/v1` `meta` envelope. Alerts are a single `PageSize`-limited page with no continuation.
- Message delivery feedback: `POST /2010-04-01/Accounts/{AccountSid}/Messages/{Sid}/Feedback.json`, echoing the `Outcome` (`confirmed`/`unconfirmed`) as the Feedback resource.
- Account API key rotation: `POST /2010-04-01/Accounts/{AccountSid}/RotateKey.json` returns the account view plus the freshly generated API key exactly once; a 409 conflict is raised as `ConflictException`.
- Public next-page helpers, standalone credential-less diagnostics and webhook signature computation/validation.
- .NET 10 alongside .NET 8, SourceLink, deterministic packaging, XML documentation for the public API, spec-driven contract tests and request/security regression coverage.

### Security

- Redact ClientOptions credentials in default string output and exclude them from JSON serialization.
- Redact the rotated account API key from `AccountWithKey` default string output so logging the rotation response never leaks it.
- Restrict pagination origins, reject redirect downgrades, strip credentials across redirect origins and avoid retrying ambiguous non-idempotent failures.

### Docs

- State that VoiceML is not yet on nuget.org and document tested local-feed/ProjectReference installation.
- Refresh resource coverage, runtime support, authentication, retry/cancellation, pagination, webhook and client-lifecycle guidance; compile the README example in CI.

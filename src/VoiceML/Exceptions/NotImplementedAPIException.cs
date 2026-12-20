namespace VoiceML.Exceptions;

/// <summary>HTTP 501 — the server does not implement the requested operation.</summary>
public sealed class NotImplementedAPIException : ApiException
{
    /// <summary>Construct with structured fields.</summary>
    public NotImplementedAPIException(string message, int statusCode, int? code = null, object? body = null, string? moreInfo = null, string? codeRaw = null, int? status = null)
        : base(message, statusCode, code, body, moreInfo, codeRaw, status) { }
}

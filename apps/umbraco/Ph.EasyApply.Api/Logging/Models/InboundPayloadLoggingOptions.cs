namespace Ph.EasyApply.Api.Logging.Models;

/// <summary>
/// Options controlling diagnostic logging of inbound generic application submission payloads.
/// </summary>
/// <remarks>
/// This is a non-production diagnostic aid. Even when <see cref="Enabled"/> is set, the
/// submission service refuses to log when the host environment is Production, so a stray
/// production config value cannot leak applicant data. File contents are never logged —
/// only field values and file metadata (name / size / content type).
/// </remarks>
public sealed class InboundPayloadLoggingOptions
{
    /// <summary>
    /// Configuration section name (relative to the PhCreative root).
    /// </summary>
    public const string ConfigSectionName = "EasyApply:InboundPayloadLogging";

    /// <summary>
    /// When true (and outside Production), inbound submission field values are logged.
    /// Defaults to false so the diagnostic is opt-in per environment.
    /// </summary>
    public bool Enabled { get; set; }
}

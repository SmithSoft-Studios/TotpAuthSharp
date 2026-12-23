namespace TotpAuthSharp.Models;

/// <summary>
///     Optional settings for generating a setup from a <see cref="TotpKey" />.
/// </summary>
public class TotpSetupOptions
{
    /// <summary>Width of the QR code in pixels. Default is 300.</summary>
    public int QrCodeWidth { get; init; } = 300;

    /// <summary>Height of the QR code in pixels. Default is 300.</summary>
    public int QrCodeHeight { get; init; } = 300;

    /// <summary>
    ///     Puts the issuer in front of the account ("My App:jane@example.com"), the form authenticator apps
    ///     recommend. Default is true.
    /// </summary>
    public bool IncludeIssuerInLabel { get; init; } = true;
}

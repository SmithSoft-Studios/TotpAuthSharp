namespace TotpAuthSharp.Interface;

/// <summary>
///     What a user needs to add your app to an authenticator app.
/// </summary>
public interface ITotpSetup
{
    /// <summary>
    ///     Provides a Uri formatted byte string ready for data attributes
    /// </summary>
    string QrCodeImage { get; }

    /// <summary>
    ///     The byte array for the QrCode
    /// </summary>
    byte[] QrCodeImageBytes { get; }

    /// <summary>
    ///     If the QR code can not be used, this code is needed to setup Google Authenticator.
    /// </summary>
    string ManualSetupKey { get; }

    /// <summary>
    ///     The <c>otpauth://</c> link held in the QR code, for a web page or app that draws its own. It contains the
    ///     secret, so send it only to the user who is enrolling, and never log it. Null if the implementation does
    ///     not provide it.
    /// </summary>
    string? SetupUri => null;
}
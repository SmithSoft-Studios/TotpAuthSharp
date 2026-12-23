using System;
using TotpAuthSharp.Models;

namespace TotpAuthSharp.Interface;

/// <summary>
///     Generates what a user needs to add your app to an authenticator app.
/// </summary>
public interface ITotpSetupGenerator
{
    /// <summary>
    /// Generates an object you will need so that the user can setup his Google Authenticator to be used with your app.
    /// </summary>
    /// <param name="issuer">Your app name or company for example.</param>
    /// <param name="accountIdentity">Name, Email or Id of the user. Spaces are removed; this is shown in the authenticator app.</param>
    /// <param name="accountSecretKey">A secret key which will be used to generate one time passwords. This key is the same needed for validating a passed TOTP.</param>
    /// <param name="qrCodeWidth">Width of the QR code. Default is 300px.</param>
    /// <param name="qrCodeHeight">Height of the QR code. Default is 300px.</param>
    /// <returns>TotpSetup with ManualSetupKey and QrCode.</returns>
    ITotpSetup Generate(string issuer, string accountIdentity, string accountSecretKey, int qrCodeWidth = 300, int qrCodeHeight = 300);

    /// <summary>
    /// Generates what a user needs to add your app to an authenticator app, from a <see cref="TotpKey" />. The
    /// issuer is put in front of the account name unless <paramref name="options" /> says otherwise, and spaces in
    /// the account name are kept.
    /// </summary>
    /// <param name="issuer">Your app or company name. It cannot contain a colon when it is included in the label.</param>
    /// <param name="accountIdentity">Name, email or id of the user, as shown in the authenticator app.</param>
    /// <param name="key">User's key. Use the same key to validate codes.</param>
    /// <param name="options">QR code size and label settings. Null uses the defaults.</param>
    /// <exception cref="NotSupportedException">The implementation does not support <see cref="TotpKey" />.</exception>
    ITotpSetup Generate(string issuer, string accountIdentity, TotpKey key, TotpSetupOptions? options = null) =>
        throw new NotSupportedException($"{GetType().Name} does not implement {nameof(Generate)} for {nameof(TotpKey)}.");
}
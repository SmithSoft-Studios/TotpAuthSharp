using System;
using System.Diagnostics.CodeAnalysis;
using System.Security.Cryptography;
using System.Text;
using TotpAuthSharp.Helper;

namespace TotpAuthSharp;

/// <summary>
///     A user's TOTP key in the standard form other TOTP libraries and authenticator apps use. Recommended for new
///     code: store <see cref="ToBase32" /> (encrypted at rest) and read it back with <see cref="FromBase32" />.
/// </summary>
/// <remarks>
///     The methods that take an <c>accountSecretKey</c> string use the characters of that string as the key, even if
///     it looks like Base32. For a secret stored for those methods use <see cref="FromAccountSecretKey" />, which
///     gives the same codes, so the user does not have to enrol again. The two kinds of stored text can look alike,
///     so record which one you have saved.
/// </remarks>
public readonly struct TotpKey : IEquatable<TotpKey>
{
    private readonly byte[]? _bytes;

    private TotpKey(byte[] bytes)
    {
        _bytes = bytes;
    }

    internal ReadOnlySpan<byte> Bytes =>
        _bytes ?? throw new InvalidOperationException($"This {nameof(TotpKey)} is empty. Create one with {nameof(Generate)}, {nameof(FromBase32)} or {nameof(FromAccountSecretKey)}.");

    /// <summary>
    ///     Creates a cryptographically random key for a new user.
    /// </summary>
    /// <param name="byteLength">Number of random bytes. Default is 20 (160 bits); at least 16.</param>
    public static TotpKey Generate(int byteLength = TotpSecret.DefaultByteLength)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(byteLength, TotpSecret.MinimumByteLength);
        return new TotpKey(RandomNumberGenerator.GetBytes(byteLength));
    }

    /// <summary>
    ///     Reads a standard Base32 key (RFC 4648), such as one saved from <see cref="ToBase32" />, a manual setup key,
    ///     or a key from another TOTP library. Upper and lower case are accepted; spaces, hyphens and trailing
    ///     padding are ignored.
    /// </summary>
    /// <exception cref="FormatException">The text is empty or is not valid Base32.</exception>
    public static TotpKey FromBase32(string base32)
    {
        Guard.NotNull(base32);
        // The text is a secret, so it is left out of the message.
        return TryFromBase32(base32, out var key) ? key : throw new FormatException("The key is not valid Base32.");
    }

    /// <summary>
    ///     Reads a standard Base32 key without throwing. See <see cref="FromBase32" />.
    /// </summary>
    /// <returns>True if the text is a valid key; otherwise false.</returns>
    public static bool TryFromBase32([NotNullWhen(true)] string? base32, out TotpKey key)
    {
        var bytes = Base32.DecodeBytes(base32);
        key = bytes is null ? default : new TotpKey(bytes);
        return bytes is not null;
    }

    /// <summary>
    ///     Converts a secret stored for the methods that take an <c>accountSecretKey</c> string, including one from
    ///     <see cref="TotpSecret.Generate" />. The codes stay the same, so the user does not have to enrol again.
    /// </summary>
    /// <exception cref="ArgumentException">The secret is empty.</exception>
    public static TotpKey FromAccountSecretKey(string accountSecretKey)
    {
        ArgumentException.ThrowIfNullOrEmpty(accountSecretKey);
        return new TotpKey(Encoding.UTF8.GetBytes(accountSecretKey));
    }

    /// <summary>
    ///     The key as standard Base32 (A-Z and 2-7, no padding). This is the text to store, and the manual setup key.
    ///     Treat it like a password.
    /// </summary>
    public string ToBase32()
    {
        return Base32.Encode(Bytes);
    }

    /// <summary>
    ///     Builds the <c>otpauth://</c> link an authenticator app reads from the QR code, for a web page or app that
    ///     draws its own. It contains the key, so send it only to the user who is enrolling, and never log it.
    /// </summary>
    /// <param name="issuer">Your app or company name.</param>
    /// <param name="accountIdentity">Name, email or id of the user, as shown in the authenticator app.</param>
    /// <param name="includeIssuerInLabel">Puts the issuer in front of the account ("My App:jane@example.com"), the
    /// form authenticator apps recommend. Default is true.</param>
    /// <exception cref="ArgumentException">The issuer contains a colon and is included in the label, where a colon
    /// separates it from the account.</exception>
    public string ToSetupUri(string issuer, string accountIdentity, bool includeIssuerInLabel = true)
    {
        Guard.NotNull(issuer);
        Guard.NotNull(accountIdentity);
        if (includeIssuerInLabel && issuer.Contains(':'))
            throw new ArgumentException("The issuer cannot contain a colon when it is included in the label.", nameof(issuer));

        var label = UrlEncoder.Encode(accountIdentity);
        if (includeIssuerInLabel)
            label = $"{UrlEncoder.Encode(issuer)}:{label}";

        return $"otpauth://totp/{label}?secret={ToBase32()}&issuer={UrlEncoder.Encode(issuer)}";
    }

    /// <summary>Returns the type name only, so the key does not end up in a log by accident.</summary>
    public override string ToString() => nameof(TotpKey);

    /// <inheritdoc />
    public bool Equals(TotpKey other) => CryptographicOperations.FixedTimeEquals(_bytes, other._bytes);

    /// <inheritdoc />
    public override bool Equals(object? obj) => obj is TotpKey other && Equals(other);

    /// <inheritdoc />
    public override int GetHashCode()
    {
        var hash = new HashCode();
        hash.AddBytes(_bytes);
        return hash.ToHashCode();
    }

    /// <summary>True if both hold the same key.</summary>
    public static bool operator ==(TotpKey left, TotpKey right) => left.Equals(right);

    /// <summary>True if the keys differ.</summary>
    public static bool operator !=(TotpKey left, TotpKey right) => !left.Equals(right);
}

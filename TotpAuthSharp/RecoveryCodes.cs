using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Security.Cryptography;
using System.Text;
using TotpAuthSharp.Helper;

namespace TotpAuthSharp;

/// <summary>
///     Single-use codes a user can sign in with when they have lost their authenticator app.
/// </summary>
/// <remarks>
///     Show the codes to the user once and store only their hashes. Each code holds 80 random bits, far too many to
///     guess even if the hashes leak, so a plain SHA-256 hash is enough.
/// </remarks>
public static class RecoveryCodes
{
    /// <summary>The number of codes created by default.</summary>
    public const int DefaultCount = 10;

    private const int Length = 16;

    // Crockford's Base32: no I, L, O or U. A typed I or L is read as 1, and O as 0.
    private const string Alphabet = "0123456789ABCDEFGHJKMNPQRSTVWXYZ";

    /// <summary>
    ///     Creates a set of cryptographically random codes, such as "K7QF-2MXA-9TRC-W4HP".
    /// </summary>
    /// <param name="count">How many codes to create. Default is 10; at least 1.</param>
    public static IReadOnlyList<string> Generate(int count = DefaultCount)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(count, 1);

        var codes = new string[count];
        for (var i = 0; i < codes.Length; i++)
        {
            var code = RandomNumberGenerator.GetString(Alphabet, Length);
            codes[i] = $"{code[..4]}-{code[4..8]}-{code[8..12]}-{code[12..]}";
        }

        return codes;
    }

    /// <summary>
    ///     Hashes a code for storage. Capitals, spaces and hyphens make no difference to the result.
    /// </summary>
    /// <returns>The SHA-256 hash as 64 lower-case hexadecimal characters.</returns>
    /// <exception cref="FormatException">The text is not a recovery code.</exception>
    public static string Hash(string code)
    {
        Guard.NotNull(code);
        // The code is a secret, so it is left out of the message.
        return TryNormalize(code, out var normalized) ? HashNormalized(normalized) : throw new FormatException("The text is not a recovery code.");
    }

    /// <summary>
    ///     Checks a code typed by the user against the stored hashes. When it matches, delete
    ///     <paramref name="matchedHash" /> so the code cannot be used again, and sign the user in only if your
    ///     delete removed it.
    /// </summary>
    /// <param name="code">The code as entered by the user.</param>
    /// <param name="hashes">The user's stored hashes, from <see cref="Hash" />.</param>
    /// <param name="matchedHash">The stored hash that matched, or null.</param>
    /// <returns>True if the code matches one of the hashes; otherwise false.</returns>
    public static bool TryMatch(string? code, IEnumerable<string> hashes, [NotNullWhen(true)] out string? matchedHash)
    {
        Guard.NotNull(hashes);
        matchedHash = null;
        if (!TryNormalize(code, out var normalized))
            return false;

        // Every hash is checked, so the time taken does not reveal which one matched.
        var expected = Encoding.UTF8.GetBytes(HashNormalized(normalized));
        foreach (var hash in hashes)
        {
            if (CryptographicOperations.FixedTimeEquals(expected, Encoding.UTF8.GetBytes(hash)))
                matchedHash = hash;
        }

        return matchedHash is not null;
    }

    private static string HashNormalized(string normalized)
    {
        return Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(normalized)));
    }

    private static bool TryNormalize(string? code, [NotNullWhen(true)] out string? normalized)
    {
        normalized = null;
        if (code is null)
            return false;

        var output = new StringBuilder(Length);
        foreach (var c in code)
        {
            if (char.IsWhiteSpace(c) || c == '-')
                continue;

            var character = c switch
            {
                'o' or 'O' => '0',
                'i' or 'I' or 'l' or 'L' => '1',
                >= 'a' and <= 'z' => (char)(c - 32),
                _ => c
            };
            if (!Alphabet.Contains(character) || output.Length == Length)
                return false;

            output.Append(character);
        }

        if (output.Length != Length)
            return false;

        normalized = output.ToString();
        return true;
    }
}

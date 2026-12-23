using System;
using System.Collections.Generic;
using System.Text;

namespace TotpAuthSharp.Helper;

internal static class Base32
{
    private static readonly string _allowedCharacters = "ABCDEFGHIJKLMNOPQRSTUVWXYZ234567";

    internal static string Encode(string accountSecretKey)
    {
        return Encode(Encoding.UTF8.GetBytes(accountSecretKey));
    }

    internal static string Encode(ReadOnlySpan<byte> data)
    {
        var output = new StringBuilder((data.Length * 8 + 4) / 5);

        for (var bitIndex = 0; bitIndex < data.Length * 8; bitIndex += 5)
        {
            var dualByte = data[bitIndex / 8] << 8;
            if (bitIndex / 8 + 1 < data.Length)
                dualByte |= data[bitIndex / 8 + 1];
            dualByte = 0x1f & (dualByte >> (16 - bitIndex % 8 - 5));
            output.Append(_allowedCharacters[dualByte]);
        }

        return output.ToString();
    }

    /// <summary>
    ///     Decodes Base32 text to bytes. Case, spaces, hyphens and trailing padding are ignored.
    /// </summary>
    /// <returns>The bytes, or null if the text is empty or not valid Base32.</returns>
    internal static byte[]? DecodeBytes(string? base32)
    {
        if (base32 is null)
            return null;

        var output = new List<byte>(base32.Length * 5 / 8);
        int buffer = 0, bits = 0, characters = 0;
        foreach (var c in base32.AsSpan().TrimEnd().TrimEnd('='))
        {
            if (char.IsWhiteSpace(c) || c == '-')
                continue;

            // Only ASCII letters are upper-cased, so look-alike characters from other alphabets are rejected.
            var value = _allowedCharacters.IndexOf(c is >= 'a' and <= 'z' ? (char)(c - 32) : c);
            if (value < 0)
                return null;

            characters++;
            buffer = ((buffer << 5) | value) & 0xfff;
            bits += 5;
            if (bits < 8)
                continue;

            bits -= 8;
            output.Add((byte)(buffer >> bits));
        }

        // Whole bytes never leave 1, 3 or 6 characters over, so a key with that length has been cut short.
        return characters == 0 || characters % 8 is 1 or 3 or 6 ? null : output.ToArray();
    }

    internal static string Decode(string base32)
    {
        var output = new List<byte>();
        var bytes = base32.ToCharArray();
        var bitIndex = 0;

        while (bitIndex < base32.Length * 5)
        {
            var dualByte = _allowedCharacters.IndexOf(bytes[bitIndex / 5]) << 10;
            if (bitIndex / 5 + 1 < bytes.Length)
                dualByte |= _allowedCharacters.IndexOf(bytes[bitIndex / 5 + 1]) << 5;
            if (bitIndex / 5 + 2 < bytes.Length)
                dualByte |= _allowedCharacters.IndexOf(bytes[bitIndex / 5 + 2]);

            dualByte = 0xff & (dualByte >> (15 - bitIndex % 5 - 8));
            output.Add((byte)dualByte);

            bitIndex += 8;
        }

        var key = Encoding.UTF8.GetString(output.ToArray());
        var nullIndex = key.IndexOf('\0');
        if (nullIndex != -1)
        {
            key = key.Remove(nullIndex);
        }
        return key;
    }
}
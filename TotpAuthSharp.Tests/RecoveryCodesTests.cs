using System;
using System.Linq;
using Xunit;

namespace TotpAuthSharp.Tests;

public class RecoveryCodesTests
{
    private const string Code = "K7QF-2MXA-9TRC-W4HP";

    // SHA-256 of "K7QF2MXA9TRCW4HP". Apps store these, so the format must never change.
    private const string CodeHash = "f3676aa7ead53ea398b22682c0f39e9fe51552517b404d0bb28fc4a4ebb3be3e";

    [Fact]
    public void Generate_CreatesTenDifferentReadableCodes()
    {
        var codes = RecoveryCodes.Generate();

        Assert.Equal(10, codes.Count);
        Assert.Equal(10, codes.Distinct().Count());
        Assert.All(codes, code => Assert.Matches("^([0-9A-HJKMNP-TV-Z]{4}-){3}[0-9A-HJKMNP-TV-Z]{4}$", code));
    }

    [Fact]
    public void Generate_UsesTheWholeAlphabet_AndTheRequestedCount()
    {
        var codes = RecoveryCodes.Generate(500);

        Assert.Equal(500, codes.Distinct().Count());
        Assert.Equal("0123456789ABCDEFGHJKMNPQRSTVWXYZ", string.Concat(string.Concat(codes).Replace("-", "").Distinct().Order()));
        Assert.Single(RecoveryCodes.Generate(1));
        Assert.Throws<ArgumentOutOfRangeException>("count", () => RecoveryCodes.Generate(0));
    }

    [Theory]
    [InlineData(Code)]
    [InlineData("k7qf2mxa9trcw4hp")]
    [InlineData(" K7QF 2MXA 9TRC W4HP ")]
    public void Hash_IgnoresHowTheCodeWasTyped(string typed)
    {
        Assert.Equal(CodeHash, RecoveryCodes.Hash(typed));
    }

    [Theory]
    [InlineData("O1L0-ABCD-EFGH-JKMN")]
    [InlineData("0ilo-abcd-efgh-jkmn")]
    [InlineData("0IlO-abcd-efgh-jkmn")]
    public void Hash_ReadsLookAlikesAsTheDigitTheyResemble(string typed)
    {
        Assert.Equal(RecoveryCodes.Hash("0110-ABCD-EFGH-JKMN"), RecoveryCodes.Hash(typed));
    }

    [Theory]
    [InlineData("")]
    [InlineData("K7QF-2MXA-9TRC-W4H")]
    [InlineData("K7QF-2MXA-9TRC-W4HPP")]
    [InlineData("K7QF-2MXA-9TRC-W4HU")]
    [InlineData("K7QF-2MXA-9TRC-W4H!")]
    [InlineData("K7QF-2MXA-9TRC-W4Hé")]
    public void InvalidCode_IsRejected_WithoutRepeatingIt(string typed)
    {
        Assert.Equal("The text is not a recovery code.", Assert.Throws<FormatException>(() => RecoveryCodes.Hash(typed)).Message);
        Assert.False(RecoveryCodes.TryMatch(typed, [CodeHash], out var matchedHash));
        Assert.Null(matchedHash);
    }

    [Fact]
    public void TryMatch_FindsTheHashToDelete_AndEachCodeWorksOnce()
    {
        var codes = RecoveryCodes.Generate();
        var stored = codes.Select(RecoveryCodes.Hash).ToList();

        foreach (var code in codes)
        {
            Assert.True(RecoveryCodes.TryMatch(code.ToLowerInvariant(), stored, out var matchedHash));
            Assert.Equal(RecoveryCodes.Hash(code), matchedHash);
            Assert.True(stored.Remove(matchedHash));
            Assert.False(RecoveryCodes.TryMatch(code, stored, out _));
        }

        Assert.Empty(stored);
    }

    [Fact]
    public void TryMatch_UnknownCode_AndMissingValues()
    {
        Assert.False(RecoveryCodes.TryMatch(Code, ["", "not a hash", RecoveryCodes.Hash(RecoveryCodes.Generate(1)[0])], out var matchedHash));
        Assert.Null(matchedHash);
        Assert.False(RecoveryCodes.TryMatch(null, [CodeHash], out _));
        Assert.Throws<ArgumentNullException>("hashes", () => RecoveryCodes.TryMatch("wrong", null, out _));
        Assert.Throws<ArgumentNullException>("code", () => RecoveryCodes.Hash(null));
    }
}

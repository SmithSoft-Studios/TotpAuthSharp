using System;
using System.Linq;
using TotpAuthSharp.Helper;
using TotpAuthSharp.Interface;
using TotpAuthSharp.Models;
using TotpAuthSharp.Tests.Helper;
using Xunit;

namespace TotpAuthSharp.Tests;

public class TotpKeyTests
{
    // The RFC 6238 key, as the string the accountSecretKey methods take and as standard Base32.
    private const string RfcSecret = "12345678901234567890";
    private const string RfcBase32 = "GEZDGNBVGY3TQOJQGEZDGNBVGY3TQOJQ";

    private readonly TotpGenerator _generator = new(FixedTimeProvider.AtUnixSeconds(1234567890)); // code 005924
    private readonly TotpValidator _validator;
    private readonly CapturingQrCodeGenerator _qrCodes = new();
    private readonly TotpKey _key = TotpKey.FromBase32(RfcBase32);

    public TotpKeyTests()
    {
        _validator = new TotpValidator(_generator);
    }

    // RFC 4648 section 10 test vectors.
    [Theory]
    [InlineData("MY======", "f")]
    [InlineData("MZXQ====", "fo")]
    [InlineData("MZXW6===", "foo")]
    [InlineData("MZXW6YQ=", "foob")]
    [InlineData("MZXW6YTB", "fooba")]
    [InlineData("MZXW6YTBOI======", "foobar")]
    [InlineData("mzxw 6ytb-oi", "foobar")]
    [InlineData(" MZXW6YTBOI== ", "foobar")]
    public void FromBase32_ReadsStandardBase32(string base32, string expected)
    {
        var key = TotpKey.FromBase32(base32);

        Assert.Equal(TotpKey.FromAccountSecretKey(expected), key);
        Assert.Equal(base32.ToUpperInvariant().Replace(" ", "").Replace("-", "").TrimEnd('='), key.ToBase32());
    }

    [Fact]
    public void FromBase32_AcceptsTheWholeAlphabetInLowerCase()
    {
        const string alphabet = "ABCDEFGHIJKLMNOPQRSTUVWXYZ234567";

        Assert.Equal(alphabet, TotpKey.FromBase32(alphabet.ToLowerInvariant()).ToBase32());
    }

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    [InlineData("====")]
    [InlineData("M")]         // 1, 3 and 6 characters cannot be whole bytes
    [InlineData("MZX")]
    [InlineData("MZXW6Y")]
    [InlineData("MZXW6YT0")]  // 0, 1, 8 and 9 are not in the alphabet
    [InlineData("MZXW6YT1")]
    [InlineData("MY==MY==")]
    [InlineData("MZXW6YTı")]  // dotless i
    public void FromBase32_RejectsInvalidText_WithoutRepeatingIt(string base32)
    {
        Assert.False(TotpKey.TryFromBase32(base32, out _));
        Assert.Equal("The key is not valid Base32.", Assert.Throws<FormatException>(() => TotpKey.FromBase32(base32)).Message);
    }

    [Fact]
    public void FromBase32_Null()
    {
        Assert.False(TotpKey.TryFromBase32(null, out _));
        Assert.Throws<ArgumentNullException>("base32", () => TotpKey.FromBase32(null));
    }

    [Theory]
    [InlineData(16)]
    [InlineData(20)]
    [InlineData(33)]
    [InlineData(64)]
    public void Generate_IsRandom_AndSurvivesBeingStored(int byteLength)
    {
        var keys = Enumerable.Range(0, 200).Select(_ => TotpKey.Generate(byteLength)).ToList();

        Assert.Equal(200, keys.Distinct().Count());
        Assert.All(keys, key =>
        {
            Assert.Equal((byteLength * 8 + 4) / 5, key.ToBase32().Length);
            Assert.Equal(key, TotpKey.FromBase32(key.ToBase32()));
        });
    }

    [Fact]
    public void Generate_DefaultsTo160Bits_AndRejectsFewerThan128()
    {
        Assert.Equal(32, TotpKey.Generate().ToBase32().Length);
        Assert.Throws<ArgumentOutOfRangeException>(() => TotpKey.Generate(15));
    }

    // The migration promise: converting a stored secret must not change anything the user's app relies on.
    [Theory]
    [MemberData(nameof(PublishedBehaviourTests.Secrets), MemberType = typeof(PublishedBehaviourTests))]
    public void FromAccountSecretKey_KeepsTheSameCodesAndSetupKey(string secret)
    {
        var stored = TotpKey.FromAccountSecretKey(secret).ToBase32();
        var key = TotpKey.FromBase32(stored);

        Assert.Equal(new TotpSetupGenerator(_qrCodes).Generate("My App", "jane", secret).ManualSetupKey, stored);
        Assert.Equal(_generator.GenerateCode(secret), _generator.GenerateCode(key));
        foreach (var step in new long[] { 0, 1, 41152263, 666666666 })
            Assert.Equal(_generator.Generate(secret, step), _generator.Generate(key, step));
    }

    [Fact]
    public void FromAccountSecretKey_RejectsNullAndEmpty()
    {
        Assert.Throws<ArgumentNullException>(() => TotpKey.FromAccountSecretKey(null));
        Assert.Throws<ArgumentException>(() => TotpKey.FromAccountSecretKey(""));
    }

    [Fact]
    public void AccountSecretKeyThatLooksLikeBase32_IsNotDecoded()
    {
        // The two kinds of stored text can look alike, so the string methods must never start guessing.
        Assert.NotEqual(_generator.GenerateCode(_key), _generator.GenerateCode(RfcBase32));
        Assert.Equal("005924", _generator.GenerateCode(_key));
    }

    [Theory]
    [InlineData("005924", 60, true)]
    [InlineData(" 005 924 ", 0, true)]
    [InlineData("005925", 60, false)]
    [InlineData("5924", 60, false)]
    [InlineData("", 60, false)]
    [InlineData(null, 60, false)]
    public void Validate_ChecksTextCodes_ForBothKindsOfSecret(string code, int tolerance, bool expected)
    {
        var step = expected ? _generator.GetCurrentTimeStep() : -1;

        Assert.Equal(expected, _validator.Validate(_key, code, tolerance));
        Assert.Equal(expected, _validator.TryValidate(_key, code, out var keyStep, tolerance));
        Assert.Equal(step, keyStep);
        Assert.Equal(expected, _validator.TryValidate(RfcSecret, code, out var secretStep, tolerance));
        Assert.Equal(step, secretStep);
    }

    [Theory]
    [MemberData(nameof(PublishedBehaviourTests.Tolerances), MemberType = typeof(PublishedBehaviourTests))]
    public void Validate_AcceptsTheSameWindowsAsTheStringMethods(int seconds)
    {
        var now = _generator.GetCurrentTimeStep();
        for (var step = now - 6; step <= now + 6; step++)
        {
            var code = _generator.Generate(_key, step);
            var expected = _validator.TryValidate(RfcSecret, code, out var expectedStep, seconds);

            Assert.Equal(expected, _validator.TryValidate(_key, code.ToString("D6"), out var actualStep, seconds));
            Assert.Equal(expectedStep, actualStep);
            Assert.Equal(expected, _validator.TryValidate(RfcSecret, code.ToString("D6"), out _, seconds));
        }
    }

    [Fact]
    public void TryValidate_TextCode_WithNullSecret_Throws()
    {
        Assert.Throws<ArgumentNullException>("accountSecretKey", () => _validator.TryValidate(null, "not a code", out _));
    }

    [Fact]
    public void Setup_FromKey_PutsTheIssuerInTheLabel_AndKeepsSpaces()
    {
        var setup = new TotpSetupGenerator(_qrCodes).Generate("My App", "Zoë Müller", _key);

        Assert.Equal($"otpauth://totp/My%20App:Zo%C3%AB%20M%C3%BCller?secret={RfcBase32}&issuer=My%20App", setup.SetupUri);
        Assert.Equal(RfcBase32, setup.ManualSetupKey);
        Assert.Equal((setup.SetupUri, 300, 300), _qrCodes.Last);
        Assert.Equal(new byte[] { 1 }, setup.QrCodeImageBytes);
    }

    [Fact]
    public void Setup_FromKey_HonoursTheOptions()
    {
        var options = new TotpSetupOptions { QrCodeWidth = 200, QrCodeHeight = 400, IncludeIssuerInLabel = false };

        var setup = new TotpSetupGenerator(_qrCodes).Generate("TACS: UAT", "jane:doe", _key, options);

        Assert.Equal($"otpauth://totp/jane%3Adoe?secret={RfcBase32}&issuer=TACS%3A%20UAT", setup.SetupUri);
        Assert.Equal((setup.SetupUri, 200, 400), _qrCodes.Last);
    }

    [Fact]
    public void Setup_FromKey_ScansFromTheRealQrCode()
    {
        var setup = new TotpSetupGenerator().Generate("My App", "jane@example.com", _key);

        Assert.Equal(setup.SetupUri, QrCodeRoundTripTests.DecodeWithZXing(setup.QrCodeImageBytes));
    }

    [Fact]
    public void Setup_FromString_AlsoExposesTheLink()
    {
        var setup = new TotpSetupGenerator(_qrCodes).Generate("My App", "Jane Doe", RfcSecret);

        Assert.Equal($"otpauth://totp/JaneDoe?secret={RfcBase32}&issuer=My%20App", setup.SetupUri);
        Assert.Equal(_qrCodes.Last.Content, setup.SetupUri);
    }

    [Fact]
    public void ToSetupUri_ChecksItsArguments()
    {
        Assert.Throws<ArgumentNullException>("issuer", () => _key.ToSetupUri(null, "jane"));
        Assert.Throws<ArgumentNullException>("accountIdentity", () => _key.ToSetupUri("My App", null));
        Assert.Throws<ArgumentException>("issuer", () => _key.ToSetupUri("TACS: UAT", "jane"));
    }

    [Fact]
    public void EmptyKey_IsRejectedEverywhere()
    {
        Assert.Contains("empty", Assert.Throws<InvalidOperationException>(() => default(TotpKey).ToBase32()).Message);
        Assert.Throws<InvalidOperationException>(() => _generator.GenerateCode(default(TotpKey)));
        Assert.Throws<InvalidOperationException>(() => _validator.Validate(default(TotpKey), "not a code"));
        Assert.Throws<InvalidOperationException>(() => new TotpSetupGenerator(_qrCodes).Generate("My App", "jane", default(TotpKey)));
    }

    [Fact]
    public void Equality_ComparesTheKey_AndToStringHidesIt()
    {
        var same = TotpKey.FromAccountSecretKey(RfcSecret);
        var other = TotpKey.Generate();

        Assert.True(_key == same && !(_key != same) && _key.Equals((object)same));
        Assert.Equal(_key.GetHashCode(), same.GetHashCode());
        Assert.NotEqual(_key.GetHashCode(), other.GetHashCode());
        Assert.True(_key != other && !(_key == other) && !_key.Equals("text"));
        Assert.Equal("TotpKey", $"{_key}");
    }

    private sealed class CapturingQrCodeGenerator : IQrCodeGenerator
    {
        public (string Content, int Width, int Height) Last { get; private set; }

        public byte[] Generate(string content, int width = 300, int height = 300)
        {
            Last = (content, width, height);
            return [1];
        }
    }
}

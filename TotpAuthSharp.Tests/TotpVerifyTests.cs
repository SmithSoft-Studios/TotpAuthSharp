using System;
using TotpAuthSharp.Interface;
using TotpAuthSharp.Models;
using TotpAuthSharp.Tests.Helper;
using Xunit;

namespace TotpAuthSharp.Tests;

public class TotpVerifyTests
{
    private const string Code = "005924"; // RFC 6238 code at this instant
    private static readonly TotpKey Key = TotpKey.FromBase32("GEZDGNBVGY3TQOJQGEZDGNBVGY3TQOJQ");

    private readonly FixedTimeProvider _clock = FixedTimeProvider.AtUnixSeconds(1234567890);
    private readonly TotpGenerator _generator;
    private readonly TotpValidator _validator;
    private readonly long _now;

    public TotpVerifyTests()
    {
        _generator = new TotpGenerator(_clock);
        _validator = new TotpValidator(_generator);
        _now = _generator.GetCurrentTimeStep();
    }

    [Theory]
    [InlineData(null, TotpStatus.Valid)]
    [InlineData(-1L, TotpStatus.Valid)]      // "none" as the 3.x samples store it
    [InlineData(41152262L, TotpStatus.Valid)] // the step before
    [InlineData(41152263L, TotpStatus.AlreadyUsed)]
    [InlineData(41152264L, TotpStatus.AlreadyUsed)] // a newer code has been used
    public void Verify_CorrectCode_DependsOnTheLastUsedTimeStep(long? lastUsedTimeStep, TotpStatus expected)
    {
        var result = _validator.Verify(Key, "005 924", lastUsedTimeStep);

        Assert.Equal(expected, result.Status);
        Assert.Equal(expected == TotpStatus.Valid, result.IsValid);
        Assert.Equal(_now, result.TimeStep);
    }

    [Theory]
    [InlineData("005925")]
    [InlineData("5924")]
    [InlineData("")]
    [InlineData(null)]
    public void Verify_WrongCode_IsInvalid(string code)
    {
        var result = _validator.Verify(Key, code, null);

        Assert.Equal((TotpStatus.Invalid, false, -1L), (result.Status, result.IsValid, result.TimeStep));
    }

    [Fact]
    public void Verify_UsesTheTolerance()
    {
        _clock.UtcNow = _clock.UtcNow.AddSeconds(60);

        Assert.True(_validator.Verify(Key, Code, null).IsValid);
        Assert.False(_validator.Verify(Key, Code, null, 30).IsValid);
    }

    [Fact]
    public void Verify_SignInSequence()
    {
        long? lastUsed = null;

        bool SignIn(string code)
        {
            var result = _validator.Verify(Key, code, lastUsed);
            if (result.IsValid)
                lastUsed = result.TimeStep;
            return result.IsValid;
        }

        var previous = _generator.Generate(Key, _now - 1).ToString("D6");
        Assert.True(SignIn(Code));
        Assert.False(SignIn(Code));
        Assert.False(SignIn(previous)); // still in tolerance, but older than the one just used
        _clock.UtcNow = _clock.UtcNow.AddSeconds(30);
        Assert.True(SignIn(_generator.GenerateCode(Key)));
    }

    [Fact]
    public void Verify_EmptyKey_Throws()
    {
        Assert.Throws<InvalidOperationException>(() => _validator.Verify(default, Code, null));
    }

    [Theory]
    [InlineData("000042", null, TotpStatus.Valid)]
    [InlineData("000042", 7L, TotpStatus.AlreadyUsed)]
    [InlineData("000043", null, TotpStatus.Invalid)]
    public void ValidatorWrittenFor31_GetsVerify(string code, long? lastUsedTimeStep, TotpStatus expected)
    {
        ITotpValidator validator = new ValidatorWrittenFor31();

        var result = validator.Verify(Key, code, lastUsedTimeStep);

        Assert.Equal(expected, result.Status);
        Assert.Equal(expected == TotpStatus.Invalid ? -1 : 7, result.TimeStep);
    }

    [Fact]
    public void Result_DefaultsToInvalid_AndHidesTheTimeStepOfAnInvalidCode()
    {
        Assert.Equal((TotpStatus.Invalid, false, -1L), (default(TotpResult).Status, default(TotpResult).IsValid, default(TotpResult).TimeStep));
        Assert.Equal(-1, new TotpResult(TotpStatus.Invalid, 5).TimeStep);
    }

    // Only the members that existed in 3.1. Do not add members here to make a build pass.
    private sealed class ValidatorWrittenFor31 : ITotpValidator
    {
        public bool Validate(string accountSecretKey, int clientTotp, int timeToleranceInSeconds = 60) => false;

        public bool TryValidate(TotpKey key, string clientTotp, out long matchedTimeStep, int timeToleranceInSeconds = 60)
        {
            matchedTimeStep = clientTotp == "000042" ? 7 : -1;
            return clientTotp == "000042";
        }
    }
}

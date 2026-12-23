using System;
using System.Collections.Generic;
using TotpAuthSharp.Interface;
using Xunit;

namespace TotpAuthSharp.Tests;

/// <summary>
///     Apps can supply their own <see cref="ITotpGenerator" /> or <see cref="ITotpValidator" />. These tests cover
///     current implementations and ones written for 2.x, which have none of the members added in 3.0. If a new
///     interface member has no default implementation, the 2.x classes below stop compiling.
/// </summary>
public class CustomImplementationTests
{
    private const string Secret = "secret";
    private const long CurrentStep = 1000;

    private readonly TotpValidator _validator = new(new CustomGenerator());
    private readonly TotpValidator _validatorFor2x = new(new GeneratorWrittenFor2x(42, 42, 7));

    [Theory]
    [InlineData(42, true)] // listed twice: a repeated code must not cancel itself out
    [InlineData(7, true)]
    [InlineData(8, false)]
    public void Validate_ChecksEveryCodeFromTheCustomGenerator(int code, bool expected)
    {
        Assert.Equal(expected, _validatorFor2x.Validate(Secret, code));
    }

    [Theory]
    [InlineData("000 042", true)]
    [InlineData("000008", false)]
    [InlineData("42", false)]
    public void Validate_TextCode_WorksWithACustomGenerator(string code, bool expected)
    {
        Assert.Equal(expected, _validatorFor2x.Validate(Secret, code));
    }

    [Fact]
    public void Validate_NullTextCode_IsNotTreatedAsZero()
    {
        var validator = new TotpValidator(new GeneratorWrittenFor2x(0));

        Assert.True(validator.Validate(Secret, "000000"));
        Assert.False(validator.Validate(Secret, null));
    }

    [Fact]
    public void Validate_PassesTheToleranceToTheCustomGenerator()
    {
        var generator = new GeneratorWrittenFor2x(42);

        new TotpValidator(generator).Validate(Secret, 42, 45);

        Assert.Equal(TimeSpan.FromSeconds(45), generator.LastTolerance);
    }

    [Theory]
    [InlineData(-3, false)]
    [InlineData(-2, true)]
    [InlineData(-1, true)]
    [InlineData(0, true)]
    [InlineData(1, true)]
    [InlineData(2, true)]
    [InlineData(3, false)]
    public void TryValidate_WithACustomGenerator_ReportsTheMatchedTimeStep(int offset, bool expected)
    {
        var step = CurrentStep + offset;

        Assert.Equal(expected, _validator.TryValidate(Secret, CustomGenerator.CodeFor(step), out var matchedTimeStep));
        Assert.Equal(expected ? step : -1, matchedTimeStep);
    }

    [Fact]
    public void NullSecret_WithACustomGenerator_ThrowsArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>("accountSecretKey", () => _validator.Validate(null, 42));
        Assert.Throws<ArgumentNullException>("accountSecretKey", () => _validator.Validate(null, "000042"));
        Assert.Throws<ArgumentNullException>("accountSecretKey", () => _validator.TryValidate(null, 42, out _));
    }

    [Fact]
    public void GeneratorWrittenFor2x_GetsGenerateCode_AndAClearErrorForTimeSteps()
    {
        ITotpGenerator generator = new GeneratorWrittenFor2x(42);

        Assert.Equal("000042", generator.GenerateCode(Secret));
        Assert.Contains(nameof(GeneratorWrittenFor2x),
            Assert.Throws<NotSupportedException>(() => generator.Generate(Secret, CurrentStep)).Message);
        Assert.Contains(nameof(GeneratorWrittenFor2x),
            Assert.Throws<NotSupportedException>(() => generator.GetCurrentTimeStep()).Message);
        Assert.Throws<NotSupportedException>(() => _validatorFor2x.TryValidate(Secret, 42, out _));
    }

    [Theory]
    [InlineData("000 042", true)]
    [InlineData("000043", false)]
    [InlineData("42", false)]
    [InlineData(null, false)]
    public void ValidatorWrittenFor2x_GetsTextCodes(string code, bool expected)
    {
        ITotpValidator validator = new ValidatorWrittenFor2x();

        Assert.Equal(expected, validator.Validate(Secret, code));
    }

    [Fact]
    public void ValidatorWrittenFor2x_GetsAClearErrorForTryValidate()
    {
        ITotpValidator validator = new ValidatorWrittenFor2x();

        var exception = Assert.Throws<NotSupportedException>(() => validator.TryValidate(Secret, 42, out _));

        Assert.Contains(nameof(ValidatorWrittenFor2x), exception.Message);
    }

    [Fact]
    public void ImplementationsWithoutTotpKey_GetAClearError()
    {
        var key = TotpKey.Generate();
        ITotpGenerator generator = new GeneratorWrittenFor2x(42);
        ITotpValidator validator = new ValidatorWrittenFor2x();
        ITotpSetupGenerator setupGenerator = new SetupGeneratorWrittenFor2x();

        Assert.Contains(nameof(GeneratorWrittenFor2x), Assert.Throws<NotSupportedException>(() => generator.Generate(key, 1)).Message);
        Assert.Throws<NotSupportedException>(() => generator.GenerateCode(key));
        Assert.Contains(nameof(ValidatorWrittenFor2x), Assert.Throws<NotSupportedException>(() => validator.Validate(key, "000042")).Message);
        Assert.Contains(nameof(SetupGeneratorWrittenFor2x),
            Assert.Throws<NotSupportedException>(() => setupGenerator.Generate("My App", "jane", key)).Message);
        Assert.Null(setupGenerator.Generate("My App", "jane", Secret).SetupUri);
    }

    [Fact]
    public void ValidatorWrittenFor30_GetsTextCodesWithTheTimeStep()
    {
        ITotpValidator validator = new ValidatorWrittenFor30();

        Assert.True(validator.TryValidate(Secret, "000 042", out var matchedTimeStep));
        Assert.Equal(CurrentStep, matchedTimeStep);
        Assert.False(validator.TryValidate(Secret, "42", out matchedTimeStep));
        Assert.Equal(-1, matchedTimeStep);
    }

    [Fact]
    public void GeneratorWithTotpKeySupport_GetsGenerateCode_AndWorksWithTheValidator()
    {
        var key = TotpKey.Generate();
        ITotpGenerator generator = new GeneratorWithTotpKey();

        Assert.Equal("001005", generator.GenerateCode(key));
        Assert.True(new TotpValidator(generator).TryValidate(key, "001003", out var matchedTimeStep));
        Assert.Equal(CurrentStep - 2, matchedTimeStep);
    }

    private sealed class GeneratorWithTotpKey : ITotpGenerator
    {
        public int Generate(string accountSecretKey) => throw new InvalidOperationException();

        public IEnumerable<int> GetValidTotps(string accountSecretKey, TimeSpan timeTolerance) => throw new InvalidOperationException();

        public int Generate(TotpKey key, long timeStep) => CustomGenerator.CodeFor(timeStep);

        public long GetCurrentTimeStep() => CurrentStep;
    }

    // Only the members that existed in 3.0. Do not add members here to make a build pass.
    private sealed class ValidatorWrittenFor30 : ITotpValidator
    {
        public bool Validate(string accountSecretKey, int clientTotp, int timeToleranceInSeconds = 60) => clientTotp == 42;

        public bool TryValidate(string accountSecretKey, int clientTotp, out long matchedTimeStep, int timeToleranceInSeconds = 60)
        {
            matchedTimeStep = clientTotp == 42 ? CurrentStep : -1;
            return clientTotp == 42;
        }
    }

    // Only the members that existed in 2.x. Do not add members here to make a build pass.
    private sealed class SetupGeneratorWrittenFor2x : ITotpSetupGenerator
    {
        public ITotpSetup Generate(string issuer, string accountIdentity, string accountSecretKey, int qrCodeWidth = 300, int qrCodeHeight = 300) =>
            new SetupWrittenFor2x();
    }

    private sealed class SetupWrittenFor2x : ITotpSetup
    {
        public string QrCodeImage => "";

        public byte[] QrCodeImageBytes => [];

        public string ManualSetupKey => "";
    }

    // Implements every member, with an easily predicted code for each time step.
    private sealed class CustomGenerator : ITotpGenerator
    {
        public static int CodeFor(long timeStep) => (int)timeStep + 5;

        public int Generate(string accountSecretKey) => CodeFor(CurrentStep);

        public int Generate(string accountSecretKey, long timeStep) => CodeFor(timeStep);

        public long GetCurrentTimeStep() => CurrentStep;

        public IEnumerable<int> GetValidTotps(string accountSecretKey, TimeSpan timeTolerance) => [CodeFor(CurrentStep)];
    }

    // Only the members that existed in 2.x. Do not add members here to make a build pass.
    private sealed class GeneratorWrittenFor2x(params int[] codes) : ITotpGenerator
    {
        public TimeSpan LastTolerance { get; private set; }

        public int Generate(string accountSecretKey) => codes[0];

        public IEnumerable<int> GetValidTotps(string accountSecretKey, TimeSpan timeTolerance)
        {
            LastTolerance = timeTolerance;
            return codes;
        }
    }

    // Only the member that existed in 2.x. Do not add members here to make a build pass.
    private sealed class ValidatorWrittenFor2x : ITotpValidator
    {
        public bool Validate(string accountSecretKey, int clientTotp, int timeToleranceInSeconds = 60) => clientTotp == 42;
    }
}

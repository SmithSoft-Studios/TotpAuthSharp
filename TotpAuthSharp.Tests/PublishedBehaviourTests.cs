using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using TotpAuthSharp.Interface;
using TotpAuthSharp.Tests.Helper;
using Xunit;

namespace TotpAuthSharp.Tests;

/// <summary>
///     Compares this build with results recorded from the TotpAuthSharp 3.0.0 package on nuget.org. The codes,
///     setup keys and setup links were also identical in 2.1.0.
///     A failure means users who have already enrolled could be locked out, or existing apps would behave
///     differently. Fix the code, not the recorded file: new behaviour belongs in new members.
/// </summary>
public class PublishedBehaviourTests
{
    private const string Secret = "12345678901234567890";

    private static readonly Recording Published = JsonSerializer.Deserialize<Recording>(
        File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Golden", "published-behaviour.json")),
        new JsonSerializerOptions(JsonSerializerDefaults.Web));

    public static TheoryData<string> Secrets() => new(Published.Enrolments.Select(e => e.Secret));

    public static TheoryData<int> Tolerances() => new(Published.Tolerances.Select(t => t.Seconds));

    public static TheoryData<string, string, string> Labels()
    {
        var data = new TheoryData<string, string, string>();
        foreach (var label in Published.Labels)
            data.Add(label.Issuer, label.Account, label.SetupUri);
        return data;
    }

    [Theory]
    [MemberData(nameof(Secrets))]
    public void ExistingSecret_StillProducesTheSameCodes(string secret)
    {
        var enrolment = Published.Enrolments.Single(e => e.Secret == secret);
        Assert.NotEmpty(enrolment.Codes);

        Assert.All(enrolment.Codes, expected =>
        {
            var clock = FixedTimeProvider.AtUnixSeconds(expected.TimeStep * 30);
            var generator = new TotpGenerator(clock);

            Assert.Equal(expected.Code, generator.GenerateCode(secret));
            Assert.Equal(int.Parse(expected.Code), generator.Generate(secret, expected.TimeStep));
            Assert.True(new TotpValidator(generator).Validate(secret, expected.Code, 0));
        });
    }

    [Theory]
    [MemberData(nameof(Secrets))]
    public void ExistingSecret_StillProducesTheSameSetup(string secret)
    {
        var enrolment = Published.Enrolments.Single(e => e.Secret == secret);
        var qrCodes = new RecordingQrCodeGenerator();

        var setup = new TotpSetupGenerator(qrCodes).Generate("TACS UAT", "Jane Doe", secret);

        Assert.Equal(enrolment.ManualSetupKey, setup.ManualSetupKey);
        Assert.Equal(enrolment.SetupUri, qrCodes.Content);
    }

    [Theory]
    [MemberData(nameof(Labels))]
    public void IssuerAndAccount_StillProduceTheSameSetupUri(string issuer, string account, string expected)
    {
        var qrCodes = new RecordingQrCodeGenerator();

        new TotpSetupGenerator(qrCodes).Generate(issuer, account, "secret");

        Assert.Equal(expected, qrCodes.Content);
    }

    [Theory]
    [MemberData(nameof(Tolerances))]
    public void Tolerance_StillAcceptsTheSameWindows(int seconds)
    {
        var generator = new TotpGenerator(FixedTimeProvider.AtUnixSeconds(1234567890));
        var validator = new TotpValidator(generator);
        var now = generator.GetCurrentTimeStep();

        var accepted = Enumerable.Range(-6, 13)
            .Where(offset => validator.Validate(Secret, generator.Generate(Secret, now + offset), seconds));

        Assert.Equal(Published.Tolerances.Single(t => t.Seconds == seconds).AcceptedOffsets, accepted);
    }

    private sealed class RecordingQrCodeGenerator : IQrCodeGenerator
    {
        public string Content { get; private set; }

        public byte[] Generate(string content, int width = 300, int height = 300)
        {
            Content = content;
            return [1];
        }
    }

    private sealed record Recording(List<Enrolment> Enrolments, List<Label> Labels, List<Tolerance> Tolerances);

    private sealed record Enrolment(string Secret, string ManualSetupKey, string SetupUri, List<TimedCode> Codes);

    private sealed record TimedCode(long TimeStep, string Code);

    private sealed record Label(string Issuer, string Account, string SetupUri);

    private sealed record Tolerance(int Seconds, List<int> AcceptedOffsets);
}

using System;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using TotpAuthSharp.Helper;
using TotpAuthSharp.Interface;
using TotpAuthSharp.Tests.Helper;
using Xunit;

namespace TotpAuthSharp.Tests;

public class AddTotpAuthTests
{
    private static readonly ServiceProviderOptions Strict = new() { ValidateOnBuild = true, ValidateScopes = true };

    [Fact]
    public void RegistersWorkingSingletons()
    {
        using var provider = new ServiceCollection().AddTotpAuth().BuildServiceProvider(Strict);
        var key = TotpKey.Generate();

        var code = provider.GetRequiredService<ITotpGenerator>().GenerateCode(key);

        Assert.True(provider.GetRequiredService<ITotpValidator>().Verify(key, code, null).IsValid);
        Assert.NotEmpty(provider.GetRequiredService<ITotpSetupGenerator>().Generate("My App", "jane", key).QrCodeImageBytes);
        Assert.IsType<SkiaQrCodeGenerator>(provider.GetRequiredService<IQrCodeGenerator>());
        Assert.Same(provider.GetRequiredService<ITotpValidator>(), provider.GetRequiredService<ITotpValidator>());
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void YourOwnServicesWin_WhicheverOrderTheyAreRegisteredIn(bool before)
    {
        var generator = Mock.Of<ITotpGenerator>();
        var validator = Mock.Of<ITotpValidator>();
        var setupGenerator = Mock.Of<ITotpSetupGenerator>();
        var services = new ServiceCollection();

        if (!before) services.AddTotpAuth();
        services.AddSingleton(generator).AddSingleton(validator).AddSingleton(setupGenerator)
            .AddSingleton<IQrCodeGenerator, ZXingQrCodeGenerator>();
        if (before) services.AddTotpAuth();

        using var provider = services.BuildServiceProvider(Strict);
        Assert.Same(generator, provider.GetRequiredService<ITotpGenerator>());
        Assert.Same(validator, provider.GetRequiredService<ITotpValidator>());
        Assert.Same(setupGenerator, provider.GetRequiredService<ITotpSetupGenerator>());
        Assert.IsType<ZXingQrCodeGenerator>(provider.GetRequiredService<IQrCodeGenerator>());
    }

    [Fact]
    public void UsesYourQrCodeGeneratorAndClock()
    {
        var qrCodes = new Mock<IQrCodeGenerator>();
        qrCodes.Setup(q => q.Generate(It.IsAny<string>(), It.IsAny<int>(), It.IsAny<int>())).Returns([7]);
        using var provider = new ServiceCollection()
            .AddSingleton(qrCodes.Object)
            .AddSingleton<TimeProvider>(FixedTimeProvider.AtUnixSeconds(1234567890))
            .AddTotpAuth()
            .BuildServiceProvider(Strict);

        var key = TotpKey.FromAccountSecretKey("12345678901234567890");
        Assert.Equal("005924", provider.GetRequiredService<ITotpGenerator>().GenerateCode(key));
        Assert.Equal(new byte[] { 7 }, provider.GetRequiredService<ITotpSetupGenerator>().Generate("My App", "jane", key).QrCodeImageBytes);
    }

    [Fact]
    public void CallingItTwiceAddsNothing_AndNullThrows()
    {
        var services = new ServiceCollection().AddTotpAuth();
        var count = services.Count;

        Assert.Equal(count, services.AddTotpAuth().Count);
        Assert.Throws<ArgumentNullException>("services", () => ((IServiceCollection)null).AddTotpAuth());
    }
}

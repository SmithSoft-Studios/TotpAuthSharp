using Microsoft.Extensions.DependencyInjection.Extensions;
using TotpAuthSharp;
using TotpAuthSharp.Helper;
using TotpAuthSharp.Interface;

// The usual namespace for these methods, so AddTotpAuth appears without an extra using.
namespace Microsoft.Extensions.DependencyInjection;

/// <summary>
///     Registers TotpAuthSharp with dependency injection.
/// </summary>
public static class TotpServiceCollectionExtensions
{
    /// <summary>
    ///     Registers <see cref="ITotpGenerator" />, <see cref="ITotpValidator" />, <see cref="IQrCodeGenerator" /> and
    ///     <see cref="ITotpSetupGenerator" /> as singletons. Services you have already registered are kept, and a
    ///     registered <see cref="System.TimeProvider" /> is used as the clock.
    /// </summary>
    /// <returns>The same collection, so calls can be chained.</returns>
    public static IServiceCollection AddTotpAuth(this IServiceCollection services)
    {
        Guard.NotNull(services);
        services.TryAddSingleton<ITotpGenerator, TotpGenerator>();
        services.TryAddSingleton<ITotpValidator, TotpValidator>();
        services.TryAddSingleton<IQrCodeGenerator, SkiaQrCodeGenerator>();
        services.TryAddSingleton<ITotpSetupGenerator, TotpSetupGenerator>();
        return services;
    }
}

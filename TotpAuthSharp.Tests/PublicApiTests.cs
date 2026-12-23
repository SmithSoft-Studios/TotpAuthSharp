using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using Xunit;

namespace TotpAuthSharp.Tests;

/// <summary>
///     Holds the public API to the rules in CONTRIBUTING.md. Published names are permanent, so every change to them
///     has to show up in a review.
/// </summary>
public class PublicApiTests
{
    private const BindingFlags Declared =
        BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly;

    private static readonly Type[] PublicTypes = typeof(TotpKey).Assembly.GetExportedTypes();

    // Members from before interfaces had default implementations. This list must never grow.
    private static readonly string[] MembersWithoutADefault =
    [
        "IQrCodeDownloader.Download", "IQrCodeGenerator.Generate", "IQrCodeImage.get_Bytes", "IQrCodeImage.get_DataUri",
        "ITotpGenerator.Generate", "ITotpGenerator.GetValidTotps", "ITotpSetup.get_ManualSetupKey",
        "ITotpSetup.get_QrCodeImage", "ITotpSetup.get_QrCodeImageBytes", "ITotpSetupGenerator.Generate",
        "ITotpValidator.Validate"
    ];

    [Fact]
    public void PublicApi_MatchesTheRecordedList()
    {
        var actual = string.Join("\n", PublicTypes.OrderBy(t => t.FullName, StringComparer.Ordinal).SelectMany(Describe)) + "\n";
        var recorded = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Golden", "public-api.txt")).ReplaceLineEndings("\n");
        var actualPath = Path.Combine(AppContext.BaseDirectory, "public-api.actual.txt");
        if (actual != recorded)
            File.WriteAllText(actualPath, actual);

        Assert.True(actual == recorded,
            $"The public API has changed. If every change is an intended addition that follows CONTRIBUTING.md, copy {actualPath} over TotpAuthSharp.Tests/Golden/public-api.txt.\n"
            + string.Join("\n", recorded.Split('\n').Except(actual.Split('\n')).Select(l => "- " + l.Trim())
                .Concat(actual.Split('\n').Except(recorded.Split('\n')).Select(l => "+ " + l.Trim()))));
    }

    [Fact]
    public void NewInterfaceMembers_HaveADefaultImplementation()
    {
        var required = PublicTypes.Where(t => t.IsInterface)
            .SelectMany(t => t.GetMethods(Declared).Where(m => m.IsAbstract).Select(m => $"{t.Name}.{m.Name}"))
            .Order(StringComparer.Ordinal);

        Assert.Equal(MembersWithoutADefault.Order(StringComparer.Ordinal), required);
    }

    [Fact]
    public void Types_AreInTheExpectedNamespaces()
    {
        string[] namespaces = ["TotpAuthSharp", "TotpAuthSharp.Helper", "TotpAuthSharp.Interface", "TotpAuthSharp.Models"];

        Assert.All(PublicTypes, type =>
        {
            if (type.IsDefined(typeof(ExtensionAttribute)))
                Assert.EndsWith("Extensions", type.Name);
            else
                Assert.Contains(type.Namespace, namespaces);

            if (type.IsInterface)
                Assert.Equal("TotpAuthSharp.Interface", type.Namespace);
        });
    }

    [Fact]
    public void Methods_FollowTheNamingRules()
    {
        var methods = PublicTypes.SelectMany(PublicMethods).ToList();

        Assert.All(methods.Where(m => m.Name.StartsWith("Try")), m =>
        {
            Assert.Equal(typeof(bool), m.ReturnType);
            Assert.Contains(m.GetParameters(), p => p.IsOut);
        });
        Assert.All(methods.Where(m => m.GetParameters().Any(p => p.IsOut)), m => Assert.StartsWith("Try", m.Name));
        Assert.All(methods.Where(m => typeof(System.Threading.Tasks.Task).IsAssignableFrom(m.ReturnType)), m => Assert.EndsWith("Async", m.Name));
        Assert.All(methods.Where(m => m.DeclaringType != typeof(TotpKey)).SelectMany(m => m.GetParameters()), p =>
        {
            if (p.ParameterType == typeof(TotpKey))
                Assert.Equal("key", p.Name);
            if (p.Name!.Contains("tolerance", StringComparison.OrdinalIgnoreCase) && p.ParameterType == typeof(int))
                Assert.Equal(("timeToleranceInSeconds", 60), (p.Name, p.DefaultValue));
        });
    }

    private static IEnumerable<MethodInfo> PublicMethods(Type type) =>
        type.GetMethods(Declared).Where(m => m.IsPublic && !m.IsDefined(typeof(CompilerGeneratedAttribute)));

    private static IEnumerable<string> Describe(Type type)
    {
        var kind = type.IsInterface ? "interface" : type.IsEnum ? "enum" : type.IsValueType ? "struct"
            : type is { IsAbstract: true, IsSealed: true } ? "static class" : type.IsSealed ? "sealed class" : "class";
        var bases = type.IsEnum ? [] : type.GetInterfaces().Select(Name).Order(StringComparer.Ordinal).ToArray();
        yield return $"{kind} {type.FullName}{(bases.Length > 0 ? " : " + string.Join(", ", bases) : "")}";

        var members = type.GetFields(Declared).Where(f => f.IsPublic && !f.IsSpecialName)
                .Select(f => f.IsLiteral ? $"const {Name(f.FieldType)} {f.Name} = {f.GetRawConstantValue()}" : $"{Name(f.FieldType)} {f.Name}")
            .Concat(type.GetConstructors(Declared).Where(c => c.IsPublic).Select(c => $"new({Parameters(c)})"))
            .Concat(type.GetProperties(Declared).Where(p => p.GetMethod is { IsPublic: true })
                .Select(p => $"{Static(p.GetMethod)}{Name(p.PropertyType)} {p.Name} {{ get;{(p.SetMethod is not { IsPublic: true } set ? "" : IsInit(set) ? " init;" : " set;")} }}"))
            .Concat(type.GetMethods(Declared).Where(m => m.IsPublic && (!m.IsSpecialName || m.Name.StartsWith("op_")))
                .Select(m => $"{Static(m)}{Name(m.ReturnType)} {m.Name}({Parameters(m)})"));
        foreach (var member in members.Order(StringComparer.Ordinal))
            yield return "    " + member;
    }

    private static string Static(MethodBase method) => method.IsStatic ? "static " : "";

    private static bool IsInit(MethodInfo setter) =>
        setter.ReturnParameter.GetRequiredCustomModifiers().Contains(typeof(IsExternalInit));

    private static string Parameters(MethodBase method) => string.Join(", ", method.GetParameters().Select(p =>
        $"{(p.IsOut ? "out " : "")}{Name(p.ParameterType)} {p.Name}{(p.HasDefaultValue ? $" = {p.DefaultValue ?? "null"}" : "")}"));

    private static string Name(Type type)
    {
        if (type.IsByRef)
            return Name(type.GetElementType());
        if (Nullable.GetUnderlyingType(type) is { } underlying)
            return Name(underlying) + "?";
        return type.IsGenericType
            ? $"{type.Name[..type.Name.IndexOf('`')]}<{string.Join(", ", type.GetGenericArguments().Select(Name))}>"
            : type.Name;
    }
}

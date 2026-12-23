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

    // The approved words. To use a new one, add it here and to CONTRIBUTING.md in the same pull request.
    private static readonly string[] TypeWords = ["Totp", "QrCode", "RecoveryCode"];

    private static readonly string[] MethodWords = ["Generate", "Get", "From", "To", "Hash", "Validate", "Verify", "Try", "Add"];

    private static readonly string[] ParameterNames =
    [
        "accountIdentity", "accountSecretKey", "base32", "byteLength", "bytes", "clientTotp", "code", "content", "count",
        "hashes", "height", "imageBytes", "includeIssuerInLabel", "issuer", "key", "lastUsedTimeStep", "manualSetupKey",
        "matchedHash", "matchedTimeStep", "options", "qrCodeGenerator", "qrCodeHeight", "qrCodeWidth", "services",
        "setupUri", "status", "timeProvider", "timeStep", "timeTolerance", "timeToleranceInSeconds", "totpGenerator", "width"
    ];

    // Published before the rules, so they stay. These lists must never grow.
    private static readonly string[] OlderTypes = ["HttpQrCodeDownloader", "IQrCodeDownloader"];

    private static readonly string[] MethodsTakingAnAccountSecretKey =
    [
        "ITotpGenerator.Generate", "ITotpGenerator.Generate", "ITotpGenerator.GenerateCode", "ITotpGenerator.GetValidTotps",
        "ITotpSetupGenerator.Generate", "ITotpValidator.TryValidate", "ITotpValidator.TryValidate",
        "ITotpValidator.Validate", "ITotpValidator.Validate", "TotpKey.FromAccountSecretKey"
    ];

    [Fact]
    public void TypeNames_UseTheApprovedWords()
    {
        Assert.All(PublicTypes, type => Assert.True(TypeWords.Any(type.Name.Contains),
            $"{type.Name} uses none of the approved words: {string.Join(", ", TypeWords)}."));
    }

    [Fact]
    public void MethodNames_StartWithAnApprovedWord()
    {
        Assert.All(RuledMethods(), m => Assert.True(MethodWords.Any(word => StartsWithWord(m.Name, word)),
            $"{m.DeclaringType!.Name}.{m.Name} does not start with an approved word: {string.Join(", ", MethodWords)}."));
    }

    [Fact]
    public void ParameterNames_AreApproved()
    {
        var parameters = RuledMethods().Cast<MethodBase>()
            .Concat(PublicTypes.Where(t => !OlderTypes.Contains(t.Name)).SelectMany(t => t.GetConstructors()))
            .SelectMany(m => m.GetParameters())
            .Where(p => p.Name != "qrCodeDownloader"); // the obsolete constructor

        Assert.All(parameters, p => Assert.True(ParameterNames.Contains(p.Name),
            $"{p.Member.DeclaringType!.Name}.{p.Member.Name} has a parameter called {p.Name}, which is not an approved name."));
    }

    [Fact]
    public void MethodWords_KeepTheirMeaning()
    {
        Assert.All(RuledMethods(), m =>
        {
            if (StartsWithWord(m.Name, "Validate"))
                Assert.Equal(typeof(bool), m.ReturnType);
            if (StartsWithWord(m.Name, "Verify"))
                Assert.EndsWith("Result", m.ReturnType.Name);
            if (StartsWithWord(m.Name, "From"))
                Assert.True(m.IsStatic && m.ReturnType == m.DeclaringType, $"{m.Name} must be static and return its own type.");
            if (StartsWithWord(m.Name, "To"))
                Assert.False(m.IsStatic, $"{m.Name} must convert the object it is called on.");
            if (StartsWithWord(m.Name, "Add"))
                Assert.True(m.IsDefined(typeof(ExtensionAttribute)), $"{m.Name} must be an extension method.");
        });
    }

    [Fact]
    public void NewMethods_TakeATotpKey_NotAString()
    {
        // Overrides in the default classes are the interface's responsibility.
        var actual = PublicTypes.Where(t => t.IsInterface || !t.GetInterfaces().Any(i => i.Name.StartsWith("ITotp")))
            .SelectMany(PublicMethods)
            .Where(m => m.GetParameters().Any(p => p.Name == "accountSecretKey"))
            .Select(m => $"{m.DeclaringType!.Name}.{m.Name}");

        Assert.Equal(MethodsTakingAnAccountSecretKey, actual.Order(StringComparer.Ordinal));
    }

    [Fact]
    public void OptionsResultsAndProperties_FollowTheRules()
    {
        Assert.All(PublicTypes.Where(t => t.Name.EndsWith("Options")), t =>
        {
            Assert.NotNull(t.GetConstructor([]));
            Assert.All(t.GetProperties(), p => Assert.True(p.SetMethod is { } set && IsInit(set), $"{t.Name}.{p.Name} must use init."));
        });
        Assert.All(PublicTypes.Where(t => t.Name.EndsWith("Result")), t =>
        {
            Assert.True(t.IsValueType, $"{t.Name} must be a struct, so a missing result means not accepted.");
            Assert.Equal(false, t.GetProperty("IsValid")?.GetValue(Activator.CreateInstance(t)));
        });
        Assert.All(PublicTypes.SelectMany(t => t.GetProperties()).Where(p => p.PropertyType == typeof(bool)),
            p => Assert.Matches("^(Is|Include)[A-Z]", p.Name));
    }

    [Fact]
    public void ApprovedWords_AreAllInTheStandard()
    {
        var standard = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "CONTRIBUTING.md"));

        Assert.All(MethodWords.Concat(ParameterNames).Concat(TypeWords), word => Assert.Contains($"`{word}", standard));
    }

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

    private static IEnumerable<MethodInfo> RuledMethods() => PublicTypes.Where(t => !OlderTypes.Contains(t.Name))
        .SelectMany(PublicMethods)
        .Where(m => !m.IsSpecialName && m.GetBaseDefinition().DeclaringType != typeof(object) && m.Name != nameof(Equals));

    private static bool StartsWithWord(string name, string word) =>
        name.StartsWith(word, StringComparison.Ordinal) && (name.Length == word.Length || !char.IsLower(name[word.Length]));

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

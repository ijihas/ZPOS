// Translates problem-detail titles and validation codes from embedded errors.{lang}.json files (spec 5.13).
using System.Collections.Frozen;
using System.Globalization;
using System.Reflection;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace PosSaas.Api.Localization;

public static partial class ErrorLocalizer
{
    public static readonly string[] SupportedCultures = ["en", "ar"];

    private static readonly FrozenDictionary<string, FrozenDictionary<string, string>> Messages =
        SupportedCultures.ToFrozenDictionary(c => c, Load);

    /// <summary>The message for <paramref name="code"/> in the current UI culture (English fallback), placeholders filled.</summary>
    public static string? Translate(string code, IReadOnlyDictionary<string, object?>? args = null)
    {
        var culture = CultureInfo.CurrentUICulture.TwoLetterISOLanguageName;
        var text = Messages.GetValueOrDefault(culture)?.GetValueOrDefault(code) ?? Messages["en"].GetValueOrDefault(code);
        return text is null || args is null ? text : Placeholder().Replace(text, m =>
            args.TryGetValue(m.Groups[1].Value, out var value) ? Convert.ToString(value, CultureInfo.CurrentCulture) ?? "" : m.Value);
    }

    public static IReadOnlyCollection<string> Codes(string culture) => Messages[culture].Keys;

    private static FrozenDictionary<string, string> Load(string culture)
    {
        var name = $"PosSaas.Api.Localization.errors.{culture}.json";
        using var stream = Assembly.GetExecutingAssembly().GetManifestResourceStream(name)
            ?? throw new InvalidOperationException($"Missing embedded resource {name}.");
        return JsonSerializer.Deserialize<Dictionary<string, string>>(stream)!.ToFrozenDictionary();
    }

    [GeneratedRegex(@"\{(\w+)\}")]
    private static partial Regex Placeholder();
}

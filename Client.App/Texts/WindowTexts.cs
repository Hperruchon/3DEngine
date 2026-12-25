using System.Collections.Concurrent;
using System.Globalization;
using System.Text.Json;

namespace Client.App;

// ADR-0800 (row P0.277, TASK-1603): the texts that the window shows, in the language of the person. Each language is one file of
// this folder, <language>.json, and the assembly holds it. WindowTextGateTests refuses a key that a file does not have.
internal sealed class WindowTexts
{
    private const string French = "fr";

    private static readonly ConcurrentDictionary<string, WindowTexts> Languages = new(StringComparer.Ordinal);

    private readonly Dictionary<string, string> _texts;

    private WindowTexts(Stream file)
    {
        using (file)
            _texts = JsonSerializer.Deserialize<Dictionary<string, string>>(file)!;
    }

    // True when the assembly has the file of the language.
    public static bool Has(string language) => typeof(WindowTexts).Assembly.GetManifestResourceInfo(Name(language)) is not null;

    // The texts of the language of the culture, or the French texts when the assembly has no file for it.
    public static WindowTexts Of(CultureInfo culture) => new(FileOf(culture.TwoLetterISOLanguageName) ?? FileOf(French)!);

    // The text of the key. A key with no text gives the key itself: a person then sees a word and not an empty control.
    public string Get(string key) => _texts.GetValueOrDefault(key, key);

    // Row P0.278 (TASK-1204): the text of the key in the language of the window, with the values in the places {0}, {1} and so on.
    // The code outside the window uses it. A command that runs on another thread keeps the language of the thread that started it.
    public static string Say(string key, params object?[] values)
        => string.Format(CultureInfo.CurrentUICulture, Languages.GetOrAdd(CultureInfo.CurrentUICulture.TwoLetterISOLanguageName, _ => Of(CultureInfo.CurrentUICulture)).Get(key), values);

    // A number of the design, which has a point, with the decimal sign of the language.
    public static string Number(string invariant) => invariant.Replace(".", CultureInfo.CurrentUICulture.NumberFormat.NumberDecimalSeparator, StringComparison.Ordinal);

    private static Stream? FileOf(string language) => typeof(WindowTexts).Assembly.GetManifestResourceStream(Name(language));

    private static string Name(string language) => $"Client.App.Texts.{language}.json";
}

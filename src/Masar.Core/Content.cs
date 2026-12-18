using System.Text.Json.Nodes;

namespace Masar.Core;

/// <summary>
/// Reads the shipped content: one JSON file per level, the themed vocabulary
/// file, and the graded reading texts. A file that cannot be read is skipped
/// rather than stopping the app, exactly as on the phone.
/// </summary>
public static class Content
{
    public static readonly string[] LevelFiles = { "a1.json", "a2.json", "b1.json" };
    public const string ExtraWordsFile = "extra_words.json";
    public const string ReadingFile = "reading.json";

    public static List<Level> LoadLevels(string contentDirectory, Action<string>? warn = null)
    {
        var levels = new List<Level>();
        foreach (var file in LevelFiles)
        {
            var path = Path.Combine(contentDirectory, file);
            try
            {
                var root = Js.Parse(File.ReadAllText(path));
                var level = Js.Obj(root["level"]) ?? root;
                levels.Add(Level.FromJson(level));
            }
            catch (Exception error)
            {
                warn?.Invoke("level " + file + " could not be loaded: " + error.Message);
            }
        }
        levels.Sort((a, b) => string.CompareOrdinal(a.Code, b.Code));

        var extraPath = Path.Combine(contentDirectory, ExtraWordsFile);
        if (File.Exists(extraPath))
        {
            try
            {
                var raw = File.ReadAllText(extraPath);
                foreach (var level in levels) level.Packs.AddRange(BuildPacks(level.Code, raw));
            }
            catch (Exception error)
            {
                warn?.Invoke("extra vocabulary could not be loaded: " + error.Message);
            }
        }
        return levels;
    }

    /// <summary>Builds one themed pack per (level, theme) from the extra vocabulary file.</summary>
    public static List<Lesson> BuildPacks(string levelCode, string raw)
    {
        var root = Js.Parse(raw);
        var byTheme = new Dictionary<string, List<Word>>();
        foreach (var entry in Js.Arr(root, "words").OfType<JsonObject>())
        {
            if (Js.S(entry, "level") != levelCode) continue;
            var theme = Js.S(entry, "theme");
            var prep = Js.SN(entry, "prep");
            var word = new Word(
                Js.S(entry, "de"),
                Js.S(entry, "ar"),
                example: Js.SN(entry, "example"),
                exampleAr: Js.SN(entry, "exampleAr"),
                plural: Js.SN(entry, "plural"),
                preposition: prep is null ? null : PrepOf(prep),
                caseName: prep is null ? null : CaseOf(prep),
                forms: Js.SN(entry, "forms"),
                ipa: Js.SN(entry, "ipa"));
            if (!byTheme.TryGetValue(theme, out var list)) byTheme[theme] = list = new List<Word>();
            list.Add(word);
        }

        var packs = new List<Lesson>();
        foreach (var (theme, words) in byTheme)
        {
            packs.Add(new Lesson(
                "extra-" + levelCode.ToLowerInvariant() + "-" + ThemeId(theme),
                0,
                theme,
                "كلمات الموضوع",
                "كلمات إضافية في " + theme,
                Array.Empty<Video>(),
                Array.Empty<Note>(),
                words));
        }
        return packs;
    }

    /// <summary>A pack's id comes from its theme name, not from its position in the file.</summary>
    private static string ThemeId(string theme)
    {
        uint hash = 0x811c9dc5;
        foreach (var unit in theme.Trim().ToLowerInvariant())
        {
            hash ^= unit;
            hash = unchecked(hash * 0x01000193);
        }
        return hash.ToString("x8");
    }

    private static string? PrepOf(string prep)
    {
        var at = prep.IndexOf(" + ", StringComparison.Ordinal);
        return at < 0 ? prep.Trim() : prep[..at].Trim();
    }

    private static string? CaseOf(string prep)
    {
        var at = prep.IndexOf(" + ", StringComparison.Ordinal);
        return at < 0 ? null : prep[(at + 3)..].Trim();
    }

    /// <summary>Every graded text of every level, keyed by level code.</summary>
    public static Dictionary<string, List<ReadingText>> LoadReadingTexts(string path)
    {
        var result = new Dictionary<string, List<ReadingText>>(StringComparer.OrdinalIgnoreCase);
        try
        {
            var root = Js.Parse(File.ReadAllText(path));
            foreach (var (key, value) in root)
            {
                var texts = (value as JsonArray)?.OfType<JsonObject>().Select(ReadingText.FromJson).ToList()
                            ?? new List<ReadingText>();
                result[key.ToUpperInvariant()] = texts;
            }
        }
        catch
        {
            // A missing reading file simply means no texts, never a crash.
        }
        return result;
    }
}

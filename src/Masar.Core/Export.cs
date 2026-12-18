using System.Text.RegularExpressions;

namespace Masar.Core;

/// <summary>
/// Text normalisation for searching: Arabic is typed with and without
/// diacritics and with different letters for the same sound, and German is
/// typed with or without umlauts and ß.
/// </summary>
public static class Export
{
    public const string AnkiFileName = "masar-german-anki.txt";

    public static string NormalizeArabic(string value)
    {
        var output = value.Trim().ToLowerInvariant();
        output = Regex.Replace(output, @"[\u064B-\u0652\u0670\u0640]", string.Empty);
        output = Regex.Replace(output, "[أإآٱ]", "ا");
        output = output.Replace("ى", "ي").Replace("ة", "ه").Replace("ؤ", "و").Replace("ئ", "ي");
        return output;
    }

    public static string NormalizeGerman(string value)
    {
        var output = value.Trim().ToLowerInvariant();
        return output.Replace("ä", "ae").Replace("ö", "oe").Replace("ü", "ue").Replace("ß", "ss");
    }

    /// <summary>True when the haystack holds the needle, with both sides normalised the way he would type them.</summary>
    public static bool MatchesSearch(string haystack, string needle)
    {
        if (needle.Trim().Length == 0) return false;
        var raw = needle.Trim().ToLowerInvariant();
        var hay = haystack.ToLowerInvariant();
        if (hay.Contains(raw, StringComparison.Ordinal)) return true;
        return NormalizeArabic(hay).Contains(NormalizeArabic(raw), StringComparison.Ordinal)
               || NormalizeGerman(hay).Contains(NormalizeGerman(raw), StringComparison.Ordinal);
    }

    /// <summary>A file Anki can import: one note per line, fields separated by tabs.</summary>
    public static string AnkiExport(Store store)
    {
        var seen = new HashSet<string>();
        var rows = new List<string>();
        foreach (var lesson in store.ReviewLessons)
            foreach (var word in lesson.Words)
            {
                if (!seen.Add(Store.WordKey(word))) continue;
                rows.Add(string.Join("\t", new[]
                {
                    word.De,
                    word.Ar,
                    word.Example ?? string.Empty,
                    word.ExampleAr ?? string.Empty,
                    word.Plural ?? string.Empty,
                    word.Ipa ?? string.Empty,
                    lesson.Title + " · " + lesson.Subtitle,
                }.Select(Field)));
            }
        var lines = new List<string>
        {
            "#separator:tab",
            "#html:false",
            "#columns:German\tArabic\tExample\tExampleArabic\tPlural\tIPA\tLesson",
        };
        lines.AddRange(rows);
        return string.Join("\n", lines);
    }

    /// <summary>A field cannot carry a tab or a newline in a tab-separated file.</summary>
    private static string Field(string value) =>
        Regex.Replace(value.Replace("\t", " "), @"[\r\n]+", " ").Trim();

    /// <summary>How many notes the export would write.</summary>
    public static int AnkiNoteCount(Store store)
    {
        var seen = new HashSet<string>();
        foreach (var lesson in store.ReviewLessons)
            foreach (var word in lesson.Words)
                seen.Add(Store.WordKey(word));
        return seen.Count;
    }
}

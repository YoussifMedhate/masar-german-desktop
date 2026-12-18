using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace Masar.Core;

/// <summary>
/// Text helpers shared by every screen: the bidi isolation of Latin runs inside
/// Arabic sentences, the Arabic counted noun, and the date and day formats the
/// app prints. Ported from the Android app's design.dart so both builds say the
/// same thing the same way.
/// </summary>
public static class Text
{
    public const string AppVersion = "1.0.2";

    private const string IsoStart = "\u2066";
    private const string IsoEnd = "\u2069";

    private static readonly Regex ArabicLetter = new(@"[\u0620-\u064A\u066E-\u06D3]", RegexOptions.Compiled);
    private static readonly Regex LatinLetter = new(@"[A-Za-z\u00C0-\u00D6\u00D8-\u00F6\u00F8-\u00FF\u0100-\u017F]", RegexOptions.Compiled);
    private static readonly Regex Space = new(@"\s", RegexOptions.Compiled);
    private static readonly Regex Digit = new("[0-9]", RegexOptions.Compiled);

    /// <summary>Wraps every Latin run inside an Arabic sentence in a left-to-right isolate.</summary>
    public static string BidiTitle(string? raw)
    {
        var value = raw ?? string.Empty;
        if (value.Length == 0) return value;
        if (!LatinLetter.IsMatch(value)) return value;
        if (!ArabicLetter.IsMatch(value)) return IsoStart + value + IsoEnd;

        var chars = value.ToCharArray();
        // 0 = Arabic, 1 = Latin, 2 = neutral (digits, punctuation, spaces)
        var kinds = new int[chars.Length];
        for (var k = 0; k < chars.Length; k++)
        {
            var s = chars[k].ToString();
            kinds[k] = LatinLetter.IsMatch(s) || Digit.IsMatch(s) ? 1 : ArabicLetter.IsMatch(s) ? 0 : 2;
        }

        var output = new List<string>();
        var i = 0;
        while (i < chars.Length)
        {
            if (kinds[i] != 1)
            {
                output.Add(chars[i].ToString());
                i++;
                continue;
            }
            var start = i;
            while (start > 0 && kinds[start - 1] == 2 && !Space.IsMatch(chars[start - 1].ToString())
                   && (start < 2 || kinds[start - 2] != 1))
            {
                start--;
            }
            var end = i;
            while (end + 1 < chars.Length)
            {
                if (kinds[end + 1] == 1)
                {
                    end++;
                    continue;
                }
                var look = end + 1;
                while (look < chars.Length && kinds[look] == 2) look++;
                if (look < chars.Length && kinds[look] == 1)
                {
                    end = look;
                    continue;
                }
                var glued = end;
                var probe = end + 1;
                while (probe < chars.Length && kinds[probe] == 2 && !Space.IsMatch(chars[probe].ToString()))
                {
                    glued = probe;
                    probe++;
                }
                end = glued;
                break;
            }
            if (start < i) output.RemoveRange(output.Count - (i - start), i - start);
            output.Add(IsoStart);
            output.Add(new string(chars, start, end - start + 1));
            output.Add(IsoEnd);
            i = end + 1;
        }
        return string.Concat(output);
    }

    /// <summary>Isolates a whole value as a left-to-right run.</summary>
    public static string Iso(string? value) => IsoStart + (value ?? string.Empty) + IsoEnd;

    /// <summary>
    /// An Arabic counted noun: one, two, three to ten, and eleven and up each
    /// take a different form.
    /// </summary>
    public static string Counted(int n, string one, string two, string few, string many)
    {
        if (n == 1) return one;
        if (n == 2) return two;
        var rest = n % 100;
        if (rest >= 3 && rest <= 10) return n.ToString(CultureInfo.InvariantCulture) + " " + few;
        return n.ToString(CultureInfo.InvariantCulture) + " " + many;
    }

    private static readonly string[] ArabicMonths =
    {
        "يناير", "فبراير", "مارس", "أبريل", "مايو", "يونيو",
        "يوليو", "أغسطس", "سبتمبر", "أكتوبر", "نوفمبر", "ديسمبر",
    };

    /// <summary>A date the way the app writes it: 12 ديسمبر 2026.</summary>
    public static string ArabicDate(DateTime at) =>
        at.Day.ToString(CultureInfo.InvariantCulture) + " " + ArabicMonths[at.Month - 1] + " " + at.Year.ToString(CultureInfo.InvariantCulture);

    /// <summary>The stored day key, yyyy-MM-dd.</summary>
    public static string DayKey(DateTime date) => date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

    /// <summary>«النهاردة», «بكرة», «بعد بكرة», or «بعد 5 أيام».</summary>
    public static string When(DateTime date, DateTime now)
    {
        var days = (int)(date.Date - now.Date).TotalDays;
        if (days <= 0) return "النهاردة";
        if (days == 1) return "بكرة";
        if (days == 2) return "بعد بكرة";
        return "بعد " + Counted(days, "يوم واحد", "يومين", "أيام", "يومًا");
    }

    /// <summary>Left-to-right numeric run for the screens that print figures.</summary>
    public static string Num(object? value) => Iso(Convert.ToString(value, CultureInfo.InvariantCulture));

    /// <summary>The whole sentence for an empty state, with the icon name the phone uses.</summary>
    public static string Trim(string? value) => (value ?? string.Empty).Trim();

    /// <summary>
    /// Reads a reminder time the way someone types it: «19:00», «9:00» or
    /// «9.30». Returns false instead of throwing, so a typo cannot take the
    /// settings screen down.
    /// </summary>
    public static bool TryParseClock(string? value, out TimeSpan time)
    {
        time = TimeSpan.Zero;
        var text = (value ?? string.Empty).Trim().Replace('.', ':');
        if (text.Length == 0) return false;
        var parts = text.Split(':');
        if (parts.Length != 2) return false;
        if (!int.TryParse(parts[0], out var hours) || !int.TryParse(parts[1], out var minutes)) return false;
        if (hours < 0 || hours > 23 || minutes < 0 || minutes > 59) return false;
        time = new TimeSpan(hours, minutes, 0);
        return true;
    }
}

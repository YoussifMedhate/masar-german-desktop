namespace Masar.Core;

/// <summary>Two German words that differ in one sound, for ear training.</summary>
public sealed class MinimalPair
{
    public MinimalPair(string a, string b, string aAr, string bAr, string why)
    {
        A = a;
        B = b;
        AAr = aAr;
        BAr = bAr;
        Why = why;
    }

    public string A { get; }
    public string B { get; }
    public string AAr { get; }
    public string BAr { get; }

    /// <summary>What separates the two words, in Arabic.</summary>
    public string Why { get; }
}

public static class Pairs
{
    public static readonly MinimalPair[] Minimal =
    {
        new("Stadt", "Staat", "مدينة", "دولة", "الـ a في Stadt قصيرة، وفي Staat طويلة: Stadt /ʃtat/ و Staat /ʃtaːt/."),
        new("Bett", "Beet", "سرير", "حوض زرع", "الـ e في Bett قصيرة ومفتوحة، وفي Beet طويلة ومغلقة."),
        new("Hund", "Hut", "كلب", "قبعة", "الفرق في آخر الكلمة: Hund بتنتهي بـ nd، و Hut بتنتهي بـ t."),
        new("Bein", "Wein", "رجل", "نبيت", "الـ b في Bein نطقها /b/، والـ w في Wein نطقها /v/ زي ڤ."),
        new("Kirche", "Kirsche", "كنيسة", "كرزة", "Kirche فيها /ç/ خفيفة، و Kirsche فيها /ʃ/ ش: كيرشِه."),
        new("Tisch", "Fisch", "ترابيزة", "سمكة", "الفرق في أول حرف: Tisch بـ /t/، و Fisch بـ /f/."),
        new("zehn", "sehen", "عشرة", "يشوف", "zehn بتبدأ بـ /ts/ تس، و sehen بـ /z/ ز."),
        new("mir", "wir", "لي", "إحنا", "mir بـ /m/، و wir بـ /v/ زي ڤ."),
    };
}

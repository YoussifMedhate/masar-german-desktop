namespace Masar.Core;

/// <summary>
/// Experience: what work pays, and what the levels need. XP comes only from
/// work; opening the app pays nothing and a wrong answer never takes XP away.
/// </summary>
public static class Xp
{
    public const int Answer = 2;
    public const int Lesson = 10;
    public const int Reading = 10;
    public const int Checkpoint = 25;

    public static readonly int[] Thresholds =
    {
        0, 100, 250, 450, 700, 1000, 1400, 1900, 2500, 3200, 4000, 5000,
    };

    public static int LevelFor(int total)
    {
        var level = 1;
        for (var i = 0; i < Thresholds.Length; i++)
            if (total >= Thresholds[i]) level = i + 1;
        return level;
    }

    public static int? NextThreshold(int total)
    {
        foreach (var threshold in Thresholds)
            if (total < threshold) return threshold;
        return null;
    }

    public static double Progress(int total)
    {
        var level = LevelFor(total);
        var start = Thresholds[level - 1];
        var next = NextThreshold(total);
        if (next is null) return 1;
        return Math.Clamp((total - start) / (double)(next.Value - start), 0, 1);
    }

    /// <summary>The line the screens print under the number, so XP is never unexplained.</summary>
    public static string Rule =>
        "XP من الشغل بس: " + Answer + " لكل إجابة صح، " + Lesson + " لحصة خلصتها، "
        + Reading + " لنص قراية أو سمع عدّيته بـ60%، " + Checkpoint + " لامتحان أو تشيك بوينت "
        + "حليته. الغلط ما بينقصش، وفتح التطبيق لوحده ما بيديش XP.";

    /// <summary>«المستوى الجاي بعد 45 XP» or the top-level line.</summary>
    public static string NextLine(int total)
    {
        var next = NextThreshold(total);
        if (next is null) return "وصلت لآخر مستوى في مسار.";
        var left = Math.Max(0, next.Value - total);
        return "المستوى الجاي بعد " + left + " XP";
    }
}

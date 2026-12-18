using System.Text.Json.Nodes;

namespace Masar.Core;

/// <summary>The four answers a card can get, in FSRS's own order (1 to 4).</summary>
public enum Grade
{
    Again = 0,
    Hard = 1,
    Good = 2,
    Easy = 3,
}

/// <summary>
/// FSRS-5, the scheduler behind the review cards: stability (how many days until
/// it is about to be forgotten) and difficulty (how hard this word is), updated
/// by every answer. The weights are the published FSRS-5 defaults (ts-fsrs
/// 4.7.0); nothing here is invented.
/// </summary>
public sealed class Fsrs
{
    public Fsrs(double desiredRetention = 0.9, int maximumInterval = 36500)
    {
        DesiredRetention = desiredRetention;
        MaximumInterval = maximumInterval;
    }

    public double DesiredRetention { get; }
    public int MaximumInterval { get; }

    public static readonly double[] DefaultWeights =
    {
        0.40255, 1.18385, 3.173, 15.69105, 7.1949, 0.5345, 1.4604, 0.0046,
        1.54575, 0.1192, 1.01925, 1.9395, 0.11, 0.29605, 2.2698, 0.2315,
        2.9898, 0.51655, 0.6621,
    };

    public const double Decay = -0.5;
    public const double Factor = 19.0 / 81.0;
    public const double MinimumStability = 0.1;
    public const double MinimumDifficulty = 1;
    public const double MaximumDifficulty = 10;

    private static double[] W => DefaultWeights;

    private static double Clamp(double value, double low, double high) => value < low ? low : value > high ? high : value;

    public double InitialStability(Grade grade) => Math.Max(W[(int)grade], MinimumStability);

    public double InitialDifficulty(Grade grade) =>
        Clamp(W[4] - ((int)grade - 3) * W[5], MinimumDifficulty, MaximumDifficulty);

    public double Retrievability(double elapsedDays, double stability)
    {
        if (stability <= 0) return 0;
        var days = Math.Max(elapsedDays, 0.0);
        return Math.Pow(1 + Factor * days / stability, Decay);
    }

    public double NextDifficulty(double difficulty, Grade grade)
    {
        var delta = difficulty - W[6] * ((int)grade - 3);
        var reverted = W[7] * InitialDifficulty(Grade.Easy) + (1 - W[7]) * delta;
        return Clamp(reverted, MinimumDifficulty, MaximumDifficulty);
    }

    public double NextStability(double difficulty, double stability, double recall, Grade grade)
    {
        if (grade == Grade.Again)
        {
            return Math.Max(
                W[11] * Math.Pow(difficulty, -W[12]) * (Math.Pow(stability + 1, W[13]) - 1) * Math.Exp((1 - recall) * W[14]),
                MinimumStability);
        }
        var hardPenalty = grade == Grade.Hard ? W[15] : 1.0;
        var easyBonus = grade == Grade.Easy ? W[16] : 1.0;
        return Math.Max(
            stability * (1 + Math.Exp(W[8]) * (11 - difficulty) * Math.Pow(stability, -W[9])
                         * (Math.Exp((1 - recall) * W[10]) - 1) * hardPenalty * easyBonus),
            MinimumStability);
    }

    public int IntervalDays(double stability)
    {
        var raw = stability / Factor * (Math.Pow(DesiredRetention, 1 / Decay) - 1);
        var days = (int)Math.Round(raw);
        if (days < 1) return 1;
        if (days > MaximumInterval) return MaximumInterval;
        return days;
    }

    /// <summary>Applies one answer to a card and returns the card after it.</summary>
    public FsrsCard Answer(FsrsCard card, Grade grade, DateTime now)
    {
        if (card.Reviews == 0)
        {
            var stability = InitialStability(grade);
            var difficulty = InitialDifficulty(grade);
            return card.With(
                stability: stability,
                difficulty: difficulty,
                reviews: 1,
                lapses: grade == Grade.Again ? 1 : 0,
                lastReview: now,
                due: now.AddDays(IntervalDays(stability)),
                lastGrade: grade,
                firstReview: card.FirstReview ?? now);
        }
        var elapsed = (now - (card.LastReview ?? now)).TotalHours / 24;
        var recall = Retrievability(elapsed <= 0 ? 0.01 : elapsed, card.Stability);
        var nextStability = NextStability(card.Difficulty, card.Stability, recall, grade);
        var nextDifficulty = NextDifficulty(card.Difficulty, grade);
        return card.With(
            stability: nextStability,
            difficulty: nextDifficulty,
            reviews: card.Reviews + 1,
            lapses: card.Lapses + (grade == Grade.Again ? 1 : 0),
            lastReview: now,
            due: now.AddDays(IntervalDays(nextStability)),
            lastGrade: grade,
            firstReview: card.FirstReview ?? card.LastReview ?? now);
    }
}

/// <summary>One card's memory state.</summary>
public sealed class FsrsCard
{
    public FsrsCard(
        double stability,
        double difficulty,
        DateTime due,
        int reviews = 0,
        int lapses = 0,
        DateTime? lastReview = null,
        Grade? lastGrade = null,
        DateTime? firstReview = null)
    {
        FirstReview = firstReview;
        Stability = stability;
        Difficulty = difficulty;
        Due = due;
        Reviews = reviews;
        Lapses = lapses;
        LastReview = lastReview;
        LastGrade = lastGrade;
    }

    public static FsrsCard FromJson(JsonObject json) => new(
        Js.D(json, "s"),
        Js.D(json, "d"),
        Js.DateOr(json, "due", new DateTime(2000, 1, 1)),
        Js.I(json, "n"),
        Js.I(json, "l"),
        Js.Date(json["last"]),
        null,
        Js.Date(json["first"]));

    public double Stability { get; }
    public double Difficulty { get; }
    public DateTime Due { get; }
    public int Reviews { get; }
    public int Lapses { get; }
    public DateTime? LastReview { get; }

    /// <summary>
    /// When the card first entered the schedule. The daily new-card cap counts
    /// words introduced today, so a card answered a second time the same day
    /// must not fall out of that count and free the cap up again.
    /// </summary>
    public DateTime? FirstReview { get; }
    public Grade? LastGrade { get; }

    public bool IsNew => Reviews == 0;

    public FsrsCard With(
        double? stability = null,
        double? difficulty = null,
        DateTime? due = null,
        int? reviews = null,
        int? lapses = null,
        DateTime? lastReview = null,
        Grade? lastGrade = null,
        DateTime? firstReview = null) => new(
        stability ?? Stability,
        difficulty ?? Difficulty,
        due ?? Due,
        reviews ?? Reviews,
        lapses ?? Lapses,
        lastReview ?? LastReview,
        lastGrade ?? LastGrade,
        firstReview ?? FirstReview);

    public JsonObject ToJson()
    {
        var json = new JsonObject
        {
            ["s"] = Stability,
            ["d"] = Difficulty,
            ["due"] = Js.Iso(Due),
            ["n"] = Reviews,
            ["l"] = Lapses,
        };
        if (LastReview is not null) json["last"] = Js.Iso(LastReview.Value);
        if (FirstReview is not null) json["first"] = Js.Iso(FirstReview.Value);
        return json;
    }
}

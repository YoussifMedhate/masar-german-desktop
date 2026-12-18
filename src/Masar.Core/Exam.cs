using System.Text.Json.Nodes;

namespace Masar.Core;

/// <summary>One section of a mock exam, timed the way the real Goethe exam times it.</summary>
public sealed class ExamSection
{
    public ExamSection(string id, string title, int minutes, int questions)
    {
        Id = id;
        Title = title;
        Minutes = minutes;
        Questions = questions;
    }

    public string Id { get; }
    public string Title { get; }
    public int Minutes { get; }
    public int Questions { get; }

    public TimeSpan Limit => TimeSpan.FromMinutes(Minutes);

    /// <summary>Speaking is practice, never a score: there is no assessor on the machine.</summary>
    public bool Scored => Id != "sprechen";
}

/// <summary>
/// The three mocks, one per level, with the official Goethe section lengths and
/// the app's own item counts (a question roughly every two minutes).
/// </summary>
public sealed class ExamPlan
{
    public const double PassShare = 0.6;

    private static readonly (string Id, string Title, int Minutes)[] A1 =
    {
        ("lesen", "القراءة", 25), ("schreiben", "الكتابة", 20), ("hoeren", "السمع", 20), ("sprechen", "الكلام", 15),
    };

    private static readonly (string Id, string Title, int Minutes)[] A2 =
    {
        ("lesen", "القراءة", 30), ("schreiben", "الكتابة", 30), ("hoeren", "السمع", 30), ("sprechen", "الكلام", 15),
    };

    private static readonly (string Id, string Title, int Minutes)[] B1 =
    {
        ("lesen", "القراءة", 65), ("schreiben", "الكتابة", 60), ("hoeren", "السمع", 40), ("sprechen", "الكلام", 15),
    };

    public ExamPlan(string levelCode, IReadOnlyList<ExamSection> sections)
    {
        LevelCode = levelCode;
        Sections = sections;
    }

    public string LevelCode { get; }
    public IReadOnlyList<ExamSection> Sections { get; }

    public static ExamPlan ForLevel(string code)
    {
        var rows = code.ToUpperInvariant() switch
        {
            "A2" => A2,
            "B1" => B1,
            _ => A1,
        };
        return new ExamPlan(
            code.ToUpperInvariant(),
            rows.Select(row => new ExamSection(row.Id, row.Title, row.Minutes, Math.Max(4, (int)Math.Round(row.Minutes * 0.6)))).ToList());
    }

    /// <summary>Practice points for the speaking section, following the shape of each level's speaking task.</summary>
    public static readonly Dictionary<string, string[]> SpeakingPoints = new()
    {
        ["A1"] = new[]
        {
            "عرّف نفسك: الاسم، السن، البلد، اللغات اللي بتتكلمها",
            "قول بتسكن فين وبتحب تعمل إيه في وقتك",
            "اسأل سؤالين عن الشخص اللي قدامك",
            "اطلب طلب بسيط بأدب (ممكن…؟ / من فضلك)",
        },
        ["A2"] = new[]
        {
            "اتكلم عن نفسك: شغلك أو دراستك، ويومك",
            "اسأل أسئلة عن موضوع من الكروت وردّ على أسئلة",
            "اتفقوا مع بعض على حاجة (ميعاد، مكان، هدية)",
            "اقترح بديل لما حد يرفض اقتراحك",
        },
        ["B1"] = new[]
        {
            "اعرض موضوع: مقدمة، إيه رأيك، سبب، مثال، خلاصة",
            "علّق على رأي مخالف بأدب",
            "اقترح حل لمشكلة مع شريكك",
            "اسأل سؤال متابعة واحد على الأقل",
        },
    };

    public IReadOnlyList<string> SpeakingTasks =>
        SpeakingPoints.TryGetValue(LevelCode, out var tasks) ? tasks : SpeakingPoints["A1"];

    public List<ExamSection> ScoredSections => Sections.Where(section => section.Scored).ToList();

    public int TotalQuestions => Sections.Sum(section => section.Questions);

    /// <summary>The scored sections only: the written part of the exam.</summary>
    public TimeSpan WrittenTime => TimeSpan.FromMinutes(Sections.Where(section => section.Id != "sprechen").Sum(section => section.Minutes));

    /// <summary>The speaking section, which is practice and carries no score.</summary>
    public TimeSpan SpeakingTime => TimeSpan.FromMinutes(Sections.Where(section => section.Id == "sprechen").Sum(section => section.Minutes));

    /// <summary>Every section, scored or not.</summary>
    public TimeSpan TotalTime => WrittenTime + SpeakingTime;

    /// <summary>
    /// The header line, worded so 65 cannot be read as the whole exam: 65 is
    /// the three scored sections, and speaking adds 15 on top of it.
    /// </summary>
    public string TimeLabel =>
        "القراءة والكتابة والسمع " + (int)WrittenTime.TotalMinutes + " دقيقة · الكلام "
        + (int)SpeakingTime.TotalMinutes + " دقيقة تدريب من غير درجة";
}

/// <summary>
/// A running attempt. Everything the timer needs is a stored timestamp, so an
/// attempt that was closed comes back with the time it really has left.
/// </summary>
public sealed class ExamAttempt
{
    public ExamAttempt(string levelCode, int sectionIndex, DateTime sectionStartedAt, Dictionary<string, int>? answers = null, Dictionary<string, int[]>? scores = null)
    {
        LevelCode = levelCode;
        SectionIndex = sectionIndex;
        SectionStartedAt = sectionStartedAt;
        Answers = answers ?? new Dictionary<string, int>();
        Scores = scores ?? new Dictionary<string, int[]>();
    }

    public static ExamAttempt Start(ExamPlan plan, DateTime now) => new(plan.LevelCode, 0, now);

    public static ExamAttempt FromJson(JsonObject json)
    {
        var answers = new Dictionary<string, int>();
        if (json["answers"] is JsonObject rawAnswers)
            foreach (var (key, value) in rawAnswers) answers[key] = Js.I(value);
        var scores = new Dictionary<string, int[]>();
        if (json["scores"] is JsonObject rawScores)
            foreach (var (key, value) in rawScores)
                if (value is JsonArray array && array.Count == 2)
                    scores[key] = new[] { Js.I(array[0]), Js.I(array[1]) };
        return new ExamAttempt(
            Js.S(json, "level"),
            Js.I(json, "section"),
            Js.DateOr(json, "started", new DateTime(2000, 1, 1)),
            answers,
            scores);
    }

    public string LevelCode { get; }
    public int SectionIndex { get; set; }
    public DateTime SectionStartedAt { get; set; }

    /// <summary>Question index (within its section) to the option he picked.</summary>
    public Dictionary<string, int> Answers { get; }

    /// <summary>Section id to [right, asked], written when a section closes.</summary>
    public Dictionary<string, int[]> Scores { get; }

    public JsonObject ToJson()
    {
        var answers = new JsonObject();
        foreach (var (key, value) in Answers) answers[key] = value;
        var scores = new JsonObject();
        foreach (var (key, value) in Scores) scores[key] = new JsonArray(value[0], value[1]);
        return new JsonObject
        {
            ["level"] = LevelCode,
            ["section"] = SectionIndex,
            ["started"] = Js.Iso(SectionStartedAt),
            ["answers"] = answers,
            ["scores"] = scores,
        };
    }

    /// <summary>Time left in the current section, worked out from the stored start.</summary>
    public TimeSpan Remaining(ExamPlan plan, DateTime now)
    {
        var section = plan.Sections[Math.Clamp(SectionIndex, 0, plan.Sections.Count - 1)];
        var left = SectionStartedAt.Add(section.Limit) - now;
        return left < TimeSpan.Zero ? TimeSpan.Zero : left;
    }

    public bool IsFinished => SectionIndex >= ExamPlan.ForLevel(LevelCode).Sections.Count;

    private IEnumerable<int[]> ScoredScores
    {
        get
        {
            var plan = ExamPlan.ForLevel(LevelCode);
            var scored = plan.ScoredSections.Select(section => section.Id).ToHashSet();
            return Scores.Where(entry => scored.Contains(entry.Key)).Select(entry => entry.Value);
        }
    }

    public int Right => ScoredScores.Sum(score => score[0]);

    public int Asked => ScoredScores.Sum(score => score[1]);

    public double Share => Asked == 0 ? 0 : Right / (double)Asked;

    public bool Passed => Share >= ExamPlan.PassShare;

    public string Encode() => ToJson().ToJsonString();
}

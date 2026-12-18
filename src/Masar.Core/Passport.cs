namespace Masar.Core;

/// <summary>One measured figure, with what produced it and when.</summary>
public sealed class SkillEvidence
{
    public SkillEvidence(int right, int asked, string source, DateTime? at = null)
    {
        Right = right;
        Asked = asked;
        Source = source;
        At = at;
    }

    public int Right { get; }
    public int Asked { get; }
    public string Source { get; }
    public DateTime? At { get; }

    public int Share => Asked == 0 ? 0 : (int)Math.Round(Right * 100.0 / Asked);
}

/// <summary>Everything measured for one unit, and nothing that was not.</summary>
public sealed class UnitEvidence
{
    public UnitEvidence(Level level, Unit unit, int lessonsDone, int lessonsTotal, Dictionary<string, SkillEvidence> checkpoint, SkillEvidence? review)
    {
        Level = level;
        Unit = unit;
        LessonsDone = lessonsDone;
        LessonsTotal = lessonsTotal;
        Checkpoint = checkpoint;
        Review = review;
    }

    public Level Level { get; }
    public Unit Unit { get; }
    public int LessonsDone { get; }
    public int LessonsTotal { get; }
    public Dictionary<string, SkillEvidence> Checkpoint { get; }
    public SkillEvidence? Review { get; }

    public bool AnyMeasured => Checkpoint.Count > 0 || Review is not null;

    public int MeasuredSkills => Passport.MeasuredSkills.Count(Checkpoint.ContainsKey);
}

/// <summary>The last finished mock exam for a level, split by the sections that carry a score.</summary>
public sealed class ExamEvidence
{
    public ExamEvidence(Dictionary<string, SkillEvidence> sections, int right, int asked, bool passed, DateTime at)
    {
        Sections = sections;
        Right = right;
        Asked = asked;
        Passed = passed;
        At = at;
    }

    public Dictionary<string, SkillEvidence> Sections { get; }
    public int Right { get; }
    public int Asked { get; }
    public bool Passed { get; }
    public DateTime At { get; }
}

/// <summary>
/// The CEFR progress passport: what the app has actually measured, unit by
/// unit, and nothing else. A skill with no measurement is absent, and the page
/// prints «لسه ما اتقاسش» for it: no zero, no estimate.
/// </summary>
public sealed class Passport
{
    public static readonly string[] Skills = { "hoeren", "lesen", "schreiben", "sprechen" };
    public static readonly string[] MeasuredSkills = { "hoeren", "lesen", "schreiben" };

    public static string SkillLabel(string skill) => skill switch
    {
        "hoeren" => "السمع",
        "lesen" => "القراءة",
        "schreiben" => "الكتابة",
        "sprechen" => "الكلام",
        _ => skill,
    };

    /// <summary>Printed under speaking wherever it appears, so the missing figure is explained.</summary>
    public const string SpeakingWhy = "مفيش حد بيسمعك في التطبيق، والتقييم الذاتي مش قياس";

    private Passport(IReadOnlyList<Level> levels, List<UnitEvidence> units, Dictionary<string, ExamEvidence> exams)
    {
        Levels = levels;
        Units = units;
        Exams = exams;
    }

    public static Passport Of(Store store)
    {
        var units = new List<UnitEvidence>();
        var exams = new Dictionary<string, ExamEvidence>();
        foreach (var level in store.Levels)
        {
            units.AddRange(LevelEvidence(store, level));
            var exam = ExamEvidenceOf(store, level);
            if (exam is not null) exams[level.Code] = exam;
        }
        return new Passport(store.Levels, units, exams);
    }

    public IReadOnlyList<Level> Levels { get; }
    public List<UnitEvidence> Units { get; }
    public Dictionary<string, ExamEvidence> Exams { get; }

    public int UnitCount => Units.Count;
    public int MeasuredUnits => Units.Count(unit => unit.AnyMeasured);
    public int Checkpoints => Units.Count(unit => unit.Checkpoint.Count > 0);
    public int MeasuredRows => Units.Sum(unit => unit.Checkpoint.Count + (unit.Review is null ? 0 : 1));

    public List<UnitEvidence> Of(Level level) => Units.Where(unit => unit.Level.Code == level.Code).ToList();

    /// <summary>The unit's own saved checkpoint, newest one wins.</summary>
    public static UnitEvidence UnitEvidence(Store store, Level level, Unit unit)
    {
        var lessons = level.LessonsOf(unit);
        var result = store.CheckpointOf(level.Code, unit);
        var checkpoint = new Dictionary<string, SkillEvidence>();
        if (result is not null)
        {
            foreach (var skill in MeasuredSkills)
            {
                var asked = result.TotalOf(skill);
                if (asked <= 0) continue;
                checkpoint[skill] = new SkillEvidence(result.RightOf(skill), asked, "شيك بوينت الوحدة", result.At);
            }
        }

        var right = 0;
        var wrong = 0;
        foreach (var lesson in lessons)
            foreach (var word in lesson.Words)
            {
                if (!store.Words.TryGetValue(Store.WordKey(word), out var state)) continue;
                right += state.Right;
                wrong += state.Wrong;
            }

        return new UnitEvidence(
            level,
            unit,
            store.DoneCount(lessons),
            lessons.Count,
            checkpoint,
            right + wrong == 0 ? null : new SkillEvidence(right, right + wrong, "إجابات مراجعة كلمات الوحدة"));
    }

    public static List<UnitEvidence> LevelEvidence(Store store, Level level) =>
        level.Units.Select(unit => UnitEvidence(store, level, unit)).ToList();

    /// <summary>The last finished mock exam for this level, or null when he has not sat one.</summary>
    public static ExamEvidence? ExamEvidenceOf(Store store, Level level)
    {
        var attempt = store.ExamAttempt;
        if (attempt is null || attempt.LevelCode != level.Code) return null;
        if (!attempt.IsFinished) return null;
        var plan = ExamPlan.ForLevel(level.Code);
        var sections = new Dictionary<string, SkillEvidence>();
        foreach (var section in plan.ScoredSections)
        {
            if (!attempt.Scores.TryGetValue(section.Id, out var score) || score[1] <= 0) continue;
            sections[section.Id] = new SkillEvidence(score[0], score[1], "امتحان " + level.Code + " التجريبي — " + section.Title, attempt.SectionStartedAt);
        }
        if (sections.Count == 0) return null;
        return new ExamEvidence(sections, attempt.Right, attempt.Asked, attempt.Passed, attempt.SectionStartedAt);
    }
}

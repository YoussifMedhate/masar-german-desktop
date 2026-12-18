namespace Masar.Core;

/// <summary>
/// Grammar spaced repetition: one card per rule, scheduled from his answers on
/// that rule's items. A grammar card is not a word card: the rule is the thing
/// he has to hold, and the evidence is every answer he gave on an item that
/// tests it.
/// </summary>
public sealed class RuleCard
{
    public RuleCard(string rule, GrammarState? state, DateTime now)
    {
        Rule = rule;
        State = state;
        Now = now;
    }

    public string Rule { get; }
    public GrammarState? State { get; }
    public DateTime Now { get; }

    public string Label => Grammar.RuleLabel(Rule);

    public int AnswersCount => State is null ? 0 : State.Right + State.Wrong;

    public bool Measured => AnswersCount > 0;

    public FsrsCard? Card => State?.Card;

    public bool Due
    {
        get
        {
            var card = Card;
            if (card is null || !Measured) return false;
            return card.Due <= Now;
        }
    }

    public int OverdueDays
    {
        get
        {
            var card = Card;
            if (card is null || !Due) return 0;
            return (int)(Now - card.Due).TotalDays;
        }
    }

    public int ScheduledDays
    {
        get
        {
            var card = Card;
            if (card?.LastReview is null) return 0;
            return (int)(card.Due - card.LastReview.Value).TotalDays;
        }
    }

    /// <summary>Why the card is where it is. Every clause is a recorded fact.</summary>
    public string Why
    {
        get
        {
            var state = State;
            var card = Card;
            if (state is null || card is null || !Measured) return "لسه ما اتسألتش على القاعدة دي، فمفيش معاد ليها";
            var parts = new List<string> { "جاوبت " + state.Right + " صح و" + state.Wrong + " غلط" };
            if (card.LastReview is not null) parts.Add("آخر إجابة " + Text.ArabicDate(card.LastReview.Value));
            if (card.Reviews > 1)
                parts.Add("الجدولة حطت " + Text.Counted(ScheduledDays, "يوم واحد", "يومين", "أيام", "يومًا") + " بين المراجعتين");
            if (Due && OverdueDays > 0)
                parts.Add("وفات على معادها " + Text.Counted(OverdueDays, "يوم واحد", "يومين", "أيام", "يومًا"));
            return string.Join(" · ", parts);
        }
    }

    public string Status => !Measured ? "لسه ما اتقاسش" : Due ? "مستحقة" : "مش مستحقة";
}

/// <summary>The rules the app can grade today.</summary>
public static class Grammar
{
    public static readonly string[] RuleIds =
    {
        "article", "plural", "verb-forms", "preposition-case", "adjective-ending",
    };

    public static string RuleLabel(string id) => id switch
    {
        "article" => "الأداة (der / die / das)",
        "plural" => "الجمع",
        "verb-forms" => "تصريف الأفعال",
        "preposition-case" => "حروف الجر والحالة اللي بعدها",
        "adjective-ending" => "نهاية الصفة",
        _ => id,
    };

    /// <summary>The rule an exercise actually tests; null for items that test a word rather than a rule.</summary>
    public static string? RuleOf(Exercise exercise) => exercise.Kind switch
    {
        ExerciseKind.Article => "article",
        ExerciseKind.Plural => "plural",
        ExerciseKind.Conjugate => "verb-forms",
        ExerciseKind.Cloze => !string.IsNullOrEmpty(exercise.Word.Preposition)
            ? "preposition-case"
            : exercise.Word.WordType == "adjective"
                ? "adjective-ending"
                : null,
        _ => null,
    };

    private static readonly Dictionary<Store, Dictionary<string, bool>> RuleItemCache = new();

    /// <summary>Which rules have items in the content, worked out once per store.</summary>
    public static Dictionary<string, bool> RuleItems(Store store)
    {
        if (RuleItemCache.TryGetValue(store, out var cached)) return cached;
        var map = new Dictionary<string, bool>();
        foreach (var rule in RuleIds)
            map[rule] = RulePractice(store.Lessons, rule, 1, new Random(0)).Count > 0;
        RuleItemCache[store] = map;
        return map;
    }

    /// <summary>Every rule the content can actually test, in the practice engine's order.</summary>
    public static List<RuleCard> Cards(Store store)
    {
        var available = RuleItems(store);
        var cards = new List<RuleCard>();
        foreach (var rule in RuleIds)
            if (available.TryGetValue(rule, out var has) && has)
                cards.Add(new RuleCard(rule, store.Grammar.TryGetValue(rule, out var state) ? state : null, store.Now));
        return cards;
    }

    /// <summary>The due cards, most overdue first.</summary>
    public static List<RuleCard> DueCards(Store store)
    {
        var due = Cards(store).Where(card => card.Due).ToList();
        due.Sort((a, b) => b.OverdueDays.CompareTo(a.OverdueDays));
        return due;
    }

    /// <summary>The items that test a rule, drawn from every lesson he has.</summary>
    public static List<Exercise> RulePractice(IEnumerable<Lesson> lessons, string rule, int max = 10, Random? random = null)
    {
        var rng = random ?? new Random();
        var output = new List<Exercise>();
        var seen = new HashSet<string>();
        foreach (var lesson in lessons)
        {
            foreach (var exercise in Practice.Build(lesson, rng, 1000))
            {
                if (RuleOf(exercise) != rule) continue;
                var key = exercise.Kind + "|" + exercise.Prompt + "|" + exercise.Answer;
                if (!seen.Add(key)) continue;
                output.Add(exercise);
                if (output.Count >= max) return output;
            }
        }
        return output;
    }
}

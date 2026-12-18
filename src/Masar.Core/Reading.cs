using System.Text.Json.Nodes;

namespace Masar.Core;

/// <summary>One comprehension question: the question, its choices, and why the right answer is right.</summary>
public sealed class ReadingQuestion
{
    public ReadingQuestion(string question, IReadOnlyList<string> options, int answer, string why)
    {
        Question = question;
        Options = options;
        Answer = answer;
        Why = why;
    }

    public static ReadingQuestion FromJson(JsonObject json) => new(
        Js.S(json, "q"),
        Js.Arr(json, "options").Select(Js.S).ToList(),
        Js.I(json, "answer"),
        Js.S(json, "why"));

    public string Question { get; }
    public IReadOnlyList<string> Options { get; }
    public int Answer { get; }
    public string Why { get; }
}

/// <summary>A graded text: reading or listening, at the level it belongs to.</summary>
public sealed class ReadingText
{
    public ReadingText(string id, string kind, string title, string titleDe, IReadOnlyList<string> lines, IReadOnlyList<ReadingQuestion> questions)
    {
        Id = id;
        Kind = kind;
        Title = title;
        TitleDe = titleDe;
        Lines = lines;
        Questions = questions;
    }

    public static ReadingText FromJson(JsonObject json) => new(
        Js.S(json, "id"),
        Js.S(json, "kind"),
        Js.S(json, "title"),
        Js.S(json, "titleDe"),
        Js.Arr(json, "lines").Select(Js.S).ToList(),
        Js.Arr(json, "questions").OfType<JsonObject>().Select(ReadingQuestion.FromJson).ToList());

    public string Id { get; }
    public string Kind { get; }
    public string Title { get; }
    public string TitleDe { get; }
    public IReadOnlyList<string> Lines { get; }
    public IReadOnlyList<ReadingQuestion> Questions { get; }

    public bool IsListening => Kind == "hoeren";

    public string KindLabel => IsListening ? "سمع" : "قراية";

    public string TextBody => string.Join(" ", Lines);

    /// <summary>The level this text belongs to, from its id (a1-lesen-1 → A1).</summary>
    public string LevelCode => Id.Split('-')[0].ToUpperInvariant();
}

/// <summary>How one attempt went.</summary>
public sealed class ReadingResult
{
    public const double PassMark = 0.6;

    public ReadingResult(int correct, int total, DateTime at)
    {
        Correct = correct;
        Total = total;
        At = at;
    }

    public static ReadingResult FromJson(JsonObject json) => new(
        Js.I(json, "correct"),
        Js.I(json, "total"),
        DateTimeOffset.FromUnixTimeMilliseconds(Js.I(json, "at")).LocalDateTime);

    public int Correct { get; }
    public int Total { get; }
    public DateTime At { get; }

    public bool Passed => Total > 0 && Correct / (double)Total >= PassMark;

    public string Label => Correct + " من " + Total;

    public JsonObject ToJson() => new()
    {
        ["correct"] = Correct,
        ["total"] = Total,
        ["at"] = new DateTimeOffset(At).ToUnixTimeMilliseconds(),
    };
}

/// <summary>The one sentence the score card prints so the mark is never a bare number.</summary>
public static class ReadingCopy
{
    public const string PassRule =
        "النجاح في Goethe من 60% في الورقة، والرقم ده بيتقاس على أسئلة النص ده.";
}

using System.Text.RegularExpressions;

namespace Masar.Core;

/// <summary>What a production exercise asks for.</summary>
public enum ExerciseKind
{
    Meaning,
    Article,
    Plural,
    Conjugate,
    Order,
    Cloze,
    Dictation,
}

public static class ExerciseKindText
{
    public static string Instruction(ExerciseKind kind) => kind switch
    {
        ExerciseKind.Meaning => "اكتب الكلمة بالألماني",
        ExerciseKind.Article => "اختار الأداة الصح",
        ExerciseKind.Plural => "اكتب الجمع",
        ExerciseKind.Conjugate => "صرّف الفعل",
        ExerciseKind.Order => "رتّب الجملة",
        ExerciseKind.Cloze => "كمّل الفراغ",
        ExerciseKind.Dictation => "اكتب اللي سمعته",
        _ => string.Empty,
    };
}

/// <summary>One production task built from a word and its optional content fields.</summary>
public sealed class Exercise
{
    public Exercise(
        ExerciseKind kind,
        Word word,
        string answer,
        string? prompt = null,
        bool promptIsGerman = false,
        IReadOnlyList<string>? options = null,
        IReadOnlyList<string>? tiles = null,
        string? spoken = null)
    {
        Kind = kind;
        Word = word;
        Answer = answer;
        Prompt = prompt;
        PromptIsGerman = promptIsGerman;
        Options = options ?? Array.Empty<string>();
        Tiles = tiles ?? Array.Empty<string>();
        Spoken = spoken;
    }

    public ExerciseKind Kind { get; }
    public Word Word { get; }
    public string? Prompt { get; }
    public bool PromptIsGerman { get; }
    public string Answer { get; }
    public IReadOnlyList<string> Options { get; }
    public IReadOnlyList<string> Tiles { get; }
    public string? Spoken { get; }

    public bool IsChoice => Kind == ExerciseKind.Article;
    public bool IsOrdering => Kind == ExerciseKind.Order;
    public bool NeedsTyping => !IsChoice && !IsOrdering;
}

/// <summary>Letters that are easy to type differently still count.</summary>
public static class Answers
{
    public static string Normalize(string value)
    {
        var lowered = value.ToLowerInvariant()
            .Replace("ä", "ae")
            .Replace("ö", "oe")
            .Replace("ü", "ue")
            .Replace("ß", "ss");
        lowered = Regex.Replace(lowered, "[.,!?;:„“\"’'()]", string.Empty);
        lowered = Regex.Replace(lowered, @"\s+", " ");
        return lowered.Trim();
    }

    public static bool Match(string typed, string expected) => Normalize(typed) == Normalize(expected);
}

/// <summary>Builds up to [max] production exercises for a lesson, drawn from its words.</summary>
public static class Practice
{
    public static List<Exercise> Build(Lesson lesson, Random? random = null, int max = 10)
    {
        var rng = random ?? new Random();
        var exercises = new List<Exercise>();
        var words = lesson.Words.ToList();
        Questions.Shuffle(words, rng);

        List<Exercise> ForWord(Word word)
        {
            var output = new List<Exercise>();

            var article = ArticleOf(word.De);
            if (word.WordType == "noun" && article is not null)
                output.Add(new Exercise(ExerciseKind.Article, word, article, prompt: word.Ar, options: new[] { "der", "die", "das" }));

            if (!string.IsNullOrEmpty(word.Plural))
                output.Add(new Exercise(ExerciseKind.Plural, word, word.Plural!, prompt: word.De + " — " + word.Ar));

            var verb = word.Verb;
            if (verb is not null && !string.IsNullOrEmpty(verb.Present3))
                output.Add(new Exercise(ExerciseKind.Conjugate, word, verb.Present3!, prompt: word.De + " — " + word.Ar + " (er / sie / es)"));

            var example = word.Example;
            if (!string.IsNullOrEmpty(example))
            {
                var gap = Cloze(example!, word.De);
                if (gap is not null)
                    output.Add(new Exercise(ExerciseKind.Cloze, word, gap.Value.Missing, prompt: gap.Value.Blanked, promptIsGerman: true));

                var tiles = TilesOf(example!);
                if (tiles.Count >= 3 && tiles.Count <= 9)
                    output.Add(new Exercise(ExerciseKind.Order, word, example!, prompt: word.Ar, tiles: tiles));

                output.Add(new Exercise(ExerciseKind.Dictation, word, example!, spoken: example!));
            }

            output.Add(new Exercise(ExerciseKind.Meaning, word, word.De, prompt: word.Ar));
            return output;
        }

        foreach (var word in words)
        {
            if (exercises.Count >= max) break;
            var candidates = ForWord(word);
            if (candidates.Count == 0) continue;
            exercises.Add(candidates[rng.Next(candidates.Count)]);
        }
        return exercises;
    }

    private static string? ArticleOf(string german)
    {
        foreach (var article in new[] { "der ", "die ", "das " })
            if (german.ToLowerInvariant().StartsWith(article, StringComparison.Ordinal)) return article.Trim();
        return null;
    }

    /// <summary>"Der Tisch ist groß." with `der Tisch` blanked out, plus the missing text.</summary>
    private static (string Blanked, string Missing)? Cloze(string sentence, string german)
    {
        var head = Regex.Split(german, @"\s+")[0].ToLowerInvariant();
        var words = Regex.Split(sentence, @"\s+");
        for (var i = 0; i < words.Length; i++)
        {
            var clean = Regex.Replace(words[i].ToLowerInvariant(), "[.,!?;:„“\"]", string.Empty);
            if (clean == head || clean == german.ToLowerInvariant())
            {
                var missing = Regex.Replace(words[i], "[.,!?;:„“\"]", string.Empty);
                var blanked = (string[])words.Clone();
                blanked[i] = "…" + words[i][missing.Length..];
                return (string.Join(" ", blanked), missing);
            }
        }
        return null;
    }

    private static List<string> TilesOf(string sentence) =>
        Regex.Split(sentence, @"\s+").Where(word => word.Length > 0).ToList();
}

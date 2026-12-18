namespace Masar.Core;

/// <summary>A word to be tested, with the lesson it came from.</summary>
public sealed class Target
{
    public Target(Lesson? lesson, Word word)
    {
        Lesson = lesson;
        Word = word;
    }

    public Lesson? Lesson { get; }
    public Word Word { get; }
}

/// <summary>One recall question: a word, the direction it is asked, and four choices.</summary>
public sealed class Question
{
    public Question(Target target, bool germanFirst, IReadOnlyList<string> options, int answer)
    {
        Target = target;
        GermanFirst = germanFirst;
        Options = options;
        Answer = answer;
    }

    public Target Target { get; }
    public bool GermanFirst { get; }
    public IReadOnlyList<string> Options { get; }
    public int Answer { get; }

    public Word Word => Target.Word;

    public string Prompt => GermanFirst ? Word.De : Word.Ar;

    public string Correct => GermanFirst ? Word.Ar : Word.De;

    public bool OptionsGerman => !GermanFirst;
}

/// <summary>
/// Builds a recall check: questions drawn at random from the targets, German to
/// meaning or meaning to German at random, with three random distractors.
/// </summary>
public static class Questions
{
    public static List<Question> Build(
        IReadOnlyList<Target> targets,
        IReadOnlyList<Word> pool,
        int max = 5,
        Random? random = null)
    {
        var rng = random ?? new Random(0);
        var shuffled = targets.ToList();
        Shuffle(shuffled, rng);
        var questions = new List<Question>();
        var asked = new HashSet<string>();
        foreach (var target in shuffled)
        {
            if (questions.Count >= max) break;
            var word = target.Word;
            if (!asked.Add(word.De)) continue;
            var germanFirst = rng.Next(2) == 0;
            var correct = germanFirst ? word.Ar : word.De;
            var seen = new HashSet<string> { correct };
            var distractors = new List<string>();
            foreach (var other in pool)
            {
                var text = germanFirst ? other.Ar : other.De;
                if (seen.Add(text)) distractors.Add(text);
            }
            Shuffle(distractors, rng);
            var options = distractors.Take(3).ToList();
            options.Add(correct);
            Shuffle(options, rng);
            questions.Add(new Question(target, germanFirst, options, options.IndexOf(correct)));
        }
        return questions;
    }

    public static void Shuffle<T>(IList<T> list, Random rng)
    {
        for (var i = list.Count - 1; i > 0; i--)
        {
            var j = rng.Next(i + 1);
            (list[i], list[j]) = (list[j], list[i]);
        }
    }
}

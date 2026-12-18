using System.Text.Json.Nodes;

namespace Masar.Core;

/// <summary>A video the lesson plays on YouTube.</summary>
public sealed class Video
{
    public Video(string id, string title, int seconds, bool primary = false)
    {
        Id = id;
        Title = title;
        Seconds = seconds;
        Primary = primary;
    }

    public static Video FromJson(JsonObject json) => new(
        Js.S(json, "id"),
        Js.S(json, "title"),
        Js.I(json, "seconds"),
        Js.B(json, "primary"));

    public string Id { get; }
    public string Title { get; }
    public int Seconds { get; }
    public bool Primary { get; }

    public string Url => "https://www.youtube.com/watch?v=" + Id;

    public string Length => (Seconds / 60).ToString() + ":" + (Seconds % 60).ToString("00");
}

/// <summary>A verb's key forms, when the content pack supplies them.</summary>
public sealed class WordVerb
{
    public WordVerb(string? present3 = null, string? praeteritum = null, string? perfekt = null, string? auxiliary = null)
    {
        Present3 = present3;
        Praeteritum = praeteritum;
        Perfekt = perfekt;
        Auxiliary = auxiliary;
    }

    public static WordVerb FromJson(JsonObject json) => new(
        Js.SN(json, "present3"),
        Js.SN(json, "praeteritum"),
        Js.SN(json, "perfekt"),
        Js.SN(json, "auxiliary"));

    public string? Present3 { get; }
    public string? Praeteritum { get; }
    public string? Perfekt { get; }
    public string? Auxiliary { get; }

    /// <summary>"er hilft · half · hat geholfen", skipping any form the pack omits.</summary>
    public string Summary => string.Join(" · ", new[] { Present3, Praeteritum, Perfekt }
        .Where(form => !string.IsNullOrEmpty(form)));

    public bool IsEmpty => Summary.Length == 0;
}

/// <summary>One word of a lesson: the German, its Arabic meaning, and what the pack knows about it.</summary>
public sealed class Word
{
    public Word(
        string de,
        string ar,
        string? example = null,
        string? exampleAr = null,
        string? wordType = null,
        string? plural = null,
        WordVerb? verb = null,
        string? preposition = null,
        string? caseName = null,
        string? forms = null,
        IEnumerable<string>? redemittel = null,
        string? ipa = null)
    {
        De = de;
        Ar = ar;
        Example = example;
        ExampleAr = exampleAr;
        WordType = wordType;
        Plural = plural;
        Verb = verb;
        Preposition = preposition;
        CaseName = caseName;
        Forms = forms;
        Redemittel = (redemittel ?? Array.Empty<string>()).Where(p => !string.IsNullOrEmpty(p)).ToList();
        Ipa = ipa?.Trim();
    }

    public static Word FromJson(JsonObject json)
    {
        var verb = json["verb"] as JsonObject;
        return new Word(
            Js.S(json, "de"),
            Js.S(json, "ar"),
            example: Js.SN(json, "example"),
            exampleAr: Js.SN(json, "exampleAr"),
            wordType: Js.SN(json, "wordType"),
            plural: Js.SN(json, "plural"),
            verb: verb is null ? null : WordVerb.FromJson(verb),
            preposition: Js.SN(json, "preposition"),
            caseName: Js.SN(json, "case"),
            forms: Js.SN(json, "forms"),
            redemittel: Js.Arr(json, "redemittel").Select(Js.S),
            ipa: Js.SN(json, "ipa"));
    }

    public string De { get; }
    public string Ar { get; }
    public string? Example { get; }
    public string? ExampleAr { get; }
    public string? WordType { get; }
    public string? Plural { get; }
    public WordVerb? Verb { get; }
    public string? Preposition { get; }
    public string? CaseName { get; }
    public string? Forms { get; }
    public IReadOnlyList<string> Redemittel { get; }
    public string? Ipa { get; }

    /// <summary>The grammar facts worth showing under the word, already labelled.</summary>
    public IEnumerable<string> Details
    {
        get
        {
            if (!string.IsNullOrEmpty(Plural)) yield return "الجمع: " + Plural;
            if (Verb is { IsEmpty: false }) yield return "التصريف: " + Verb.Summary;
            if ((Verb is null || Verb.IsEmpty) && !string.IsNullOrEmpty(Forms)) yield return "التصريف: " + Forms;
            if (!string.IsNullOrEmpty(Preposition))
            {
                yield return string.IsNullOrEmpty(CaseName)
                    ? "بييجي مع: " + Preposition
                    : "بييجي مع: " + Preposition + " + " + CaseName;
            }
        }
    }

    /// <summary>The German phrase to speak for this word: its example when it has one.</summary>
    public string Speakable => string.IsNullOrEmpty(Example) ? De : Example!;

    public JsonObject ToJson()
    {
        var json = new JsonObject { ["de"] = De, ["ar"] = Ar };
        if (Example is not null) json["example"] = Example;
        if (ExampleAr is not null) json["exampleAr"] = ExampleAr;
        if (WordType is not null) json["wordType"] = WordType;
        if (Plural is not null) json["plural"] = Plural;
        if (Ipa is not null) json["ipa"] = Ipa;
        return json;
    }
}

/// <summary>A grammar note: a title and its lines, in Arabic with the German kept as it is.</summary>
public sealed class Note
{
    public Note(string title, IReadOnlyList<string> lines)
    {
        Title = title;
        Lines = lines;
    }

    public static Note FromJson(JsonObject json) => new(
        Js.S(json, "title"),
        Js.Arr(json, "lines").Select(Js.S).ToList());

    public string Title { get; }
    public IReadOnlyList<string> Lines { get; }
}

/// <summary>One sitting of a long lesson.</summary>
public sealed class LessonSession
{
    public LessonSession(int index, IReadOnlyList<Video> videos, IReadOnlyList<Note> notes, IReadOnlyList<Word> words)
    {
        Index = index;
        Videos = videos;
        Notes = notes;
        Words = words;
    }

    public int Index { get; }
    public IReadOnlyList<Video> Videos { get; }
    public IReadOnlyList<Note> Notes { get; }
    public IReadOnlyList<Word> Words { get; }

    public bool IsEmpty => Videos.Count == 0 && Notes.Count == 0 && Words.Count == 0;
}

/// <summary>Where a lesson sits in the printed book of its level.</summary>
public sealed class BookRange
{
    public BookRange(int start, int end)
    {
        Start = start;
        End = end;
    }

    public int Start { get; }
    public int End { get; }

    /// <summary>
    /// «صفحة 12» for one page, «صفحة 12–14» for a spread. The numbers and the
    /// dash are one left-to-right run: without the isolate the dash is neutral
    /// and the range prints backwards (14–12) inside an Arabic line.
    /// </summary>
    public string Label => Start == End
        ? "صفحة " + Text.Iso(Start.ToString())
        : "صفحة " + Text.Iso(Start + "–" + End);
}

/// <summary>A lesson: its videos, its grammar notes, its words, and its pages in the printed book.</summary>
public sealed class Lesson
{
    public const int SessionTarget = 25;

    public Lesson(
        string id,
        int number,
        string title,
        string subtitle,
        string goal,
        IReadOnlyList<Video> videos,
        IReadOnlyList<Note> notes,
        IReadOnlyList<Word> words,
        BookRange? book = null)
    {
        Id = id;
        Number = number;
        Title = title;
        Subtitle = subtitle;
        Goal = goal;
        Videos = videos;
        Notes = notes;
        Words = words;
        Book = book;
    }

    public static Lesson FromJson(JsonObject json)
    {
        BookRange? book = null;
        if (json["book"] is JsonObject range && range["start"] is not null && range["end"] is not null)
            book = new BookRange(Js.I(range, "start"), Js.I(range, "end"));
        return new Lesson(
            Js.S(json, "id"),
            Js.I(json, "number"),
            Js.S(json, "title"),
            Js.S(json, "subtitle"),
            Js.S(json, "goal"),
            Js.Arr(json, "videos").OfType<JsonObject>().Select(Video.FromJson).ToList(),
            Js.Arr(json, "notes").OfType<JsonObject>().Select(Note.FromJson).ToList(),
            Js.Arr(json, "words").OfType<JsonObject>().Select(Word.FromJson).ToList(),
            book);
    }

    public string Id { get; }
    public int Number { get; }
    public string Title { get; }
    public string Subtitle { get; }
    public string Goal { get; }
    public IReadOnlyList<Video> Videos { get; }
    public IReadOnlyList<Note> Notes { get; }
    public IReadOnlyList<Word> Words { get; }
    public BookRange? Book { get; }

    public Video MainVideo => Videos[0];

    public int Seconds => Videos.Sum(video => video.Seconds);

    public string Length => (int)Math.Round(Seconds / 60.0) + " دقيقة";

    /// <summary>How long the lesson really takes: the video, a minute per note, a third of a minute per word.</summary>
    public int StudyMinutes => (int)Math.Round(Seconds / 60.0) + Notes.Count + (int)Math.Round(Words.Count / 3.0);

    private List<LessonSession>? _sessions;

    /// <summary>The lesson cut into ~25-minute sittings.</summary>
    public IReadOnlyList<LessonSession> Sessions
    {
        get
        {
            if (_sessions is not null) return _sessions;
            if (StudyMinutes <= SessionTarget)
            {
                _sessions = new List<LessonSession> { new(0, Videos, Notes, Words) };
                return _sessions;
            }
            var parts = new List<List<object>>();
            var current = new List<object>();
            double used = 0;
            void Add(object item, double cost)
            {
                if (current.Count > 0 && used + cost > SessionTarget)
                {
                    parts.Add(current);
                    current = new List<object>();
                    used = 0;
                }
                current.Add(item);
                used += cost;
            }
            foreach (var video in Videos) Add(video, video.Seconds / 60.0);
            foreach (var note in Notes) Add(note, 1);
            foreach (var word in Words) Add(word, 1 / 3.0);
            if (current.Count > 0) parts.Add(current);
            _sessions = parts.Select((part, index) => new LessonSession(
                index,
                part.OfType<Video>().ToList(),
                part.OfType<Note>().ToList(),
                part.OfType<Word>().ToList())).ToList();
            return _sessions;
        }
    }

    /// <summary>The sitting he should open: the first one he has not finished.</summary>
    public int FirstOpenSession(ISet<string> doneSessions)
    {
        var all = Sessions;
        foreach (var session in all)
            if (!doneSessions.Contains(Id + "|" + session.Index)) return session.Index;
        return all[^1].Index;
    }
}

/// <summary>A run of lessons with one can-do goal, ending in a checkpoint.</summary>
public sealed class Unit
{
    public Unit(string title, string canDo, int from, int to)
    {
        Title = title;
        CanDo = canDo;
        From = from;
        To = to;
    }

    public static Unit FromJson(JsonObject json) => new(
        Js.S(json, "title"),
        Js.S(json, "canDo"),
        Js.I(json, "from", 1),
        Js.I(json, "to", 1));

    public string Title { get; }
    public string CanDo { get; }
    public int From { get; }
    public int To { get; }

    public bool Holds(Lesson lesson) => lesson.Number >= From && lesson.Number <= To;
}

/// <summary>One level of the course, loaded from one JSON file.</summary>
public sealed class Level
{
    public Level(string code, string title, string line, IReadOnlyList<Lesson> lessons, int orderVersion = 1, IReadOnlyList<Unit>? units = null)
    {
        Code = code;
        Title = title;
        Line = line;
        Lessons = lessons;
        OrderVersion = orderVersion;
        Units = units ?? new List<Unit>
        {
            new(title, line, lessons.Count == 0 ? 1 : lessons[0].Number, lessons.Count == 0 ? 1 : lessons[^1].Number),
        };
    }

    public static Level FromJson(JsonObject json)
    {
        var lessons = Js.Arr(json, "lessons").OfType<JsonObject>().Select(Lesson.FromJson).ToList();
        var units = Js.Arr(json, "units").OfType<JsonObject>().Select(Unit.FromJson).ToList();
        return new Level(
            Js.S(json, "code"),
            Js.S(json, "title"),
            Js.S(json, "line"),
            lessons,
            Js.I(json, "orderVersion", 1),
            units);
    }

    public string Code { get; }
    public string Title { get; }
    public string Line { get; }
    public IReadOnlyList<Lesson> Lessons { get; }
    public int OrderVersion { get; }
    public IReadOnlyList<Unit> Units { get; }

    /// <summary>Themed vocabulary packs: reviewable, never counted as lessons.</summary>
    public List<Lesson> Packs { get; } = new();

    public IEnumerable<Word> AllWords => Lessons.SelectMany(lesson => lesson.Words);

    public int VideoCount => Lessons.Sum(lesson => lesson.Videos.Count);

    public int WordCount => Lessons.Sum(lesson => lesson.Words.Count);

    public Lesson? ById(string id) => Lessons.FirstOrDefault(lesson => lesson.Id == id);

    public Unit? UnitOf(Lesson lesson) => Units.FirstOrDefault(unit => unit.Holds(lesson));

    public List<Lesson> LessonsOf(Unit unit) => Lessons.Where(unit.Holds).ToList();
}

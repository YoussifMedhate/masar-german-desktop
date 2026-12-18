using System.Text.Json.Nodes;

namespace Masar.Core;

/// <summary>One word's place in the review schedule.</summary>
public sealed class WordState
{
    public WordState(int stage = 0, DateTime? due = null, int right = 0, int wrong = 0)
    {
        Stage = stage;
        Due = due ?? new DateTime(2000, 1, 1);
        Right = right;
        Wrong = wrong;
    }

    public int Stage { get; set; }
    public DateTime Due { get; set; }
    public int Right { get; set; }
    public int Wrong { get; set; }

    /// <summary>The FSRS memory state. Null on a card saved before FSRS, until the migration fills it in.</summary>
    public FsrsCard? Card { get; set; }

    public JsonObject ToJson()
    {
        var json = new JsonObject
        {
            ["stage"] = Stage,
            ["due"] = Js.Iso(Due),
            ["right"] = Right,
            ["wrong"] = Wrong,
        };
        if (Card is not null) json["fsrs"] = Card.ToJson();
        return json;
    }

    public static WordState FromJson(JsonObject json)
    {
        var state = new WordState(
            Js.I(json, "stage"),
            Js.DateOr(json, "due", new DateTime(2000, 1, 1)),
            Js.I(json, "right"),
            Js.I(json, "wrong"));
        if (json["fsrs"] is JsonObject card) state.Card = FsrsCard.FromJson(card);
        return state;
    }
}

/// <summary>One grammar rule's card: the FSRS memory state plus the answers that fed it.</summary>
public sealed class GrammarState
{
    public FsrsCard? Card { get; set; }
    public int Right { get; set; }
    public int Wrong { get; set; }
    public DateTime? LastAt { get; set; }
    public bool? LastCorrect { get; set; }

    public JsonObject ToJson()
    {
        var json = new JsonObject { ["right"] = Right, ["wrong"] = Wrong };
        if (Card is not null) json["fsrs"] = Card.ToJson();
        if (LastAt is not null) json["last"] = Js.Iso(LastAt.Value);
        if (LastCorrect is not null) json["ok"] = LastCorrect.Value;
        return json;
    }

    public static GrammarState FromJson(JsonObject json)
    {
        var state = new GrammarState
        {
            Right = Js.I(json, "right"),
            Wrong = Js.I(json, "wrong"),
            LastAt = Js.Date(json["last"]),
        };
        if (json["fsrs"] is JsonObject card) state.Card = FsrsCard.FromJson(card);
        if (json["ok"] is JsonValue ok && ok.TryGetValue<bool>(out var flag)) state.LastCorrect = flag;
        return state;
    }
}

/// <summary>A word that is due, with the lesson that holds it.</summary>
public sealed class DueWord
{
    public DueWord(Lesson lesson, Word word, WordState state)
    {
        Lesson = lesson;
        Word = word;
        State = state;
    }

    public Lesson Lesson { get; }
    public Word Word { get; }
    public WordState State { get; }
}

/// <summary>One wrong answer, kept so mistakes can be grouped into patterns later.</summary>
public sealed class Mistake
{
    public Mistake(string wordKey, string german, string kind, string? pattern, DateTime at)
    {
        WordKey = wordKey;
        German = german;
        Kind = kind;
        Pattern = pattern;
        At = at;
    }

    public static Mistake FromJson(JsonObject json) => new(
        Js.S(json, "word"),
        Js.S(json, "de"),
        Js.S(json, "kind"),
        Js.SN(json, "pattern"),
        Js.DateOr(json, "at", new DateTime(2000, 1, 1)));

    public string WordKey { get; }
    public string German { get; }
    public string Kind { get; }
    public string? Pattern { get; }
    public DateTime At { get; }

    public JsonObject ToJson() => new()
    {
        ["word"] = WordKey,
        ["de"] = German,
        ["kind"] = Kind,
        ["pattern"] = Pattern,
        ["at"] = Js.Iso(At),
    };
}

/// <summary>A saved unit checkpoint: how many he got right in each of the four skills, and when.</summary>
public sealed class CheckpointResult
{
    public CheckpointResult(Dictionary<string, int[]> skills, DateTime at)
    {
        Skills = skills;
        At = at;
    }

    public static CheckpointResult FromJson(JsonObject json)
    {
        var skills = new Dictionary<string, int[]>();
        if (json["skills"] is JsonObject raw)
        {
            foreach (var (key, value) in raw)
            {
                if (value is JsonArray array && array.Count == 2)
                    skills[key] = new[] { Js.I(array[0]), Js.I(array[1]) };
            }
        }
        return new CheckpointResult(skills, Js.DateOr(json, "at", new DateTime(2000, 1, 1)));
    }

    /// <summary>Skill name to [right, asked].</summary>
    public Dictionary<string, int[]> Skills { get; }
    public DateTime At { get; }

    public int Right => Skills.Values.Sum(value => value[0]);
    public int Total => Skills.Values.Sum(value => value[1]);

    public int RightOf(string skill) => Skills.TryGetValue(skill, out var value) ? value[0] : 0;
    public int TotalOf(string skill) => Skills.TryGetValue(skill, out var value) ? value[1] : 0;

    public JsonObject ToJson()
    {
        var skills = new JsonObject();
        foreach (var (key, value) in Skills) skills[key] = new JsonArray(value[0], value[1]);
        return new JsonObject { ["skills"] = skills, ["at"] = Js.Iso(At) };
    }
}

/// <summary>
/// Everything the app remembers: which lessons are finished, where each word
/// sits in the spaced schedule, and which days he studied. The document it
/// writes is the Android app's progress format, version 8.
/// </summary>
public sealed class Store
{
    public const int ProgressVersion = 8;
    public const string OwnLessonId = "own";
    public static readonly TimeSpan RelearnGap = TimeSpan.FromMinutes(10);
    public static readonly int[] Intervals = { 1, 3, 7, 16, 35, 75 };
    public static readonly int[] NewCardChoices = { 5, 10, 15, 20, 30, 40 };
    public static readonly int[] SessionCapChoices = { 20, 40, 60, 100 };

    private readonly IStorage _storage;
    private readonly Func<DateTime> _clock;

    public Store(IStorage storage, IReadOnlyList<Level> levels, Func<DateTime>? clock = null, string activeLevel = "A1")
    {
        _storage = storage;
        _clock = clock ?? (() => DateTime.Now);
        Levels = levels;
        ActiveLevel = activeLevel;
    }

    /// <summary>Raised after any change a screen should redraw for.</summary>
    public event Action? Changed;

    public IReadOnlyList<Level> Levels { get; }
    public string ActiveLevel { get; set; }
    public List<Word> OwnWords { get; } = new();
    public HashSet<string> DoneLessons { get; } = new();
    public HashSet<string> WatchedVideos { get; } = new();
    public HashSet<string> DoneSessions { get; } = new();
    public Dictionary<string, CheckpointResult> Checkpoints { get; } = new();
    public Fsrs Fsrs { get; } = new();
    public List<Mistake> Mistakes { get; } = new();
    public ExamAttempt? ExamAttempt { get; set; }
    public int NewCardsPerDay { get; set; } = 15;
    public int SessionCap { get; set; } = 60;
    public Dictionary<string, WordState> Words { get; } = new();
    public Dictionary<string, GrammarState> Grammar { get; } = new();
    public Dictionary<string, ReadingResult> Reading { get; } = new();
    public int Xp { get; set; }
    public HashSet<string> XpAwards { get; } = new();
    public HashSet<string> Favourites { get; } = new();
    public HashSet<string> StudyDays { get; } = new();
    public Dictionary<string, string> Notes { get; } = new();
    public Dictionary<string, int> Skills { get; } = new();
    public Dictionary<string, string> StartLessons { get; } = new();
    public string Appearance { get; set; } = "system";
    public DateTime? LastBackupAt { get; set; }
    public bool Loaded { get; private set; }

    public DateTime Now => _clock();

    public IEnumerable<Lesson> Lessons => Levels.SelectMany(level => level.Lessons);

    public IEnumerable<Lesson> PackLessons => Levels.SelectMany(level => level.Packs);

    public Lesson OwnLesson => new(
        OwnLessonId,
        0,
        "كلماتي",
        "Meine Wörter",
        "كلمات ضفتها بنفسك، وبتدخل المراجعة زي أي كلمة تانية.",
        Array.Empty<Video>(),
        Array.Empty<Note>(),
        OwnWords.ToList());

    public List<Lesson> ReviewLessons
    {
        get
        {
            var lessons = new List<Lesson>();
            lessons.AddRange(Lessons);
            lessons.AddRange(PackLessons);
            if (OwnWords.Count > 0) lessons.Add(OwnLesson);
            return lessons;
        }
    }

    public Level? LevelByCode(string code) => Levels.FirstOrDefault(level => level.Code == code);

    public Level? ActiveLevelData => LevelByCode(ActiveLevel) ?? Levels.FirstOrDefault();

    /// <summary>A word's identity is the word itself and its meaning, not the lesson it appeared in.</summary>
    public static string WordKey(Word word) => Norm(word.De) + "#" + Norm(word.Ar);

    private static string Norm(string value) =>
        string.Join(" ", value.ToLowerInvariant().Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));

    public Lesson? LessonOf(string id) => Lessons.FirstOrDefault(lesson => lesson.Id == id);

    /// <summary>The lesson that closes a level replays earlier videos, so it is exempt from duplicate rules.</summary>
    public bool IsReviewLesson(Lesson lesson)
    {
        var level = LevelByCode(lesson.Id.Split('-')[0].ToUpperInvariant());
        if (level is null || level.Lessons.Count == 0) return false;
        if (level.Lessons[^1].Id != lesson.Id) return false;
        var earlier = level.Lessons.Where(other => other.Id != lesson.Id)
            .SelectMany(other => other.Videos).Select(video => video.Id).ToHashSet();
        return lesson.Videos.Count > 0 && lesson.Videos.All(video => earlier.Contains(video.Id));
    }

    public void Load()
    {
        var raw = _storage.Read();
        if (!string.IsNullOrEmpty(raw))
        {
            try
            {
                Apply(Js.Parse(raw!));
            }
            catch
            {
                // A corrupt file should never keep him out of the app.
                ClearProgress();
            }
        }
        Loaded = true;
        Changed?.Invoke();
    }

    private void Apply(JsonObject data)
    {
        Xp = Js.I(data, "xp");
        XpAwards.Clear();
        foreach (var key in Js.Arr(data, "xpAwards")) XpAwards.Add(Js.S(key));

        OwnWords.Clear();
        foreach (var raw in Js.Arr(data, "own").OfType<JsonObject>()) OwnWords.Add(Word.FromJson(raw));

        Reading.Clear();
        if (data["reading"] is JsonObject reading)
            foreach (var (key, value) in reading)
                if (value is JsonObject entry) Reading[key] = ReadingResult.FromJson(entry);

        Appearance = Js.SN(data, "appearance") ?? "system";
        LastBackupAt = Js.Date(data["lastBackup"]);
        var storedLevel = Js.SN(data, "activeLevel");
        if (storedLevel is not null && LevelByCode(storedLevel) is not null) ActiveLevel = storedLevel;

        DoneLessons.Clear();
        foreach (var id in Js.Arr(data, "done")) DoneLessons.Add(Js.S(id));
        StudyDays.Clear();
        foreach (var day in Js.Arr(data, "days")) StudyDays.Add(Js.S(day));
        WatchedVideos.Clear();
        foreach (var key in Js.Arr(data, "videos")) WatchedVideos.Add(Js.S(key));
        DoneSessions.Clear();
        foreach (var key in Js.Arr(data, "sessions")) DoneSessions.Add(Js.S(key));
        Favourites.Clear();
        foreach (var key in Js.Arr(data, "favs")) Favourites.Add(Js.S(key));

        // A file replaces everything: an attempt or a grammar card that the
        // file does not carry must not survive the import.
        ExamAttempt = data["exam"] is JsonObject exam ? ExamAttempt.FromJson(exam) : null;
        Grammar.Clear();
        if (data["grammar"] is JsonObject grammar)
            foreach (var (key, value) in grammar)
                if (value is JsonObject entry) Grammar[key] = GrammarState.FromJson(entry);

        if (data["newPerDay"] is not null) NewCardsPerDay = Math.Clamp(Js.I(data, "newPerDay"), 0, 100);
        if (data["cap"] is not null) SessionCap = Math.Clamp(Js.I(data, "cap"), 5, 500);

        Mistakes.Clear();
        foreach (var entry in Js.Arr(data, "mistakes").OfType<JsonObject>()) Mistakes.Add(Mistake.FromJson(entry));

        Checkpoints.Clear();
        if (data["checkpoints"] is JsonObject checkpoints)
            foreach (var (key, value) in checkpoints)
                if (value is JsonObject entry) Checkpoints[key] = CheckpointResult.FromJson(entry);

        var version = Js.I(data, "v", 1);
        Notes.Clear();
        if (data["notes"] is JsonObject notes)
            foreach (var (key, value) in notes)
                if (value is JsonValue note && note.TryGetValue<string>(out var text) && text.Trim().Length > 0)
                    Notes[key] = text;

        Skills.Clear();
        if (data["skills"] is JsonObject skills)
            foreach (var (key, value) in skills) Skills[key] = Js.I(value);

        StartLessons.Clear();
        if (data["startLessons"] is JsonObject starts)
            foreach (var (key, value) in starts)
                if (Js.S(value).Length > 0) StartLessons[key] = Js.S(value);

        Words.Clear();
        if (data["words"] is JsonObject words)
        {
            foreach (var (key, value) in words)
            {
                if (value is not JsonObject entry) continue;
                var moved = version >= 2 ? key : MigrateKey(key);
                if (moved is null) continue;
                MergeState(Words, moved, WordState.FromJson(entry));
            }
        }
    }

    /// <summary>Version 1 keyed a word by `lessonId|German`; move those cards onto the word's own identity.</summary>
    private string? MigrateKey(string oldKey)
    {
        var at = oldKey.LastIndexOf('|');
        var german = Norm(at < 0 ? oldKey : oldKey[(at + 1)..]);
        foreach (var lesson in Lessons)
            foreach (var word in lesson.Words)
                if (Norm(word.De) == german) return WordKey(word);
        return null;
    }

    private static void MergeState(Dictionary<string, WordState> into, string key, WordState state)
    {
        if (!into.TryGetValue(key, out var existing))
        {
            into[key] = state;
            return;
        }
        var furthest = state.Stage > existing.Stage ? state : existing;
        existing.Stage = furthest.Stage;
        existing.Due = furthest.Due;
        if (state.Right > existing.Right) existing.Right = state.Right;
        if (state.Wrong > existing.Wrong) existing.Wrong = state.Wrong;
    }

    private void ClearProgress()
    {
        DoneLessons.Clear();
        WatchedVideos.Clear();
        DoneSessions.Clear();
        Checkpoints.Clear();
        Mistakes.Clear();
        Words.Clear();
        StudyDays.Clear();
        Favourites.Clear();
        Notes.Clear();
        Skills.Clear();
        StartLessons.Clear();
    }

    private string Encode()
    {
        var json = new JsonObject
        {
            ["v"] = ProgressVersion,
            ["appearance"] = Appearance,
            ["activeLevel"] = ActiveLevel,
            ["done"] = new JsonArray(DoneLessons.OrderBy(x => x, StringComparer.Ordinal).Select(x => (JsonNode)x!).ToArray()),
            ["videos"] = new JsonArray(WatchedVideos.OrderBy(x => x, StringComparer.Ordinal).Select(x => (JsonNode)x!).ToArray()),
            ["sessions"] = new JsonArray(DoneSessions.OrderBy(x => x, StringComparer.Ordinal).Select(x => (JsonNode)x!).ToArray()),
            ["newPerDay"] = NewCardsPerDay,
            ["cap"] = SessionCap,
            ["favs"] = new JsonArray(Favourites.OrderBy(x => x, StringComparer.Ordinal).Select(x => (JsonNode)x!).ToArray()),
            ["days"] = new JsonArray(StudyDays.OrderBy(x => x, StringComparer.Ordinal).Select(x => (JsonNode)x!).ToArray()),
        };

        var checkpoints = new JsonObject();
        foreach (var (key, value) in Checkpoints) checkpoints[key] = value.ToJson();
        json["checkpoints"] = checkpoints;

        var mistakes = new JsonArray();
        foreach (var mistake in Mistakes) mistakes.Add(mistake.ToJson());
        json["mistakes"] = mistakes;

        if (ExamAttempt is not null) json["exam"] = ExamAttempt.ToJson();

        var words = new JsonObject();
        foreach (var (key, value) in Words) words[key] = value.ToJson();
        json["words"] = words;

        var grammar = new JsonObject();
        foreach (var (key, value) in Grammar) grammar[key] = value.ToJson();
        json["grammar"] = grammar;

        if (Reading.Count > 0)
        {
            var reading = new JsonObject();
            foreach (var (key, value) in Reading) reading[key] = value.ToJson();
            json["reading"] = reading;
        }

        if (OwnWords.Count > 0)
        {
            var own = new JsonArray();
            foreach (var word in OwnWords) own.Add(word.ToJson());
            json["own"] = own;
        }

        var notes = new JsonObject();
        foreach (var (key, value) in Notes) notes[key] = value;
        json["notes"] = notes;

        var skills = new JsonObject();
        foreach (var (key, value) in Skills) skills[key] = value;
        json["skills"] = skills;

        var starts = new JsonObject();
        foreach (var (key, value) in StartLessons) starts[key] = value;
        json["startLessons"] = starts;

        if (LastBackupAt is not null) json["lastBackup"] = Js.Iso(LastBackupAt.Value);
        if (Xp > 0) json["xp"] = Xp;
        if (XpAwards.Count > 0)
            json["xpAwards"] = new JsonArray(XpAwards.OrderBy(x => x, StringComparer.Ordinal).Select(x => (JsonNode)x!).ToArray());

        return json.ToJsonString();
    }

    public string Note(string lessonId) => Notes.TryGetValue(lessonId, out var text) ? text : string.Empty;

    public void SetNote(string lessonId, string text)
    {
        var trimmed = text.Trim();
        if (trimmed.Length == 0) Notes.Remove(lessonId);
        else Notes[lessonId] = trimmed;
        Save();
        Changed?.Invoke();
    }

    public int Skill(string name) => Skills.TryGetValue(name, out var value) ? value : 0;

    public void BumpSkill(string name, int by = 1)
    {
        Skills[name] = Skill(name) + by;
        Save();
        Changed?.Invoke();
    }

    public Lesson? StartLessonFor(string levelCode) =>
        StartLessons.TryGetValue(levelCode, out var id)
            ? Lessons.FirstOrDefault(lesson => lesson.Id == id)
            : null;

    public void SetStartLesson(string levelCode, Lesson lesson)
    {
        StartLessons[levelCode] = lesson.Id;
        Save();
        Changed?.Invoke();
    }

    public void Save() => _storage.Write(Encode());

    public string ExportJson() => Encode();

    /// <summary>Records that a copy of his progress really left the app.</summary>
    public void MarkBackup(DateTime at)
    {
        LastBackupAt = at;
        Save();
        Changed?.Invoke();
    }

    public static ProgressPeek Peek(string raw) => ProgressPeek.Of(raw);

    /// <summary>Replaces everything with a pasted progress file.</summary>
    public void ImportJson(string raw)
    {
        var decoded = Js.Parse(raw);
        var version = decoded["v"];
        if (version is null || Js.I(version) < 1) throw new FormatException("الملف مش من مسار ألماني");
        if (Js.I(version) > ProgressVersion) throw new FormatException("الملف من نسخة أحدث من التطبيق");
        ClearProgress();
        Apply(decoded);
        Save();
        Changed?.Invoke();
    }

    public bool IsDone(string lessonId) => DoneLessons.Contains(lessonId);

    public bool VideoWatched(string lessonId, string videoId) => WatchedVideos.Contains(lessonId + "|" + videoId);

    public void SetVideoWatched(string lessonId, string videoId, bool watched)
    {
        var key = lessonId + "|" + videoId;
        if (watched) WatchedVideos.Add(key);
        else WatchedVideos.Remove(key);
        Save();
        Changed?.Invoke();
    }

    public int WatchedCountOf(Lesson lesson) => lesson.Videos.Count(video => VideoWatched(lesson.Id, video.Id));

    public bool SessionDone(string lessonId, int index) => DoneSessions.Contains(lessonId + "|" + index);

    public int SessionsDoneOf(Lesson lesson) => lesson.Sessions.Count(session => SessionDone(lesson.Id, session.Index));

    public void MarkSessionDone(string lessonId, int index)
    {
        DoneSessions.Add(lessonId + "|" + index);
        Save();
        Changed?.Invoke();
    }

    public void ClearSessionDone(string lessonId, int index)
    {
        DoneSessions.Remove(lessonId + "|" + index);
        Save();
        Changed?.Invoke();
    }

    /// <summary>The lessons his misses came from, worst first.</summary>
    public List<(Lesson Lesson, int Count)> WeakLessonsByMistakes()
    {
        var counts = new Dictionary<string, int>();
        foreach (var mistake in Mistakes)
            counts[mistake.WordKey] = (counts.TryGetValue(mistake.WordKey, out var n) ? n : 0) + 1;
        var byLesson = new Dictionary<string, int>();
        var seen = new HashSet<string>();
        foreach (var lesson in ReviewLessons)
            foreach (var word in lesson.Words)
            {
                var key = WordKey(word);
                if (!seen.Add(key)) continue;
                if (!counts.TryGetValue(key, out var count)) continue;
                byLesson[lesson.Id] = (byLesson.TryGetValue(lesson.Id, out var existing) ? existing : 0) + count;
            }
        var output = new List<(Lesson, int)>();
        foreach (var (id, count) in byLesson)
        {
            var lesson = LessonOf(id);
            if (lesson is not null) output.Add((lesson, count));
        }
        output.Sort((a, b) => b.Item2.CompareTo(a.Item2));
        return output;
    }

    /// <summary>The grammar patterns behind his misses, most frequent first.</summary>
    public List<(string Pattern, int Count)> WeakPatterns()
    {
        var counts = new Dictionary<string, int>();
        foreach (var mistake in Mistakes)
        {
            if (mistake.Pattern is null) continue;
            counts[mistake.Pattern] = (counts.TryGetValue(mistake.Pattern, out var n) ? n : 0) + 1;
        }
        var output = counts.Select(entry => (entry.Key, entry.Value)).ToList();
        output.Sort((a, b) => b.Item2.CompareTo(a.Item2));
        return output;
    }

    /// <summary>A unit's identity is its level and where it starts.</summary>
    public static string UnitKey(string levelCode, Unit unit) => levelCode + "|u" + unit.From;

    public CheckpointResult? CheckpointOf(string levelCode, Unit unit) =>
        Checkpoints.TryGetValue(UnitKey(levelCode, unit), out var result) ? result : null;

    public void SaveCheckpoint(string levelCode, Unit unit, CheckpointResult result)
    {
        Checkpoints[UnitKey(levelCode, unit)] = result;
        Award("cp:" + UnitKey(levelCode, unit), Masar.Core.Xp.Checkpoint);
        MarkStudied();
        Save();
        Changed?.Invoke();
    }

    public int DoneCount(IEnumerable<Lesson> of) => of.Count(lesson => IsDone(lesson.Id));

    public double ProgressOf(IReadOnlyCollection<Lesson> of) => of.Count == 0 ? 0 : DoneCount(of) / (double)of.Count;

    public Lesson? NextLesson(IReadOnlyCollection<Lesson> of) => of.FirstOrDefault(lesson => !IsDone(lesson.Id));

    /// <summary>One entry per word, not per lesson: a word repeated across lessons is a single card.</summary>
    public List<DueWord> DueQueue(IEnumerable<Lesson> of, int? limit = null)
    {
        var queue = new List<DueWord>();
        var seen = new HashSet<string>();
        var current = Now;
        foreach (var lesson in of)
            foreach (var word in lesson.Words)
            {
                if (!seen.Add(WordKey(word))) continue;
                if (!Words.TryGetValue(WordKey(word), out var state)) continue;
                if (state.Due <= current) queue.Add(new DueWord(lesson, word, state));
            }
        queue.Sort((a, b) => a.State.Due.CompareTo(b.State.Due));
        var cap = limit ?? queue.Count;
        return queue.Count > cap ? queue.GetRange(0, cap) : queue;
    }

    public int DueCount(IEnumerable<Lesson> of)
    {
        var current = Now;
        var seen = new HashSet<string>();
        var count = 0;
        foreach (var lesson in of)
            foreach (var word in lesson.Words)
            {
                if (!seen.Add(WordKey(word))) continue;
                if (Words.TryGetValue(WordKey(word), out var state) && state.Due <= current) count++;
            }
        return count;
    }

    public void StartExam(ExamPlan plan)
    {
        ExamAttempt = ExamAttempt.Start(plan, Now);
        Save();
        Changed?.Invoke();
    }

    public void SaveExam(ExamAttempt attempt)
    {
        ExamAttempt = attempt;
        if (attempt.Answers.Count > 0)
        {
            Award("exam:" + attempt.LevelCode + ":" + new DateTimeOffset(attempt.SectionStartedAt).ToUnixTimeMilliseconds(), Masar.Core.Xp.Checkpoint);
            MarkStudied();
        }
        Save();
        Changed?.Invoke();
    }

    public void ClearExam()
    {
        ExamAttempt = null;
        Save();
        Changed?.Invoke();
    }

    public void SetSessionCap(int value)
    {
        SessionCap = Math.Clamp(value, 5, 500);
        Save();
        Changed?.Invoke();
    }

    public void SetNewCardsPerDay(int value)
    {
        NewCardsPerDay = Math.Clamp(value, 0, 100);
        Save();
        Changed?.Invoke();
    }

    /// <summary>How many new words were introduced today.</summary>
    public int NewIntroducedToday
    {
        get
        {
            var count = 0;
            foreach (var state in Words.Values)
            {
                var card = state.Card;
                if (card is null) continue;
                // The day the card entered the schedule, not the day of its
                // latest answer: otherwise answering a word again today frees a
                // place in the cap and more new words slip in.
                var introduced = card.FirstReview ?? card.LastReview;
                if (introduced is null) continue;
                if (Text.DayKey(introduced.Value) == Text.DayKey(Now)) count++;
            }
            return count;
        }
    }

    public int NewRoomToday => Math.Clamp(NewCardsPerDay - NewIntroducedToday, 0, NewCardsPerDay);

    /// <summary>The new words the session may introduce today, in lesson order.</summary>
    public List<DueWord> NewQueue(IEnumerable<Lesson> of, int? limit = null)
    {
        var room = limit ?? NewRoomToday;
        var output = new List<DueWord>();
        var seen = new HashSet<string>();
        foreach (var lesson in of.Where(lesson => lesson.Id != OwnLessonId))
            foreach (var word in lesson.Words)
            {
                var key = WordKey(word);
                if (!seen.Add(key)) continue;
                if (Words.ContainsKey(key)) continue;
                if (output.Count >= room) break;
                output.Add(new DueWord(lesson, word, new WordState(0, Now)));
            }
        // His own words are the ones he asked for by hand, so the daily cap does not hold them back.
        foreach (var lesson in of.Where(lesson => lesson.Id == OwnLessonId))
            foreach (var word in lesson.Words)
            {
                var key = WordKey(word);
                if (!seen.Add(key)) continue;
                if (Words.ContainsKey(key)) continue;
                output.Add(new DueWord(lesson, word, new WordState(0, Now)));
            }
        return output;
    }

    public DateTime? NextDue(IEnumerable<Lesson> of)
    {
        DateTime? next = null;
        var seen = new HashSet<string>();
        foreach (var lesson in of)
            foreach (var word in lesson.Words)
            {
                if (!seen.Add(WordKey(word))) continue;
                if (!Words.TryGetValue(WordKey(word), out var state)) continue;
                if (state.Due <= Now) continue;
                if (next is null || state.Due < next) next = state.Due;
            }
        return next;
    }

    /// <summary>The lesson's words that have never been asked: no card, no schedule.</summary>
    public List<Word> NewWordsOf(Lesson lesson)
    {
        var seen = new HashSet<string>();
        return lesson.Words.Where(word => !Words.ContainsKey(WordKey(word)) && seen.Add(WordKey(word))).ToList();
    }

    /// <summary>Pays an amount once for a key, so the same work never pays twice.</summary>
    private void Award(string key, int amount)
    {
        if (!XpAwards.Add(key)) return;
        Xp += amount;
    }

    public int XpLevel => Masar.Core.Xp.LevelFor(Xp);

    private void MarkStudied() => StudyDays.Add(Text.DayKey(Now));

    /// <summary>Seeds the schedule from the recall check at the end of a lesson.</summary>
    public void CompleteLesson(Lesson lesson, IEnumerable<Word>? correct = null, IEnumerable<Word>? missed = null)
    {
        DoneLessons.Add(lesson.Id);
        Award("lesson:" + lesson.Id, Masar.Core.Xp.Lesson);
        MarkStudied();
        var current = Now;
        var rightKeys = (correct ?? Array.Empty<Word>()).Select(WordKey).ToHashSet();
        var missedKeys = (missed ?? Array.Empty<Word>()).Select(WordKey).ToHashSet();
        foreach (var word in lesson.Words)
        {
            var key = WordKey(word);
            var wasRight = rightKeys.Contains(key);
            var missedThisOne = missedKeys.Contains(key);
            if (!wasRight && !missedThisOne) continue;
            if (!Words.TryGetValue(key, out var existing))
            {
                Words[key] = new WordState(
                    missedThisOne ? 0 : 1,
                    missedThisOne ? current : current.AddDays(Intervals[0]),
                    missedThisOne ? 0 : 1,
                    missedThisOne ? 1 : 0);
                continue;
            }
            if (missedThisOne)
            {
                existing.Stage = 0;
                existing.Due = current;
                existing.Wrong += 1;
            }
            else
            {
                existing.Right += 1;
                if (existing.Stage < 1)
                {
                    existing.Stage = 1;
                    existing.Due = current.AddDays(Intervals[0]);
                }
            }
        }
        StudyDays.Add(Text.DayKey(current));
        Save();
        Changed?.Invoke();
    }

    /// <summary>One review answer. Right moves the word on; wrong brings it back later the same day.</summary>
    public void Review(Word word, bool correct, string kind = "recall")
    {
        var key = WordKey(word);
        var state = Words.TryGetValue(key, out var existing) ? existing : new WordState(0, Now);
        var current = Now;
        var card = Fsrs.Answer(state.Card ?? MigratedCard(state, word), correct ? Grade.Good : Grade.Again, current);
        if (correct)
        {
            state.Right += 1;
            state.Stage = Math.Clamp(state.Stage + 1, 1, Intervals.Length);
        }
        else
        {
            state.Wrong += 1;
            // A wrong answer drops the card two stages, not to the start.
            state.Stage = Math.Clamp(state.Stage - 2, 0, Intervals.Length);
        }
        if (!correct) card = card.With(due: current.Add(RelearnGap));
        state.Card = card;
        state.Due = card.Due;
        Words[key] = state;
        if (correct) Award("w:" + WordKey(word) + "#" + kind, Masar.Core.Xp.Answer);
        StudyDays.Add(Text.DayKey(current));
        if (!correct) LogMistake(word, kind);
        Save();
        Changed?.Invoke();
    }

    /// <summary>A card saved before FSRS: its stability comes from the interval it was already on.</summary>
    public FsrsCard MigratedCard(WordState state, Word word)
    {
        var gap = (state.Due - Now).Days;
        var scheduled = gap > 0 ? gap : 1;
        var answers = state.Right + state.Wrong;
        var accuracy = answers == 0 ? 0.9 : state.Right / (double)answers;
        var difficulty = Math.Clamp(
            Fsrs.MinimumDifficulty + (1 - accuracy) * (Fsrs.MaximumDifficulty - Fsrs.MinimumDifficulty),
            Fsrs.MinimumDifficulty,
            Fsrs.MaximumDifficulty);
        return new FsrsCard(
            scheduled,
            difficulty,
            state.Due,
            answers == 0 ? 0 : answers,
            state.Wrong,
            Now.AddDays(-scheduled));
    }

    /// <summary>One answer on a grammar item; the rule's card goes through the same scheduler.</summary>
    public void AnswerRule(string rule, bool correct)
    {
        if (!Grammar.TryGetValue(rule, out var state)) Grammar[rule] = state = new GrammarState();
        var current = Now;
        state.Card = Fsrs.Answer(state.Card ?? NewRuleCard(current), correct ? Grade.Good : Grade.Again, current);
        if (correct) state.Right += 1;
        else state.Wrong += 1;
        state.LastAt = current;
        state.LastCorrect = correct;
        MarkStudied();
        Save();
        Changed?.Invoke();
    }

    /// <summary>Adds a word he typed in. The same German and Arabic pair is not added twice.</summary>
    public bool AddOwnWord(string de, string ar, string? plural = null, string? example = null, string? exampleAr = null, string? wordType = null)
    {
        var german = de.Trim();
        var arabic = ar.Trim();
        if (german.Length == 0 || arabic.Length == 0) return false;
        var word = new Word(
            german,
            arabic,
            example: string.IsNullOrWhiteSpace(example) ? null : example!.Trim(),
            exampleAr: string.IsNullOrWhiteSpace(exampleAr) ? null : exampleAr!.Trim(),
            wordType: wordType,
            plural: string.IsNullOrWhiteSpace(plural) ? null : plural!.Trim());
        if (OwnWords.Any(existing => WordKey(existing) == WordKey(word))) return false;
        OwnWords.Add(word);
        MarkStudied();
        Save();
        Changed?.Invoke();
        return true;
    }

    /// <summary>Takes a word of his own back out, and its schedule with it.</summary>
    public void RemoveOwnWord(Word word)
    {
        OwnWords.RemoveAll(existing => WordKey(existing) == WordKey(word));
        Words.Remove(WordKey(word));
        Save();
        Changed?.Invoke();
    }

    /// <summary>Records how a graded text went. Only the last attempt is kept.</summary>
    public void RecordReading(string textId, int correct, int total)
    {
        Reading[textId] = new ReadingResult(correct, total, Now);
        if (total > 0 && correct / (double)total >= ReadingResult.PassMark) Award("text:" + textId, Masar.Core.Xp.Reading);
        MarkStudied();
        Save();
        Changed?.Invoke();
    }

    private static FsrsCard NewRuleCard(DateTime current) => new(0, 0, current);

    public void LogMistake(Word word, string kind)
    {
        Mistakes.Add(new Mistake(WordKey(word), word.De, kind, PatternOf(word), Now));
        while (Mistakes.Count > 600) Mistakes.RemoveAt(0);
    }

    /// <summary>The grammar pattern a word belongs to, from what the content says about it.</summary>
    public static string? PatternOf(Word word)
    {
        if (!string.IsNullOrEmpty(word.Preposition)) return "preposition-case";
        if (!string.IsNullOrEmpty(word.Plural)) return "plural";
        if (word.Verb is { IsEmpty: false }) return "verb-forms";
        if (!string.IsNullOrEmpty(word.Forms)) return "verb-forms";
        if (word.WordType == "adjective") return "adjective-ending";
        return null;
    }

    public void SetActiveLevel(string code)
    {
        if (ActiveLevel == code || LevelByCode(code) is null) return;
        ActiveLevel = code;
        Changed?.Invoke();
        Save();
    }

    public void SetAppearance(string value)
    {
        Appearance = value;
        Changed?.Invoke();
        Save();
    }

    public void Reset()
    {
        DoneLessons.Clear();
        Words.Clear();
        StudyDays.Clear();
        Save();
        Changed?.Invoke();
    }

    /// <summary>Days in a row he studied, counting back from today.</summary>
    public int Streak
    {
        get
        {
            if (StudyDays.Count == 0) return 0;
            var day = Now.Date;
            if (!StudyDays.Contains(Text.DayKey(day)))
            {
                day = day.AddDays(-1);
                if (!StudyDays.Contains(Text.DayKey(day))) return 0;
            }
            var count = 0;
            while (StudyDays.Contains(Text.DayKey(day)))
            {
                count++;
                day = day.AddDays(-1);
            }
            return count;
        }
    }

    /// <summary>Words he has got wrong at least once, worst first.</summary>
    public List<DueWord> WeakWords(int limit = 100)
    {
        var found = new List<DueWord>();
        var seen = new HashSet<string>();
        foreach (var lesson in ReviewLessons)
            foreach (var word in lesson.Words)
            {
                var key = WordKey(word);
                if (!seen.Add(key)) continue;
                if (!Words.TryGetValue(key, out var state) || state.Wrong == 0) continue;
                found.Add(new DueWord(lesson, word, state));
            }
        found.Sort((a, b) =>
        {
            var byWrong = b.State.Wrong.CompareTo(a.State.Wrong);
            return byWrong != 0 ? byWrong : a.State.Due.CompareTo(b.State.Due);
        });
        return found.Count > limit ? found.GetRange(0, limit) : found;
    }

    /// <summary>Starred words, in lesson order.</summary>
    public List<DueWord> FavouriteWords()
    {
        var output = new List<DueWord>();
        foreach (var lesson in ReviewLessons)
            foreach (var word in lesson.Words)
            {
                var key = WordKey(word);
                if (Favourites.Contains(key))
                    output.Add(new DueWord(lesson, word, Words.TryGetValue(key, out var state) ? state : new WordState()));
            }
        return output;
    }

    public bool IsFavourite(Word word) => Favourites.Contains(WordKey(word));

    public int FavouriteCount => Favourites.Count;

    public void ToggleFavourite(Word word)
    {
        var key = WordKey(word);
        if (!Favourites.Remove(key)) Favourites.Add(key);
        Save();
        Changed?.Invoke();
    }

    public int TrackedWords => Words.Count;

    /// <summary>One card per word, not one per place the word appears.</summary>
    public int ReviewWordCount
    {
        get
        {
            var seen = new HashSet<string>();
            foreach (var lesson in ReviewLessons)
                foreach (var word in lesson.Words)
                    seen.Add(WordKey(word));
            return seen.Count;
        }
    }

    public int SettledWords => Words.Values.Count(state => state.Stage >= 3);
}

/// <summary>A progress file's shape, read without applying it.</summary>
public sealed class ProgressPeek
{
    public ProgressPeek(int version, int words, int lessons)
    {
        Version = version;
        Words = words;
        Lessons = lessons;
    }

    public int Version { get; }
    public int Words { get; }
    public int Lessons { get; }

    public static ProgressPeek Of(string raw)
    {
        var decoded = Js.Parse(raw);
        var version = decoded["v"];
        if (version is null || Js.I(version) < 1) throw new FormatException("الملف مش من مسار ألماني");
        if (Js.I(version) > Store.ProgressVersion) throw new FormatException("الملف من نسخة أحدث من التطبيق");
        return new ProgressPeek(
            Js.I(version),
            (decoded["words"] as JsonObject)?.Count ?? 0,
            (decoded["done"] as JsonArray)?.Count ?? 0);
    }
}

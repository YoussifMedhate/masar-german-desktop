using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Masar.Core;

namespace Masar.Desktop.Views;

/// <summary>
/// The unit checkpoint: listening, reading and writing are asked and scored;
/// speaking is practice with a self-rating, because a self-rating is not a
/// measurement. Only the three scored skills go into the saved result.
/// </summary>
public static class CheckpointView
{
    public static Control Build(AppCtx ctx, Level level, Unit unit) =>
        ctx.Cached("checkpoint:" + level.Code + ":" + unit.From, () => new CheckpointScreen(ctx, level, unit)).Build();
}

internal sealed class CheckpointScreen
{
    private const int PerSkill = 5;
    private readonly AppCtx _ctx;
    private readonly Level _level;
    private readonly Unit _unit;
    private readonly List<Word> _words;
    private readonly Dictionary<string, List<int>> _scores = new();
    private readonly Dictionary<string, int> _index = new() { ["hoeren"] = 0, ["lesen"] = 0, ["schreiben"] = 0 };
    private readonly TextBox _typed = Ui.Field("اكتب الكلمة بالألماني");
    private string _phase = "hoeren";
    private bool? _correct;
    private bool _done;

    public CheckpointScreen(AppCtx ctx, Level level, Unit unit)
    {
        _ctx = ctx;
        _level = level;
        _unit = unit;
        _words = level.LessonsOf(unit).SelectMany(lesson => lesson.Words).ToList();
        foreach (var skill in new[] { "hoeren", "lesen", "schreiben" }) _scores[skill] = new List<int> { 0, 0 };
    }

    private string Skill => _phase;

    /// <summary>Where the checkpoint is, for the tests.</summary>
    public int Step => _index[Skill];

    public string Phase => _phase;

    private Word? Current =>
        _words.Count == 0 ? null : _words[(_index[Skill] * 7 + 3) % _words.Count];

    public Control Build()
    {
        var palette = Palette.Current;
        var stack = Ui.Col(12);
        if (_words.Count == 0)
            return Ui.Page(Ui.PageHeader("شيك بوينت الوحدة"), Ui.Empty("مفيش كلمات في الوحدة دي", "اختار وحدة فيها دروس."));

        if (_done) return Result(stack);

        stack.Children.Add(Ui.PageHeader("شيك بوينت · " + _unit.Title,
            "السمع والقراءة والكتابة بيتقاسوا هنا، والكلام تدريب من غير درجة.",
            _level.Code + " · " + Text.ArabicDate(_ctx.Store.Now)));

        var step = Skill switch { "hoeren" => "السمع", "lesen" => "القراءة", _ => "الكتابة" };
        stack.Children.Add(Ui.Row(10,
            Ui.Ar(step + " · سؤال " + (_index[Skill] + 1) + " من " + PerSkill, 12.5, FontWeight.Bold, palette.Muted),
            Ui.Spacer(0),
            Ui.Num(_scores[Skill][0] + " صح", 12, FontWeight.Bold, palette.Accent)));
        stack.Children.Add(Ui.Bar((_index[Skill] + (_correct is null ? 0 : 1)) / (double)PerSkill, 6));

        var word = Current!;
        var prompt = Ui.Col(10);
        if (Skill == "hoeren")
        {
            prompt.Children.Add(Ui.Ar("اسمع الكلمة واختار معناها", 12.5, null, palette.Muted));
            prompt.Children.Add(Ui.Btn("اسمع", () =>
            {
                if (!_ctx.Services.Say(word.De)) _ctx.Toast("مفيش صوت ألماني على الجهاز ده.");
            }, BtnKind.Ghost));
        }
        else if (Skill == "lesen")
        {
            prompt.Children.Add(Ui.Ar("إيه معنى الكلمة دي؟", 12.5, null, palette.Muted));
            prompt.Children.Add(Ui.De(word.De, 24, FontWeight.Bold));
        }
        else
        {
            prompt.Children.Add(Ui.Ar("اكتب الكلمة بالألماني", 12.5, null, palette.Muted));
            prompt.Children.Add(Ui.Ar(word.Ar, 22, FontWeight.Bold, null, TextWrapping.Wrap, TextAlignment.Center));
        }
        stack.Children.Add(Ui.Card(prompt, padding: new Thickness(16, 20)));

        if (Skill == "schreiben")
        {
            stack.Children.Add(_typed);
            if (_correct is null) stack.Children.Add(Ui.Btn("تحقق", CheckTyped, expand: true));
        }
        else
        {
            var options = Options(word);
            foreach (var option in options)
            {
                var state = _correct is null ? 0 : option == word.Ar ? 1 : option == (_picked ?? string.Empty) ? 2 : 0;
                var captured = option;
                var card = new Border
                {
                    Background = new SolidColorBrush(state == 1 ? palette.DoneBg : palette.Card),
                    BorderBrush = new SolidColorBrush(state == 1 ? palette.Accent : state == 2 ? palette.Danger : palette.Border),
                    BorderThickness = new Thickness(1),
                    CornerRadius = new CornerRadius(10),
                    Padding = new Thickness(14, 13),
                    Child = Ui.Ar(option, 14.5, FontWeight.SemiBold, state == 2 ? palette.Danger : palette.Ink),
                    Cursor = new Avalonia.Input.Cursor(Avalonia.Input.StandardCursorType.Hand),
                };
                card.PointerPressed += (_, _) => Pick(captured, captured == word.Ar);
                stack.Children.Add(card);
            }
        }

        if (_correct is not null)
        {
            stack.Children.Add(Ui.Card(Ui.Ar(_correct.Value ? "صح" : "غلط — الصح: " + word.De + " = " + word.Ar,
                13.5, FontWeight.Bold, _correct.Value ? palette.DoneFg : palette.Warn),
                background: _correct.Value ? palette.DoneBg : palette.WarnSoft));
            stack.Children.Add(Ui.Btn(_index[Skill] + 1 >= PerSkill ? "الجزء اللي بعده" : "التالي", Next, expand: true));
        }

        return Ui.PageFrom(stack);
    }

    private string? _picked;

    private List<string> Options(Word word)
    {
        var pool = _words.Select(other => other.Ar).Where(meaning => meaning != word.Ar).Distinct().Take(3).ToList();
        var options = new List<string>(pool) { word.Ar };
        Questions.Shuffle(options, new Random(word.De.Length + _index[Skill]));
        return options;
    }

    private void Pick(string picked, bool correct)
    {
        if (_correct is not null) return;
        _picked = picked;
        _correct = correct;
        Record(correct);
        _ctx.Nav.Refresh();
    }

    private void CheckTyped()
    {
        if (_correct is not null) return;
        var word = Current!;
        _correct = Answers.Match(_typed.Text ?? string.Empty, word.De);
        Record(_correct.Value);
        _ctx.Nav.Refresh();
    }

    private void Record(bool correct)
    {
        _scores[Skill][1]++;
        if (correct) _scores[Skill][0]++;
    }

    private void Next()
    {
        _correct = null;
        _picked = null;
        _typed.Text = string.Empty;
        if (_index[Skill] + 1 < PerSkill)
        {
            _index[Skill]++;
            _ctx.Nav.Refresh();
            return;
        }
        _phase = Skill switch { "hoeren" => "lesen", "lesen" => "schreiben", _ => "sprechen" };
        if (_phase == "sprechen")
        {
            Save();
            _done = true;
        }
        _ctx.Nav.Refresh();
    }

    private void Save()
    {
        var result = new CheckpointResult(
            new Dictionary<string, int[]>
            {
                ["hoeren"] = _scores["hoeren"].ToArray(),
                ["lesen"] = _scores["lesen"].ToArray(),
                ["schreiben"] = _scores["schreiben"].ToArray(),
            },
            _ctx.Store.Now);
        _ctx.Store.SaveCheckpoint(_level.Code, _unit, result);
    }

    private Control Result(StackPanel stack)
    {
        var palette = Palette.Current;
        var store = _ctx.Store;
        var result = store.CheckpointOf(_level.Code, _unit);
        stack.Children.Add(Ui.PageHeader("خلصت الشيك بوينت",
            "اتحفظ في جواز التقدم كقياس للوحدة دي.",
            result is null ? string.Empty : result.Right + " من " + result.Total + " صح"));
        if (result is not null)
        {
            foreach (var skill in Passport.MeasuredSkills)
                stack.Children.Add(Ui.Ar(Passport.SkillLabel(skill) + ": " + result.RightOf(skill) + " من " + result.TotalOf(skill),
                    13, FontWeight.SemiBold));
            stack.Children.Add(Ui.Bar(result.Total == 0 ? 0 : result.Right / (double)result.Total, 8));
        }
        stack.Children.Add(Ui.Card(Ui.Col(6,
            Ui.Ar("الكلام: " + Passport.SpeakingWhy, 11.5, null, palette.Muted),
            Ui.Ar("تقدر تعيد الشيك بوينت في أي وقت من صفحة المستوى.", 11.5, null, palette.Muted))));
        stack.Children.Add(Ui.Btn("ارجع للمستوى", () => _ctx.Nav.Back(), expand: true));
        return Ui.PageFrom(stack);
    }
}

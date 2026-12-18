using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Masar.Core;

namespace Masar.Desktop.Views;

/// <summary>
/// The CEFR passport: what the app has actually measured, unit by unit. A
/// skill with no measurement prints «لسه ما اتقاسش» instead of a zero.
/// </summary>
public static class PassportView
{
    public static Control Build(AppCtx ctx, string? focus = null)
    {
        var store = ctx.Store;
        var palette = Palette.Current;
        var passport = Passport.Of(store);
        var stack = Ui.Col(12);

        stack.Children.Add(Ui.PageHeader(
            "جواز التقدم",
            "كل رقم هنا مقاس بحاجة التطبيق شافها: شيك بوينت محفوظ، أو إجاباتك في المراجعة، أو امتحان خلصته.",
            passport.MeasuredUnits + " من " + passport.UnitCount + " وحدة فيها قياس"));

        var summary = new Grid { ColumnDefinitions = new ColumnDefinitions("*,10,*,10,*") };
        var cells = new (string Label, string Value)[]
        {
            ("وحدات فيها قياس", passport.MeasuredUnits + "/" + passport.UnitCount),
            ("شيك بوينتات محفوظة", passport.Checkpoints.ToString()),
            ("صفوف مهارات مقاسة", passport.MeasuredRows.ToString()),
        };
        for (var i = 0; i < cells.Length; i++)
        {
            var card = Ui.Card(Ui.Col(4, Ui.Ar(cells[i].Label, 11.5, null, palette.Muted), Ui.Num(cells[i].Value, 17)));
            Grid.SetColumn(card, i * 2);
            summary.Children.Add(card);
        }
        stack.Children.Add(summary);

        foreach (var level in store.Levels)
        {
            if (focus is not null && level.Code != focus) continue;
            stack.Children.Add(Ui.SectionHead(level.Code + " — " + level.Title, level.Line));
            var exam = passport.Exams.TryGetValue(level.Code, out var found) ? found : null;
            if (exam is not null)
            {
                var examBody = Ui.Col(4,
                    Ui.Row(10,
                        Ui.Ar("آخر امتحان تجريبي", 13.5, FontWeight.Bold),
                        Ui.Spacer(0),
                        Ui.Pill(exam.Passed ? "ناجح" : "مش ناجح", exam.Passed ? Tone.Done : Tone.Warn, dense: true)),
                    Ui.Ar(exam.Right + " من " + exam.Asked + " · " + Text.ArabicDate(exam.At), 11.5, null, palette.Muted));
                foreach (var (skill, evidence) in exam.Sections)
                    examBody.Children.Add(Ui.Ar(Passport.SkillLabel(skill) + ": " + evidence.Right + "/" + evidence.Asked + " (" + evidence.Share + "%)", 11.5, null, palette.Muted));
                stack.Children.Add(Ui.Card(examBody, alt: true));
            }

            foreach (var unit in passport.Of(level))
            {
                var body = Ui.Col(6);
                body.Children.Add(Ui.Row(10,
                    Ui.Ar(unit.Unit.Title, 13.5, FontWeight.Bold),
                    Ui.Spacer(0),
                    Ui.Num(unit.LessonsDone + "/" + unit.LessonsTotal + " دروس", 11.5, FontWeight.Normal, palette.Muted)));
                body.Children.Add(Ui.Ar("أقدر أعمل: " + unit.Unit.CanDo, 11.5, null, palette.Muted));

                foreach (var skill in Passport.MeasuredSkills)
                {
                    if (unit.Checkpoint.TryGetValue(skill, out var evidence))
                        body.Children.Add(SkillRow(Passport.SkillLabel(skill), evidence.Right, evidence.Asked, evidence.Source, evidence.At));
                    else
                        body.Children.Add(Ui.Ar(Passport.SkillLabel(skill) + ": لسه ما اتقاسش", 11.5, null, palette.Faint));
                }
                if (unit.Review is not null)
                    body.Children.Add(SkillRow("مراجعة كلمات الوحدة", unit.Review.Right, unit.Review.Asked, unit.Review.Source, null));
                body.Children.Add(Ui.Ar(Passport.SkillLabel("sprechen") + ": " + Passport.SpeakingWhy, 11, null, palette.Faint));

                stack.Children.Add(Ui.Card(body));
            }
        }

        return Ui.PageFrom(stack);
    }

    private static Control SkillRow(string label, int right, int asked, string source, DateTime? at)
    {
        var palette = Palette.Current;
        var share = asked == 0 ? 0 : (int)Math.Round(right * 100.0 / asked);
        var body = Ui.Col(3,
            Ui.Row(10,
                Ui.Ar(label, 12.5, FontWeight.SemiBold),
                Ui.Spacer(0),
                Ui.Num(right + "/" + asked + " · " + share + "%", 12, FontWeight.Bold, palette.Accent)),
            Ui.Bar(asked == 0 ? 0 : right / (double)asked, 5),
            Ui.Ar(source + (at is null ? string.Empty : " · " + Text.ArabicDate(at.Value)), 10.5, null, palette.Faint));
        return body;
    }
}

using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Masar.Core;

namespace Masar.Desktop.Views;

/// <summary>
/// One level: where he is, the level exam and its helpers, then the units and
/// their lessons. Every lesson is open; «مفتوح» means not finished yet.
/// </summary>
public static class LevelView
{
    public static Control Build(AppCtx ctx, Level level)
    {
        var store = ctx.Store;
        var palette = Palette.Current;
        var content = level.Lessons;
        var done = store.DoneCount(content);
        var placed = store.StartLessonFor(level.Code);
        var next = store.NextLesson(content) ?? (done == 0 ? placed : null);
        var progress = content.Count == 0 ? 0 : done / (double)content.Count;
        var stack = Ui.Col(12);

        stack.Children.Add(Ui.PageHeader(
            level.Title,
            level.Line,
            done + " من " + Text.Counted(content.Count, "درس واحد", "درسين", "دروس", "درسًا") + " خلصتها"));

        // Reading and listening entry, and the two ear-training screens.
        stack.Children.Add(Ui.Card(Ui.Row(10,
            Ui.Ar("القراية والسمع", 13, FontWeight.Bold),
            Ui.Ar("نصوص متدرجة وأسئلة فهم", 11.5, null, palette.Muted),
            Ui.Btn("افتح", () => ctx.Nav.Push("القراية والسمع", () => ReadingView.Build(ctx)), BtnKind.Ghost, small: true))));

        var earGrid = new Grid { ColumnDefinitions = new ColumnDefinitions("*,10,*") };
        var pairs = Ui.Clickable(Ui.Card(Ui.Ar("أزواج متشابهة", 12.5, FontWeight.Bold)),
            () => ctx.Nav.Push("أزواج متشابهة", () => PairsView.Build(ctx)));
        var shadow = Ui.Clickable(Ui.Card(Ui.Ar("ترديد", 12.5, FontWeight.Bold)),
            () => ctx.Nav.Push("الترديد", () => ShadowView.Build(ctx, level.Code)));
        Grid.SetColumn(shadow, 2);
        earGrid.Children.Add(pairs);
        earGrid.Children.Add(shadow);
        stack.Children.Add(earGrid);

        // Where he is.
        var nextBody = Ui.Col(8,
            Ui.Ar(next is null ? "خلصت المستوى. راجع كلماتك." : "اللي بعده: " + next.Number + " — " + next.Title, 13.5, FontWeight.Bold),
            Ui.BarRow(progress, (int)Math.Round(progress * 100) + "%"));
        if (next is not null)
            nextBody.Children.Add(Ui.Btn("كمّل من الدرس " + next.Number,
                () => ctx.Nav.Push("الدرس " + next.Number, () => LessonView.Build(ctx, next)), expand: true));
        stack.Children.Add(Ui.Card(nextBody));

        // The level exam and its helpers.
        var exam = Ui.Col(8,
            Ui.Ar("امتحان المستوى", 14.5, FontWeight.Bold),
            Ui.Ar("امتحان سريع من 12 سؤال، أو محاكاة مؤقتة بأوقات جوته الرسمية للأجزاء اللي ليها درجة "
                  + "(قراءة، كتابة، سمع) مع تدريب كلام من غير درجة. اللي تغلط فيه بيرجع لجدول المراجعة، "
                  + "و«تحليل الأخطاء» بيرتّب أضعف الدروس والمواضيع من سجل غلطاتك.", 12.3, null, palette.Muted),
            Ui.Btn("امتحان سريع · 12 سؤال",
                () => ctx.Nav.Push("امتحان سريع", () => LevelCheckView.Build(ctx, level)), expand: true),
            Ui.Btn("امتحان " + level.Code + " التجريبي بوقت",
                () => ctx.Nav.Push("امتحان تجريبي", () => MockExamView.Build(ctx, level)), BtnKind.Ghost, expand: true),
            Ui.Btn("تحليل الأخطاء",
                () => ctx.Nav.Push("تحليل الأخطاء", () => DiagnosisView.Build(ctx)), BtnKind.Ghost, expand: true),
            Ui.Btn("مش مبتدئ؟ اختبار تحديد المستوى",
                () => ctx.Nav.Push("تحديد المستوى", () => PlacementView.Build(ctx, level)), BtnKind.Ghost, expand: true));
        stack.Children.Add(Ui.Card(exam));

        stack.Children.Add(Ui.Btn(
            level.Packs.Count == 0
                ? "مواضيع الكلمات"
                : "مواضيع الكلمات (" + level.Packs.Sum(pack => pack.Words.Count) + " كلمة)",
            () => ctx.Nav.Push("مواضيع الكلمات", () => ThemesView.Build(ctx, level)),
            BtnKind.Ghost, expand: true));

        stack.Children.Add(Ui.SectionHead(
            "الدروس",
            "كل الدروس مفتوحة. «مفتوح» معناها إنك لسه ما خلصتهوش، مش مقفول — تقدر تفتح أي درس في أي وقت."));

        foreach (var unit in level.Units)
        {
            var inUnit = level.LessonsOf(unit);
            var unitDone = store.DoneCount(inUnit);
            var last = store.CheckpointOf(level.Code, unit);
            var head = Ui.Col(4,
                Ui.Row(10,
                    Ui.Ar(unit.Title, 15.5, FontWeight.Bold),
                    Ui.Spacer(0),
                    Ui.Num(unitDone + "/" + inUnit.Count, 12, FontWeight.Bold, palette.Muted)),
                Ui.Ar("أقدر أعمل: " + unit.CanDo, 11.5, null, palette.Muted),
                Ui.Row(8,
                    Ui.Btn(last is null ? "شيك بوينت الوحدة" : "شيك بوينت تاني",
                        () => ctx.Nav.Push("شيك بوينت الوحدة", () => CheckpointView.Build(ctx, level, unit)),
                        BtnKind.Ghost, small: true),
                    last is null ? Ui.Spacer(0) : Ui.Pill("آخر نتيجة " + last.Right + "/" + last.Total, Tone.Done, dense: true)));
            stack.Children.Add(new Border { Padding = new Thickness(0, 14, 0, 4), Child = head });

            foreach (var lesson in inUnit)
                stack.Children.Add(LessonTile(ctx, lesson, next?.Id == lesson.Id));
        }

        stack.Children.Add(Ui.Card(Ui.Ar(
            level.Code + " فيها " + Text.Counted(level.Lessons.Count, "درس واحد", "درسين", "دروس", "درسًا")
            + " و" + Text.Counted(level.VideoCount, "فيديو واحد", "فيديوهين", "فيديوهات", "فيديو") + ". اللي نزل شغال كامل.",
            12.5, null, palette.Muted)));

        return Ui.PageFrom(stack);
    }

    private static Control LessonTile(AppCtx ctx, Lesson lesson, bool isNext)
    {
        var store = ctx.Store;
        var palette = Palette.Current;
        var done = store.IsDone(lesson.Id);
        var number = new Border
        {
            Width = 34,
            Height = 34,
            CornerRadius = new CornerRadius(9),
            Background = new SolidColorBrush(done ? palette.AccentSoft : palette.CardAlt),
            Child = done ? Ui.Ar("✓", 15, FontWeight.Bold, palette.AccentInk, TextWrapping.NoWrap, TextAlignment.Center)
                         : Ui.Num(lesson.Number, 15, FontWeight.Bold),
            VerticalAlignment = VerticalAlignment.Top,
        };
        var body = Ui.Col(3,
            Ui.Ar(lesson.Title, 15, FontWeight.Bold),
            Ui.De(lesson.Subtitle, 12, null, palette.Muted),
            Ui.Ar(Text.Counted(lesson.Videos.Count, "فيديو واحد", "فيديوهين", "فيديوهات", "فيديو")
                 + " · " + lesson.Length + " · "
                 + Text.Counted(lesson.Words.Count, "كلمة واحدة", "كلمتين", "كلمات", "كلمة")
                 + (lesson.Sessions.Count > 1 ? " · " + lesson.Sessions.Count + " حصص" : ""),
                11.5, null, palette.Faint));
        if (isNext) body.Children.Add(Ui.Ar("الهدف: " + lesson.Goal, 11.5, null, palette.Muted));

        var pill = done ? Ui.Pill("خلصته", Tone.Done, dense: true)
            : isNext ? Ui.Pill("ابدأ من هنا", Tone.Accent, dense: true)
            : Ui.Pill("مفتوح", Tone.Plain, dense: true);

        var card = Ui.Card(Ui.Row(12, number, body, pill), padding: new Thickness(12));
        return Ui.Clickable(card, () => ctx.Nav.Push("الدرس " + lesson.Number, () => LessonView.Build(ctx, lesson)));
    }
}

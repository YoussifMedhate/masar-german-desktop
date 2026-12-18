using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Masar.Core;

namespace Masar.Desktop.Views;

/// <summary>
/// The home screen: where he is in the active level, what is due today, his XP,
/// and the levels themselves.
/// </summary>
public static class HomeView
{
    public static Control Build(AppCtx ctx)
    {
        var store = ctx.Store;
        var level = store.ActiveLevelData;
        var lessons = level?.Lessons ?? (IReadOnlyList<Lesson>)Array.Empty<Lesson>();
        var done = store.DoneCount(lessons);
        var next = store.NextLesson(lessons);
        var stack = Ui.Col(12);

        stack.Children.Add(Ui.PageHeader(
            "مسار ألماني",
            "من الصفر لحد B1 — بالعربي، خطوة خطوة",
            level is null ? "مستواك الحالي" : "مستواك الحالي " + level.Code));

        stack.Children.Add(Hero(ctx, level, done, lessons.Count, next));

        stack.Children.Add(Ui.Btn("خطة النهاردة", () => ctx.Nav.Push("خطة النهاردة", () => DailyPlanView.Build(ctx)), expand: true));

        stack.Children.Add(ReviewCard(ctx));
        stack.Children.Add(StatsRow(ctx));
        stack.Children.Add(XpCard(ctx));

        stack.Children.Add(Ui.SectionHead("إزاي الكلمات بتثبت", "الكلمة بترجعلك قبل ما تنساها، وكل مرة بعد مدة أطول"));
        stack.Children.Add(ScheduleCard());

        stack.Children.Add(Ui.SectionHead(
            "المستويات",
            "كل مستوى لوحده، وتقدمك محفوظ في كل واحد",
            Ui.Btn("افتح المستويات", () => ctx.Nav.Show("المستويات", () => LevelsView.Build(ctx)), BtnKind.Quiet, small: true)));
        foreach (var each in store.Levels) stack.Children.Add(LevelRow(ctx, each));

        return Ui.PageFrom(stack);
    }

    private static Control Hero(AppCtx ctx, Level? level, int done, int total, Lesson? next)
    {
        var palette = Palette.Current;
        var progress = total == 0 ? 0 : done / (double)total;
        var inner = Ui.Col(10);
        inner.Children.Add(Ui.Row(9,
            new Border
            {
                Background = new SolidColorBrush(palette.Mint),
                CornerRadius = new CornerRadius(6),
                Padding = new Thickness(9, 3),
                Child = new TextBlock
                {
                    Text = level?.Code ?? "A1",
                    FontFamily = Fonts.Cairo,
                    FontSize = 12,
                    FontWeight = FontWeight.Bold,
                    Foreground = new SolidColorBrush(Color.Parse("#0B1F1A")),
                    FlowDirection = FlowDirection.LeftToRight,
                },
            },
            Ui.Ar(level?.Title ?? "المستوى الأول — البداية", 15.5, FontWeight.Bold, Colors.White)));

        inner.Children.Add(Ui.Ar(
            done + " من " + Text.Counted(total, "درس واحد", "درسين", "دروس", "درسًا") + " خلصتها",
            13, FontWeight.SemiBold, Colors.White));

        inner.Children.Add(Ui.Bar(progress, 8, palette.Mint));

        inner.Children.Add(Ui.Ar(
            next is null ? "خلصت دروس المستوى ده. راجع كلماتك." : "اللي بعده: الدرس " + next.Number + " — " + next.Title,
            12.5, null, Color.Parse("#CFD8D4")));

        inner.Children.Add(Ui.Btn(
            next is null ? "راجع كلماتك" : "كمّل من الدرس " + next.Number,
            next is null
                ? () => ctx.Nav.Show("المراجعة", () => ReviewView.Build(ctx))
                : () => ctx.Nav.Push("الدرس " + next.Number, () => LessonView.Build(ctx, next)),
            expand: true));

        return new Border
        {
            CornerRadius = new CornerRadius(16),
            Padding = new Thickness(18, 16),
            Background = new LinearGradientBrush
            {
                StartPoint = new RelativePoint(1, 0, RelativeUnit.Relative),
                EndPoint = new RelativePoint(0, 1, RelativeUnit.Relative),
                GradientStops =
                {
                    new GradientStop(palette.HeroFrom, 0),
                    new GradientStop(palette.HeroTo, 1),
                },
            },
            Child = inner,
        };
    }

    private static Control ReviewCard(AppCtx ctx)
    {
        var store = ctx.Store;
        var palette = Palette.Current;
        var due = store.DueCount(store.ReviewLessons);
        var next = store.NextDue(store.ReviewLessons);
        var tracked = store.TrackedWords;
        string title;
        string line;
        if (tracked == 0)
        {
            title = "مفيش كلمات لسه";
            line = "خلص أول درس، والكلمات اللي تجاوب عليها صح هتدخل جدول المراجعة.";
        }
        else if (due == 0)
        {
            title = "مفيش مراجعة مستحقة";
            line = next is null ? "كل كلماتك في ميعادها." : "أقرب مراجعة: " + Text.When(next.Value, store.Now);
        }
        else
        {
            title = due == 1 ? "عندك كلمة واحدة مستحقة" : due == 2 ? "عندك كلمتين مستحقين" : "عندك " + due + " كلمة مستحقة";
            line = "المراجعة بتاخد دقيقتين، وبعدها كل كلمة بتاخد ميعاد جديد.";
        }

        var body = Ui.Col(3, Ui.Ar(title, 15, FontWeight.Bold), Ui.Ar(line, 12.5, null, palette.Muted));
        var card = Ui.Card(Ui.Row(12,
            new Border
            {
                Width = 40,
                Height = 40,
                CornerRadius = new CornerRadius(10),
                Background = new SolidColorBrush(palette.AccentSoft),
                Child = Ui.Num(due, 15, FontWeight.Bold, palette.AccentInk),
                VerticalAlignment = VerticalAlignment.Top,
            },
            body));
        return Ui.Clickable(card, () => ctx.Nav.Show("المراجعة", () => ReviewView.Build(ctx)));
    }

    private static Control StatsRow(AppCtx ctx)
    {
        var store = ctx.Store;
        var content = store.Levels.SelectMany(level => level.Lessons).ToList();
        var grid = new Grid { ColumnDefinitions = new ColumnDefinitions("*,10,*,10,*") };
        var stats = new (string Label, string Value)[]
        {
            ("دروس", store.DoneCount(content) + "/" + content.Count),
            ("كلمات في المراجعة", store.TrackedWords.ToString()),
            ("أيام شغل ورا بعض", store.Streak.ToString()),
        };
        for (var i = 0; i < stats.Length; i++)
        {
            var card = Ui.Card(Ui.Col(4,
                Ui.Ar(stats[i].Label, 11.5, null, Palette.Current.Muted),
                Ui.Num(stats[i].Value, 17, FontWeight.Bold)), padding: new Thickness(12));
            Grid.SetColumn(card, i * 2);
            grid.Children.Add(card);
        }
        return grid;
    }

    private static Control XpCard(AppCtx ctx)
    {
        var store = ctx.Store;
        var palette = Palette.Current;
        var head = new Grid { ColumnDefinitions = new ColumnDefinitions("Auto,8,Auto,*,Auto") };
        head.Children.Add(Ui.Pill("المستوى " + store.XpLevel, Tone.Accent));
        var xp = Ui.Num(store.Xp + " XP", 15, FontWeight.Bold);
        Grid.SetColumn(xp, 2);
        head.Children.Add(xp);
        var nextLine = Ui.Ar(Xp.NextLine(store.Xp), 11.5, null, palette.Muted);
        Grid.SetColumn(nextLine, 4);
        head.Children.Add(nextLine);
        return Ui.Card(Ui.Col(8, head, Ui.Bar(Xp.Progress(store.Xp), 7), Ui.Ar(Xp.Rule, 11, null, palette.Muted)));
    }

    private static Control ScheduleCard()
    {
        var palette = Palette.Current;
        var steps = new (string When, string What)[]
        {
            ("بعد الدرس", "اختبار استرجاع سريع على كلمات الدرس"),
            ("بعد يوم", "أول مراجعة للكلمات"),
            ("بعد 3 أيام", "المراجعة التانية"),
            ("بعد أسبوع", "المراجعة التالتة"),
            ("بعد 16 و35 يوم", "الكلمة بتثبت، وبتفضل ترجع من وقت للتاني"),
        };
        var stack = Ui.Col(10);
        for (var i = 0; i < steps.Length; i++)
        {
            stack.Children.Add(Ui.Row(10,
                new Border
                {
                    Width = 9,
                    Height = 9,
                    CornerRadius = new CornerRadius(5),
                    Background = new SolidColorBrush(i == 0 ? palette.Accent : palette.BorderStrong),
                    VerticalAlignment = VerticalAlignment.Top,
                    Margin = new Thickness(0, 6, 0, 0),
                },
                Ui.Col(1, Ui.Ar(steps[i].When, 13, FontWeight.Bold), Ui.Ar(steps[i].What, 12, null, palette.Muted))));
        }
        return Ui.Card(stack);
    }

    private static Control LevelRow(AppCtx ctx, Level level)
    {
        var store = ctx.Store;
        var palette = Palette.Current;
        var active = store.ActiveLevel == level.Code;
        var percent = (int)Math.Round(store.ProgressOf(level.Lessons) * 100);
        var card = Ui.Card(Ui.Row(10,
            Ui.Pill(level.Code, active ? Tone.Accent : Tone.Plain),
            Ui.Col(1,
                Ui.Ar(level.Title, 13.5, FontWeight.Bold),
                Ui.Ar(Text.Counted(level.Lessons.Count, "درس واحد", "درسين", "دروس", "درسًا") + " · "
                    + Text.Counted(level.WordCount, "كلمة واحدة", "كلمتين", "كلمات", "كلمة"), 11.5, null, palette.Faint)),
            Ui.Num(percent + "%", 12.5, FontWeight.Bold, palette.Accent)));
        return Ui.Clickable(card, () =>
        {
            store.SetActiveLevel(level.Code);
            ctx.Nav.Push(level.Title, () => LevelView.Build(ctx, level));
        });
    }
}

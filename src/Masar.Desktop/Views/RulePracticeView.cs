using Avalonia.Controls;
using Masar.Core;

namespace Masar.Desktop.Views;

/// <summary>The items that test one grammar rule, asked as a session of their own.</summary>
public static class RulePracticeView
{
    public static Control Build(AppCtx ctx, string rule)
    {
        return ctx.Cached("rule:" + rule, () =>
        {
            var exercises = Grammar.RulePractice(ctx.Store.Lessons, rule, 10, new Random());
            return new ExerciseRunner(ctx, Grammar.RuleLabel(rule), exercises, "خلصت — ارجع للقواعد");
        });
    }
}

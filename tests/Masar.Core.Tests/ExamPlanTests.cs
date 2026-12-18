using Masar.Core;
using Xunit;

namespace Masar.Core.Tests;

/// <summary>
/// The mock exam header must not call the scored sections' 65 minutes the whole
/// exam: speaking adds 15 minutes on top and carries no score.
/// </summary>
public class ExamPlanTests
{
    [Theory]
    [InlineData("A1", 65, 15)]
    [InlineData("A2", 90, 15)]
    [InlineData("B1", 165, 15)]
    public void Written_and_speaking_time_are_counted_apart(string code, int written, int speaking)
    {
        var plan = ExamPlan.ForLevel(code);

        Assert.Equal(written, (int)plan.WrittenTime.TotalMinutes);
        Assert.Equal(speaking, (int)plan.SpeakingTime.TotalMinutes);
        Assert.Equal(written + speaking, (int)plan.TotalTime.TotalMinutes);
    }

    [Fact]
    public void The_header_label_names_the_written_part_and_the_speaking_part()
    {
        var label = ExamPlan.ForLevel("A1").TimeLabel;

        Assert.Contains("65", label);
        Assert.Contains("15", label);
        Assert.Contains("الكلام", label);
        Assert.DoesNotContain("الوقت الكلي", label);
    }

    [Fact]
    public void Speaking_is_never_scored()
    {
        foreach (var code in new[] { "A1", "A2", "B1" })
        {
            var plan = ExamPlan.ForLevel(code);
            Assert.DoesNotContain(plan.ScoredSections, section => section.Id == "sprechen");
            Assert.Equal(plan.Sections.Count - 1, plan.ScoredSections.Count);
        }
    }
}

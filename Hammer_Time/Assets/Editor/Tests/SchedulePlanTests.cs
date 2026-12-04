using NUnit.Framework;
using UnityEngine;

public class SchedulePlanTests
{
    static TournyAsset Event(string name, int id)
    {
        var a = ScriptableObject.CreateInstance<TournyAsset>();
        a.tourny = new Tourny { name = name, id = id, teams = 8 };
        return a;
    }

    [Test]
    public void PlansBecomeWeeksOfCopies()
    {
        var rookie = Event("Rookie", 0);
        var plans = new[]
        {
            new WeekPlan { middle = rookie },
            new WeekPlan { clubNight = true },
        };
        plans[0].Retitle(1);
        plans[1].Retitle(2);

        var weeks = SeasonCalendar.FromPlans(plans);
        Assert.AreEqual(2, weeks.Length);
        Assert.AreEqual("Week 1 - Rookie", weeks[0].title);
        Assert.AreEqual("Week 2 - Club night only", weeks[1].title);
        Assert.IsTrue(weeks[1].clubNight);
        Assert.IsFalse(SeasonCalendar.Scheduled(weeks[0].left));      // empty slots are blank events, never null
        Assert.IsFalse(SeasonCalendar.Scheduled(weeks[1].middle));

        weeks[0].middle.complete = true;                              // playing must not change the asset
        Assert.IsFalse(rookie.tourny.complete);
        Assert.AreEqual(0, weeks[0].middle.id);
    }
}

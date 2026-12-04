using System.Collections.Generic;
using NUnit.Framework;

public class TeamGrowthTests
{
    static IEnumerable<IList<int>> Results(params int[] order) => new[] { (IList<int>)new List<int>(order) };

    [Test]
    public void WinnersGainMoreThanPlacersAndTheTourMoreThanTheRest()
    {
        Assert.Greater(TeamGrowth.Gain(false, 1), TeamGrowth.Gain(false, 3));
        Assert.Greater(TeamGrowth.Gain(false, 3), TeamGrowth.Gain(false, 0));
        Assert.Greater(TeamGrowth.Gain(true, 0), TeamGrowth.Gain(false, 0));
    }

    [Test]
    public void ThePlayersTeamNeverGrows()
    {
        var league = new List<Team> { new Team { id = 0 }, new Team { id = 1 } };
        for (int w = 0; w < 18; w++) TeamGrowth.Week(league, 0, Results(0, 1));
        Assert.AreEqual(0f, league[0].growth);
        Assert.Greater(league[1].growth, 0f);
    }

    [Test]
    public void ASeasonOfWinsIsAFewPointsNotAJump()
    {
        var tour = new Team { id = 1, onTour = true };
        var rest = new Team { id = 2 };
        var league = new List<Team> { new Team { id = 0 }, tour, rest };
        for (int w = 0; w < 18; w++) TeamGrowth.Week(league, 0, Results(1, 2));
        Assert.AreEqual(TeamGrowth.Cap, tour.growth);                 // a winner every week reaches the cap
        Assert.Greater(rest.growth, 10f);
        Assert.Less(rest.growth, tour.growth + 0.01f);

        var quiet = new Team { id = 3 };
        for (int w = 0; w < 18; w++) TeamGrowth.Week(new List<Team> { quiet }, 0, Results());
        Assert.AreEqual(18 * TeamGrowth.WeeklyBase, quiet.growth, 0.01f);      // never placing: the base only
    }

    [Test]
    public void BaseTakesLearningOutSoTeamsAreRankedWhereTheyStarted()
    {
        var team = new Team { id = 1 };
        team.strength = 40;
        float start = TeamGrowth.Base(team);
        team.growth = 12f;
        team.strength = 40 + 2;                                        // learning shows up as 12/6 more per skill
        Assert.AreEqual(start, TeamGrowth.Base(team), 0.01f);
    }
}

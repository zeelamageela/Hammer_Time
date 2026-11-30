using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;

public class RoundupTests
{
    static Headlines Lines() => Headlines.Parse(File.ReadAllText("Assets/Resources/Headlines.csv"));

    static Roundup.Facts Facts(int week = 3)
    {
        var teams = Enumerable.Range(0, 12).Select(i => new Team { id = i, name = "T" + i }).ToList();
        return new Roundup.Facts
        {
            week = week, league = teams, playerId = 0, book = new ChampionshipBook(), headlines = Lines(),
            rating = t => t.id, events = id => new Tourny { id = id, location = "Basel, Switzerland" },
        };
    }

    static void Won(Roundup.Facts f, int week, int eventId, int[] order, float prize = 100,
        bool club = false, bool championship = false)
    {
        var t = new Tourny { id = eventId, name = "Event " + eventId, clubNight = club, championship = championship };
        f.book.AddResult(week, t, order.Select(f.Find).ToList(), prize);
    }

    [Test]
    public void EveryTriggerHasLinesThatFillInCompletely()
    {
        var lines = Lines();
        var words = new Dictionary<string, string>
            { { "team", "A" }, { "you", "B" }, { "title", "C" }, { "event", "D" }, { "town", "E" }, { "count", "two" } };
        foreach (var trigger in new[] { Headlines.Champion, Headlines.Qualify, Headlines.MissOut, Headlines.WinsAgain,
                     Headlines.Upset, Headlines.NewLeader, Headlines.BigClimb, Headlines.Deadline, Headlines.Plain })
        {
            Assert.GreaterOrEqual(lines.Lines(trigger).Count, 3, trigger);
            for (int week = 1; week <= 4; week++)
            {
                string line = lines.Line(trigger, week, words, true);
                StringAssert.DoesNotContain("{", line);
                Assert.AreNotEqual(line, lines.Line(trigger, week + 1, words, true), trigger + " runs twice");
            }
        }
        Assert.AreEqual("Pizza Cup", lines.ShortName(6, "long name"));
        Assert.AreEqual("long name", lines.ShortName(999, "long name"));
    }

    [Test]
    public void EveryLineUsesOnlyTheWordsItsHeadlineIsGiven()
    {
        // what Roundup.Headline hands each trigger
        var given = new Dictionary<string, string[]>
        {
            { Headlines.Champion, new[] { "team", "title", "town" } },
            { Headlines.Qualify, new[] { "you", "title" } },
            { Headlines.MissOut, new[] { "you", "title" } },
            { Headlines.WinsAgain, new[] { "team", "count" } },
            { Headlines.Upset, new[] { "team", "event", "town" } },
            { Headlines.NewLeader, new[] { "team" } },
            { Headlines.BigClimb, new[] { "team", "count" } },
            { Headlines.Deadline, new[] { "title" } },
            { Headlines.Plain, new[] { "team", "event", "town" } },
        };
        var lines = Lines();
        foreach (var trigger in given)
            foreach (var line in lines.Lines(trigger.Key))
            {
                string filled = line;
                foreach (var word in trigger.Value) filled = filled.Replace("{" + word + "}", "x");
                StringAssert.DoesNotContain("{", filled, trigger.Key + ": " + line);
            }
    }

    [Test]
    public void ChampionAndUpsetHeadlinesFillEveryWeek()
    {
        for (int week = 1; week <= 12; week++)
        {
            var f = Facts(week);
            f.Find(6).club = "Gimli";
            Won(f, week, 100, new[] { 6, 7 }, championship: true);
            Won(f, week, 21, new[] { 1, 5, 6, 7, 8, 9 });
            foreach (var line in Roundup.Build(f).headlines) StringAssert.DoesNotContain("{", line);
        }
    }

    [Test]
    public void SoCloseIsOnlySaidAfterANarrowMiss()
    {
        var words = new Dictionary<string, string> { { "you", "B" }, { "title", "C" } };
        for (int week = 0; week < 12; week++)
            StringAssert.DoesNotStartWith("So close", Lines().Line(Headlines.MissOut, week, words));
        Assert.IsTrue(Enumerable.Range(0, 12).Any(w => Lines().Line(Headlines.MissOut, w, words, true).StartsWith("So close")));
    }

    [Test]
    public void WinnersListEveryEventAndPutTheClubOnOneLine()
    {
        var f = Facts();
        Won(f, 3, 1, new[] { 4, 5 }, 500);
        Won(f, 3, 100, new[] { 6, 7 }, 100, championship: true);
        Won(f, 3, 50, new[] { 0, 8 }, 1000, club: true);
        Won(f, 3, 50, new[] { 9, 10 }, 1000, club: true);
        Won(f, 2, 2, new[] { 1, 2 });
        var card = Roundup.Build(f);
        CollectionAssert.AreEqual(new[] { "Tour Championship", "Jim Jumbo", "Event 50" }, card.winners.Select(w => w.title));
        Assert.AreEqual("T0, T9", card.winners[2].winners);
        Assert.IsTrue(card.winners[2].player);
    }

    [Test]
    public void MoversAreTheBiggestClimbersAndThePlayer()
    {
        var f = Facts();
        f.book.Close(2, new[] { 0, 1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11 });
        f.book.Close(3, new[] { 9, 8, 1, 2, 3, 4, 5, 0, 6, 7, 10, 11 });
        var card = Roundup.Build(f);
        CollectionAssert.AreEqual(new[] { "T9", "T8", "T1", "T0" }.Take(2), card.movers.Take(2).Select(m => m.name));
        var me = card.movers.Single(m => m.player);
        Assert.AreEqual(8, me.place);
        Assert.AreEqual(-7, me.gained);
        Assert.IsFalse(card.first);

        var opening = Facts(1);
        opening.book.Close(1, new[] { 3, 4, 5, 0 });
        var start = Roundup.Build(opening);
        Assert.IsTrue(start.first);
        CollectionAssert.AreEqual(new[] { "T3", "T4", "T5", "T0" }, start.movers.Select(m => m.name));
    }

    [Test]
    public void OnlyTheTopStoryIsAHeadline()
    {
        var f = Facts();
        Won(f, 3, 100, new[] { 6, 7 }, 100, championship: true);
        f.ahead.Add(new Roundup.Ahead { id = Championships.Club, inField = true });
        f.closing.Add(Championships.Tour);
        var card = Roundup.Build(f);
        Assert.AreEqual(1, card.headlines.Count);
        StringAssert.Contains("T6", card.headlines[0]);
    }

    [Test]
    public void ASecondWinMakesNewsAheadOfAnUpset()
    {
        var f = Facts();
        Won(f, 2, 1, new[] { 11, 2 });
        Won(f, 3, 2, new[] { 11, 2 });
        Won(f, 3, 21, new[] { 1, 5, 6, 7, 8, 9 }, 50);
        var card = Roundup.Build(f);
        StringAssert.Contains("T11", card.headlines.Single());
    }

    [Test]
    public void AQuietWeekStillHasOneHeadline()
    {
        var f = Facts();
        Won(f, 3, 21, new[] { 11, 2 });
        var card = Roundup.Build(f);
        Assert.AreEqual(1, card.headlines.Count);
    }

    [Test]
    public void MissingOutIsNewsOnlyWithARealChance()
    {
        var f = Facts();
        f.ahead.Add(new Roundup.Ahead { id = Championships.World });
        Assert.IsEmpty(Roundup.Build(f).headlines);
        f.ahead[0].inContention = true;
        Assert.AreEqual(1, Roundup.Build(f).headlines.Count);
    }

    [Test]
    public void HeadlinesAreCapitalisedLikeANewspaper()
    {
        Assert.AreEqual("Autobot Makes the Club!", Roundup.TitleCase("Autobot makes the Club!"));
        Assert.AreEqual("There's a New Sheriff in Town: The Pas", Roundup.TitleCase("There's a new sheriff in town: the Pas"));
        Assert.AreEqual("Dupuis Says \"Who's Next?\"", Roundup.TitleCase("Dupuis says \"Who's next?\""));
        Assert.AreEqual("Here Comes McKay With an Upset LA Open Victory",
            Roundup.TitleCase("Here comes McKay with an upset LA Open victory"));
    }

    [Test]
    public void OnlyThePlayersOwnNameIsHighlighted()
    {
        Assert.AreEqual("So Close, <color=#FF0000>Park</color>", Roundup.Highlight("So Close, Park", "Park", "FF0000"));
        Assert.AreEqual("Parker Wins", Roundup.Highlight("Parker Wins", "Park", "FF0000"));
        Assert.AreEqual("<color=#FF0000>Park</color>'s Week", Roundup.Highlight("Park's Week", "Park", "FF0000"));
        Assert.AreEqual("Parker Wins", Roundup.Highlight("Parker Wins", "", "FF0000"));
    }

    [Test]
    public void PlacesReadNaturally()
    {
        CollectionAssert.AreEqual(new[] { "1st", "2nd", "3rd", "4th", "11th", "12th", "13th", "21st", "32nd" },
            new[] { 1, 2, 3, 4, 11, 12, 13, 21, 32 }.Select(Roundup.Ordinal));
    }
}

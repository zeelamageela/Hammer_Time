using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

public class LeagueWeekTests
{
    static Championships.Season NewSeason(int seed)
    {
        var random = new System.Random(seed);
        var entries = League.Build("Me", "CAN", "Gimli", random.Next);
        var teams = entries.Select((e, i) => new Team
        {
            id = i, name = e.name, country = e.country, club = e.club,
            onTour = e.onTour || i == 0, player = i == 0,
        }).ToList();
        return new Championships.Season
        {
            league = teams,
            tourTeams = teams.Where(t => t.onTour).ToList(),
            book = new ChampionshipBook(),
            playerId = 0,
            clubWeek = 9,
            lateWeek = 18,
            rating = t => entries[t.id].strength,
        };
    }

    static Tourny Make(int id, int teams, bool tour = false, bool qualifier = false, bool ko = false) =>
        new Tourny { name = "E" + id, id = id, teams = teams, prizeMoney = 1000, tour = tour, qualifier = qualifier, ko1 = ko };

    static SeasonWeek Week() => new SeasonWeek
    {
        clubNight = true, left = new Tourny(), middle = Make(1, 12), right = Make(20, 16, tour: true),
    };

    static Tourny Night()
    {
        var t = new Tourny { name = "Club", id = 50, entryFee = 250 };
        ClubNight.Prepare(t);
        return t;
    }

    static System.Func<float> Random(int seed)
    {
        var r = new System.Random(seed);
        return () => (float)r.NextDouble();
    }

    [Test]
    public void NobodyEntersTwoThingsAndEntryRulesHold()
    {
        for (int seed = 0; seed < 40; seed++)
        {
            var s = NewSeason(seed);
            var week = Week();
            week.left = Make(50, 8, qualifier: true);
            var tourBefore = new HashSet<int>(s.league.Where(t => t.onTour).Select(t => t.id));   // the qualifier's winner joins the tour as it ends
            LeagueWeek.Run(s, 4, week, Night(), Random(seed));
            var entered = s.book.results.SelectMany(r => r.teams).ToList();
            CollectionAssert.AllItemsAreUnique(entered);
            CollectionAssert.DoesNotContain(entered, 0);
            foreach (var r in s.book.results)
            {
                if (r.clubNight) Assert.IsTrue(r.teams.All(id => s.Find(id).club == "Gimli"));
                else if (r.eventId == 20) Assert.IsTrue(r.teams.All(id => tourBefore.Contains(id)));
                else if (r.eventId == 50) Assert.IsTrue(r.teams.All(id => !tourBefore.Contains(id)));
                if (r.eventId == 1) Assert.LessOrEqual(r.teams.Count, 12);
            }
        }
    }

    [Test]
    public void ThePlayersFieldIsBusyAndTheirEventIsNotPlayedAgain()
    {
        var s = NewSeason(2);
        var week = Week();
        var mine = s.league.Take(12).ToList();
        s.book.AddResult(4, week.middle, mine, 500);
        LeagueWeek.Run(s, 4, week, Night(), Random(2));
        Assert.AreEqual(1, s.book.results.Count(r => r.eventId == 1 && !r.clubNight));
        var elsewhere = s.book.results.Skip(1).SelectMany(r => r.teams);
        CollectionAssert.IsEmpty(elsewhere.Intersect(mine.Select(t => t.id)));
    }

    [Test]
    public void TeamsInAChampionshipPlayNothingElseThatWeek()
    {
        var s = NewSeason(6);
        var championship = new Tourny { name = "Champs", id = 100, teams = 6, championship = true };
        s.book.AddResult(16, championship, s.league.Skip(1).Take(6).ToList(), 100);
        LeagueWeek.Run(s, 16, Week(), Night(), Random(6));
        CollectionAssert.AllItemsAreUnique(s.book.results.SelectMany(r => r.teams));
    }

    [Test]
    public void ChampionshipTeamsAreAwayThatWeekOnly()
    {
        var book = new ChampionshipBook();
        book.AddResult(17, new Tourny { id = 101, championship = true }, new List<Team> { new Team { id = 4 } }, 1);
        book.AddResult(17, Make(1, 8), new List<Team> { new Team { id = 9 } }, 1);
        CollectionAssert.AreEquivalent(new[] { 4 }, book.InChampionship(17));
        Assert.IsEmpty(book.InChampionship(16));
    }

    [Test]
    public void ResultsGoIntoTheSeasonRecords()
    {
        var s = NewSeason(3);
        LeagueWeek.Run(s, 4, Week(), Night(), Random(3));
        Assert.Greater(s.league.Sum(t => t.seasonWins), 0);
        Assert.AreEqual(s.league.Sum(t => t.seasonWins), s.league.Sum(t => t.seasonLosses));
        Assert.Greater(s.league.Sum(t => t.seasonEarnings), 0);
        var tour = s.book.results.Single(r => r.eventId == 20);
        Assert.AreEqual(25f, s.Find(tour.winner).tourPoints);
        Assert.IsTrue(s.book.nights.Count > 0);
        Assert.AreEqual(32, s.book.tables.Single().money.Count);
    }

    [Test]
    public void AWeekIsOnlyPlayedOnce()
    {
        var s = NewSeason(4);
        LeagueWeek.Run(s, 4, Week(), Night(), Random(4));
        float money = s.league.Sum(t => t.seasonEarnings);
        LeagueWeek.Run(s, 4, Week(), Night(), Random(5));
        Assert.AreEqual(money, s.league.Sum(t => t.seasonEarnings));
    }

    [Test]
    public void EveryFieldSizeFinishesWithEveryTeamPlaced()
    {
        var s = NewSeason(5);
        for (int size = 1; size <= 16; size++)
            foreach (bool knockout in new[] { false, true })
            {
                var field = s.league.Skip(1).Take(size).ToList();
                var order = LeagueWeek.Play(s, field, knockout, Random(size));
                CollectionAssert.AreEquivalent(field, order);
            }
    }

    [Test]
    public void TourPointsMatchTheTable()
    {
        Assert.AreEqual(25f, LeagueWeek.TourPoints(1));
        Assert.AreEqual(12f, LeagueWeek.TourPoints(4));
        Assert.AreEqual(0f, LeagueWeek.TourPoints(8));
        Assert.AreEqual(1f, LeagueWeek.TourPoints(13));
    }

    [Test]
    public void TheBookClearsItsResults()
    {
        var book = new ChampionshipBook();
        book.AddResult(1, Make(1, 8), new List<Team> { new Team { id = 7 } }, 10);
        book.Close(1, new[] { 7 });
        book.Clear();
        Assert.IsEmpty(book.results);
        Assert.IsFalse(book.Played(1));
    }
}

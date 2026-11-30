using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

public class ChampionshipsTests
{
    // a real new-career league: id 0 is the player
    static Championships.Season NewSeason(int seed = 1)
    {
        var random = new System.Random(seed);
        var entries = League.Build("Me", "CAN", "Gimli", random.Next);
        var teams = entries.Select((e, i) => new Team
        {
            id = i, name = e.name, country = e.country, club = e.club, onTour = e.onTour,
            player = i == 0, seasonEarnings = i * 100, tourPoints = e.onTour ? i : 0,
        }).ToList();
        return new Championships.Season
        {
            league = teams,
            tourTeams = teams.Where(t => t.onTour || t.player).ToList(),
            book = new ChampionshipBook(),
            playerId = 0,
            clubWeek = 9,
            lateWeek = 18,
            rating = t => entries[t.id].strength,
        };
    }

    // the player's results as given; the other club members play about three weeks in four
    static void Nights(Championships.Season s, int from, int to, int playerNights, int playerWins)
    {
        var random = new System.Random(7);
        for (int w = from; w <= to; w++)
        {
            if (playerNights-- > 0) s.book.RecordNight(w, 0, playerWins, 3 - playerWins);
            var turnout = s.ClubTeams().Where(t => t.id != 0 && random.NextDouble() < 0.75).ToList();
            LeagueWeek.ClubNights(s, w, null, turnout, () => (float)random.NextDouble());
        }
    }

    static Tourny Event(int id)
    {
        var t = new Tourny { id = id, championship = true };
        Championships.Prepare(t, "CAN", "Gimli");
        return t;
    }

    static float Next(System.Random r) => (float)r.NextDouble();

    [Test]
    public void ClubFieldTakesTheBestNightsAtTheHomeClub()
    {
        var winner = NewSeason();
        Nights(winner, 2, 8, 3, 3);
        var field = Championships.Field(winner, Championships.Club);
        Assert.AreEqual(4, field.Count);
        CollectionAssert.Contains(field, 0);
        Assert.IsTrue(field.All(id => winner.Find(id).club == "Gimli"));

        var loser = NewSeason();
        Nights(loser, 2, 8, 7, 0);
        CollectionAssert.DoesNotContain(Championships.Field(loser, Championships.Club), 0);
    }

    [Test]
    public void OnlyTheThreeBestNightsCount()
    {
        var s = NewSeason();
        foreach (var night in new[] { (2, 1, -2), (3, 3, 7), (4, 0, -9), (5, 2, 1), (6, 3, 4), (7, 2, 3) })
            s.book.RecordNight(night.Item1, 0, night.Item2, 3 - night.Item2, night.Item3);
        var me = Championships.RaceAt(s, 8).table.Single(r => r.team.id == 0);
        Assert.AreEqual(6, me.nights);
        Assert.AreEqual(16, me.points, "3, 3 and the better of the nights with 2 wins");
        Assert.AreEqual(14, me.difference);
    }

    [Test]
    public void LevelPointsAreSplitOnPointDifference()
    {
        var s = NewSeason();
        var mates = s.ClubTeams().Where(t => t.id != 0).Take(4).ToList();
        for (int i = 0; i < 4; i++) s.book.RecordNight(2, mates[i].id, 2, 1, 4 - i);
        s.book.RecordNight(2, 0, 2, 1, 5);
        var table = Championships.RaceAt(s, 2).table;
        Assert.AreEqual(0, table[0].team.id);
        CollectionAssert.AreEqual(mates.Take(3).Select(t => t.id), table.Skip(1).Take(3).Select(r => r.team.id));
        Assert.IsFalse(table.Single(r => r.team == mates[3]).qualifies);
    }

    [Test]
    public void TheRaceCountsTonightOnceAndMarksFourPlaces()
    {
        var s = NewSeason();
        Nights(s, 2, 4, 1, 3);
        var tonight = new[] { new ChampionshipBook.Night { week = 5, team = 0, wins = 2, losses = 0 } };
        var race = Championships.RaceAt(s, 5, tonight);
        Assert.AreEqual(Championships.Club, race.championship);
        Assert.AreEqual(8, race.lastWeek);
        var me = race.table.Single(r => r.team.id == 0);
        Assert.AreEqual(2, me.nights);
        Assert.AreEqual(10, me.points);
        Assert.IsTrue(me.qualifies);
        Assert.AreEqual(4, race.table.Count(r => r.qualifies));
        Assert.AreEqual(s.ClubTeams().Count, race.table.Count);

        s.book.RecordNight(5, 0, 0, 3);     // once it is in the book, the book wins
        Assert.AreEqual(6, Championships.RaceAt(s, 5, tonight).table.Single(r => r.team.id == 0).points);
    }

    [Test]
    public void ThePlayerNeedsAPointToTakeAPlace()
    {
        var s = NewSeason();
        Assert.IsFalse(Championships.RaceAt(s, 2).table.Single(r => r.team.id == 0).qualifies);
        s.book.RecordNight(2, 0, 1, 2, -3);
        Assert.IsTrue(Championships.RaceAt(s, 2).table.Single(r => r.team.id == 0).qualifies);
    }

    [Test]
    public void ClubNightsCountTowardTheRaceOfTheirWeek()
    {
        var s = NewSeason();
        Assert.IsNull(Championships.RaceAt(s, 9));
        Assert.IsNull(Championships.RaceAt(s, 18));
        Assert.AreEqual(Championships.LateClub, Championships.RaceAt(s, 17).championship);
        Assert.AreEqual(Championships.LateClub, Championships.RaceAt(s, 11).championship);
        Assert.AreEqual(17, Championships.RaceAt(s, 11).lastWeek);
    }

    [Test]
    public void TheShortTableAlwaysListsThePlayer()
    {
        var table = Enumerable.Range(0, 9).Select(i => new Championships.ClubRow { team = new Team { id = i } }).ToList();
        CollectionAssert.AreEqual(new[] { 0, 1, 2, 3, 4, 5, 8 }, ClubNightView.Shown(table, 8, 7));
        CollectionAssert.AreEqual(new[] { 0, 1, 2, 3, 4, 5, 6 }, ClubNightView.Shown(table, 2, 7));
        Assert.AreEqual("+4", ClubNightView.PlusMinus(4));
        Assert.AreEqual("-2", ClubNightView.PlusMinus(-2));
        Assert.AreEqual("0", ClubNightView.PlusMinus(0));
    }

    [Test]
    public void MissingTheClubChampionshipRulesOutNationals()
    {
        var s = NewSeason();
        s.Player.seasonEarnings = 1000000;
        Nights(s, 2, 8, 0, 0);
        var random = new System.Random(3);
        Championships.Simulate(s, Event(Championships.Club), () => Next(random));
        var field = Championships.Field(s, Championships.National);
        Assert.AreEqual(12, field.Count);
        CollectionAssert.AllItemsAreUnique(field);
        CollectionAssert.DoesNotContain(field, 0);
        CollectionAssert.Contains(field, s.book.Champion(Championships.Club));
        Assert.IsTrue(field.All(id => s.Find(id).country == "CAN"));
    }

    [Test]
    public void PlayingTheClubChampionshipKeepsNationalsOpenOnMoney()
    {
        var s = NewSeason();
        s.Player.seasonEarnings = 1000000;
        Nights(s, 2, 8, 7, 3);
        CollectionAssert.Contains(Championships.Field(s, Championships.Club), 0);
        s.book.SetChampion(Championships.Club, Championships.Field(s, Championships.Club).First(id => id != 0));
        CollectionAssert.Contains(Championships.Field(s, Championships.National), 0);
    }

    [Test]
    public void LateSeasonTakesNationalTeamsButNotTheWorldField()
    {
        var s = NewSeason();
        Nights(s, 2, 8, 0, 0);
        var random = new System.Random(4);
        Championships.Simulate(s, Event(Championships.Club), () => Next(random));
        Championships.Simulate(s, Event(Championships.National), () => Next(random));
        Nights(s, 11, 17, 5, 3);
        var late = Championships.Field(s, Championships.LateClub);
        Assert.AreEqual(4, late.Count);
        CollectionAssert.Contains(late, 0);
        CollectionAssert.IsEmpty(late.Intersect(Championships.Field(s, Championships.World)));
    }

    [Test]
    public void WorldsHaveOneTeamFromEveryCountry()
    {
        var s = NewSeason();
        Nights(s, 2, 8, 0, 0);
        var random = new System.Random(5);
        Championships.Simulate(s, Event(Championships.Club), () => Next(random));
        Championships.Simulate(s, Event(Championships.National), () => Next(random));
        var field = Championships.Field(s, Championships.World);
        Assert.AreEqual(14, field.Count);
        Assert.AreEqual(14, field.Select(id => s.Find(id).country).Distinct().Count());
        CollectionAssert.Contains(field, s.book.Champion(Championships.National));
        CollectionAssert.DoesNotContain(field, 0);
    }

    [Test]
    public void TourNeedsTheQualifierAndPlayersGoesOnMoney()
    {
        var s = NewSeason();
        s.Player.tourPoints = 10000;
        CollectionAssert.DoesNotContain(Championships.Field(s, Championships.Tour), 0);
        s.book.Clear();
        s.tourQualified = true;
        Assert.AreEqual(6, Championships.Field(s, Championships.Tour).Count);
        CollectionAssert.Contains(Championships.Field(s, Championships.Tour), 0);
        CollectionAssert.AreEqual(new[] { 31, 30, 29, 28, 27, 26, 25, 24 }, Championships.Field(s, Championships.Players));
    }

    [Test]
    public void AFieldStaysAsDrawn()
    {
        var s = NewSeason();
        var first = Championships.Field(s, Championships.Players).ToArray();
        s.Player.seasonEarnings = 1000000;
        CollectionAssert.AreEqual(first, Championships.Field(s, Championships.Players));
    }

    [Test]
    public void SimulatingPaysThePurseAndRecordsAWinner()
    {
        var s = NewSeason();
        float before = s.league.Sum(t => t.seasonEarnings);
        var t = Event(Championships.Players);
        t.prizeMoney = 1000;
        var random = new System.Random(6);
        var winner = Championships.Simulate(s, t, () => Next(random));
        Assert.AreEqual(winner.id, s.book.Champion(Championships.Players));
        Assert.AreEqual(975f, s.league.Sum(x => x.seasonEarnings) - before);
        Assert.AreEqual(16, s.league.Sum(x => x.seasonWins), "three draws for eight teams and the page playoff");
        Assert.AreEqual(16, s.league.Sum(x => x.seasonLosses));
    }

    [Test]
    public void PrepareFillsOnlyWhatIsBlank()
    {
        var club = Event(Championships.Club);
        Assert.AreEqual(4, club.teams);
        Assert.AreEqual("Gimli Curling Club", club.location);
        Assert.AreEqual(5000, club.prizeMoney);
        Assert.AreEqual("Canada", Event(Championships.National).location);

        var players = new Tourny { id = Championships.Players, championship = true, teams = 16, prizeMoney = 150000, location = "Toronto" };
        Championships.Prepare(players, "CAN", "Gimli");
        Assert.AreEqual(8, players.teams);
        Assert.AreEqual(150000, players.prizeMoney);
        Assert.AreEqual("Toronto", players.location);
    }

    [Test]
    public void ThePlayerFlagFollowsTheTeamId()
    {
        var league = new[] { new Team { id = 3, player = true }, new Team { id = 0 }, null };
        Standings.MarkPlayer(0, league, null);
        Assert.IsFalse(league[0].player);
        Assert.IsTrue(league[1].player);
    }

    [Test]
    public void HistoryIsSetAsideOnceForAnEvent()
    {
        var teams = new[] { new Team { id = 4 }, new Team { id = 0 } };
        Assert.IsFalse(Standings.HistoryHeld(teams, null));
        Assert.IsFalse(Standings.HistoryHeld(teams, new UnityEngine.Vector4[0]));
        var other = new[] { new UnityEngine.Vector4(1, 0, 0, 4), new UnityEngine.Vector4(1, 0, 0, 9) };
        Assert.IsFalse(Standings.HistoryHeld(teams, other), "a different event");
        var mine = new[] { new UnityEngine.Vector4(6, 7, 100, 0), new UnityEngine.Vector4(1, 0, 0, 4) };
        Assert.IsTrue(Standings.HistoryHeld(teams, mine));
    }

    [Test]
    public void TheBookSurvivesSaving()
    {
        var book = new ChampionshipBook();
        book.RecordNight(2, 0, 2, 1);
        book.RecordNight(2, 0, 3, 0);
        Assert.AreEqual(1, book.nights.Count, "one result per team per week");
        Assert.IsNull(book.Field(Championships.Club));
        Assert.AreEqual(-1, book.Champion(Championships.Club));
        book.SetChampion(Championships.Club, 4);
        book.SetField(Championships.Club, new List<int> { 4, 5 });
        Assert.AreEqual(4, book.Champion(Championships.Club));
        Assert.AreEqual(2, book.Field(Championships.Club).Count);
    }
}

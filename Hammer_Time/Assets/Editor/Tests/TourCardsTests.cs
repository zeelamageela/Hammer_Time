using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

public class TourCardsTests
{
    static List<Team> League(int count = 32, int onTour = 16)
    {
        var list = new List<Team>();
        for (int i = 0; i < count; i++)
            list.Add(new Team { id = i, name = "T" + i, strength = 10 + i, onTour = i < onTour });
        return list;
    }

    [Test]
    public void WinnerTakesTheLowestAiTourCard()
    {
        var league = League();
        for (int i = 0; i < 16; i++) league[i].tourPoints = 30 - i;      // team 15 is last on points
        league[0].tourPoints = 0;                                         // the player's seat: never taken
        var dropped = TourCards.Award(league, 20, 0, t => t.strength);
        Assert.AreEqual(15, dropped.id);
        Assert.IsTrue(league[20].onTour);
        Assert.IsFalse(league[15].onTour);
        Assert.IsTrue(league[0].onTour);
        Assert.AreEqual(16, league.Count(t => t.onTour));
    }

    [Test]
    public void TiesOnPointsDropTheWeakestTeam()
    {
        var league = League();
        var dropped = TourCards.Award(league, 20, 0, t => t.strength);
        Assert.AreEqual(1, dropped.id);                                   // all on 0 points: weakest AI team goes
    }

    [Test]
    public void NothingChangesForTheWrongWinner()
    {
        var league = League();
        Assert.IsNull(TourCards.Award(league, 0, 0, t => t.strength));    // the player earns a card by qualifying, not here
        Assert.IsNull(TourCards.Award(league, 5, 0, t => t.strength));    // already on tour
        Assert.AreEqual(16, league.Count(t => t.onTour));
    }

    [Test]
    public void NewCardStartsOnZeroPoints()
    {
        var league = League();
        league[20].tourPoints = 40;
        TourCards.Award(league, 20, 0, t => t.strength);
        Assert.AreEqual(0f, league[20].tourPoints);
    }

    [Test]
    public void TourStopIsFullWithThePlayerAndSomeAway()
    {
        var league = League();
        var tour = league.Where(t => t.onTour).ToList();
        var rng = new System.Random(3);
        for (int round = 0; round < 50; round++)
        {
            var field = TourCards.Stop(tour, league, 0, 16, t => t.strength, () => (float)rng.NextDouble());
            Assert.AreEqual(16, field.Length);
            Assert.AreEqual(0, field[0].id);
            Assert.AreEqual(16, field.Distinct().Count());
        }
        var all = TourCards.Stop(tour, league, 0, 16, t => t.strength, () => 0.99f);
        Assert.IsTrue(all.All(t => t.onTour));                            // nobody away: only tour teams
        var none = TourCards.Stop(tour, league, 0, 16, t => t.strength, () => 0f);
        Assert.AreEqual(1, none.Count(t => t.onTour));                    // everybody away: the player plus the best of the rest
        Assert.AreEqual(31, none[1].id);
    }
}

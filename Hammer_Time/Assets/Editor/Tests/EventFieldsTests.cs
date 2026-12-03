using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

public class EventFieldsTests
{
    // 32 teams, ids 0-31: 0 is the player (weakest), the odd ids are on tour; strength rises with the id
    static List<Team> League()
    {
        var league = new List<Team>();
        for (int i = 0; i < 32; i++)
            league.Add(new Team { id = i, name = "T" + i, strength = i == 0 ? 1 : 10 + i, onTour = i % 2 == 1, player = i == 0 });
        return league;
    }

    static Tourny Event(int teams, float prize) => new Tourny { teams = teams, prizeMoney = (int)prize };

    static Team[] Pick(List<Team> league, Tourny t, int seed)
    {
        var rng = new System.Random(seed);
        return EventFields.Field(league, 0, t, x => x.strength, n => rng.Next(n));
    }

    [Test]
    public void ThePlayerIsAlwaysInAndTheFieldIsFull()
    {
        foreach (var prize in new[] { 6500f, 160000f })
            for (int seed = 0; seed < 20; seed++)
            {
                var field = Pick(League(), Event(16, prize), seed);
                Assert.AreEqual(16, field.Length);
                Assert.IsTrue(field.Any(t => t.id == 0), "the player is in, even the weakest team at a big purse");
                Assert.AreEqual(16, field.Select(t => t.id).Distinct().Count(), "nobody twice");
            }
    }

    [Test]
    public void LocalEventsAreAQuarterTourTeams()
    {
        for (int seed = 0; seed < 30; seed++)
        {
            var field = Pick(League(), Event(12, 6500), seed);
            Assert.AreEqual(12 / EventFields.TourShareDivisor, field.Count(t => t.onTour), "a quarter of the field is tour teams");
        }
    }

    [Test]
    public void BigPursesTakeOnlyTheBetterTeams()
    {
        var league = League();
        var strong = EventFields.Strong(league, x => x.strength);
        Assert.AreEqual(22, strong.Count, "two thirds of 32, rounded up");
        Assert.IsFalse(strong.Contains(0), "the weakest team is not among them");
        for (int seed = 0; seed < 30; seed++)
            foreach (var t in Pick(league, Event(16, 160000), seed).Where(t => t.id != 0))
                Assert.IsTrue(strong.Contains(t.id), t.name + " is too weak for a big purse");
    }

    [Test]
    public void OnlyOpenEventsWithABigPurseAreInternational()
    {
        Assert.IsTrue(EventFields.International(Event(16, 25000)));
        Assert.IsFalse(EventFields.International(Event(16, 16500)));
        Assert.IsFalse(EventFields.International(new Tourny { teams = 16, prizeMoney = 40000, tour = true }));
        Assert.IsFalse(EventFields.International(new Tourny { teams = 16, prizeMoney = 150000, championship = true }));
        Assert.IsFalse(EventFields.International(new Tourny { teams = 8, prizeMoney = 30000, qualifier = true }));
    }

    [Test]
    public void ASmallLeagueStillFillsTheEvent()
    {
        var league = League().Take(10).ToList();
        Assert.AreEqual(10, Pick(league, Event(16, 160000), 1).Length, "everyone who is there");
        Assert.AreEqual(10, Pick(league, Event(12, 6500), 1).Length);
    }
}

using System.Linq;
using NUnit.Framework;

public class SeasonCalendarTests
{
    static Tourny E(int id, bool tour = false, bool qualifier = false, bool championship = false) =>
        new Tourny { id = id, name = "E" + id, tour = tour, qualifier = qualifier, championship = championship };

    static SeasonWeek[] Built() => SeasonCalendar.Build(
        Enumerable.Range(0, 12).Select(i => E(i)).ToArray(),
        Enumerable.Range(20, 6).Select(i => E(i, tour: true)).ToArray(),
        Enumerable.Range(50, 4).Select(i => E(i, qualifier: true)).ToArray(),
        E(102, championship: true), E(103, championship: true), E(104, championship: true),
        E(100, championship: true), E(101, championship: true), E(105, championship: true));

    static int[] Ids(Tourny[] offered) => offered.Select(t => t == null ? -1 : t.id).ToArray();

    [Test]
    public void TourStopsNeedQualifyingAndQualifiersEndWithIt()
    {
        var weeks = Built();
        CollectionAssert.AreEqual(new[] { -1, 5, -1 }, Ids(SeasonCalendar.Offer(weeks[3], false, In(false, false))));
        CollectionAssert.AreEqual(new[] { -1, 5, 20 }, Ids(SeasonCalendar.Offer(weeks[3], true, In(false, false))));
        CollectionAssert.AreEqual(new[] { -1, 1, 50 }, Ids(SeasonCalendar.Offer(weeks[1], false, In(false, false))));
        CollectionAssert.AreEqual(new[] { -1, 1, -1 }, Ids(SeasonCalendar.Offer(weeks[1], true, In(false, false))));
    }

    [Test]
    public void ChampionshipsNeedAPlaceAndTheNewOnesAreNotOfferedYet()
    {
        var weeks = Built();
        CollectionAssert.AreEqual(new[] { -1, -1, -1 }, Ids(SeasonCalendar.Offer(weeks[15], true, In(false, true))));
        CollectionAssert.AreEqual(new[] { -1, 100, -1 }, Ids(SeasonCalendar.Offer(weeks[15], true, In(true, false))));
        CollectionAssert.AreEqual(new[] { -1, 101, -1 }, Ids(SeasonCalendar.Offer(weeks[16], false, In(false, true))));
        CollectionAssert.AreEqual(new[] { -1, -1, 3 }, Ids(SeasonCalendar.Offer(weeks[8], true, In(true, true))),
            "the Club Championship week has another event");
        foreach (int week in new[] { 15, 18 })
            CollectionAssert.AreEqual(new[] { -1, -1, -1 }, Ids(SeasonCalendar.Offer(weeks[week - 1], true, In(true, true))));
    }

    [Test]
    public void PlayedEventsAreNotOfferedAgain()
    {
        var weeks = Built();
        weeks[3].middle.complete = true;
        CollectionAssert.AreEqual(new[] { -1, -1, 20 }, Ids(SeasonCalendar.Offer(weeks[3], true, In(false, false))));
    }

    [Test]
    public void EveryEventIsOnTheCalendarOnce()
    {
        var weeks = Built();
        Assert.AreEqual(SeasonCalendar.Weeks, weeks.Length);
        var ids = weeks.SelectMany(w => w.Slots).Where(SeasonCalendar.Scheduled).Select(t => t.id).ToList();
        Assert.AreEqual(12 + 6 + 4 + 6, ids.Count);
        CollectionAssert.AllItemsAreUnique(ids);
    }

    static System.Func<int, bool> In(bool tour, bool players) =>
        id => (tour && id == SeasonCalendar.TourChampionshipId) || (players && id == SeasonCalendar.PlayersChampionshipId);

    [Test]
    public void ListsComeOutInIdOrderForTheTrophyCabinet()
    {
        var weeks = Built();
        CollectionAssert.AreEqual(new[] { 0, 1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11 }, SeasonCalendar.Regular(weeks).Select(t => t.id));
        CollectionAssert.AreEqual(new[] { 20, 21, 22, 23, 24, 25 }, SeasonCalendar.Tour(weeks).Select(t => t.id));
        CollectionAssert.AreEqual(new[] { 50, 51, 52, 53 }, SeasonCalendar.Qualifiers(weeks).Select(t => t.id));
        Assert.AreEqual("E101", SeasonCalendar.Championship(weeks, SeasonCalendar.PlayersChampionshipId).name);
        Assert.IsNull(SeasonCalendar.Championship(weeks, 999));
    }

    [Test]
    public void ClubNightsSkipTheOpenerAndTheMidSeasonBreak()
    {
        var club = Built().Select((w, i) => (w.clubNight, week: i + 1)).Where(w => w.clubNight).Select(w => w.week);
        CollectionAssert.AreEqual(new[] { 2, 3, 4, 5, 6, 7, 8, 11, 12, 13, 14, 15, 16, 17, 18 }, club);
    }
}

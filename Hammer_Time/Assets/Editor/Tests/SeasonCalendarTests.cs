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

    [Test]
    public void EveryEventIsOnTheCalendarOnce()
    {
        var weeks = Built();
        Assert.AreEqual(SeasonCalendar.Weeks, weeks.Length);
        var ids = weeks.SelectMany(w => w.Slots).Where(SeasonCalendar.Scheduled).Select(t => t.id).ToList();
        Assert.AreEqual(12 + 6 + 4 + 6, ids.Count);
        CollectionAssert.AllItemsAreUnique(ids);
    }

    [Test]
    public void ListsComeOutInCalendarOrder()
    {
        var weeks = Built();
        CollectionAssert.AreEqual(new[] { 0, 1, 6, 5, 2, 7, 8, 3, 4, 9, 10, 11 }, SeasonCalendar.Regular(weeks).Select(t => t.id));
        CollectionAssert.AreEqual(new[] { 20, 21, 22, 23, 24, 25 }, SeasonCalendar.Tour(weeks).Select(t => t.id));
        CollectionAssert.AreEqual(new[] { 50, 51, 52, 53 }, SeasonCalendar.Qualifiers(weeks).Select(t => t.id));
        Assert.AreEqual("E101", SeasonCalendar.Championship(weeks, SeasonCalendar.PlayersChampionshipId).name);
        Assert.IsNull(SeasonCalendar.Championship(weeks, 999));
    }

    [Test]
    public void ClubNightsSkipTheOpenerAndChampionshipWeeks()
    {
        var club = Built().Select((w, i) => (w.clubNight, week: i + 1)).Where(w => w.clubNight).Select(w => w.week);
        CollectionAssert.AreEqual(new[] { 2, 3, 4, 5, 6, 7, 8, 11, 12, 13, 14 }, club);
    }
}

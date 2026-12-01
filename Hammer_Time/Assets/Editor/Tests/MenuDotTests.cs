using System.Collections.Generic;
using NUnit.Framework;

public class MenuDotTests
{
    [Test]
    public void ADotShowsOnlyForSomethingNotSeen()
    {
        var seen = new HashSet<string> { "a" };
        Assert.IsFalse(MenuDotRules.AnyNew(new string[0], seen));
        Assert.IsFalse(MenuDotRules.AnyNew(new[] { "a" }, seen));
        Assert.IsTrue(MenuDotRules.AnyNew(new[] { "a", "b" }, seen));
    }

    [Test]
    public void TrainingListsWhatCanBeBoughtNow()
    {
        Assert.AreEqual(0, MenuDotRules.Training(null, 1, 100000f).Count);   // the first levels need player level 2
        Assert.AreEqual(0, MenuDotRules.Training(null, 2, 499f).Count);
        Assert.AreEqual(3, MenuDotRules.Training(null, 2, 500f).Count);
        CollectionAssert.AreEqual(new[] { "train1:2" }, MenuDotRules.Training(new[] { 4, 1, 4 }, 2, 1000f));
    }

    [Test]
    public void GearComesBackOnlyForSomethingBetterThanSeen()
    {
        var seen = new HashSet<string>();
        var keys = new List<string>();
        MenuDotRules.Gear(keys, 0, 2, 6);
        seen.UnionWith(keys);
        var worse = new List<string>();
        MenuDotRules.Gear(worse, 0, 2, 5);
        Assert.IsFalse(MenuDotRules.AnyNew(worse, seen));
        var better = new List<string>();
        MenuDotRules.Gear(better, 0, 2, 7);
        Assert.IsTrue(MenuDotRules.AnyNew(better, seen));
        var none = new List<string>();
        MenuDotRules.Gear(none, 0, 5, 5);
        Assert.AreEqual(0, none.Count);
        var penalised = new List<string>();
        MenuDotRules.Gear(penalised, 0, -80, 2);   // gear with a penalty counts as nothing
        CollectionAssert.AreEqual(new[] { "gear0:1", "gear0:2" }, penalised);
    }

    [Test]
    public void AFreeAgentMustFitTheWeeklyMoney()
    {
        var costs = new[] { 100f, 200f, 300f };
        Assert.IsTrue(MenuDotRules.CanHire(1000f, 600f, costs, 2, 100f));    // 1000 - 600 - 100 - 200
        Assert.IsFalse(MenuDotRules.CanHire(1000f, 600f, costs, 2, 101f));
        Assert.IsTrue(MenuDotRules.CanHire(1000f, 600f, costs, 0, -100f));
    }

    [Test]
    public void PassingKeysAreForgottenOnceTheyPass()
    {
        var seen = new HashSet<string> { "free0:7", "sponsor7" };
        Assert.IsFalse(MenuDotRules.Forget(seen, new[] { "free0:7" }));
        Assert.IsTrue(MenuDotRules.Forget(seen, new string[0]));
        CollectionAssert.AreEquivalent(new[] { "sponsor7" }, seen);
    }
}

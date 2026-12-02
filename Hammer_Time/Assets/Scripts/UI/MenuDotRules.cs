using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>The career menu screens that can have a dot on their button.</summary>
public enum MenuSection { Gear = 0, Team = 1, Sponsors = 2, Training = 3, SkipSkills = 4 }

/// <summary>
/// When a menu button gets its dot. Each screen lists what there is to do on it as short keys ("this training level can be bought",
/// "this player would improve the team"). The button shows a dot while any key has not been seen, and opening the screen marks them
/// all seen, so a dot comes back only for something new. Pure arithmetic so it can be tested; MenuDot shows it.
/// </summary>
public static class MenuDotRules
{
    /// <summary>Keys that stand for a passing state: once it passes they are forgotten, so the next time counts as new.</summary>
    public const string PassingPrefix = "free";

    public static bool AnyNew(IEnumerable<string> current, ICollection<string> seen)
    {
        foreach (string key in current)
            if (!seen.Contains(key)) return true;
        return false;
    }

    /// <summary>Drops passing keys that are no longer current. True if anything was dropped.</summary>
    public static bool Forget(HashSet<string> seen, ICollection<string> current)
    {
        return seen.RemoveWhere(k => k.StartsWith(PassingPrefix, StringComparison.Ordinal) && !current.Contains(k)) > 0;
    }

    /// <summary>One key for each track whose next level the player may buy and can pay for.</summary>
    public static List<string> Training(int[] owned, int playerLevel, float cash)
    {
        var keys = new List<string>();
        for (int t = 0; t < TrainingCatalog.Tracks; t++)
        {
            var track = (TrainingTrack)t;
            var next = TrainingCatalog.Next(owned, track);
            if (next != null && TrainingCatalog.LevelAllows(owned, track, playerLevel) && cash >= next.cost)
                keys.Add("train" + t + ":" + (TrainingCatalog.Owned(owned, track) + 1));
        }
        return keys;
    }

    /// <summary>
    /// A key for every step from what is equipped up to the best item within reach, so the dot returns only when something better
    /// than any seen before can be bought (the shop's stock changes often; "any new item" would keep the dot lit all season).
    /// </summary>
    public static void Gear(List<string> keys, int slot, int equippedPoints, int bestAffordablePoints)
    {
        for (int points = Math.Max(0, equippedPoints) + 1; points <= bestAffordablePoints; points++)
            keys.Add("gear" + slot + ":" + points);
    }

    /// <summary>Can this free agent be paid for in that position (the same sum the free agent screen uses)?</summary>
    public static bool CanHire(float cash, float weeklyCost, float[] teamCosts, int position, float agentCost)
    {
        float spare = cash - weeklyCost;
        for (int i = 0; i < teamCosts.Length; i++)
            if (i != position) spare -= teamCosts[i];
        return agentCost <= spare;
    }
}

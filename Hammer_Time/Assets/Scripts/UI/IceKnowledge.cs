using UnityEngine;

/// <summary>
/// How much the player's team can tell them about a venue's ice, in pips (0 to MaxPips; IceReadout shows what each is worth).
/// One for having thrown a stone there, one for having played a whole event there, and one each for On-Ice Training levels 2
/// and 4. The two for the venue are kept for the rest of the career. Games outside a career are not gated.
/// </summary>
public static class IceKnowledge
{
    public const int MaxPips = 4;
    const string Thrown = "Thrown", Finished = "Finished";

    public static int Pips(bool thrown, bool finished, int trainingPips)
    {
        return Mathf.Clamp((thrown ? 1 : 0) + (finished ? 1 : 0) + trainingPips, 0, MaxPips);
    }

    /// <summary>The pips for the venue the game is at.</summary>
    public static int Here()
    {
        TrainingAids.Refresh();
        string key = Key();
        if (key == "" || !TrainingAids.Gated) return MaxPips;
        return Pips(Has(key + Thrown), Has(key + Finished), TrainingAids.IceReadPips);
    }

    /// <summary>What would earn the team its next pip.</summary>
    public enum Step { ThrowStone, FinishEvent, FirstTraining, SecondTraining, Nothing }

    public static Step Next(bool thrown, bool finished, int trainingPips)
    {
        if (!thrown) return Step.ThrowStone;
        if (!finished) return Step.FinishEvent;
        return trainingPips < 1 ? Step.FirstTraining : trainingPips < 2 ? Step.SecondTraining : Step.Nothing;
    }

    /// <summary>The next pip to be earned at the venue the game is at.</summary>
    public static Step NextHere()
    {
        TrainingAids.Refresh();
        string key = Key();
        if (key == "" || !TrainingAids.Gated) return Step.Nothing;
        return Next(Has(key + Thrown), Has(key + Finished), TrainingAids.IceReadPips);
    }

    /// <summary>The player has thrown a stone at this venue.</summary>
    public static void NoteThrow() { Mark(Thrown); }

    /// <summary>The player has seen an event at this venue through to the end.</summary>
    public static void NoteEventFinished() { Mark(Finished); }

    /// <summary>The venue the game is at, in this career; "" outside a career's events.</summary>
    static string Key()
    {
        var career = Object.FindFirstObjectByType<CareerManager>();
        var settings = Object.FindFirstObjectByType<GameSettingsPersist>();
        if (career == null || career.currentTourny == null || (settings != null && settings.cashGame)) return "";
        VenueIce.Identify(out _, out int seed, out int venue, out _);
        return "IceKnown_" + seed + "_" + venue + "_";
    }

    static bool Has(string key)
    {
        try { return PlayerPrefs.GetInt(key, 0) == 1; }
        catch { return false; }
    }

    static void Mark(string what)
    {
        string key = Key();
        if (key == "" || Has(key + what)) return;
        try { PlayerPrefs.SetInt(key + what, 1); PlayerPrefs.Save(); } catch { }
    }
}

/// <summary>
/// The team's own feel for the ice: on a visit with no read of the player's yet, the aim line starts part of the way from the
/// usual ice for that kind of rink toward the ice as it really is. How far depends on the team's consistency and cohesion,
/// as totalled on the team screen (all four players, with gear and training).
///
/// A tester option for now (pause menu: Team Read).
/// </summary>
public static class TeamRead
{
    const string Key = "TeamRead";
    /// <summary>A team averaging this or less starts from the usual ice; one at GreatAt starts Most of the way to the real ice.</summary>
    public const float WeakAt = 90f, GreatAt = 300f, Most = 0.6f;

    public static bool Enabled
    {
        get { try { return PlayerPrefs.GetInt(Key, 0) == 1; } catch { return false; } }
        set { try { PlayerPrefs.SetInt(Key, value ? 1 : 0); PlayerPrefs.Save(); } catch { } }
    }

    /// <summary>How far toward the real ice a team with these totals starts (0 to Most).</summary>
    public static float Share(float consistency, float cohesion)
    {
        return Most * Mathf.InverseLerp(WeakAt, GreatAt, (consistency + cohesion) * 0.5f);
    }

    /// <summary>The share for the player's team now (0 when switched off or outside a career).</summary>
    public static float ShareNow()
    {
        if (!Enabled) return 0f;
        var career = Object.FindFirstObjectByType<CareerManager>();
        if (career == null || career.cStats == null) return 0f;
        CareerStats bonus = career.SkillBonus;
        float consistency = career.cStats.finesseAccuracy + bonus.finesseAccuracy;
        float cohesion = career.cStats.sweepCohesion + bonus.sweepCohesion;
        if (career.activePlayers != null)
            foreach (var mate in career.activePlayers)
                if (mate != null) { consistency += mate.finesse; cohesion += mate.sweepCohesion; }
        return Share(consistency, cohesion);
    }
}

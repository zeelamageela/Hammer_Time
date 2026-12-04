using System;
using System.Collections.Generic;

/// <summary>
/// How the AI teams get better through the season. The league already rises week by week (CareerManager.RebalanceTeamStrength
/// sets every team's skills from where it ranks). On top of that each AI team learns: a base amount every week, more on the
/// tour, and more again for winning or placing in an event. What a team has learned is its <see cref="Team.growth"/>, and
/// the rebalance adds it to the team's skill total, so winners pull ahead of the field and teams that never place fall back.
/// Over 18 weeks a tour team learns about 15 points of skill total, the best teams about 25.
/// </summary>
public static class TeamGrowth
{
    /// <summary>Experience every AI team gets each week, in points of skill total.</summary>
    public const float WeeklyBase = 0.4f;
    public const float TourExtra = 0.4f;
    public const float WinnerBonus = 1.5f;
    public const float TopFourBonus = 0.5f;

    /// <summary>A team never learns more than this in a season.</summary>
    public const float Cap = 25f;

    /// <summary>Points a team earns in a week. <paramref name="place"/> is its best finish (1 = won), 0 if it placed in nothing.</summary>
    public static float Gain(bool onTour, int place)
    {
        float gain = WeeklyBase + (onTour ? TourExtra : 0f);
        if (place == 1) gain += WinnerBonus;
        else if (place >= 2 && place <= 4) gain += TopFourBonus;
        return gain;
    }

    /// <summary>A team's strength without what it has learned, so the rebalance ranks teams by where they started.</summary>
    public static float Base(Team t) => t.strength - t.growth / 6f;

    /// <summary>
    /// Grows every team except the player's from one week's results (each a finishing order of team ids). Returns how many
    /// teams learned something.
    /// </summary>
    public static int Week(IEnumerable<Team> league, int playerId, IEnumerable<IList<int>> results)
    {
        var best = new Dictionary<int, int>();
        foreach (var order in results)
            for (int i = 0; i < order.Count; i++)
                if (!best.TryGetValue(order[i], out int place) || i + 1 < place) best[order[i]] = i + 1;

        int grown = 0;
        foreach (var team in league)
        {
            if (team == null || team.id == playerId) continue;
            best.TryGetValue(team.id, out int place);
            float before = team.growth;
            team.growth = Math.Min(Cap, before + Gain(team.onTour, place));
            if (team.growth > before) grown++;
        }
        return grown;
    }
}

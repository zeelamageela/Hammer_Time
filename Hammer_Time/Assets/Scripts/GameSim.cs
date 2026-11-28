using UnityEngine;

/// <summary>
/// One simulated end. Both teams are rated the same way: the average of their three shooting skills (0-100).
/// The hammer team usually scores; every point of skill between the teams moves that chance by a little under 1%.
/// </summary>
public static class GameSim
{
    public const float BlankChance = 0.3f;
    public const float HammerScores = 0.7f;    // between equal teams, when the end is not blanked
    public const float PerSkillPoint = 0.008f;

    public static float Rating(float weight, float aim, float finesse) => (weight + aim + finesse) / 3f;

    public static float HammerChance(float hammerRating, float otherRating)
    {
        return Mathf.Clamp(HammerScores + (hammerRating - otherRating) * PerSkillPoint, 0.2f, 0.95f);
    }

    /// <summary>
    /// The end's score as (red, yellow). The last two ends are never blanked. <paramref name="random"/> returns 0 to 1.
    /// </summary>
    public static Vector2Int End(float red, float yellow, bool redHammer, bool lastTwoEnds, System.Func<float> random)
    {
        if (!lastTwoEnds && random() < BlankChance) return Vector2Int.zero;

        bool hammerScores = random() < HammerChance(redHammer ? red : yellow, redHammer ? yellow : red);
        bool redScores = hammerScores == redHammer;

        float r = random();
        int points = hammerScores
            ? (r < 0.40f ? 1 : r < 0.82f ? 2 : r < 0.96f ? 3 : 4)
            : (r < 0.75f ? 1 : r < 0.95f ? 2 : 3);
        return redScores ? new Vector2Int(points, 0) : new Vector2Int(0, points);
    }
}

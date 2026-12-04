using System;
using System.Collections.Generic;
using System.Linq;

/// <summary>
/// The tour's 16 cards. They are earned: the best AI team at a qualifier takes a card from the AI tour team lowest on
/// the tour points list (the player's own card comes from qualifying, and is never taken). Tour stops are not always
/// full: each tour team may be away, and the best teams off the tour are invited to fill the places.
/// </summary>
public static class TourCards
{
    /// <summary>The chance that a tour team is not at a given tour stop.</summary>
    public const float AwayChance = 0.15f;

    /// <summary>
    /// Gives the card to the winner and takes one from the weakest AI tour team. Returns that team, or null if nothing
    /// changed (the winner is the player, is on tour already, or there is no one to take a card from).
    /// </summary>
    public static Team Award(IEnumerable<Team> league, int winnerId, int playerId, Func<Team, float> rating)
    {
        var all = league.Where(t => t != null).ToList();
        var winner = all.FirstOrDefault(t => t.id == winnerId);
        if (winner == null || winner.onTour || winner.id == playerId) return null;

        var lowest = all.Where(t => t.onTour && t.id != playerId)
                        .OrderBy(t => t.tourPoints).ThenBy(rating).FirstOrDefault();
        if (lowest == null) return null;

        lowest.onTour = false;
        winner.onTour = true;
        winner.tourPoints = 0f;     // a new card starts from nothing
        return lowest;
    }

    /// <summary>The first team in a finishing order that is not the player.</summary>
    public static Team BestAi(IEnumerable<Team> order, int playerId) =>
        order.FirstOrDefault(t => t != null && t.id != playerId);

    /// <summary>
    /// Who plays a tour stop of <paramref name="size"/> places: the player, the tour teams who turn up, and the best
    /// of the rest to make up the numbers.
    /// </summary>
    public static Team[] Stop(IList<Team> tour, IList<Team> league, int playerId, int size,
        Func<Team, float> rating, Func<float> random)
    {
        var field = new List<Team>();
        var player = tour.FirstOrDefault(t => t != null && t.id == playerId)
                     ?? league.FirstOrDefault(t => t != null && t.id == playerId);
        if (player != null) field.Add(player);

        foreach (var team in tour)
            if (team != null && team.id != playerId && field.Count < size && random() >= AwayChance) field.Add(team);

        foreach (var team in league.Where(t => t != null && !field.Contains(t) && !t.onTour).OrderByDescending(rating))
            if (field.Count < size) field.Add(team);
        return field.ToArray();
    }
}

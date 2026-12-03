using System;
using System.Collections.Generic;
using System.Linq;

/// <summary>
/// Who turns up at an open event (not a tour stop, qualifier, club night or championship, which have their own fields).
///
/// A local event is mostly teams that are not on tour, with a quarter of the field from the tour for company. An international event, one with a big
/// purse, only takes the better teams. The player is always in the field: nothing here stops the player entering anything.
/// </summary>
public static class EventFields
{
    /// <summary>An open event with at least this much prize money is an international one.</summary>
    public const float InternationalPrize = 25000f;

    /// <summary>An international event takes teams from this top share of the league, by rating.</summary>
    public const float InternationalShare = 2f / 3f;

    /// <summary>At a local event, at most this share of the field (a quarter) is tour teams.</summary>
    public const int TourShareDivisor = 4;

    public static bool International(Tourny t) =>
        t != null && !t.tour && !t.qualifier && !t.clubNight && !t.championship && t.prizeMoney >= InternationalPrize;

    /// <summary>The ids of the teams good enough for an international event.</summary>
    public static HashSet<int> Strong(IEnumerable<Team> league, Func<Team, float> rating)
    {
        var teams = league.Where(t => t != null).OrderByDescending(rating).ToList();
        int count = (int)Math.Ceiling(teams.Count * InternationalShare);
        return new HashSet<int>(teams.Take(count).Select(t => t.id));
    }

    /// <summary>The player and the others at an open event, picked at random from those who suit it.</summary>
    public static Team[] Field(IList<Team> league, int playerId, Tourny t, Func<Team, float> rating, Func<int, int> next)
    {
        Team player = null;
        var others = new List<Team>();
        foreach (var team in league)
        {
            if (team == null) continue;
            if (team.id == playerId) player = team;
            else others.Add(team);
        }
        Shuffle(others, next);

        int size = t.teams;
        var field = new List<Team>();
        if (player != null) field.Add(player);

        if (International(t))
        {
            // the player comes whatever the rating: only the rest are chosen from the strong teams
            var strong = Strong(league, rating);
            foreach (var team in others)
                if (field.Count < size && strong.Contains(team.id)) field.Add(team);
        }
        else
        {
            // a quarter of the field is tour teams (the player counts as one when on tour), the rest are not
            int tourLimit = size / TourShareDivisor;
            int tourTeams = player != null && player.onTour ? 1 : 0;
            int offTourPlaces = size - Math.Max(0, tourLimit - tourTeams);
            foreach (var team in others)
                if (field.Count < offTourPlaces && !team.onTour) field.Add(team);
            foreach (var team in others)
                if (field.Count < size && team.onTour && tourTeams < tourLimit) { field.Add(team); tourTeams++; }
        }

        // too few of the right sort: take whoever is left, so the event is never short
        foreach (var team in others)
            if (field.Count < size && !field.Contains(team)) field.Add(team);
        return field.ToArray();
    }

    static void Shuffle(List<Team> list, Func<int, int> next)
    {
        for (int i = list.Count - 1; i > 0; i--)
        {
            int j = next(i + 1);
            (list[i], list[j]) = (list[j], list[i]);
        }
    }
}

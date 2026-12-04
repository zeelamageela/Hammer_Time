using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

/// <summary>One week of the season: the three events on the selector, left to right. A blank name means nothing there.</summary>
[Serializable]
public class SeasonWeek
{
    public string title;
    public bool clubNight;   // the home club's night goes in the left slot
    public Tourny left;
    public Tourny middle;
    public Tourny right;

    public Tourny[] Slots => new[] { left, middle, right };
}

/// <summary>One week as set up in the inspector: events dragged into the three slots.</summary>
[Serializable]
public class WeekPlan
{
    [Tooltip("Filled in from the events")]
    public string title;
    [Tooltip("The home club's night goes in the left slot")]
    public bool clubNight;
    public TournyAsset left;
    public TournyAsset middle;
    public TournyAsset right;

    public void Retitle(int number) =>
        title = "Week " + number + (middle != null && middle.tourny != null && Scheduled(middle.tourny)
            ? " - " + middle.tourny.name : " - Club night only")
              + (right != null && right.tourny != null && Scheduled(right.tourny) ? " + " + right.tourny.name : "");

    static bool Scheduled(Tourny t) => SeasonCalendar.Scheduled(t);
}

/// <summary>
/// The season, week by week. It is the one place events are defined (on TournySelector); the lists the rest of the
/// career code works with are read from it.
/// </summary>
public static class SeasonCalendar
{
    public const int Weeks = 18;

    public const int TourChampionshipId = 100;
    public const int PlayersChampionshipId = 101;

    public const int TourChampionshipPlaces = 6;
    public const int PlayersChampionshipPlaces = 8;

    /// <summary>The playing calendar from the inspector's plans. Each event is a copy, so playing never changes the assets.</summary>
    public static SeasonWeek[] FromPlans(IEnumerable<WeekPlan> plans) => plans.Select(p => new SeasonWeek
    {
        title = p.title,
        clubNight = p.clubNight,
        left = Copy(p.left),
        middle = Copy(p.middle),
        right = Copy(p.right),
    }).ToArray();

    static Tourny Copy(TournyAsset a) => a != null && a.tourny != null ? a.tourny.Copy() : new Tourny();

    public static bool Scheduled(Tourny t) => t != null && !string.IsNullOrWhiteSpace(t.name);

    /// <summary>
    /// What the player is offered in a week's three slots (null for nothing): events not yet played; tour stops once
    /// on the tour and qualifiers until then; a championship only if the player is in it (see Championships).
    /// </summary>
    public static Tourny[] Offer(SeasonWeek week, bool onTour, Func<int, bool> inChampionship)
    {
        var offered = new Tourny[3];
        if (week == null) return offered;
        var slots = week.Slots;
        for (int i = 0; i < slots.Length; i++)
        {
            Tourny t = slots[i];
            if (!Scheduled(t) || t.complete) continue;
            bool open = t.championship ? inChampionship(t.id) : t.tour ? onTour : !t.qualifier || !onTour;
            if (open) offered[i] = t;
        }
        return offered;
    }

    /// <summary>
    /// Every event that matches, each once, in id order (whatever week it is in). The old schedule picks events by
    /// position, and the main menu's trophy cabinet shows them in this order.
    /// </summary>
    public static Tourny[] Events(IEnumerable<SeasonWeek> weeks, Func<Tourny, bool> wanted)
    {
        var found = new List<Tourny>();
        var ids = new HashSet<int>();
        foreach (var week in weeks)
        {
            if (week == null) continue;
            foreach (var t in week.Slots)
                if (Scheduled(t) && wanted(t) && ids.Add(t.id)) found.Add(t);
        }
        found.Sort((a, b) => a.id.CompareTo(b.id));
        return found.ToArray();
    }

    public static Tourny[] Regular(IEnumerable<SeasonWeek> weeks) =>
        Events(weeks, t => !t.tour && !t.qualifier && !t.championship && !t.clubNight);

    public static Tourny[] Tour(IEnumerable<SeasonWeek> weeks) => Events(weeks, t => t.tour);

    public static Tourny[] Qualifiers(IEnumerable<SeasonWeek> weeks) => Events(weeks, t => t.qualifier);

    public static Tourny Championship(IEnumerable<SeasonWeek> weeks, int id)
    {
        var found = Events(weeks, t => t.championship && t.id == id);
        return found.Length > 0 ? found[0] : null;
    }

    /// <summary>Lays the events out as the 18-week season. Events are found by id; a missing one leaves its slot empty.</summary>
    public static SeasonWeek[] Build(Tourny[] regular, Tourny[] tour, Tourny[] qualifiers,
        Tourny club, Tourny lateClub, Tourny national, Tourny tourChampionship, Tourny players, Tourny world)
    {
        Tourny Get(Tourny[] list, int id) => list == null ? null : Array.Find(list, t => t != null && t.id == id);
        Tourny R(int id) => Get(regular, id);
        Tourny T(int id) => Get(tour, id);
        Tourny Q(int id) => Get(qualifiers, id);
        SeasonWeek W(int number, bool clubNight, Tourny middle, Tourny right = null) => new SeasonWeek
        {
            title = "Week " + number + (Scheduled(middle) ? " - " + middle.name : " - Club night only"),
            clubNight = clubNight,
            left = new Tourny(),
            middle = middle ?? new Tourny(),
            right = right ?? new Tourny(),
        };

        return new[]
        {
            W(1, false, R(0)),
            W(2, true, R(1), Q(50)),
            W(3, true, R(6), Q(51)),
            W(4, true, R(5), T(20)),
            W(5, true, R(2), Q(52)),
            W(6, true, R(7), T(21)),
            W(7, true, R(8), Q(53)),
            W(8, true, null, T(22)),
            W(9, false, club, R(3)),
            W(10, false, R(4)),
            W(11, true, R(9), T(23)),
            W(12, true, R(10), T(24)),
            W(13, true, R(11), T(25)),
            W(14, true, null),
            W(15, true, national),
            W(16, true, tourChampionship),
            W(17, true, players),
            W(18, true, world, lateClub),
        };
    }
}

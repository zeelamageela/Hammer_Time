using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

/// <summary>
/// The rest of the curling world: after each week, every other team enters at most one of that week's events, the
/// events are played out, and the results go into the season records and the book. No fees or money limits.
///
/// Tour stops take tour teams, qualifiers take teams that are not on tour, club nights take the home club, and
/// anyone can enter the other events. The teams in the player's event are busy, and championships have their own
/// rules (see Championships).
/// </summary>
public static class LeagueWeek
{
    enum Kind { Tour, Qualifier, Open, Club }

    // how much each sort of team likes each sort of event: tour, qualifier, open, club night
    static readonly float[] TourTeam = { 0.75f, 0f, 0.2f, 0.05f };
    static readonly float[] Clubmate = { 0f, 0.2f, 0.2f, 0.6f };
    static readonly float[] Other = { 0f, 0.4f, 0.6f, 0f };

    static readonly float[] PlayoffShares = { 0.5f, 0.25f, 0.15f, 0.075f };
    static readonly float[] KnockoutShares = { 0.5f, 0.25f, 0.125f, 0.125f };
    static readonly float[] QualifierShares = { 0.25f, 0.25f, 0.25f, 0.25f };

    /// <summary>Tour points for a finishing place.</summary>
    public static float TourPoints(int place)
    {
        switch (place)
        {
            case 1: return 25f;
            case 2: return 18f;
            case 3: return 15f;
            case 4: return 12f;
            case 5: return 10f;
            case 6: return 8f;
            case 7: return 6f;
            case 9: return 4f;
            case 11: return 2f;
            case 13: return 1f;
            default: return 0f;
        }
    }

    static float[] Shares(Tourny t) => t.qualifier ? QualifierShares : t.ko1 ? KnockoutShares : PlayoffShares;

    /// <summary>What first place collects.</summary>
    public static float WinnerShare(Tourny t) =>
        t == null ? 0f : t.clubNight ? t.prizeMoney : Mathf.Floor(t.prizeMoney * Shares(t)[0]);

    /// <summary>
    /// Plays the week's events the player was not in. Does nothing for a week already played.
    /// </summary>
    public static void Run(Championships.Season s, int week, SeasonWeek events, Tourny clubNight, Func<float> random)
    {
        if (events == null || s.book.Played(week)) return;

        var mine = s.book.results.Where(r => r.week == week && r.teams.Contains(s.playerId)).ToList();
        // nobody plays twice: the player's event, and any championship already played this week
        var busy = new HashSet<int>(s.book.results.Where(r => r.week == week).SelectMany(r => r.teams)) { s.playerId };

        var open = events.Slots
            .Where(t => SeasonCalendar.Scheduled(t) && !t.championship && !mine.Any(r => !r.clubNight && r.eventId == t.id))
            .ToList();
        var fields = open.ToDictionary(t => t, t => new List<Team>());
        var club = s.ClubTeams();
        var strong = EventFields.Strong(s.league, s.rating);   // the big purses are for the better teams
        var atClub = new List<Team>();

        foreach (var team in Shuffled(s.league.Where(t => t != null && !busy.Contains(t.id)), random))
        {
            float[] likes = team.onTour ? TourTeam : club.Contains(team) ? Clubmate : Other;

            // the events this team could still get into, each weighted by how much it likes that sort
            var choices = open.Where(t => fields[t].Count < t.teams && Eligible(team, t)
                                          && (!EventFields.International(t) || strong.Contains(team.id)))
                .Select(t => (t, weight: likes[(int)KindOf(t)])).ToList();
            foreach (Kind kind in new[] { Kind.Tour, Kind.Qualifier, Kind.Open })
            {
                // two events of a sort share that sort's weight
                int count = choices.Count(c => KindOf(c.t) == kind);
                if (count > 1)
                    choices = choices.Select(c => KindOf(c.t) == kind ? (c.t, c.weight / count) : c).ToList();
            }
            if (events.clubNight && clubNight != null && club.Contains(team))
                choices.Add((null, likes[(int)Kind.Club]));

            float total = choices.Sum(c => c.weight);
            if (total <= 0f) continue;     // nothing for this team this week
            float pick = random() * total;
            foreach (var c in choices)
            {
                pick -= c.weight;
                if (c.weight <= 0f || pick > 0f) continue;
                if (c.t == null) atClub.Add(team);
                else fields[c.t].Add(team);
                break;
            }
        }

        foreach (var t in open)
        {
            var field = fields[t];
            if (field.Count < 2) continue;
            var order = Play(s, field, t.ko1, random);
            Pay(order, t.prizeMoney, Shares(t));
            if (t.qualifier) TourCards.Award(s.league, order[0].id, s.playerId, s.rating);   // the winner earns a tour card
            if (t.tour)
                for (int i = 0; i < order.Count; i++)
                    order[i].tourPoints += TourPoints(i + 1);
            s.book.AddResult(week, t, order, WinnerShare(t));
        }

        ClubNights(s, week, clubNight, atClub, random);
        s.book.Close(week, Standings.Money(s.league).Select(t => t.id));

        // the week's experience: every AI team gets a little better, the winners more (see TeamGrowth)
        TeamGrowth.Week(s.league, s.playerId, s.book.results.Where(r => r.week == week).Select(r => (IList<int>)r.teams));
    }

    static Kind KindOf(Tourny t) => t.tour ? Kind.Tour : t.qualifier ? Kind.Qualifier : Kind.Open;

    static bool Eligible(Team team, Tourny t) => t.tour ? team.onTour : !t.qualifier || !team.onTour;

    /// <summary>The club members who turned up play in fours; each group's winner takes its pot.</summary>
    public static void ClubNights(Championships.Season s, int week, Tourny clubNight, List<Team> entrants,
        Func<float> random)
    {
        var groups = new List<List<Team>>();
        for (int i = 0; i < entrants.Count; i += ClubNight.Teams)
            groups.Add(entrants.Skip(i).Take(ClubNight.Teams).ToList());
        if (groups.Count > 1 && groups[groups.Count - 1].Count < 2)
        {
            groups[groups.Count - 2].AddRange(groups[groups.Count - 1]);
            groups.RemoveAt(groups.Count - 1);
        }

        foreach (var group in groups)
        {
            if (group.Count < 2) continue;
            var wins = group.ToDictionary(t => t, t => 0);
            var losses = group.ToDictionary(t => t, t => 0);
            var difference = group.ToDictionary(t => t, t => 0);
            for (int a = 0; a < group.Count; a++)
                for (int b = a + 1; b < group.Count; b++)
                {
                    Team winner = Championships.Game(s, group[a], group[b], random);
                    wins[winner]++;
                    Team loser = winner == group[a] ? group[b] : group[a];
                    losses[loser]++;
                    int margin = 1 + (int)(random() * random() * 6f);     // mostly close games
                    difference[winner] += margin;
                    difference[loser] -= margin;
                }
            var order = group.OrderByDescending(t => wins[t]).ThenByDescending(t => difference[t])
                             .ThenByDescending(t => s.rating(t)).ToList();
            float pot = clubNight != null ? clubNight.prizeMoney : 0f;
            order[0].seasonEarnings += pot;
            foreach (var t in group) s.book.RecordNight(week, t.id, wins[t], losses[t], difference[t]);
            if (clubNight != null) s.book.AddResult(week, clubNight, order, pot);
        }
    }

    /// <summary>
    /// One event played out, finishing order first. A single knockout, or a few draws followed by the page playoff.
    /// </summary>
    public static List<Team> Play(Championships.Season s, IList<Team> field, bool knockout, Func<float> random)
    {
        if (knockout)
        {
            var alive = Shuffled(field, random);
            var out_ = new List<Team>();
            while (alive.Count > 1)
            {
                var through = new List<Team>();
                for (int i = 0; i + 1 < alive.Count; i += 2)
                {
                    Team winner = Championships.Game(s, alive[i], alive[i + 1], random);
                    through.Add(winner);
                    out_.Insert(0, winner == alive[i] ? alive[i + 1] : alive[i]);
                }
                if (alive.Count % 2 == 1) through.Add(alive[alive.Count - 1]);
                alive = through;
            }
            return alive.Concat(out_).ToList();
        }

        var wins = field.ToDictionary(t => t, t => 0);
        int draws = field.Count > 12 ? 5 : field.Count > 8 ? 4 : Mathf.Min(3, field.Count - 1);
        for (int d = 0; d < draws; d++)
        {
            var turn = Shuffled(field, random);
            for (int i = 0; i + 1 < turn.Count; i += 2)
                wins[Championships.Game(s, turn[i], turn[i + 1], random)]++;
        }
        var order = field.OrderByDescending(t => wins[t]).ThenByDescending(t => s.rating(t)).ToList();

        if (order.Count < 4)
        {
            if (order.Count > 1 && Championships.Game(s, order[0], order[1], random) == order[1])
                (order[0], order[1]) = (order[1], order[0]);
            return order;
        }

        Team Loser(Team a, Team b, Team winner) => winner == a ? b : a;
        Team top = Championships.Game(s, order[0], order[1], random);
        Team lower = Championships.Game(s, order[2], order[3], random);
        Team beaten = Loser(order[0], order[1], top);
        Team semi = Championships.Game(s, beaten, lower, random);
        Team champion = Championships.Game(s, top, semi, random);
        var finish = new List<Team> { champion, Loser(top, semi, champion), Loser(beaten, lower, semi),
                                      Loser(order[2], order[3], lower) };
        finish.AddRange(order.Skip(4));
        return finish;
    }

    public static void Pay(IList<Team> order, float prize, float[] shares = null)
    {
        shares = shares ?? PlayoffShares;
        for (int i = 0; i < order.Count && i < shares.Length; i++)
            order[i].seasonEarnings += Mathf.Floor(prize * shares[i]);
    }

    static List<Team> Shuffled(IEnumerable<Team> teams, Func<float> random)
    {
        var list = teams.ToList();
        for (int i = list.Count - 1; i > 0; i--)
        {
            int j = Mathf.Min((int)(random() * (i + 1)), i);
            (list[i], list[j]) = (list[j], list[i]);
        }
        return list;
    }
}

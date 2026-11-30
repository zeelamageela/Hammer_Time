using System;
using System.Collections.Generic;
using System.Linq;

/// <summary>What the championships need to remember through a season. Saved with the career.</summary>
[Serializable]
public class ChampionshipBook
{
    [Serializable]
    public class Night
    {
        public int week;
        public int team;
        public int wins;
        public int losses;
        public int difference;      // points for less points against
    }

    [Serializable]
    public class Entry
    {
        public int championship;
        public List<int> field = new List<int>();
        public int champion = -1;
    }

    /// <summary>One event's outcome, for the player's event and every other.</summary>
    [Serializable]
    public class Result
    {
        public int week;
        public int eventId;
        public string eventName;
        public bool clubNight;
        public bool championship;
        public int winner = -1;
        public float prize;                             // what the winner collected
        public List<int> teams = new List<int>();       // finishing order where it is known
    }

    /// <summary>The money list at the end of a week, to show who moved.</summary>
    [Serializable]
    public class Table
    {
        public int week;
        public List<int> money = new List<int>();
    }

    /// <summary>A week's headlines, kept so an old roundup reads as it first did.</summary>
    [Serializable]
    public class News
    {
        public int week;
        public List<string> headlines = new List<string>();
    }

    public int clubWeek;      // the week of the Club Championship, noted from the calendar for the screens that lack it
    public int lateWeek;      // and of the Late Season one
    public List<News> news = new List<News>();
    public List<Night> nights = new List<Night>();      // home club night results
    public List<Entry> entries = new List<Entry>();
    public List<Result> results = new List<Result>();
    public List<Table> tables = new List<Table>();      // one for each week played out

    public bool Played(int week) => tables.Exists(t => t.week == week);

    public void Close(int week, IEnumerable<int> money)
    {
        if (!Played(week)) tables.Add(new Table { week = week, money = money.ToList() });
    }

    public void AddResult(int week, Tourny t, IList<Team> order, float prize)
    {
        if (order.Count == 0) return;
        results.Add(new Result
        {
            week = week, eventId = t.id, eventName = t.name, clubNight = t.clubNight, championship = t.championship,
            winner = order[0].id, prize = prize, teams = order.Select(x => x.id).ToList(),
        });
    }

    /// <summary>The teams in a championship played that week: they are not free for anything else.</summary>
    public HashSet<int> InChampionship(int week) =>
        new HashSet<int>(results.Where(r => r.week == week && r.championship).SelectMany(r => r.teams));

    public bool HasNight(int week, int team) => nights.Exists(n => n.week == week && n.team == team);

    public void RecordNight(int week, int team, int wins, int losses, int difference = 0)
    {
        if (HasNight(week, team)) return;
        nights.Add(new Night { week = week, team = team, wins = wins, losses = losses, difference = difference });
    }

    Entry Find(int championship) => entries.Find(e => e.championship == championship);

    Entry Open(int championship)
    {
        Entry e = Find(championship);
        if (e == null) entries.Add(e = new Entry { championship = championship });
        return e;
    }

    /// <summary>Who is in a championship, or null if the field has not been drawn up yet.</summary>
    public List<int> Field(int championship)
    {
        Entry e = Find(championship);
        return e == null || e.field.Count == 0 ? null : e.field;
    }

    public void SetField(int championship, IEnumerable<int> teams) => Open(championship).field = teams.ToList();

    /// <summary>The winner's team id, or -1 while it is undecided.</summary>
    public int Champion(int championship) => Find(championship)?.champion ?? -1;

    public void SetChampion(int championship, int team) => Open(championship).champion = team;

    public void Clear()
    {
        nights.Clear();
        entries.Clear();
        results.Clear();
        tables.Clear();
        news.Clear();
    }
}

/// <summary>
/// Who gets into each championship, and how one is played out without the player.
///
/// Club: the four best club night records at the home club before it, counting each team's best three nights at two
/// points a win, level teams split on point difference. Late Season: the same from the nights after it, played in the
/// last week and leaving out the World field. National: the eight club champions and the next four at home on money;
/// the player must have been in the Club Championship. World: the home National champion and the best team of every
/// other country. Tour: the top six on tour points (the player only with a tour qualifier). Players': the top eight on
/// money.
/// </summary>
public static class Championships
{
    public const int Tour = SeasonCalendar.TourChampionshipId;
    public const int Players = SeasonCalendar.PlayersChampionshipId;
    public const int Club = 102;
    public const int LateClub = 103;
    public const int National = 104;
    public const int World = 105;

    /// <summary>The championships added after the first two, in the order their trophies are listed.</summary>
    public static readonly int[] Added = { Club, LateClub, National, World };

    public const int NightsCounted = 3;     // a team's best nights are the ones that count toward a club championship
    public const int PointsPerWin = 2;
    public const int NationalAtLarge = 4;

    public static int Size(int id)
    {
        switch (id)
        {
            case Tour: return SeasonCalendar.TourChampionshipPlaces;
            case Players: return SeasonCalendar.PlayersChampionshipPlaces;
            case National: return 12;
            case World: return League.Countries.Length;
            default: return ClubNight.Teams;
        }
    }

    /// <summary>The purse used when the calendar lists none.</summary>
    public static int DefaultPrize(int id)
    {
        switch (id)
        {
            case Club: return 5000;
            case LateClub: return 3000;
            case National: return 60000;
            case World: return 200000;
            default: return 0;
        }
    }

    /// <summary>Fills in what the rules decide: the field size, and anything the calendar left blank.</summary>
    public static void Prepare(Tourny t, string homeCountry, string homeClub)
    {
        if (t == null || !t.championship) return;
        t.teams = Size(t.id);
        if (string.IsNullOrWhiteSpace(t.format)) t.format = "Round Robin";
        if (t.prizeMoney <= 0) t.prizeMoney = DefaultPrize(t.id);
        if (t.id == Club || t.id == LateClub) ClubNight.At(t, homeClub);
        else if (t.id == National && string.IsNullOrWhiteSpace(t.location)) t.location = League.CountryName(homeCountry);
    }

    public class Season
    {
        public IList<Team> league;
        public IList<Team> tourTeams;
        public ChampionshipBook book;
        public int playerId;
        public bool tourQualified;
        public int clubWeek;                // the week of the Club Championship
        public int lateWeek;                // the week of the Late Season Club Championship
        public Func<Team, float> rating;

        public Team Player => league.FirstOrDefault(t => t != null && t.id == playerId);

        public Team Find(int id) => league.FirstOrDefault(t => t != null && t.id == id);

        /// <summary>Everyone at the player's club, the player included.</summary>
        public List<Team> ClubTeams()
        {
            Team player = Player;
            if (player == null) return new List<Team>();
            return league.Where(t => t != null && (t == player ||
                (!string.IsNullOrEmpty(t.club) && string.Equals(t.club, player.club, StringComparison.OrdinalIgnoreCase))))
                .ToList();
        }
    }

    /// <summary>A championship's field, drawn up the first time it is asked for and kept.</summary>
    public static List<int> Field(Season s, int id)
    {
        var known = s.book.Field(id);
        if (known != null) return known;

        List<Team> field;
        switch (id)
        {
            case Club:
                field = ByClubRecord(s, s.ClubTeams(), 0, s.clubWeek);
                break;
            case LateClub:
                var worlds = Field(s, World);       // played the same week
                field = ByClubRecord(s, s.ClubTeams().Where(t => !worlds.Contains(t.id)), s.clubWeek, s.lateWeek);
                break;
            case National:
                field = NationalField(s);
                break;
            case World:
                field = WorldField(s);
                break;
            case Tour:
                field = Standings.Tour(s.tourTeams).Where(t => t.id != s.playerId || s.tourQualified)
                                 .Take(Size(id)).ToList();
                break;
            default:
                field = Standings.Money(s.league).Take(Size(id)).ToList();
                break;
        }

        s.book.SetField(id, field.Select(t => t.id));
        return s.book.Field(id) ?? new List<int>();
    }

    /// <summary>One team's club night record over a stretch of weeks.</summary>
    public class ClubRow
    {
        public Team team;
        public int nights;          // played
        public int points;          // from the nights that count
        public int difference;      // point difference over the same nights
        public bool qualifies;      // holds one of the places as things stand
    }

    /// <summary>
    /// The club night table over the weeks between the two given, neither included: each team's best nights at two
    /// points a win, level teams split on point difference. Places nobody has earned go to the next best, but never to
    /// the player without a point.
    /// </summary>
    public static List<ClubRow> ClubTable(Season s, IEnumerable<Team> teams, int after, int before,
        IEnumerable<ChampionshipBook.Night> played)
    {
        var table = teams.Select(t =>
        {
            var nights = played.Where(n => n.team == t.id && n.week > after && n.week < before).ToList();
            var best = nights.OrderByDescending(n => n.wins).ThenByDescending(n => n.difference)
                             .Take(NightsCounted).ToList();
            return new ClubRow
            {
                team = t, nights = nights.Count,
                points = PointsPerWin * best.Sum(n => n.wins), difference = best.Sum(n => n.difference),
            };
        })
        .OrderByDescending(r => r.points).ThenByDescending(r => r.difference)
        .ThenByDescending(r => s.rating(r.team))
        .ToList();

        foreach (var row in table.Where(r => r.team.id != s.playerId || r.points > 0).Take(ClubNight.Teams))
            row.qualifies = true;
        return table;
    }

    static List<Team> ByClubRecord(Season s, IEnumerable<Team> teams, int after, int before) =>
        ClubTable(s, teams, after, before, s.book.nights).Where(r => r.qualifies).Select(r => r.team).ToList();

    /// <summary>A race for a club championship while its club nights are being played.</summary>
    public class ClubRace
    {
        public int championship;    // Club or LateClub
        public int lastWeek;        // the last week that counts
        public List<ClubRow> table;
    }

    /// <summary>
    /// The race the club nights of a week count toward, or null when they count toward none. "tonight" holds results
    /// not yet in the book.
    /// </summary>
    public static ClubRace RaceAt(Season s, int week, IEnumerable<ChampionshipBook.Night> tonight = null)
    {
        int after, before, id;
        if (week < s.clubWeek) { id = Club; after = 0; before = s.clubWeek; }
        else if (week > s.clubWeek && week < s.lateWeek) { id = LateClub; after = s.clubWeek; before = s.lateWeek; }
        else return null;

        var played = s.book.nights.ToList();
        if (tonight != null)
            played.AddRange(tonight.Where(n => !played.Any(p => p.week == n.week && p.team == n.team)));
        return new ClubRace { championship = id, lastWeek = before - 1, table = ClubTable(s, s.ClubTeams(), after, before, played) };
    }

    /// <summary>How strong a team is when a result is simulated.</summary>
    public static float TeamRating(Team t)
    {
        t.UpdateTeamSkillsFromPlayers();
        return GameSim.Rating(t.weight, t.aim, t.finesse);
    }

    static List<Team> NationalField(Season s)
    {
        Team player = s.Player;
        var home = s.league.Where(t => t != null && player != null && t.country == player.country).ToList();
        var club = s.ClubTeams();
        bool playedClub = s.book.Field(Club)?.Contains(s.playerId) ?? false;

        // the other clubs' champions are the home teams from elsewhere; ours is whoever won the Club Championship
        var field = home.Where(t => !club.Contains(t)).ToList();
        Team clubChampion = s.Find(s.book.Champion(Club));
        if (clubChampion != null) field.Add(clubChampion);
        field = Standings.Money(field).Take(Size(National) - NationalAtLarge).ToList();

        var rest = home.Where(t => !field.Contains(t) && (t.id != s.playerId || playedClub));
        field.AddRange(Standings.Money(rest).Take(Size(National) - field.Count));
        return field;
    }

    static List<Team> WorldField(Season s)
    {
        string homeCountry = s.Player?.country;
        var field = new List<Team>();
        foreach (var country in League.Countries)
        {
            Team entry;
            if (country == homeCountry)
                entry = s.Find(s.book.Champion(National));
            else
                entry = s.league.Where(t => t != null && t.country == country && t.id != s.playerId)
                                .OrderByDescending(t => t.seasonEarnings).ThenByDescending(t => s.rating(t))
                                .FirstOrDefault();
            if (entry != null) field.Add(entry);
        }
        return field;
    }

    /// <summary>
    /// Plays a championship out without the player: the winner is recorded, the games count in the season records and
    /// the purse is paid in the playoff shares.
    /// </summary>
    public static Team Simulate(Season s, Tourny t, Func<float> random, int week = 0)
    {
        var field = Field(s, t.id).Select(s.Find).Where(team => team != null).ToList();
        if (field.Count == 0) return null;

        var order = LeagueWeek.Play(s, field, false, random);
        LeagueWeek.Pay(order, t.prizeMoney);
        s.book.SetChampion(t.id, order[0].id);
        s.book.AddResult(week, t, order, UnityEngine.Mathf.Floor(t.prizeMoney * 0.5f));
        return order[0];
    }

    /// <summary>One game of eight ends, more if level. Counts in both season records.</summary>
    public static Team Game(Season s, Team red, Team yellow, Func<float> random)
    {
        float redRating = s.rating(red), yellowRating = s.rating(yellow);
        int redScore = 0, yellowScore = 0;
        bool redHammer = random() < 0.5f;
        for (int end = 0; end < 8 || redScore == yellowScore; end++)
        {
            var result = GameSim.End(redRating, yellowRating, redHammer, end >= 6, random);
            redScore += result.x;
            yellowScore += result.y;
            if (result.x > 0) redHammer = false;
            else if (result.y > 0) redHammer = true;
        }
        Team winner = redScore > yellowScore ? red : yellow;
        winner.seasonWins++;
        (winner == red ? yellow : red).seasonLosses++;
        return winner;
    }
}

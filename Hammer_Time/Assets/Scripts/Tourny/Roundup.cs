using System;
using System.Collections.Generic;
using System.Linq;

/// <summary>
/// The headline lines (Resources/Headlines.csv): rows of "headline,trigger,line" and "short name,event id,name".
/// Lines hold {team}, {you}, {title}, {event}, {town} and {count}.
/// </summary>
public class Headlines
{
    public const string File = "Headlines";

    public const string Champion = "Champion";
    public const string Qualify = "You qualify";
    public const string MissOut = "You miss out";
    public const string WinsAgain = "Wins again";
    public const string Upset = "Upset";
    public const string NewLeader = "New money leader";
    public const string BigClimb = "Big climb";
    public const string Deadline = "Deadline";
    public const string Plain = "Nothing special";

    /// <summary>The line that only makes sense after a narrow miss.</summary>
    public const string NarrowMiss = "So close";

    readonly Dictionary<string, List<string>> lines = new Dictionary<string, List<string>>();
    readonly Dictionary<int, string> shortNames = new Dictionary<int, string>();

    public static Headlines Parse(string csv)
    {
        var h = new Headlines();
        foreach (var row in (csv ?? "").Split('\n'))
        {
            var cells = Cells(row.TrimEnd('\r'));
            if (cells.Count < 3) continue;
            if (cells[0] == "headline")
            {
                if (!h.lines.TryGetValue(cells[1], out var list)) h.lines[cells[1]] = list = new List<string>();
                list.Add(cells[2]);
            }
            else if (cells[0] == "short name" && int.TryParse(cells[1], out int id)) h.shortNames[id] = cells[2];
        }
        return h;
    }

    static List<string> Cells(string row)
    {
        var cells = new List<string>();
        var cell = new System.Text.StringBuilder();
        bool quoted = false;
        for (int i = 0; i < row.Length; i++)
        {
            char c = row[i];
            if (c == '"')
            {
                if (quoted && i + 1 < row.Length && row[i + 1] == '"') { cell.Append('"'); i++; }
                else quoted = !quoted;
            }
            else if (c == ',' && !quoted) { cells.Add(cell.ToString()); cell.Length = 0; }
            else cell.Append(c);
        }
        cells.Add(cell.ToString());
        return cells;
    }

    public IReadOnlyList<string> Lines(string trigger) =>
        lines.TryGetValue(trigger, out var list) ? list : (IReadOnlyList<string>)new string[0];

    public string ShortName(int eventId, string fallback) =>
        shortNames.TryGetValue(eventId, out var name) ? name : fallback;

    /// <summary>A filled-in line for a trigger. The lines take turns by week, so none runs two weeks together.</summary>
    public string Line(string trigger, int week, Dictionary<string, string> words, bool narrowMiss = false)
    {
        var choices = Lines(trigger).Where(l => narrowMiss || !l.StartsWith(NarrowMiss, StringComparison.Ordinal))
                                    .ToList();
        if (choices.Count == 0) return null;
        string line = choices[Math.Abs(week) % choices.Count];
        foreach (var word in words) line = line.Replace("{" + word.Key + "}", word.Value);
        return line;
    }
}

/// <summary>
/// What happened in a week: who won each event, and a headline picked from what stands out (the order of the checks in Headline is their priority).
/// </summary>
public static class Roundup
{
    public const int MostHeadlines = 1;
    public const int Movers = 3;
    public const int Climb = 5;          // places gained that make news
    public const int NarrowMiss = 2;     // places short that count as close

    public class Winner
    {
        public string title;
        public string winners;
        public float prize;
        public bool championship;
        public bool player;
    }

    public class Mover
    {
        public string name;
        public int place;
        public int gained;      // places gained since the week before; negative for places lost
        public bool player;
    }

    public class Card
    {
        public int week;
        public string playerName;
        public List<string> headlines = new List<string>();
        public List<Winner> winners = new List<Winner>();
        public List<Mover> movers = new List<Mover>();
        public bool first;      // nothing to compare with yet: the movers are the leaders
    }

    /// <summary>A championship in the coming week, and whether the player is in it or how they missed.</summary>
    public class Ahead
    {
        public int id;
        public bool inField;
        public bool inContention;   // the player had a real chance, so missing it is news
        public int placesShort;     // 0 when it is not a places race
    }

    public class Facts
    {
        public int week;                    // the week being reported
        public IList<Team> league;
        public int playerId;
        public ChampionshipBook book;
        public Headlines headlines;
        public Func<int, Tourny> events;    // an event by id, for its short name and town; may return null
        public Func<Team, float> rating;
        public List<Ahead> ahead = new List<Ahead>();
        public List<int> closing = new List<int>();   // championships whose qualifying ends in the coming week

        public Team Find(int id) => league.FirstOrDefault(t => t != null && t.id == id);
        public string Name(int id) => Find(id)?.name ?? "";
    }

    public static string Title(int championship)
    {
        switch (championship)
        {
            case Championships.Club: return "Club";
            case Championships.LateClub: return "Late Season";
            case Championships.National: return "National";
            case Championships.Tour: return "Tour";
            case Championships.Players: return "Players'";
            case Championships.World: return "World";
            default: return "";
        }
    }

    static int Rank(ChampionshipBook.Result r) =>
        r.championship ? 0 : r.clubNight ? 2 : 1;

    public static Card Build(Facts f)
    {
        var card = new Card { week = f.week, playerName = f.Name(f.playerId) };
        var results = f.book.results.Where(r => r.week == f.week && r.winner >= 0).ToList();

        foreach (var r in results.Where(r => !r.clubNight).OrderBy(Rank).ThenByDescending(r => r.prize))
            card.winners.Add(new Winner
            {
                title = r.championship ? Title(r.eventId) + " Championship" : f.headlines.ShortName(r.eventId, r.eventName),
                winners = f.Name(r.winner), prize = r.prize, championship = r.championship,
                player = r.winner == f.playerId,
            });

        // the club's night is one line, however many groups played it
        var nights = results.Where(r => r.clubNight).ToList();
        if (nights.Count > 0)
            card.winners.Add(new Winner
            {
                title = nights[0].eventName,
                winners = string.Join(", ", nights.Select(r => f.Name(r.winner))),
                prize = nights[0].prize, player = nights.Any(r => r.winner == f.playerId),
            });

        Move(f, card);
        Headline(f, card, results);
        return card;
    }

    static ChampionshipBook.Table Table(Facts f, int week) => f.book.tables.Find(t => t.week == week);

    static void Move(Facts f, Card card)
    {
        var now = Table(f, f.week);
        if (now == null) return;
        var before = Table(f, f.week - 1);
        card.first = before == null;

        Mover Make(int id)
        {
            int place = now.money.IndexOf(id) + 1;
            int was = before == null ? place : before.money.IndexOf(id) + 1;
            return new Mover { name = f.Name(id), place = place, gained = was - place, player = id == f.playerId };
        }

        var all = now.money.Select(Make).ToList();
        var shown = card.first
            ? all.Take(Movers).ToList()
            : all.Where(m => m.gained > 0).OrderByDescending(m => m.gained).ThenBy(m => m.place).Take(Movers).ToList();
        var me = all.FirstOrDefault(m => m.player);
        if (me != null && shown.All(m => !m.player)) shown.Add(me);
        card.movers = shown.OrderBy(m => m.place).ToList();
    }

    static void Headline(Facts f, Card card, List<ChampionshipBook.Result> results)
    {
        var featured = new HashSet<string>();   // one headline to a team

        void Add(string trigger, Dictionary<string, string> words, bool narrow = false)
        {
            if (card.headlines.Count >= MostHeadlines) return;
            words.TryGetValue("team", out var team);
            if (team != null && featured.Contains(team)) return;
            string line = f.headlines.Line(trigger, f.week, words, narrow);
            if (line == null) return;
            card.headlines.Add(line);
            if (team != null) featured.Add(team);
        }
        Dictionary<string, string> Words(params string[] pairs)
        {
            var words = new Dictionary<string, string>();
            for (int i = 0; i + 1 < pairs.Length; i += 2) words[pairs[i]] = pairs[i + 1];
            return words;
        }

        string you = f.Name(f.playerId);
        var open = results.Where(r => !r.clubNight && !r.championship).OrderByDescending(r => r.prize).ToList();

        // 1. a championship won: the player's first, then the biggest
        var title = results.Where(r => r.championship)
            .OrderByDescending(r => r.winner == f.playerId).ThenByDescending(r => r.prize).FirstOrDefault();
        if (title != null) Add(Headlines.Champion, Words("team", f.Name(title.winner), "title", Title(title.eventId),
            "town", HomeTown(f, title.winner)));          // the champions' own town

        // 2. the player in or out of a championship about to be played
        var next = f.ahead.Where(a => a.inField).Concat(f.ahead.Where(a => !a.inField && a.inContention))
                          .FirstOrDefault();
        if (next != null)
            Add(next.inField ? Headlines.Qualify : Headlines.MissOut, Words("you", you, "title", Title(next.id)),
                !next.inField && next.placesShort > 0 && next.placesShort <= NarrowMiss);

        // 3. someone winning again
        foreach (var r in open)
        {
            int wins = f.book.results.Count(x => !x.clubNight && x.week <= f.week && x.winner == r.winner);
            if (wins < 2 || featured.Contains(f.Name(r.winner))) continue;
            Add(Headlines.WinsAgain, Words("team", f.Name(r.winner), "count", Number(wins)));
            break;
        }

        // 4. a winner from the bottom third of its field
        foreach (var r in open.Where(r => r.teams.Count >= 6))
        {
            var winner = f.Find(r.winner);
            if (winner == null) continue;
            float rating = f.rating(winner);
            int weaker = r.teams.Select(f.Find).Count(t => t != null && t != winner && f.rating(t) < rating);
            if (weaker * 3 >= r.teams.Count || featured.Contains(winner.name)) continue;
            Add(Headlines.Upset, Words("team", winner.name,
                "event", f.headlines.ShortName(r.eventId, r.eventName), "town", Town(f, r.eventId)));
            break;
        }

        // 5 and 6. the money list
        var now = Table(f, f.week);
        var before = Table(f, f.week - 1);
        if (now != null && before != null && now.money.Count > 0 && before.money.Count > 0)
        {
            if (now.money[0] != before.money[0]) Add(Headlines.NewLeader, Words("team", f.Name(now.money[0])));
            var riser = card.movers.Where(m => !featured.Contains(m.name)).OrderByDescending(m => m.gained).FirstOrDefault();
            if (riser != null && riser.gained >= Climb)
                Add(Headlines.BigClimb, Words("team", riser.name, "count", Number(riser.gained)));
        }

        // 7. qualifying about to end
        if (f.closing.Count > 0) Add(Headlines.Deadline, Words("title", Title(f.closing[0])));

        // 8. otherwise, the week's biggest event
        if (card.headlines.Count == 0 && open.Count > 0)
        {
            var r = open[0];
            Add(Headlines.Plain, Words("team", f.Name(r.winner),
                "event", f.headlines.ShortName(r.eventId, r.eventName), "town", Town(f, r.eventId)));
        }
    }

    static string HomeTown(Facts f, int teamId)
    {
        string club = f.Find(teamId)?.club;
        return string.IsNullOrWhiteSpace(club) ? "The whole town" : club.Trim();
    }

    static string Town(Facts f, int eventId)
    {
        string location = f.events?.Invoke(eventId)?.location;
        if (string.IsNullOrWhiteSpace(location)) return "town";
        return location.Split(',')[0].Trim();
    }

    static string Number(int n)
    {
        string[] words = { "zero", "one", "two", "three", "four", "five", "six", "seven", "eight", "nine", "ten" };
        return n >= 0 && n < words.Length ? words[n] : n.ToString();
    }

    static readonly HashSet<string> SmallWords = new HashSet<string>
        { "a", "an", "and", "as", "at", "but", "by", "for", "in", "of", "on", "or", "the", "to", "vs" };

    /// <summary>
    /// A headline's capitals: every word but the little ones, which still get one at the start, the end and after a
    /// colon. Letters are only ever raised, so names and "LA" stay as written.
    /// </summary>
    public static string TitleCase(string line)
    {
        var words = (line ?? "").Split(' ');
        for (int i = 0; i < words.Length; i++)
        {
            bool edge = i == 0 || i == words.Length - 1 || words[i - 1].EndsWith(":", StringComparison.Ordinal);
            if (!edge && SmallWords.Contains(words[i].TrimEnd(',', '.', '!', '?', ':'))) continue;
            int first = 0;
            while (first < words[i].Length && !char.IsLetterOrDigit(words[i][first])) first++;
            if (first < words[i].Length)
                words[i] = words[i].Substring(0, first) + char.ToUpperInvariant(words[i][first]) +
                           words[i].Substring(first + 1);
        }
        return string.Join(" ", words);
    }

    /// <summary>The line with the name, wherever it stands on its own, wrapped in a rich text colour.</summary>
    public static string Highlight(string line, string name, string colour)
    {
        if (string.IsNullOrWhiteSpace(name)) return line;
        return System.Text.RegularExpressions.Regex.Replace(line,
            @"(?<!\w)" + System.Text.RegularExpressions.Regex.Escape(name) + @"(?!\w)",
            found => "<color=#" + colour + ">" + found.Value + "</color>",
            System.Text.RegularExpressions.RegexOptions.IgnoreCase);
    }

    public static string Ordinal(int n)
    {
        int tens = n % 100;
        string end = tens >= 11 && tens <= 13 ? "th" : n % 10 == 1 ? "st" : n % 10 == 2 ? "nd" : n % 10 == 3 ? "rd" : "th";
        return n + end;
    }
}

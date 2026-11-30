using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// The club night's extras on the event screen: point difference in place of the next opponent, and the race for the
/// club championship under tonight's standings. The ClubRace object in Tourny_Home_1 holds it: tick it on there to
/// see it, then move and restyle its headings. Its lines are copies of the standings row, so they look like tonight's.
/// Hidden for every other kind of event.
/// </summary>
public class ClubNightView : MonoBehaviour
{
    [Header("The race table (this object)")]
    public Text title;
    [Tooltip("The standings row every line of the table is made from")]
    public GameObject rowPrefab;
    public RectTransform rows;
    [Tooltip("The line drawn under the last qualifying place")]
    public GameObject cutLine;

    [Header("Tonight's standings")]
    public Text standingsHeader;
    [Tooltip("The header over tonight's standings on a club night")]
    public string standingsHeaderWords = "Win Loss        +/-       ";
    public RectTransform standingsScroll;
    [Tooltip("How far the bottom of tonight's standings moves up to make room")]
    public float raise = 220f;

    [Header("Words")]
    public string clubTitle = "CLUB RACE";
    public string lateTitle = "LATE SEASON RACE";
    public int mostRows = 5;
    [Tooltip("The height of a table line, in the standings row's own units: tonight's lines are 85")]
    public float rowHeight = 68f;

    const float TileBorder = 15f;

    readonly List<GameObject> lines = new List<GameObject>();
    bool raised;

    public static string PlusMinus(int difference) => difference > 0 ? "+" + difference : difference.ToString();

    /// <summary>Makes room and lists the race. Hides the table in weeks whose club nights count toward nothing.</summary>
    public void Show(CareerManager cm, IList<Team> tonight)
    {
        if (standingsHeader != null) standingsHeader.text = standingsHeaderWords;

        var book = cm.championshipBook;
        var season = new Championships.Season
        {
            league = cm.teams, book = book, playerId = cm.playerTeamIndex,
            clubWeek = book.clubWeek, lateWeek = book.lateWeek, rating = Championships.TeamRating,
        };
        // tonight's games so far are not in the book until the night is over
        var sofar = tonight.Where(t => t.wins + t.loss > 0)
            .Select(t => new ChampionshipBook.Night
            {
                week = cm.week, team = t.id, wins = t.wins, losses = t.loss, difference = t.pointDifferential,
            });
        var race = Championships.RaceAt(season, cm.week, sofar.ToList());

        gameObject.SetActive(race != null);
        if (race == null) return;

        if (!raised && standingsScroll != null)
        {
            raised = true;
            standingsScroll.offsetMin += new Vector2(0f, raise);
        }

        title.text = race.championship == Championships.Club ? clubTitle : lateTitle;

        cutLine.SetActive(false);
        foreach (var old in lines)
        {
            old.SetActive(false);
            Destroy(old);
        }
        lines.Clear();
        var layout = rows.GetComponent<VerticalLayoutGroup>();
        if (layout != null) layout.spacing = 0f;       // each line is exactly rowHeight tall

        int lastIn = race.table.FindLastIndex(r => r.qualifies);
        foreach (int place in Shown(race.table, cm.playerTeamIndex, mostRows))
        {
            var entry = race.table[place];
            var line = Instantiate(rowPrefab, rows);
            var cells = line.GetComponent<RowVariables>().standDisplay;
            cells.name.text = place + 1 + " " + entry.team.name;
            cells.wins.text = entry.points.ToString();
            cells.loss.transform.parent.gameObject.SetActive(false);     // points say it all
            cells.nextOpp.text = PlusMinus(entry.difference);
            cells.panel.enabled = entry.team.id == cm.playerTeamIndex;
            SetHeight(line.transform, rowHeight);
            SetHeight(cells.panel.transform, rowHeight);
            // the tile picture has a clear border, so a tile a little taller than its line leaves a small gap
            foreach (var cell in new[] { cells.name, cells.wins, cells.nextOpp })
                SetHeight(cell.transform.parent, rowHeight + TileBorder);
            if (place == lastIn)
            {
                var cut = (RectTransform)Instantiate(cutLine, line.transform, false).transform;
                float middle = ((RectTransform)cells.name.transform.parent).anchoredPosition.y;
                cut.anchoredPosition = new Vector2(cut.anchoredPosition.x, middle - rowHeight * 0.5f);
                cut.gameObject.SetActive(true);
            }
            lines.Add(line);
        }
    }

    static void SetHeight(Transform part, float height) =>
        ((RectTransform)part).SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, height);

    /// <summary>Which places to list: the top ones, with the player's in the last line if it is further down.</summary>
    public static List<int> Shown(IList<Championships.ClubRow> table, int playerId, int most)
    {
        var shown = Enumerable.Range(0, Mathf.Min(most, table.Count)).ToList();
        for (int i = shown.Count; i < table.Count; i++)
            if (table[i].team.id == playerId && shown.Count > 0) shown[shown.Count - 1] = i;
        return shown;
    }
}

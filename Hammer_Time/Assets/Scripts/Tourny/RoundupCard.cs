using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// The weekly roundup on screen. The card is the RoundupCard object in Arena_Selector: tick it on there to see it, then
/// move, resize and restyle its parts. The texts under Rows are patterns: every line on the card is a copy of one of
/// them, so a change to a pattern changes all its lines. It is hidden when the game starts, saved on or off.
/// </summary>
public class RoundupCard : MonoBehaviour
{
    [Header("Parts")]
    public Text weekText;
    public Button previousButton;
    public Button continueButton;
    public Button nextButton;
    public ScrollRect scroll;

    [Header("Line patterns (under Rows)")]
    public Text headlineLine;
    public Text sectionLine;
    public Text eventLine;
    public Text resultLine;

    [Header("Words")]
    public string weekWords = "Week {0}";
    public string winnersHeading = "WINNERS";

    [Tooltip("The colour of a result line about the player")]
    public Color playerColour = new Color32(214, 202, 122, 255);
    [Tooltip("The colour of the player's team name inside a headline")]
    public Color headlineNameColour = new Color32(126, 134, 232, 255);

    public Roundup.Card Current { get; private set; }
    public bool IsOpen => gameObject.activeSelf;

    readonly List<GameObject> lines = new List<GameObject>();
    Func<int, Roundup.Card> cards;
    int first, last;
    bool wired;

    /// <summary>Opens the card on a week; the arrows page between firstWeek and that week.</summary>
    public void Show(Func<int, Roundup.Card> cards, int firstWeek, int week)
    {
        if (!wired)
        {
            wired = true;
            previousButton.onClick.AddListener(() => Page(Current.week - 1));
            continueButton.onClick.AddListener(Close);
            nextButton.onClick.AddListener(() => Page(Current.week + 1));
        }
        this.cards = cards;
        first = firstWeek;
        last = week;
        gameObject.SetActive(true);
        Page(week);
    }

    public void Close()
    {
        gameObject.SetActive(false);
    }

    void Line(Text pattern, string words, bool player = false)
    {
        var line = Instantiate(pattern, pattern.transform.parent);
        line.text = words;
        if (player) line.color = playerColour;
        line.gameObject.SetActive(true);
        line.transform.SetAsLastSibling();
        lines.Add(line.gameObject);
    }

    void Page(int week)
    {
        Current = cards(Mathf.Clamp(week, first, last));
        weekText.text = string.Format(weekWords, Current.week);
        previousButton.interactable = Current.week > first;
        nextButton.interactable = Current.week < last;

        foreach (var pattern in new[] { headlineLine, sectionLine, eventLine, resultLine })
            pattern.gameObject.SetActive(false);
        foreach (var old in lines)
        {
            old.SetActive(false);
            Destroy(old);
        }
        lines.Clear();

        foreach (var headline in Current.headlines)
            Line(headlineLine, Roundup.Highlight(Roundup.TitleCase(headline), Current.playerName,
                                                 ColorUtility.ToHtmlStringRGB(headlineNameColour)));

        Line(sectionLine, winnersHeading);
        foreach (var w in Current.winners)
        {
            Line(eventLine, w.title.ToUpperInvariant());
            Line(resultLine, w.winners + (w.prize > 0f ? "   $" + w.prize.ToString("n0") : ""), w.player);
        }

        scroll.verticalNormalizedPosition = 1f;
    }
}

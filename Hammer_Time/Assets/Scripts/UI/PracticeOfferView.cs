using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// The look of the practice offer on an event's home screen: the button, and the window it opens. It is the Practice Offer prefab
/// (Assets/Prefabs/UI), placed in each event home scene; move and restyle anything in it freely, keeping the links below filled.
/// The game writes the subtitle, the ice readout (see IceReadout), the marks of the pip list and the Throw label's count; nothing else here is changed by it. When to show it, and what the Throw button leads to, are PracticeSession's business.
/// </summary>
public class PracticeOfferView : MonoBehaviour
{
    [Tooltip("The button on the home screen that opens the window.")]
    public Button offerButton;
    [Tooltip("Covers the home screen behind the window and takes its touches.")]
    public GameObject shade;
    public GameObject card;
    public Button throwButton;
    public Button notNowButton;

    [Tooltip("The ice readout inside the window (the Ice Readout prefab).")]
    public IceReadout readout;

    [Header("Subtitle: what the next Ice Read pip will show")]
    public Text hintText;
    [Tooltip("By the pip to be earned next: first to fourth.")]
    public string[] nextHints =
    {
        "Next pip: how fast the ice is",
        "Next pip: how much it curls",
        "Next pip: rough numbers",
        "Next pip: exact numbers",
    };
    [Tooltip("Shown once every pip is earned.")]
    public string allEarnedHint = "Tune in your weight and line";

    [Header("How to earn the pips: one mark and line each, in the order of IceKnowledge.Steps")]
    public Image[] stepMarks;
    public Text[] stepTexts;
    public Color stepDone = new Color(0.95f, 0.91f, 0.87f);
    public Color stepToDo = new Color(0.16f, 0.28f, 0.44f);
    [Tooltip("How faded a finished line's words are.")]
    [Range(0f, 1f)] public float doneFade = 0.5f;

    [Header("Throw button")]
    public Text throwLabel;
    [Tooltip("Adds the number of practice rocks: Throw (4).")]
    public bool showRocks = true;

    bool due;

    void Awake()
    {
        offerButton.onClick.AddListener(Open);
        notNowButton.onClick.AddListener(Close);
        throwButton.onClick.AddListener(PracticeSession.Go);
        // whatever is left showing in the editor starts hidden
        offerButton.gameObject.SetActive(false);
        Close();
    }

    /// <summary>Whether this event is offering practice right now.</summary>
    public void Show(bool offered)
    {
        due = offered;
        if (!due) Close();
        offerButton.gameObject.SetActive(due && !card.activeSelf);
    }

    void Open()
    {
        readout.ShowNow();
        ShowSteps(IceKnowledge.StepsHere(), IceKnowledge.Here());
        if (throwLabel != null) throwLabel.text = showRocks ? "Throw (" + PracticeStones.Rocks + ")" : "Throw";
        shade.SetActive(true);
        card.SetActive(true);
        offerButton.gameObject.SetActive(false);
    }

    /// <summary>The subtitle and the list: what is done is marked and faded, what is left stands out.</summary>
    public void ShowSteps(bool[] done, int pips)
    {
        if (hintText != null)
            hintText.text = pips < nextHints.Length ? nextHints[pips] : allEarnedHint;
        for (int i = 0; i < done.Length; i++)
        {
            if (stepMarks != null && i < stepMarks.Length && stepMarks[i] != null)
                stepMarks[i].color = done[i] ? stepDone : stepToDo;
            if (stepTexts != null && i < stepTexts.Length && stepTexts[i] != null)
            {
                Color words = stepTexts[i].color;
                words.a = done[i] ? doneFade : 1f;
                stepTexts[i].color = words;
            }
        }
    }

    public void Close()
    {
        shade.SetActive(false);
        card.SetActive(false);
        offerButton.gameObject.SetActive(due);
    }
}

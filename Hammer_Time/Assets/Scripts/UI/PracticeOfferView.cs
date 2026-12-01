using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// The look of the practice offer on an event's home screen: the button, and the window it opens. It is the Practice Offer prefab
/// (Assets/Prefabs/UI), placed in each event home scene; move and restyle anything in it freely, keeping the links below filled.
/// The game writes the subtitle, the ice readout (see IceReadout) and the Throw label's count; nothing else here is changed by it. When to show it, and what the Throw button leads to, are PracticeSession's business.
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

    [Header("Subtitle: what earns the next Ice Read pip")]
    public Text hintText;
    public string throwHint = "Throw a stone to start reading this ice";
    public string finishHint = "Finish this event for your next pip";
    public string firstTrainingHint = "Train Release Drills for your next pip";
    public string secondTrainingHint = "Train Pinpoint for your next pip";
    [Tooltip("Shown once every pip is earned.")]
    public string allEarnedHint = "Tune in your weight and line";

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
        if (hintText != null) hintText.text = Hint(IceKnowledge.NextHere());
        if (throwLabel != null) throwLabel.text = showRocks ? "Throw (" + PracticeStones.Rocks + ")" : "Throw";
        shade.SetActive(true);
        card.SetActive(true);
        offerButton.gameObject.SetActive(false);
    }

    string Hint(IceKnowledge.Step next)
    {
        switch (next)
        {
            case IceKnowledge.Step.ThrowStone: return throwHint;
            case IceKnowledge.Step.FinishEvent: return finishHint;
            case IceKnowledge.Step.FirstTraining: return firstTrainingHint;
            case IceKnowledge.Step.SecondTraining: return secondTrainingHint;
            default: return allEarnedHint;
        }
    }

    public void Close()
    {
        shade.SetActive(false);
        card.SetActive(false);
        offerButton.gameObject.SetActive(due);
    }
}

using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// The look of the ice board that comes up after each practice rock: the Ice Board prefab (Assets/Resources). Move and restyle anything
/// in it freely, keeping the links below filled. The game writes the three text fields, shows or hides the Next stone and Adjust read
/// buttons, and slides Done to the middle after the last rock; what the buttons do is PracticeStones' business.
/// If the prefab is missing, PracticeStones builds a plain one in code.
/// </summary>
public class IceBoardView : MonoBehaviour
{
    public const string ResourceName = "Ice Board";

    [Tooltip("The window itself: shown and hidden as a whole.")]
    public RectTransform card;
    [Tooltip("What each rock did, one line per rock.")]
    public TMP_Text results;
    [Tooltip("The ice readout inside the window (the Ice Readout prefab).")]
    public IceReadout readout;
    [Tooltip("The button draw line, and the coach's warning.")]
    public TMP_Text read;
    public Button adjustButton;
    public Button nextButton;
    public Button doneButton;
}

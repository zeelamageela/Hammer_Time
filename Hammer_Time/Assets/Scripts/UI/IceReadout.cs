using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// The words for a button draw's numbers: seconds hog to hog (higher = faster ice) and feet of curl. Each value is rounded to
/// the tenth that is shown before it is compared, so an exact number and its word always agree.
/// </summary>
[System.Serializable]
public class IceBands
{
    [Header("Speed, seconds hog to hog (below the first is Heavy)")]
    public float normalFrom = 13.5f;
    public float fastFrom = 15f;
    [Tooltip("More than this is Very Keen.")]
    public float veryKeenAbove = 16f;

    [Header("Curl, feet (below the first is Straight)")]
    public float normalCurlFrom = 2.5f;
    public float someSwingFrom = 4f;
    [Tooltip("More than this is Swingy.")]
    public float swingyAbove = 5.5f;

    public string SpeedWord(float seconds)
    {
        int t = Tenths(seconds);
        return t < Tenths(normalFrom) ? "Heavy" : t < Tenths(fastFrom) ? "Normal" : t <= Tenths(veryKeenAbove) ? "Fast" : "Very Keen";
    }

    public string CurlWord(float feet)
    {
        int t = Tenths(feet);
        return t < Tenths(normalCurlFrom) ? "Straight" : t < Tenths(someSwingFrom) ? "Normal Curl"
            : t <= Tenths(swingyAbove) ? "Some Swing" : "Swingy";
    }

    static int Tenths(float value) { return Mathf.RoundToInt(value * 10f); }
}

/// <summary>
/// The ice readout and its Ice Read pips. It is the Ice Readout prefab (Assets/Resources), used in the practice window, on the
/// practice ice board and in the in-game ICE panel: restyle it there and all three follow. The game writes the numbers, the
/// words and the pips' colours.
///
/// What each pip adds (see IceKnowledge for how they are earned):
/// 0 nothing, 1 the speed word, 2 both words, 3 rough numbers, 4 exact numbers.
/// </summary>
public class IceReadout : MonoBehaviour
{
    public const string ResourceName = "Ice Readout";

    public Text speedNumber;
    public Text speedWord;
    public Text curlNumber;
    public Text curlWord;
    public IceBands bands = new IceBands();

    [Header("Ice Read pips")]
    public Image[] pips;
    public Color pipFilled = new Color(0.95f, 0.91f, 0.87f);
    public Color pipEmpty = new Color(0.16f, 0.28f, 0.44f);

    /// <summary>A draw to the button on this ice: seconds hog to hog.</summary>
    public float DrawSeconds { get; private set; }
    /// <summary>A draw to the button on this ice: feet of curl.</summary>
    public float DrawFeet { get; private set; }

    /// <summary>The ice the game is on, as far as the team can read it.</summary>
    public void ShowNow()
    {
        IceConditions.InForce(out float speed, out float curl);
        Show(IceUnits.Seconds(speed), IceUnits.Feet(curl), IceKnowledge.Here());
    }

    /// <summary>These conditions with this many pips. Blank texts keep their places.</summary>
    public void Show(float seconds, float feet, int level)
    {
        DrawSeconds = seconds;
        DrawFeet = feet;
        speedWord.text = level >= 1 ? bands.SpeedWord(seconds) : "";
        curlWord.text = level >= 2 ? bands.CurlWord(feet) : "";
        speedNumber.text = Number(seconds, level, "s");
        curlNumber.text = Number(feet, level, " ft");
        for (int i = 0; i < pips.Length; i++)
            pips[i].color = i < level ? pipFilled : pipEmpty;
    }

    /// <summary>"" below 3 pips, "~14.5s" (to the nearest half) at 3, "14.3s" at 4.</summary>
    public static string Number(float value, int level, string unit)
    {
        if (level < 3) return "";
        var plain = System.Globalization.CultureInfo.InvariantCulture;
        if (level == 3) return "~" + (Mathf.Round(value * 2f) / 2f).ToString("0.0", plain) + unit;
        return value.ToString("0.0", plain) + unit;
    }
}

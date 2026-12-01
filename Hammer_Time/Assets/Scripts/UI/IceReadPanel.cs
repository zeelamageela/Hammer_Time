using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// The player's ice menu (see PlayerRead): an ICE button, there whenever the sheet is quiet (after a shot as much as before one),
/// that opens speed and curl settings. Built in code so no scene has to contain it; move things by the numbers in Build.
/// </summary>
public class IceReadPanel : MonoBehaviour
{
    static IceReadPanel instance;

    static readonly Color Back = new Color(0.07f, 0.1f, 0.17f, 0.95f);
    static readonly Color ButtonColour = new Color(0.16f, 0.28f, 0.44f, 1f);
    static readonly Color Ink = new Color(0.95f, 0.91f, 0.87f, 1f);

    GameManager gm;
    static TMP_FontAsset font;
    RectTransform openButton, panel;
    Slider speedSlider, curlSlider;
    TMP_Text speedText, curlText;
    RectTransform iceBox;
    IceReadout readout;

    /// <summary>Called as each turn starts.</summary>
    public static void OnTurn(GameManager game)
    {
        PracticeStones.OnTurn();
        if (!PlayerRead.Active) return;
        PlayerRead.Prepare();
        if (instance == null)
        {
            instance = new GameObject("Ice Read Panel").AddComponent<IceReadPanel>();
            instance.Build();
        }
        instance.gm = game;
    }

    /// <summary>Whether a touch here belongs to this menu, so it must not pick up the rock.</summary>
    public static bool Blocks(Vector2 screen)
    {
        if (PracticeStones.Blocks(screen)) return true;
        if (instance == null) return false;
        return Over(instance.openButton, screen) || Over(instance.panel, screen) || Over(instance.iceBox, screen);
    }

    /// <summary>Whether the settings are open.</summary>
    public static bool IsOpen { get { return instance != null && instance.panel.gameObject.activeSelf; } }

    /// <summary>Opens the settings, if there is a game they can open over.</summary>
    public static void OpenNow() { if (instance != null && instance.Playing()) instance.Open(); }

    static bool Over(RectTransform rect, Vector2 screen)
    {
        return rect.gameObject.activeInHierarchy && RectTransformUtility.RectangleContainsScreenPoint(rect, screen, null);
    }

    /// <summary>The state of a game in play: a team's turn, or the moment after it while the shot is scored.</summary>
    static bool InPlay(GameState state)
    {
        return state == GameState.REDTURN || state == GameState.YELLOWTURN || state == GameState.CHECKSCORE;
    }

    /// <summary>Whether the ICE button is offered: during play, no rock running, and the player's own rock not in hand.</summary>
    public static bool Offered(GameState state, bool inHand, bool rockMoving) { return InPlay(state) && !inHand && !rockMoving; }

    /// <summary>Whether this is a game in play that isn't paused. An open menu stays open as long as this holds.</summary>
    bool Playing() { return gm != null && PlayerRead.Active && Time.timeScale != 0f && InPlay(gm.state) && gm.rockList != null; }

    bool PlayersTurn()
    {
        return (gm.state == GameState.REDTURN && !gm.aiTeamRed) || (gm.state == GameState.YELLOWTURN && !gm.aiTeamYellow);
    }

    /// <summary>The player is pulling their rock back, or has let go and it has yet to leave their hand.</summary>
    bool InHand()
    {
        if (!PlayersTurn() || gm.rockCurrent < 0 || gm.rockCurrent >= gm.rockList.Count) return false;
        GameObject rock = gm.rockList[gm.rockCurrent].rock;
        if (rock == null || gm.rockList[gm.rockCurrent].rockInfo.released) return false;
        var flick = rock.GetComponent<Rock_Flick>();
        return flick != null && (flick.isPressed || flick.springReleased);
    }

    bool RockMoving()
    {
        foreach (var entry in gm.rockList)
        {
            if (entry.rock == null || !entry.rock.activeInHierarchy || !entry.rockInfo.released || entry.rockInfo.outOfPlay) continue;
            var body = entry.rock.GetComponent<Rigidbody2D>();
            if (body != null && body.linearVelocity.sqrMagnitude > 0.01f) return true;
        }
        return false;
    }

    void Update()
    {
        bool playing = Playing();
        bool inHand = playing && InHand();
        bool offered = playing && Offered(gm.state, inHand, RockMoving());
        // once open it stays open through the other team's shot, until Done or the player picks up their rock
        if (!playing || inHand) panel.gameObject.SetActive(false);
        openButton.gameObject.SetActive(offered && !panel.gameObject.activeSelf && !PracticeStones.DialogOpen);
    }

    void Open()
    {
        // the sliders count tenths of a second and of a foot
        speedSlider.SetValueWithoutNotify(Mathf.Round(IceUnits.Seconds(PlayerRead.Speed) * 10f));
        curlSlider.SetValueWithoutNotify(Mathf.Round(IceUnits.Feet(PlayerRead.Curl) * 10f));
        Relabel();
        readout.ShowNow();
        panel.gameObject.SetActive(true);
        openButton.gameObject.SetActive(false);
    }

    void Changed(float unused)
    {
        PlayerRead.Set(IceUnits.SpeedFromSeconds(speedSlider.value / 10f), IceUnits.CurlFromFeet(curlSlider.value / 10f));
        Relabel();
    }

    void ResetToAverage()
    {
        PlayerRead.StartFresh();
        Open();
    }

    void Relabel()
    {
        speedText.text = "Weight  " + (speedSlider.value / 10f).ToString("0.0") + " s";
        curlText.text = "Curl  " + (curlSlider.value / 10f).ToString("0.0") + " ft";
    }

    // ---- building ----

    /// <summary>The game's font, as the timing panel has it.</summary>
    internal static void FindFont()
    {
        var timing = Resources.Load<TimingPanel>(TimingPanel.ResourceName);
        if (timing != null && timing.weightName != null) font = timing.weightName.font;
    }

    void Build()
    {
        FindFont();

        var canvas = gameObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 500;
        var scaler = gameObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1080f, 1920f);
        scaler.matchWidthOrHeight = 0.5f;
        gameObject.AddComponent<GraphicRaycaster>();

        Vector2 middle = new Vector2(0.5f, 0.5f), right = new Vector2(1f, 0.5f);

        openButton = Press(transform, "ICE", right, new Vector2(-110f, 180f), new Vector2(180f, 120f), Open);

        // above the hack, so the rock and the room to pull it back stay clear
        panel = Box(transform, "Read", middle, new Vector2(0f, 380f), new Vector2(920f, 620f));
        Words(panel, "YOUR ICE READ", new Vector2(0f, 260f), new Vector2(860f, 70f), 60f);
        Words(panel, "button draw: hog to hog seconds, and feet of curl", new Vector2(0f, 207f), new Vector2(860f, 45f), 34f);
        speedText = Row(panel, 100f, IceUnits.MinSeconds, IceUnits.MaxSeconds, out speedSlider);
        curlText = Row(panel, -80f, IceUnits.MinFeet, IceUnits.MaxFeet, out curlSlider);
        Press(panel, TeamRead.Enabled ? "Team's guess" : "Venue average", middle, new Vector2(-215f, -235f), new Vector2(400f, 100f), ResetToAverage);
        Press(panel, "Done", middle, new Vector2(215f, -235f), new Vector2(400f, 100f), () => panel.gameObject.SetActive(false));

        // what the team can tell about this ice, above the settings (it opens and closes with them)
        iceBox = Box(panel, "Ice", middle, new Vector2(0f, 435f), new Vector2(920f, 240f));
        readout = Readout(iceBox, Vector2.zero, 0.65f);

        openButton.gameObject.SetActive(false);
        panel.gameObject.SetActive(false);
    }

    /// <summary>A copy of the Ice Readout prefab, shrunk to fit.</summary>
    internal static IceReadout Readout(Transform parent, Vector2 at, float scale)
    {
        IceReadout made = Instantiate(Resources.Load<IceReadout>(IceReadout.ResourceName), parent, false);
        var rect = (RectTransform)made.transform;
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = at;
        rect.localScale = new Vector3(scale, scale, 1f);
        return made;
    }

    /// <summary>A label over a slider with a one-step button at each end.</summary>
    TMP_Text Row(RectTransform parent, float y, float min, float max, out Slider slider)
    {
        var label = Words(parent, "", new Vector2(0f, y + 55f), new Vector2(860f, 70f), 48f);

        var go = DefaultControls.CreateSlider(new DefaultControls.Resources());
        Place((RectTransform)go.transform, parent, new Vector2(0.5f, 0.5f), new Vector2(0f, y - 30f), new Vector2(560f, 50f));
        var made = go.GetComponent<Slider>();
        made.minValue = Mathf.Round(min * 10f);
        made.maxValue = Mathf.Round(max * 10f);
        made.wholeNumbers = true;
        made.onValueChanged.AddListener(Changed);
        go.transform.Find("Background").GetComponent<Image>().color = new Color(1f, 1f, 1f, 0.25f);
        made.fillRect.GetComponent<Image>().color = ButtonColour;
        made.handleRect.sizeDelta = new Vector2(60f, 30f);   // big enough for a thumb
        made.handleRect.GetComponent<Image>().color = Ink;

        Press(parent, "-", new Vector2(0.5f, 0.5f), new Vector2(-380f, y - 30f), new Vector2(100f, 100f), () => made.value -= 1f);
        Press(parent, "+", new Vector2(0.5f, 0.5f), new Vector2(380f, y - 30f), new Vector2(100f, 100f), () => made.value += 1f);
        slider = made;
        return label;
    }

    internal static void Place(RectTransform rect, Transform parent, Vector2 anchor, Vector2 at, Vector2 size)
    {
        rect.SetParent(parent, false);
        rect.anchorMin = rect.anchorMax = anchor;
        rect.anchoredPosition = at;
        rect.sizeDelta = size;
    }

    internal static RectTransform Box(Transform parent, string name, Vector2 anchor, Vector2 at, Vector2 size)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Image));
        Place((RectTransform)go.transform, parent, anchor, at, size);
        go.GetComponent<Image>().color = Back;
        return (RectTransform)go.transform;
    }

    internal static RectTransform Press(Transform parent, string text, Vector2 anchor, Vector2 at, Vector2 size, UnityEngine.Events.UnityAction action)
    {
        var box = Box(parent, text, anchor, at, size);
        box.GetComponent<Image>().color = ButtonColour;
        box.gameObject.AddComponent<Button>().onClick.AddListener(action);
        Words(box, text, Vector2.zero, size, 52f);
        return box;
    }

    internal static TMP_Text Words(Transform parent, string text, Vector2 at, Vector2 size, float fontSize)
    {
        var go = new GameObject("Text", typeof(RectTransform));
        Place((RectTransform)go.transform, parent, new Vector2(0.5f, 0.5f), at, size);
        var label = go.AddComponent<TextMeshProUGUI>();
        if (font != null) label.font = font;
        label.text = text;
        label.fontSize = fontSize;
        label.enableAutoSizing = true;
        label.fontSizeMin = 20f;
        label.fontSizeMax = fontSize;
        label.alignment = TextAlignmentOptions.Center;
        label.color = Ink;
        label.raycastTarget = false;
        return label;
    }
}

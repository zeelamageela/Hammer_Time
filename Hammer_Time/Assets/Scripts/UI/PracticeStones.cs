using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Practice stones: before the player's first shot at an event, they may throw up to four rocks with the real controls and check
/// their read of the ice against them (see PlayerRead). The offer is on the event's home screen (see PracticeSession). After each
/// rock the ice board lists what the rocks did, with what the team can tell about the ice (see IceReadout). If the read
/// is still well out, the coach says so, here or after three such throws in a game. The computer team always takes its four
/// before the first game (see AiRead).
///
/// The practice rocks are thrown on a sheet of their own: nothing is scored or saved.
/// Built in code so no scene has to contain it; move things by the numbers in Build. A tester option for now (pause menu:
/// Practice Stones).
/// </summary>
public class PracticeStones : MonoBehaviour
{
    const string Key = "PracticeStones";
    public const int Rocks = 4;
    /// <summary>Throws in a row, in a game, that a wrong read must miss before the coach speaks up.</summary>
    public const int CoachAfter = 3;

    public static bool Enabled
    {
        get { try { return PlayerPrefs.GetInt(Key, 0) == 1; } catch { return false; } }
        set { try { PlayerPrefs.SetInt(Key, value ? 1 : 0); PlayerPrefs.Save(); } catch { } }
    }

    /// <summary>A practice rock is being thrown: the turn ends here instead of going on to the next rock. (Never left over from a
    /// game that was left part way: the practice goes with its scene.)</summary>
    public static bool Throwing { get { return throwing && instance != null; } }

    static bool throwing;

    static bool atRest;

    /// <summary>The practice rock has come to rest (called by the turn).</summary>
    public static void ThrowDone() { atRest = true; }

    // ---- what the rocks did -------------------------------------------------------------------------------------------------

    struct Aim
    {
        public Vector2 launcher, weightVelocity;
        public bool inTurn;
    }

    static Aim lastAim;
    static bool haveAim;
    static readonly List<Aim> gameThrows = new List<Aim>();
    static string coachGame;       // the game the throws above belong to
    static bool coached, coachWaiting;

    /// <summary>The player has let a rock go, aimed like this (before any shooter error).</summary>
    public static void NoteThrow(Vector2 launcher, Vector2 weightVelocity, bool inTurn)
    {
        lastAim = new Aim { launcher = launcher, weightVelocity = weightVelocity, inTurn = inTurn };
        haveAim = true;
        IceKnowledge.NoteThrow();   // practice or game, the team has now seen a stone on this ice
        if (Throwing || PracticeSession.Active) return;
        Mark("Shot");   // the first real shot at an event closes the practice offer
        if (!Enabled || !PlayerRead.Active) return;

        string game = GameKey();
        if (game != coachGame) { coachGame = game; gameThrows.Clear(); coached = coachWaiting = false; }
        gameThrows.Add(lastAim);
        if (gameThrows.Count > CoachAfter) gameThrows.RemoveAt(0);
        if (coached || gameThrows.Count < CoachAfter) return;
        foreach (var aim in gameThrows)
            if (Miss(aim) <= ReadGrade.CloseFeet) return;
        coachWaiting = true;
    }

    /// <summary>How far, in feet, the read as it is now would be out on a throw.</summary>
    static float Miss(Aim aim)
    {
        return ReadGrade.MissFeet(aim.launcher, aim.weightVelocity, aim.inTurn, PlayerRead.Profile, RockPhysicsSettings.Current);
    }

    /// <summary>Where a rock finished against where the line said, in feet (the sheet's units; +y is longer, +x is right).</summary>
    public static string Finish(Vector2 line, Vector2 rock, bool outOfPlay)
    {
        bool lineThrough = line.y >= ReadGrade.BackOfHouseY - 0.05f;
        if (outOfPlay) return lineThrough ? "ran through, as your line did" : "went out of play; your line did not";
        float along = (rock.y - line.y) * IceUnits.FeetPerUnit, across = (rock.x - line.x) * IceUnits.FeetPerUnit;
        var parts = new List<string>();
        if (Mathf.Abs(along) >= 1f) parts.Add(Mathf.Abs(along).ToString("0") + " ft " + (along > 0f ? "long" : "short"));
        if (Mathf.Abs(across) >= 1f) parts.Add(Mathf.Abs(across).ToString("0") + " ft " + (across > 0f ? "right" : "left"));
        return parts.Count == 0 ? "finished on your line" : string.Join(", ", parts);
    }

    static string Seconds(float s) { return s > 0f ? s.ToString("0.0") + " s" : "--"; }

    // ---- which game -----------------------------------------------------------------------------------------------------------

    /// <summary>One event in one week of a career; "" outside a career.</summary>
    static string EventKey()
    {
        var career = FindFirstObjectByType<CareerManager>();
        if (career == null || career.currentTourny == null) return "";
        return "Practice_" + career.IceSeed + "_" + career.season + "_" + career.week + "_" + career.currentTourny.id;
    }

    static string Stored(string what)
    {
        string key = EventKey();
        if (key == "") return "";
        try { return PlayerPrefs.GetString(key + "_" + what, ""); }
        catch { return ""; }
    }

    static void Mark(string what, string value = "yes")
    {
        string key = EventKey();
        if (key == "" || Stored(what) == value) return;
        try { PlayerPrefs.SetString(key + "_" + what, value); PlayerPrefs.Save(); } catch { }
    }

    /// <summary>Whether this event still offers practice: none taken yet, and no shot thrown in a game.</summary>
    public static bool Open { get { return EventKey() != "" && Stored("Done") == "" && Stored("Shot") == ""; } }

    /// <summary>The practice has been thrown; it is offered once an event.</summary>
    public static void Done() { Mark("Done"); }

    /// <summary>Names the computer team in the player's first game at this event.</summary>
    public static void NoteFirstOpponent(string team) { Mark("First", team); }

    static string GameKey()
    {
        var gm = FindFirstObjectByType<GameManager>();
        return gm == null ? "" : EventKey() + "_" + gm.redTeamName + "_" + gm.yellowTeamName;
    }

    /// <summary>Practice rocks the computer team threw before this game (they count as watched in its read).</summary>
    public static int ComputerRocks(GameManager gm)
    {
        if (!Enabled || gm == null) return 0;
        string first = Stored("First");
        return first != "" && first == (gm.aiTeamRed ? gm.redTeamName : gm.yellowTeamName) ? Rocks : 0;
    }

    // ---- the practice itself -------------------------------------------------------------------------------------------------

    /// <summary>The practice, on the sheet PracticeSession has opened; leaves the sheet when it is over.</summary>
    public static IEnumerator Practice(GameManager gm)
    {
        throwing = false;
        PlayerRead.Prepare();
        yield return Instance().Throws(gm);
        PracticeSession.Finish();
    }

    IEnumerator Throws(GameManager gm)
    {
        bool red = !gm.aiTeamRed;
        string team = red ? gm.redTeamName : gm.yellowTeamName;
        var mine = new List<int>();
        for (int i = 0; i < gm.rockList.Count && mine.Count < Rocks; i++)
            if (gm.rockList[i].rockInfo.teamName == team) mine.Add(i);

        var board = new List<string>();
        var aims = new List<Aim>();

        for (int n = 0; n < mine.Count; n++)
        {
            GameObject rock = gm.rockList[mine[n]].rock;
            Rock_Info info = gm.rockList[mine[n]].rockInfo;
            atRest = false;
            haveAim = false;
            throwing = true;
            gm.rockCurrent = mine[n];
            banner.text = "PRACTICE STONE " + (n + 1) + " OF " + mine.Count;
            banner.gameObject.SetActive(true);
            if (red) gm.OnRedTurn(); else gm.OnYellowTurn();

            yield return new WaitUntil(() => atRest);
            yield return new WaitForSeconds(1f);
            gm.EndPracticeThrow();
            banner.gameObject.SetActive(false);

            if (haveAim)
            {
                aims.Add(lastAim);
                board.Add((n + 1) + ".  " + Report(lastAim, rock, info.outOfPlay));
            }

            bool last = n == mine.Count - 1;
            while (true)
            {
                Board(board, aims, last);
                yield return new WaitUntil(() => choice != Choice.None);
                if (choice != Choice.Adjust) break;
                Hide();
                IceReadPanel.OpenNow();
                yield return new WaitUntil(() => !IceReadPanel.IsOpen);
            }
            Choice picked = choice;
            Hide();
            throwing = false;
            rock.SetActive(false);   // a clear sheet for the next one
            if (picked == Choice.Done) break;
        }
    }

    static string Report(Aim aim, GameObject rock, bool outOfPlay)
    {
        var read = PlayerRead.Active ? PlayerRead.Profile : RockPhysicsSettings.Current;
        var timer = rock.GetComponent<SplitTimer>();
        float took = timer != null ? timer.HogToHog : -1f;
        float expected = IceClock.HogToHog(TimingPredictor.HogToHog(
            read.LaunchVelocityFromWeightVelocity(aim.weightVelocity), aim.inTurn, read), read);
        Vector2 line = ReadGrade.Finish(aim.launcher, aim.weightVelocity, aim.inTurn, read);
        if (outOfPlay && took < 0f) return "Did not reach the far hog line";
        return "Hog to hog " + Seconds(took) + " (your read: " + Seconds(expected) + ")\n"
            + Finish(line, rock.transform.position, outOfPlay);
    }

    /// <summary>The button draw the aim line is set for right now (the player's read).</summary>
    public static string DrawLine()
    {
        if (!PlayerRead.Active) return "Turn on Adjustable Line to set a read of the ice.";
        return "Button Draw - " + IceUnits.Seconds(PlayerRead.Speed).ToString("0.0") + "s hog-to-hog, "
            + IceUnits.Feet(PlayerRead.Curl).ToString("0.0") + " ft of curl";
    }

    // ---- the coach during a game ---------------------------------------------------------------------------------------------

    /// <summary>Called as each turn starts: says anything the coach has been waiting to say.</summary>
    public static void OnTurn()
    {
        if (!coachWaiting || coached || Throwing || !Enabled || !PlayerRead.Active) return;
        if (GameKey() != coachGame) return;
        coached = true;
        coachWaiting = false;
        var panel = Instance();
        panel.coach.gameObject.SetActive(true);
    }

    /// <summary>The offer or the ice board is up.</summary>
    public static bool DialogOpen
    {
        get { return instance != null && instance.board.gameObject.activeInHierarchy; }
    }

    /// <summary>Whether a touch here belongs to this, so it must not pick up the rock.</summary>
    public static bool Blocks(Vector2 screen)
    {
        if (instance == null) return false;
        if (DialogOpen) return true;
        return instance.coach.gameObject.activeInHierarchy
            && RectTransformUtility.RectangleContainsScreenPoint(instance.coach, screen, null);
    }

    // ---- building ------------------------------------------------------------------------------------------------------------

    enum Choice { None, Next, Done, Adjust }

    static PracticeStones instance;
    Choice choice;
    Canvas canvas;
    RectTransform board, coach, adjustButton, nextButton, doneButton;
    TMP_Text boardText, boardRead, banner;
    IceReadout readout;

    static PracticeStones Instance()
    {
        if (instance == null)
        {
            instance = new GameObject("Practice Stones").AddComponent<PracticeStones>();
            instance.Build();
        }
        return instance;
    }

    void Update()
    {
        canvas.enabled = Time.timeScale != 0f;   // out of the pause menu's way
    }

    void Hide()
    {
        choice = Choice.None;
        board.gameObject.SetActive(false);
    }

    void Board(List<string> lines, List<Aim> aims, bool last)
    {
        choice = Choice.None;
        boardText.text = lines.Count > 0 ? string.Join("\n<size=50%> </size>\n", lines) : "No throws measured yet.";

        // the coach judges the read as it stands now, so putting it right clears the warning
        float miss = 0f;
        foreach (var aim in aims) miss += Miss(aim);
        bool wayOff = PlayerRead.Active && aims.Count > 0 && miss / aims.Count > ReadGrade.CloseFeet;
        readout.ShowNow();
        boardRead.text = DrawLine() + (wayOff ? "\n\n<b>Coach:</b> that line is still missing. Fix your read before we play." : "");

        adjustButton.gameObject.SetActive(PlayerRead.Active);
        nextButton.gameObject.SetActive(!last);
        doneButton.anchoredPosition = new Vector2(last ? 0f : 310f, doneButton.anchoredPosition.y);
        board.gameObject.SetActive(true);
    }

    void Build()
    {
        IceReadPanel.FindFont();

        canvas = gameObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 600;
        var scaler = gameObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1080f, 1920f);
        scaler.matchWidthOrHeight = 0.5f;
        gameObject.AddComponent<GraphicRaycaster>();

        Vector2 middle = new Vector2(0.5f, 0.5f);

        banner = IceReadPanel.Words(transform, "", new Vector2(0f, 760f), new Vector2(900f, 80f), 56f);

        // high on the screen, so the house and the rock stay in view below it
        board = IceReadPanel.Box(transform, "Board", middle, new Vector2(0f, 430f), new Vector2(1000f, 1020f));
        IceReadPanel.Words(board, "ICE BOARD", new Vector2(0f, 460f), new Vector2(920f, 70f), 58f);
        boardText = IceReadPanel.Words(board, "", new Vector2(0f, 255f), new Vector2(920f, 330f), 34f);
        readout = IceReadPanel.Readout(board, new Vector2(0f, -55f), 0.75f);
        boardRead = IceReadPanel.Words(board, "", new Vector2(0f, -270f), new Vector2(920f, 150f), 34f);
        adjustButton = IceReadPanel.Press(board, "Adjust read", middle, new Vector2(-310f, -425f), new Vector2(290f, 110f),
            () => choice = Choice.Adjust);
        nextButton = IceReadPanel.Press(board, "Next stone", middle, new Vector2(0f, -425f), new Vector2(290f, 110f),
            () => choice = Choice.Next);
        doneButton = IceReadPanel.Press(board, "Done", middle, new Vector2(310f, -425f), new Vector2(290f, 110f),
            () => choice = Choice.Done);

        coach = IceReadPanel.Box(transform, "Coach", middle, new Vector2(0f, 560f), new Vector2(960f, 330f));
        IceReadPanel.Words(coach, "<b>Coach:</b> your line has missed three in a row. Tap ICE and fix your read.",
            new Vector2(0f, 60f), new Vector2(880f, 170f), 48f);
        IceReadPanel.Press(coach, "Got it", middle, new Vector2(0f, -95f), new Vector2(360f, 100f),
            () => coach.gameObject.SetActive(false));

        banner.gameObject.SetActive(false);
        board.gameObject.SetActive(false);
        coach.gameObject.SetActive(false);
    }
}

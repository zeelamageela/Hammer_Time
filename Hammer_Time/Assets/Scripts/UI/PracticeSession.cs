using System.Collections.Generic;
using System.Reflection;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// The practice offer on an event's home screen, and the visit to the sheet it starts (see PracticeStones).
///
/// The sheet is opened on top of the home screen, which is switched off meanwhile and switched back on afterwards, so the event is
/// exactly as it was left: nothing on the home screen is built again. The match needs the game settings set up as for the player's
/// first game, so they are copied first and put back after, and the career is not saved in between (see CareerManager.SaveCareer).
/// Leaving through the pause menu puts the settings back too, and the offer is still there next time.
///
/// The button and card are PracticeOfferView, in the home scene.
/// </summary>
public class PracticeSession : MonoBehaviour
{
    const string Sheet = "TournyGame";

    /// <summary>On the sheet for practice (or on the way there or back).</summary>
    public static bool Active { get; private set; }

    static PracticeSession instance;

    PracticeOfferView view;
    float nextLook;

    GameSettingsPersist settings;
    Dictionary<FieldInfo, object> kept;
    Scene home;
    readonly List<GameObject> homeObjects = new List<GameObject>();
    readonly HashSet<GameObject> homeRoots = new HashSet<GameObject>();
    int music;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Create()
    {
        if (instance != null) return;
        Active = false;
        var holder = new GameObject("Practice Session");
        DontDestroyOnLoad(holder);
        instance = holder.AddComponent<PracticeSession>();
    }

    void OnEnable() { SceneManager.sceneLoaded += Loaded; }
    void OnDisable() { SceneManager.sceneLoaded -= Loaded; }

    // ---- the offer ------------------------------------------------------------------------------------------------------------

    void Update()
    {
        if (Active || Time.unscaledTime < nextLook) return;
        nextLook = Time.unscaledTime + 0.25f;

        if (view == null) view = FindFirstObjectByType<PracticeOfferView>();
        if (view != null) view.Show(Due());
    }

    static Button PlayButton()
    {
        var knockout = FindFirstObjectByType<PlayoffManager_SingleK>();
        if (knockout != null) return knockout.playButton;
        var tm = FindFirstObjectByType<TournyManager>();
        return tm != null ? tm.playButton : null;
    }

    /// <summary>On an event's home screen, with the player's first game still to be played.</summary>
    static bool Due()
    {
        if (!PracticeStones.Enabled || !SceneManager.GetActiveScene().name.StartsWith("Tourny_Home") || !IceConditions.Allowed)
            return false;
        var gsp = GameSettingsPersist.instance;
        if (gsp == null || gsp.cashGame || gsp.debug) return false;

        var tm = FindFirstObjectByType<TournyManager>();
        if (tm == null || tm.teams == null || tm.draw != 0) return false;
        var knockout = FindFirstObjectByType<PlayoffManager_SingleK>();
        var playoff = FindFirstObjectByType<PlayoffManager>();
        if (knockout != null ? knockout.playoffRound > 1 : playoff != null && playoff.playoffRound > 0) return false;
        Button play = PlayButton();
        if (play == null || !play.gameObject.activeInHierarchy) return false;

        Team opponent = Opponent(tm.teams);
        if (opponent == null) return false;
        PracticeStones.NoteFirstOpponent(opponent.name);
        return PracticeStones.Open;
    }

    static Team Opponent(Team[] teams)
    {
        string name = null;
        foreach (var team in teams)
            if (team != null && team.player) name = team.nextOpp;
        foreach (var team in teams)
            if (team != null && !team.player && team.name == name) return team;
        return null;
    }

    // ---- to the sheet and back ------------------------------------------------------------------------------------------------

    /// <summary>Off to the sheet (the offer's Throw button).</summary>
    public static void Go()
    {
        if (instance != null) instance.Leave();
    }

    void Leave()
    {
        if (Active || !Due()) return;
        settings = GameSettingsPersist.instance;
        home = SceneManager.GetActiveScene();
        AudioManager audio = AudioManager.instance;
        music = audio != null ? audio.CurrentBG : 0;

        Keep();
        settings.TournySetup(btn: 0, forceNewGame: true);   // teams, colours and hammer, as for the first game
        Active = true;
        if (view != null) view.Show(false);

        homeObjects.Clear();
        homeRoots.Clear();
        foreach (var root in home.GetRootGameObjects())
        {
            homeRoots.Add(root);
            if (!root.activeSelf) continue;
            homeObjects.Add(root);
            root.SetActive(false);
        }
        SceneManager.LoadSceneAsync(Sheet, LoadSceneMode.Additive);
    }

    /// <summary>The practice is over: back to the home screen.</summary>
    public static void Finish()
    {
        if (!Active || instance == null) return;
        PracticeStones.Done();
        Scene sheet = SceneManager.GetSceneByName(Sheet);
        SceneManager.SetActiveScene(instance.home);
        SceneManager.UnloadSceneAsync(sheet).completed += _ => instance.Return();
    }

    void Return()
    {
        if (!Active) return;
        // anything the sheet made while the home screen was still in front goes with it
        foreach (var root in home.GetRootGameObjects())
            if (!homeRoots.Contains(root)) Destroy(root);
        PutBack();
        Time.timeScale = 1f;
        AudioManager audio = AudioManager.instance;
        if (audio != null)
        {
            audio.Stop("Ambience");
            audio.PlayBG(music);
        }
        foreach (var root in homeObjects)
            if (root != null) root.SetActive(true);
        Active = false;
    }

    void Loaded(Scene scene, LoadSceneMode mode)
    {
        if (!Active) return;
        if (mode == LoadSceneMode.Additive)
        {
            if (scene.name == Sheet) SceneManager.SetActiveScene(scene);
            return;
        }
        // left through the menu: both screens are gone
        PutBack();
        Active = false;
    }

    void Keep()
    {
        kept = new Dictionary<FieldInfo, object>();
        foreach (var field in typeof(GameSettingsPersist).GetFields(
            BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly))
        {
            object value = field.GetValue(settings);
            kept[field] = value is System.Array array ? array.Clone() : value;   // the match writes into some of these
        }
    }

    void PutBack()
    {
        if (settings == null || kept == null) return;
        foreach (var pair in kept) pair.Key.SetValue(settings, pair.Value);
        kept = null;
    }
}

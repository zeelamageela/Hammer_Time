using System.Collections;
using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// A testing shortcut: press S on an event screen to simulate the rest of the event and stop on its results. It presses
/// the screen's own Sim and Continue buttons, so everything is recorded as if clicked by hand. Editor and development
/// builds only.
/// </summary>
public class EventSimulator : MonoBehaviour
{
    public const KeyCode Key = KeyCode.S;

    const float Pause = 0.4f;       // between presses, for the screen to catch up
    const int Patience = 8;         // pauses with nothing to press before giving up
    const int MostPresses = 60;

    public static bool Running { get; private set; }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Install()
    {
        Running = false;
        if (!Application.isEditor && !Debug.isDebugBuild) return;
        var holder = new GameObject("EventSimulator");
        DontDestroyOnLoad(holder);
        holder.AddComponent<EventSimulator>();
    }

    static bool OnEventScreen => SceneManager.GetActiveScene().name.StartsWith("Tourny_Home");

    void Update()
    {
        if (Input.GetKeyDown(Key)) Simulate();
    }

    public void Simulate()
    {
        if (!Running && OnEventScreen) StartCoroutine(Run());
    }

    /// <summary>The button on screen wired to a method, if it can be pressed.</summary>
    static Button Showing(string method) =>
        FindObjectsByType<Button>().FirstOrDefault(b => b.isActiveAndEnabled && b.interactable &&
            Enumerable.Range(0, b.onClick.GetPersistentEventCount()).Any(i => b.onClick.GetPersistentMethodName(i) == method));

    IEnumerator Run()
    {
        Running = true;
        int idle = 0, presses = 0;
        while (OnEventScreen && presses < MostPresses && idle < Patience)
        {
            var manager = FindAnyObjectByType<TournyManager>();
            if (manager != null && manager.isStandingsReady)
            {
                if (Showing("TournyComplete") != null) break;       // the results: leaving them is the player's click
                var press = Showing("set_enabled") ?? Showing("OnSim");     // on to the playoffs, or sim what is next
                if (press != null)
                {
                    press.onClick.Invoke();
                    presses++;
                    idle = -1;
                }
                else if (Showing("PlayDraw") != null)
                {
                    // a game to play and no Sim button (the first week hides it): sim it all the same
                    var knockout = FindAnyObjectByType<PlayoffManager_SingleK>();
                    if (knockout != null && knockout.isActiveAndEnabled) knockout.OnSim();
                    else manager.OnSim();
                    presses++;
                    idle = -1;
                }
            }
            idle++;
            yield return new WaitForSecondsRealtime(Pause);
        }
        Running = false;
    }
}

using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// One-off: turns the events written out inside the Arena_Selector scene into event assets (Assets/Events), and fills
/// the schedule with them. Run it with Arena_Selector open, then save the scene.
/// </summary>
public static class SeasonCalendarBuilder
{
    const string Folder = "Assets/Events";

    [MenuItem("Hammer Time/Move Events To Assets")]
    static void Move()
    {
        var selector = Object.FindFirstObjectByType<TournySelector>(FindObjectsInactive.Include);
        if (selector == null)
        {
            EditorUtility.DisplayDialog("Events", "Open the Arena_Selector scene first.", "OK");
            return;
        }
        if (selector.calendar == null || selector.calendar.Length == 0)
        {
            EditorUtility.DisplayDialog("Events", "There is no old calendar in this scene to move.", "OK");
            return;
        }
        if (selector.schedule != null && selector.schedule.Length > 0 &&
            !EditorUtility.DisplayDialog("Events", "A schedule already exists. Moving again replaces it.", "Replace", "Cancel"))
            return;

        Undo.RecordObject(selector, "Move Events To Assets");
        selector.schedule = selector.calendar.Select(Plan).ToArray();
        for (int i = 0; i < selector.schedule.Length; i++) selector.schedule[i].Retitle(i + 1);
        selector.calendar = new SeasonWeek[0];
        EditorUtility.SetDirty(selector);
        AssetDatabase.SaveAssets();
        EditorSceneManager.MarkSceneDirty(selector.gameObject.scene);
        Selection.activeObject = selector.gameObject;
        Debug.Log("[Events] Moved " + selector.schedule.Length + " weeks into Assets/Events. Save the scene.");
    }

    static WeekPlan Plan(SeasonWeek w) => new WeekPlan
    {
        title = w.title,
        clubNight = w.clubNight,
        left = AssetFor(w.left),
        middle = AssetFor(w.middle),
        right = AssetFor(w.right),
    };

    static TournyAsset AssetFor(Tourny t)
    {
        if (!SeasonCalendar.Scheduled(t)) return null;
        string kind = t.championship ? "Championships" : t.tour ? "Tour" : t.qualifier ? "Qualifiers" : "Open";
        string dir = Folder + "/" + kind;
        Directory.CreateDirectory(dir);
        string path = dir + "/" + Safe(t.name) + " (" + t.id + ").asset";

        var asset = AssetDatabase.LoadAssetAtPath<TournyAsset>(path);
        if (asset == null)
        {
            asset = ScriptableObject.CreateInstance<TournyAsset>();
            AssetDatabase.CreateAsset(asset, path);
        }
        asset.tourny = t.Copy();
        asset.tourny.complete = false;
        asset.tourny.trophyWon = false;
        EditorUtility.SetDirty(asset);
        return asset;
    }

    static string Safe(string name) =>
        new string(name.Select(c => Path.GetInvalidFileNameChars().Contains(c) ? '-' : c).ToArray());
}

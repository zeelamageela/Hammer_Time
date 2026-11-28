using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// One-off: turns the old separate event lists on TournySelector into the week-by-week calendar. Run it with
/// Arena_Selector open, then save the scene.
/// </summary>
public static class SeasonCalendarBuilder
{
    [MenuItem("Hammer Time/Build Week Calendar")]
    static void Build()
    {
        var selector = Object.FindFirstObjectByType<TournySelector>(FindObjectsInactive.Include);
        if (selector == null)
        {
            EditorUtility.DisplayDialog("Week Calendar", "Open the Arena_Selector scene first.", "OK");
            return;
        }
        if (selector.calendar != null && selector.calendar.Length > 0 &&
            !EditorUtility.DisplayDialog("Week Calendar",
                "A calendar already exists. Rebuilding replaces it, and any changes made in it, with the old lists.",
                "Rebuild", "Cancel"))
            return;

        Undo.RecordObject(selector, "Build Week Calendar");
        // the old money-list "World Championship" is the Players' Championship; the new World is the national champions'
        if (selector.provChampionship != null) selector.provChampionship.name = "The Players' Championship";
        selector.calendar = SeasonCalendar.Build(selector.tournies, selector.tour, selector.provQual,
            selector.clubChampionship, selector.lateClubChampionship, selector.nationalChampionship,
            selector.tourChampionship, selector.provChampionship, selector.worldChampionship);
        EditorUtility.SetDirty(selector);
        EditorSceneManager.MarkSceneDirty(selector.gameObject.scene);
        Selection.activeObject = selector.gameObject;
        Debug.Log("[Week Calendar] Built " + selector.calendar.Length + " weeks on TournySelector. Save the scene.");
    }
}

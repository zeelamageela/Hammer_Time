using UnityEngine;

/// <summary>An event kept as an asset (Create > Hammer Time > Event), so the season can be laid out by dragging events into slots.</summary>
[CreateAssetMenu(menuName = "Hammer Time/Event", fileName = "New Event")]
public class TournyAsset : ScriptableObject
{
    public Tourny tourny = new Tourny();
}

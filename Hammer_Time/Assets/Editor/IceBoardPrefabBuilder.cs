using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Makes the Ice Board prefab (Assets/Resources/Ice Board.prefab) the first time. After that the prefab is yours to edit:
/// this refuses to overwrite it, so delete the prefab first if you want it rebuilt from scratch.
/// </summary>
public static class IceBoardPrefabBuilder
{
    const string Path = "Assets/Resources/Ice Board.prefab";
    static readonly Color Back = new Color(0.07f, 0.1f, 0.17f, 1f);
    static readonly Color ButtonColour = new Color(0.16f, 0.28f, 0.44f, 1f);
    static readonly Color Ink = new Color(0.95f, 0.91f, 0.87f, 1f);

    [MenuItem("Hammer Time/Create Ice Board Prefab")]
    public static void Create()
    {
        if (AssetDatabase.LoadAssetAtPath<GameObject>(Path) != null)
        {
            Debug.Log("The Ice Board prefab already exists; edit it at " + Path + " (delete it first to rebuild).");
            return;
        }

        var panel = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/MinimalUI/Panel_solid.png");
        var timing = Resources.Load<TimingPanel>(TimingPanel.ResourceName);
        TMP_FontAsset font = timing != null && timing.weightName != null ? timing.weightName.font : null;

        var root = new GameObject("Ice Board", typeof(RectTransform));
        var rootRect = (RectTransform)root.transform;
        rootRect.anchorMin = Vector2.zero;
        rootRect.anchorMax = Vector2.one;
        rootRect.offsetMin = rootRect.offsetMax = Vector2.zero;
        var view = root.AddComponent<IceBoardView>();

        // high on the screen, so the house and the rock stay in view below it
        view.card = Box(rootRect, "Card", new Vector2(0f, 430f), new Vector2(1000f, 1020f), panel, Back);
        Words(view.card, "Title", "ICE BOARD", new Vector2(0f, 460f), new Vector2(920f, 90f), 74f, font);
        view.results = Words(view.card, "Results", "", new Vector2(0f, 255f), new Vector2(920f, 330f), 36f, font);
        view.readout = Readout(view.card, new Vector2(0f, -55f), 0.75f);
        view.read = Words(view.card, "Read", "", new Vector2(0f, -270f), new Vector2(920f, 150f), 36f, font);
        view.adjustButton = Press(view.card, "Adjust read", new Vector2(-310f, -425f), panel, font);
        view.nextButton = Press(view.card, "Next stone", new Vector2(0f, -425f), panel, font);
        view.doneButton = Press(view.card, "Done", new Vector2(310f, -425f), panel, font);

        PrefabUtility.SaveAsPrefabAsset(root, Path);
        Object.DestroyImmediate(root);
        AssetDatabase.SaveAssets();
        Debug.Log("Made " + Path + ". Edit it there; the practice ice board uses it.");
    }

    static void Place(RectTransform rect, Transform parent, Vector2 at, Vector2 size)
    {
        rect.SetParent(parent, false);
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = at;
        rect.sizeDelta = size;
    }

    static RectTransform Box(Transform parent, string name, Vector2 at, Vector2 size, Sprite sprite, Color colour)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Image));
        Place((RectTransform)go.transform, parent, at, size);
        var image = go.GetComponent<Image>();
        image.sprite = sprite;
        image.type = Image.Type.Sliced;
        image.color = colour;
        return (RectTransform)go.transform;
    }

    static TMP_Text Words(Transform parent, string name, string text, Vector2 at, Vector2 size, float fontSize, TMP_FontAsset font)
    {
        var go = new GameObject(name, typeof(RectTransform));
        Place((RectTransform)go.transform, parent, at, size);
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

    static Button Press(Transform parent, string text, Vector2 at, Sprite sprite, TMP_FontAsset font)
    {
        var box = Box(parent, text, at, new Vector2(290f, 120f), sprite, ButtonColour);
        var button = box.gameObject.AddComponent<Button>();
        button.targetGraphic = box.GetComponent<Image>();
        Words(box, "Label", text, Vector2.zero, new Vector2(270f, 100f), 60f, font);
        return button;
    }

    static IceReadout Readout(Transform parent, Vector2 at, float scale)
    {
        var source = Resources.Load<IceReadout>(IceReadout.ResourceName);
        if (source == null) return null;
        var made = (IceReadout)PrefabUtility.InstantiatePrefab(source, parent);
        var rect = (RectTransform)made.transform;
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = at;
        rect.localScale = new Vector3(scale, scale, 1f);
        return made;
    }
}

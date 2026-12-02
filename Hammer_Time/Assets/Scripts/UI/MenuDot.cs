using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// The dot on one career menu button, or beside a line on a screen (the "Menu Dot" prefab, a child of the button or the line in
/// Arena_Selector). What has been seen is kept for each career. The menu switches a button off while its screen is open, so
/// MenuDotWatcher does the looking. The dot sits just after its label, vertically centred, wherever the label's words end.
/// </summary>
[ExecuteAlways]
public class MenuDot : MonoBehaviour
{
    public MenuSection section;
    [Tooltip("What is shown and hidden. Left on in the scene so it can be styled.")]
    public GameObject dot;
    [Tooltip("The words the dot follows. Found as the parent's first child if left empty.")]
    public Text label;
    [Tooltip("Space between the last letter and the dot.")]
    public float gap = 30f;
    [Tooltip("Moves the dot from where it would sit.")]
    public Vector2 nudge = Vector2.zero;

    TournySelector selector;
    SponsorManager sponsors;
    CareerManager career;

    void Awake()
    {
        if (!Application.isPlaying) return;   // in the editor the dot stays as styled
        if (dot != null) dot.SetActive(false);
        MenuDotWatcher.Ensure();
        Place();
    }

    void Update()
    {
        if (!Application.isPlaying) Place();
    }

    /// <summary>Puts the dot after the label's last letter. (The label is centred in its button, which is where the words end.)</summary>
    public void Place()
    {
        if (label == null && transform.parent != null && transform.parent.childCount > 0)
            label = transform.parent.GetChild(0).GetComponent<Text>();
        var rect = transform as RectTransform;
        if (label == null || rect == null || string.IsNullOrEmpty(label.text)) return;

        // where the last letter ends, as drawn (the label's size shrinks to fit its button, so its width is measured, not guessed)
        if (label.isActiveAndEnabled) label.Rebuild(CanvasUpdate.PreRender);   // as it is now, not as it was before the layout moved
        var drawn = label.cachedTextGenerator;
        float end = float.NegativeInfinity;
        for (int i = 0; i < drawn.vertexCount; i++) end = Mathf.Max(end, drawn.verts[i].position.x);
        float unit = 1f / label.pixelsPerUnit;
        if (float.IsNegativeInfinity(end))   // not drawn yet: the words are centred, so half their size on from the middle
        {
            var settings = label.GetGenerationSettings(label.rectTransform.rect.size);
            end = label.rectTransform.rect.center.x / unit + label.cachedTextGeneratorForLayout.GetPreferredWidth(label.text, settings) * 0.5f;
        }
        var button = (RectTransform)rect.parent;
        Vector3 edge = button.InverseTransformPoint(label.rectTransform.TransformPoint(new Vector3(end * unit, label.rectTransform.rect.center.y, 0f)));
        edge -= (Vector3)button.rect.center;   // from the button's middle, which is where the dot is anchored
        float x = edge.x + gap + rect.rect.width * 0.5f;
        float y = edge.y;
        rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = new Vector2(x, y) + nudge;
    }

    public void Look()
    {
        Place();   // the words may have been drawn, or changed, since the last look
        if (career == null) career = FindFirstObjectByType<CareerManager>();
        if (selector == null) selector = FindFirstObjectByType<TournySelector>();
        if (career == null || selector == null) { Show(false); return; }

        List<string> keys = Keys();
        if (keys == null) { Show(false); return; }   // the screen is not set up yet
        if (section == MenuSection.SkipSkills) { Show(keys.Count > 0); return; }   // stays until the points are spent

        string store = "MenuDots_" + career.IceSeed + "_" + section;
        var seen = new HashSet<string>(PlayerPrefs.GetString(store, "").Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries));
        bool changed = MenuDotRules.Forget(seen, keys);
        GameObject panel = Panel();
        if (panel != null && panel.activeInHierarchy)
            foreach (string key in keys) changed |= seen.Add(key);
        if (changed) PlayerPrefs.SetString(store, string.Join(",", seen));

        Show(MenuDotRules.AnyNew(keys, seen));
    }

    void Show(bool on)
    {
        if (dot != null && dot.activeSelf != on) dot.SetActive(on);
    }

    GameObject Panel()
    {
        switch (section)
        {
            case MenuSection.Gear: return selector.playerMenu;
            case MenuSection.Team: return selector.teamPanel;
            case MenuSection.Sponsors: return selector.powerUpPanel;
            default: return selector.trainingManager != null ? selector.trainingManager.panel : null;
        }
    }

    List<string> Keys()
    {
        switch (section)
        {
            case MenuSection.Gear: return GearKeys();
            case MenuSection.Team: return TeamKeys();
            case MenuSection.Sponsors: return SponsorKeys();
            case MenuSection.SkipSkills: return SkillKeys();
            default: return MenuDotRules.Training(career.trainingLevels, career.level, career.cash);
        }
    }

    /// <summary>Skill points waiting to be spent on the skip (the Team screen's Skip line).</summary>
    int SkillPoints()
    {
        var xp = FindFirstObjectByType<XPManager>(FindObjectsInactive.Include);
        return xp != null ? xp.skillPoints : career.skillPoints;
    }

    List<string> SkillKeys()
    {
        var keys = new List<string>();
        if (SkillPoints() > 0) keys.Add("skills");
        return keys;
    }

    /// <summary>Items on sale that beat what is equipped and can be paid for.</summary>
    List<string> GearKeys()
    {
        EquipmentManager shop = selector.em;
        if (shop == null || shop.activeEquip == null || shop.activeEquip.Length < 4 || shop.forSaleUIs == null) return null;
        var stock = new[] { shop.handles, shop.heads, shop.footwear, shop.apparel };   // the order of the equipped slots
        var keys = new List<string>();
        for (int slot = 0; slot < stock.Length; slot++)
        {
            if (stock[slot] == null) return null;
            int listed = 0, best = 0;
            foreach (var item in stock[slot])
            {
                if (item == null || item.owned) continue;
                if (listed++ >= shop.forSaleUIs.Length) break;   // the buy screen shows only the first few
                if (item.cost <= career.cash) best = Mathf.Max(best, Points(item));
            }
            MenuDotRules.Gear(keys, slot, Points(shop.activeEquip[slot]), best);
        }
        return keys;
    }

    static int Points(Equipment item)
    {
        int sum = 0;
        if (item != null && item.stats != null)
            foreach (int stat in item.stats) sum += stat;
        return sum;
    }

    /// <summary>Free agents who are better than someone on the team and can be paid for in that place.</summary>
    List<string> TeamKeys()
    {
        TeamMenu menu = selector.teamMenu;
        Player[] team = career.activePlayers;
        if (menu == null || menu.freeAgents == null || menu.pm == null || team == null || team.Length < 3) return null;
        var costs = new float[3];
        for (int i = 0; i < costs.Length; i++)
        {
            if (team[i] == null) return null;
            costs[i] = team[i].cost;
        }
        var keys = new List<string>();
        foreach (var agent in menu.freeAgents)
        {
            if (agent == null || string.IsNullOrEmpty(agent.name)) continue;
            for (int i = 0; i < costs.Length; i++)
            {
                if (agent.id == team[i].id || Points(agent) <= Points(team[i])) continue;
                if (!MenuDotRules.CanHire(career.cash, menu.pm.costPerWeek, costs, i, agent.cost)) continue;
                keys.Add("agent" + agent.id);
                break;
            }
        }
        int points = SkillPoints();
        if (points > 0) keys.Add("points" + points);   // more points than last seen
        return keys;
    }

    static int Points(Player p)
    {
        return p.weight + p.finesse + p.aim + p.sweepStrength + p.sweepEnduro + p.sweepCohesion;
    }

    /// <summary>Sponsors who can be signed, and contracts that have run out.</summary>
    List<string> SponsorKeys()
    {
        if (sponsors == null) sponsors = FindFirstObjectByType<SponsorManager>(FindObjectsInactive.Include);
        if (sponsors == null || sponsors.availSponsorCards == null || sponsors.activeCards == null || sponsors.activeIdList == null)
            return null;
        var keys = new List<string>();
        foreach (var card in sponsors.availSponsorCards)
            if (card != null && card.id != 99 && card.cost > 0) keys.Add("sponsor" + card.id);
        if (keys.Count == 0) return keys;
        for (int i = 0; i < sponsors.activeCards.Length && i < sponsors.activeIdList.Length; i++)
        {
            var card = sponsors.activeCards[i];
            if (card != null && card.id == 99 && sponsors.activeIdList[i] != 99)
                keys.Add(MenuDotRules.PassingPrefix + i + ":" + sponsors.activeIdList[i]);
        }
        return keys;
    }
}

/// <summary>Has every menu dot look a few times a second, those on switched-off buttons too. Made by the first dot.</summary>
public class MenuDotWatcher : MonoBehaviour
{
    const float LookEvery = 0.25f;

    static MenuDotWatcher instance;
    float nextLook;

    public static void Ensure()
    {
        if (instance == null) instance = new GameObject("Menu Dot Watcher").AddComponent<MenuDotWatcher>();
    }

    void Update()
    {
        if (Time.unscaledTime < nextLook) return;
        nextLook = Time.unscaledTime + LookEvery;
        foreach (var dot in FindObjectsByType<MenuDot>(FindObjectsInactive.Include)) dot.Look();
    }
}

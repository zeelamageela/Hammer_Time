using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using TigerForge;
using MoreMountains.Tools;
using UnityEngine.UIElements;
using Button = UnityEngine.UI.Button;
using Image = UnityEngine.UI.Image;
using Lofelt.NiceVibrations;
using System;

public class TournySelector : MonoBehaviour
{
    CareerManager cm;
    public XPManager xpm;
    public EquipmentManager em;
    [Header("Dialogue")]
    public Canvas dialogueCanvas;
    public GameObject dialogueGO;
    public DialogueData dialogueData;
    public DialogueTrigger coachGreen;

    public string mode;

    public Sprite buttonOutline_pressed;
    public Sprite buttonFilled_pressed;
    public Sprite buttonOutline;
    public Sprite buttonFilled;

    public Text weekText;
    public Text teamNameText;
    public Text teamNameAlertText;
    public Text earningsText;
    public Text recordText;

    public Scrollbar hScroll;
    bool drag;

    public Button[] menuButtons;
    public Button backButton;
    public Color btnWht;
    public Color btnBlk;

    public Text XPText;

    public GameObject playButton;
    [Header("Events")]
    [Tooltip("The season week by week: drag events (Create > Hammer Time > Event) into the slots.")]
    public WeekPlan[] schedule;
    // what the game plays: copies of the scheduled events (or, in scenes not yet moved to events, the old inline calendar)
    [HideInInspector] public SeasonWeek[] calendar;
    [Tooltip("Club night looks and fees, taking turns.")]
    public Tourny[] locals;

    // Read from the calendar when the scene starts (see ReadCalendar). Hidden: edit the calendar instead.
    [HideInInspector] public Tourny[] tournies;
    [HideInInspector] public Tourny[] tourQual;
    [HideInInspector] public Tourny[] tour;
    [HideInInspector] public Tourny[] provQual;
    [HideInInspector] public Tourny[] majors;
    [HideInInspector] public Tourny[] singleKOs;
    [HideInInspector] public Tourny tourChampionship;
    [HideInInspector] public Tourny provChampionship;   // the Players' Championship

    // not offered by the game yet
    [HideInInspector] public Tourny clubChampionship = new Tourny { name = "The Club Championship", id = 102, teams = 4, championship = true };
    [HideInInspector] public Tourny lateClubChampionship = new Tourny { name = "Late Season Club Championship", id = 103, teams = 4, championship = true };
    [HideInInspector] public Tourny nationalChampionship = new Tourny { name = "The National Championship", id = 104, teams = 12, championship = true };
    [HideInInspector] public Tourny worldChampionship = new Tourny { name = "The World Championship", id = 105, teams = 14, championship = true };

    void OnValidate()
    {
        if (schedule != null)
            for (int i = 0; i < schedule.Length; i++) schedule[i]?.Retitle(i + 1);
    }

    void Awake()
    {
        ReadCalendar();
        if (roundupCard != null) roundupCard.Close();   // it may be left showing in the scene
    }

    /// <summary>Fills the event lists from the calendar. Without a calendar the lists saved in the scene are used.</summary>
    void ReadCalendar()
    {
        if (schedule != null && schedule.Length > 0) calendar = SeasonCalendar.FromPlans(schedule);
        if (calendar == null || calendar.Length == 0) return;
        tournies = SeasonCalendar.Regular(calendar);
        tour = SeasonCalendar.Tour(calendar);
        provQual = SeasonCalendar.Qualifiers(calendar);
        singleKOs = System.Array.FindAll(tournies, t => t.ko1);
        tourChampionship = SeasonCalendar.Championship(calendar, SeasonCalendar.TourChampionshipId) ?? tourChampionship;
        provChampionship = SeasonCalendar.Championship(calendar, SeasonCalendar.PlayersChampionshipId) ?? provChampionship;
    }

    public Tourny[] panel1Tournies;
    public Tourny[] panel2Tournies;

    public Tourny[] activeTournies;
    public GameObject[] panelGOs;

    public Tourny emptyTourny;
    public Tourny currentTourny;

    public Color[] green;
    public Color[] dimmed;
    public Color[] yellow;
    public Color[] purple;

    public TournyPanel[] panels;

    public GameObject quitButton;
    public GameObject mainMenuGO;
    public GameObject tournyScrollGO;
    public GameObject playerMenu;
    public GameObject xpWindow;
    public GameObject profPanelGO;
    public ProfilePanel profPanel;
    public GameObject teamPanel;
    public TeamMenu teamMenu;
    public GameObject powerUpPanel;
    public GameObject skillbars;
    public GameObject options;

    public ProvStandings provStandings;
    public TrainingManager trainingManager;   // the Training screen (replaces the Standings screen on the hub menu)
    public TourStandings tourStandings;
    int week;

    public int menuBut_Select;
    public bool provQualDialogue;
    bool tourQualDialogue;
    EasyFileSave myFile;
    public bool teamPaid;

    private bool isFirstRun = true; // Add this field to track the first run 
    private int lastExpandedIndex = -1;
    List<Tourny> pendingMarked;    // events consumed by the last PlayTourny, so Back can undo exactly those

    private void Start()
    {
        cm = FindFirstObjectByType<CareerManager>();
        //if (cm.inProgress)
        //cm.LoadCareer();
        teamNameText.text = cm.playerName + " " + cm.teamName;
        //recordText.text = cm.record.x.ToString() + "-" + cm.record.y.ToString();
        //earningsText.text = "$" + cm.earnings.ToString();
        //XPText.text = cm.xp.ToString() + "/" + cm.totalXp.ToString();

        //Profile(true);
        SetUp();
        teamPaid = false;
    }

    public void SetUp()
    {

        GameSettingsPersist gsp = FindFirstObjectByType<GameSettingsPersist>();
        SponsorManager pm = FindFirstObjectByType<SponsorManager>();

        GameLog.Info("TSel cm.week is " + cm.week);
        GameLog.Info($"[TournySelector] SetUp() - Checking tournament arrays BEFORE any loading:");
        
        // DEBUG: Check initial state of tournament arrays
        if (tournies != null)
        {
            for (int i = 0; i < tournies.Length; i++)
            {
                if (tournies[i] != null)
                {
                    GameLog.Info($"  tournies[{i}] '{tournies[i].name}' (ID {tournies[i].id}): complete={tournies[i].complete}, trophyWon={tournies[i].trophyWon}");
                }
            }
        }

        if (cm.week == 0)
        {
            // CRITICAL FIX: Starting new career - clear all tournament completion flags
            GameLog.Info("[TournySelector] New career (week 0) - clearing all completion flags");
            ClearAllCompletionFlags();
            
            // Then set up new season
            GameLog.Info("[TournySelector] New career (week 0) - calling NewSeason()");
            cm.NewSeason();
        }
        else
        {
            // CRITICAL FIX: Pass 'this' to LoadCareer so it can set tournament completion status
            // BEFORE SetActiveTournies() is called
            GameLog.Info("[TournySelector] Existing career (week > 0) - calling LoadCareer()");
            cm.LoadCareer(tSel: this);
            
            // CRITICAL FIX: Apply any pending completion data that was stored during load
            // This handles the case where LoadCareer() was called from CareerSettings (before TournySelector existed)
            // If the save was created before teams were included in the JSON format,
            // teams will be an empty array. Rebuild from pool so tournaments can proceed.
            if (cm.teams == null || cm.teams.Length == 0)
            {
                Debug.LogWarning("[TournySelector] Teams missing from save — rebuilding from team pool");
                cm.RebuildTeamsFromPool();
            }

            GameLog.Info("[TournySelector] Calling ApplyPendingCompletionData() to sync any stored completion IDs");
            cm.ApplyPendingCompletionData(this);
            GameLog.Info("[TournySelector] ApplyPendingCompletionData() returned - verifying CM arrays and pending state");
            
            // CRITICAL FIX: After loading, sync completion status from CareerManager arrays
            // This handles the case where we just returned from a tournament
            // and TournySelector was recreated (fresh ScriptableObjects)
            SyncCompletionFromCareerManager();
            
            GameLog.Info($"[TournySelector] SetUp() - Checking tournament arrays AFTER loading/syncing:");

            // DEBUG: Check state after loading
            if (tournies != null)
            {
                for (int i = 0; i < tournies.Length; i++)
                {
                    if (tournies[i] != null)
                    {
                        GameLog.Info($"  tournies[{i}] '{tournies[i].name}' (ID {tournies[i].id}): complete={tournies[i].complete}, trophyWon={tournies[i].trophyWon}");
                    }
                }
            }
        }

        // Safety: ensure any pending completion data gets applied again before UI builds
        GameLog.Info("[TournySelector] Final sync before opening team menu: invoking ApplyPendingCompletionData() as safety");
        cm.ApplyPendingCompletionData(this);
        teamMenu.TeamMenuOpen();
        pm.SetUp();

        em.SetInventory();

        //provStandings.SetUp();
        //Debug.Log("Skill Points are " + xpm.skillPoints);

        SetActiveTournies();
    }

    /// <summary>
    /// Syncs tournament completion status from CareerManager arrays to TournySelector arrays
    /// This is needed when TournySelector is recreated after a tournament
    /// </summary>
    private void SyncCompletionFromCareerManager()
    {
        GameLog.Info("[TournySelector] Syncing completion status from CareerManager arrays...");
        
        // Sync regular tournaments
        if (cm.tournies != null && tournies != null)
        {
            for (int i = 0; i < cm.tournies.Length && i < tournies.Length; i++)
            {
                if (cm.tournies[i] != null && tournies[i] != null && cm.tournies[i].id == tournies[i].id)
                {
                    tournies[i].complete = cm.tournies[i].complete;
                    tournies[i].trophyWon = cm.tournies[i].trophyWon;
                    if (cm.tournies[i].complete)
                        GameLog.Info($"  ? Synced tournies[{i}] '{tournies[i].name}' - complete");
                }
            }
        }
        
        // Sync tour tournaments
        if (cm.tour != null && tour != null)
        {
            for (int i = 0; i < cm.tour.Length && i < tour.Length; i++)
            {
                if (cm.tour[i] != null && tour[i] != null && cm.tour[i].id == tour[i].id)
                {
                    tour[i].complete = cm.tour[i].complete;
                    tour[i].trophyWon = cm.tour[i].trophyWon;
                    if (cm.tour[i].complete)
                        GameLog.Info($"  ? Synced tour[{i}] '{tour[i].name}' - complete");
                }
            }
        }
        
        // Sync provincial qualifiers
        if (cm.prov != null && provQual != null)
        {
            for (int i = 0; i < cm.prov.Length && i < provQual.Length; i++)
            {
                if (cm.prov[i] != null && provQual[i] != null && cm.prov[i].id == provQual[i].id)
                {
                    provQual[i].complete = cm.prov[i].complete;
                    provQual[i].trophyWon = cm.prov[i].trophyWon;
                    if (cm.prov[i].complete)
                        GameLog.Info($"  ? Synced provQual[{i}] '{provQual[i].name}' - complete");
                }
            }
        }
        
        // Sync championships
        if (cm.champ != null && cm.champ.Length >= 2)
        {
            if (cm.champ[0] != null && tourChampionship != null)
            {
                tourChampionship.complete = cm.champ[0].complete;
                tourChampionship.trophyWon = cm.champ[0].trophyWon;
                if (cm.champ[0].complete)
                    GameLog.Info($"  ? Synced tourChampionship - complete");
            }
            if (cm.champ[1] != null && provChampionship != null)
            {
                provChampionship.complete = cm.champ[1].complete;
                provChampionship.trophyWon = cm.champ[1].trophyWon;
                if (cm.champ[1].complete)
                    GameLog.Info($"  ? Synced provChampionship - complete");
            }
        }
        
        GameLog.Info("[TournySelector] ? Completion sync complete");
    }
    
    /// <summary>
    /// Clears all tournament completion flags for a new career/season
    /// Call this when starting a brand new career to reset all tournaments
    /// </summary>
    public void ClearAllCompletionFlags()
    {
        GameLog.Info("[TournySelector] Clearing ALL tournament completion flags for new career...");
        
        int clearedCount = 0;
        
        // Clear regular tournaments
        if (tournies != null)
        {
            for (int i = 0; i < tournies.Length; i++)
            {
                if (tournies[i] != null)
                {
                    tournies[i].complete = false;
                    tournies[i].trophyWon = false;
                    clearedCount++;
                }
            }
        }
        
        // Clear tour tournaments
        if (tour != null)
        {
            for (int i = 0; i < tour.Length; i++)
            {
                if (tour[i] != null)
                {
                    tour[i].complete = false;
                    tour[i].trophyWon = false;
                    clearedCount++;
                }
            }
        }
        
        // Clear provincial qualifiers
        if (provQual != null)
        {
            for (int i = 0; i < provQual.Length; i++)
            {
                if (provQual[i] != null)
                {
                    provQual[i].complete = false;
                    provQual[i].trophyWon = false;
                    clearedCount++;
                }
            }
        }
        
        // Clear tour qualifiers
        if (tourQual != null)
        {
            for (int i = 0; i < tourQual.Length; i++)
            {
                if (tourQual[i] != null)
                {
                    tourQual[i].complete = false;
                    tourQual[i].trophyWon = false;
                    clearedCount++;
                }
            }
        }
        
        // Clear championships
        if (tourChampionship != null)
        {
            tourChampionship.complete = false;
            tourChampionship.trophyWon = false;
            clearedCount++;
        }
        
        if (provChampionship != null)
        {
            provChampionship.complete = false;
            provChampionship.trophyWon = false;
            clearedCount++;
        }
        
        // Clear majors
        if (majors != null)
        {
            for (int i = 0; i < majors.Length; i++)
            {
                if (majors[i] != null)
                {
                    majors[i].complete = false;
                    majors[i].trophyWon = false;
                    clearedCount++;
                }
            }
        }
        
        // Clear single KOs
        if (singleKOs != null)
        {
            for (int i = 0; i < singleKOs.Length; i++)
            {
                if (singleKOs[i] != null)
                {
                    singleKOs[i].complete = false;
                    singleKOs[i].trophyWon = false;
                    clearedCount++;
                }
            }
        }
        
        GameLog.Info($"[TournySelector] ? Cleared {clearedCount} tournament completion flags");
    }

    IEnumerator WaitForDialogue()
    {
        yield return new WaitUntil(() => dialogueGO.activeSelf == false);
        teamMenu.TeamMenuOpen();
        Expand(menuButtons[2]);
        if (cm.provQual)
        {
            if (!cm.qualDialogue[2] | !cm.qualDialogue[3])
            {
                dialogueGO.SetActive(true);
                if (cm.week < 10)
                {
                    coachGreen.TriggerDialogue("Qualifiers", 3);
                }
                else
                {
                    coachGreen.TriggerDialogue("Qualifiers", 2);
                }
                cm.qualDialogue[3] = true;
                cm.qualDialogue[2] = true;
            }
        }
    }

    // Update is called once per frame
    public void Update()
    {
        if (Input.GetMouseButtonDown(0))
        {
            drag = true;
            if (Input.GetMouseButtonUp(0))
                drag = false;
        }

        if (Input.GetMouseButtonUp(0) && drag)
            drag = false;

        //Debug.Log("drag = " + drag);
        if (!drag)
        {
            if (hScroll.value < 0.25f)
            {
                hScroll.value = Mathf.Lerp(hScroll.value, 0, 2 * Time.deltaTime);
            }
            if (hScroll.value >= 0.25f && hScroll.value < 0.75f)
            {
                hScroll.value = Mathf.Lerp(hScroll.value, 0.5f, 2 * Time.deltaTime);
            }
            if (hScroll.value >= 0.75f)
            {
                hScroll.value = Mathf.Lerp(hScroll.value, 1, 2 * Time.deltaTime);
            }
        }

        //if (cm.week > 3 & xpm.skillPoints > 0)
        //{
        //    teamNameText.gameObject.SetActive(false);
        //    teamNameAlertText.text = teamNameText.text;
        //    teamNameAlertText.gameObject.SetActive(true);
        //}
        //else
        //{
        //    teamNameText.gameObject.SetActive(true);
        //    teamNameAlertText.gameObject.SetActive(false);
        //}
    }

    void Shuffle(Tourny[] a = null, int[] b = null)
    {
        if (a != null)
        {
            // Loops through array
            for (int i = a.Length - 1; i > 0; i--)
            {
                // Randomize a number between 0 and i (so that the range decreases each time)
                int rnd = UnityEngine.Random.Range(0, i);

                // Save the value of the current i, otherwise it'll overwrite when we swap the values
                Tourny temp = a[i];

                // Swap the new and old values
                a[i] = a[rnd];
                a[rnd] = temp;
            }
        }

        if (b != null)
        {
            // Loops through array
            for (int i = b.Length - 1; i > 0; i--)
            {
                // Randomize a number between 0 and i (so that the range decreases each time)
                int rnd = UnityEngine.Random.Range(0, i);

                // Save the value of the current i, otherwise it'll overwrite when we swap the values
                int temp = b[i];

                // Swap the new and old values
                b[i] = b[rnd];
                b[rnd] = temp;
            }
        }
    }

    // Careers with a built league follow the calendar. Older careers, and the debug circuit modes, keep the old schedule.
    bool FollowsCalendar()
    {
        if (calendar == null || calendar.Length == 0 || cm.teams == null) return false;
        if (mode == "tour" || mode == "singleKO" || mode == "tournies" || mode == "provQual") return false;
        return System.Array.Exists(cm.teams, t => t != null && !string.IsNullOrEmpty(t.country));
    }

    /// <summary>This week's three events from the calendar, or the end of the season after the last week.</summary>
    void OfferCalendarWeek(int select, StorylineManager slm)
    {
        if (cm.week <= 6 && slm != null) slm.FirstFiveTrigger();

        for (int i = 0; i < 3; i++)
            activeTournies[i] = emptyTourny;

        if (cm.week > calendar.Length)
        {
            bool playedPlayers = provChampionship != null && provChampionship.complete;
            BeginEnding(SeasonEnding(EndingPicker.Qualification(cm.provQual, cm.tourQual, playedPlayers)));
            return;
        }

        SeasonWeek week = calendar[Mathf.Max(cm.week, 1) - 1];

        Championships.Season season = SeasonSoFar();
        System.Func<float> random = () => UnityEngine.Random.value;

        // the rest of the world plays the weeks that have gone by
        for (int w = 1; w < cm.week; w++)
        {
            if (season.book.Played(w)) continue;
            Tourny night = locals != null && locals.Length > 0 ? locals[ClubNight.Pick(w, locals.Length)] : null;
            LeagueWeek.Run(season, w, calendar[w - 1], night, random);
            cm.RefreshTour();             // a qualifier may have changed who is on tour
            season.tourTeams = cm.tourTeams;
        }

        // championships due this week: draw the fields (National before Late Season, which leaves its teams out) and
        // play out the ones the player is not in
        var due = new List<Tourny>();
        foreach (var slot in week.Slots)
            if (SeasonCalendar.Scheduled(slot) && slot.championship) due.Add(slot);
        due.Sort((a, b) => (a.id == Championships.LateClub).CompareTo(b.id == Championships.LateClub));

        bool PlayerIn(int id) => season.book.Champion(id) < 0 && Championships.Field(season, id).Contains(cm.playerTeamIndex);
        bool playing = false;
        foreach (var t in due)
        {
            if (PlayerIn(t.id))
            {
                playing = true;
                if (t.id == Championships.Tour) cm.tourQual = true;
            }
            else if (season.book.Champion(t.id) < 0)
            {
                Championships.Simulate(season, t, random, cm.week);
                cm.RebuildRankLists();
            }
        }

        Tourny[] offered = SeasonCalendar.Offer(week, cm.provQual, PlayerIn);
        bool nothing = true;
        for (int i = 0; i < 3; i++)
        {
            Tourny slot = week.Slots[i];
            if (offered[i] == null) continue;
            activeTournies[i] = offered[i];
            nothing = false;
        }

        // club night weeks have one unless the player has a championship that week; and a week with nothing to enter,
        // or nothing the player can pay for, still needs something to play, so the season can move on
        bool broke = !TournyFees.AnyAffordable(activeTournies, emptyTourny, cm.costPerWeek, cm.cash);
        if (((week.clubNight && !playing) || nothing || broke) && locals != null && locals.Length > 0)
        {
            int slot = activeTournies[0] == emptyTourny ? 0
                     : ClubNight.Slot(false, activeTournies[1] == emptyTourny, activeTournies[2] == emptyTourny);
            activeTournies[slot] = locals[select];
        }

        Debug.Log("[Ending] week " + cm.week + " offer check: cash " + cm.cash + ", weekly cost " + cm.costPerWeek + ", offered " + string.Join(", ", System.Array.ConvertAll(activeTournies, t => t == null ? "none" : t == emptyTourny ? "empty" : t.name + " $" + t.entryFee)));
        if (cm.week > 1 && !TournyFees.AnyAffordable(activeTournies, emptyTourny, cm.costPerWeek, cm.cash))
            BeginEnding(5);
        else
            WeeklyRoundup(season);
    }

    Headlines headlines;

    [Header("Weekly roundup")]
    public RoundupCard roundupCard;
    public Button roundupButton;        // on the standings screen

    /// <summary>
    /// Shows last week's roundup the first time the new week is seen, and puts a button for it on the standings screen.
    /// </summary>
    void WeeklyRoundup(Championships.Season season)
    {
        int last = cm.week - 1;
        if (roundupButton != null) roundupButton.gameObject.SetActive(roundupCard != null && last >= 1);
        if (roundupCard == null || last < 1) return;
        if (headlines == null)
        {
            var file = Resources.Load<TextAsset>(Headlines.File);
            headlines = Headlines.Parse(file != null ? file.text : "");
        }

        var book = cm.championshipBook;
        if (!book.news.Exists(n => n.week == last))
        {
            var fresh = Roundup.Build(RoundupFacts(season, last));
            book.news.Add(new ChampionshipBook.News { week = last, headlines = fresh.headlines });
            ShowRoundup(season, last);
        }

        if (roundupButton != null)
        {
            roundupButton.onClick.RemoveAllListeners();
            roundupButton.onClick.AddListener(() => ShowRoundup(SeasonSoFar(), cm.week - 1));
        }
    }

    void ShowRoundup(Championships.Season season, int week)
    {
        if (roundupCard == null || week < 1) return;
        roundupCard.Show(w =>
        {
            var facts = RoundupFacts(season, w);
            var card = Roundup.Build(facts);
            var kept = facts.book.news.Find(n => n.week == w);
            if (kept != null) card.headlines = kept.headlines;
            return card;
        }, 1, week);
    }

    Roundup.Facts RoundupFacts(Championships.Season season, int week)
    {
        var facts = new Roundup.Facts
        {
            week = week,
            league = cm.teams,
            playerId = cm.playerTeamIndex,
            book = cm.championshipBook,
            headlines = headlines,
            rating = season.rating,
            events = id =>
            {
                foreach (var seasonWeek in calendar)
                    foreach (var slot in seasonWeek.Slots)
                        if (SeasonCalendar.Scheduled(slot) && slot.id == id) return slot;
                return null;
            },
        };

        // what the headlines say about the weeks ahead only makes sense for the week just gone
        if (week != cm.week - 1) return facts;

        bool InField(int id) => facts.book.Field(id)?.Contains(cm.playerTeamIndex) ?? false;
        foreach (var slot in WeekSlots(cm.week))
        {
            if (!slot.championship) continue;
            var ahead = new Roundup.Ahead { id = slot.id, inField = InField(slot.id) };
            switch (slot.id)
            {
                case Championships.Club:
                    ahead.inContention = facts.book.nights.Exists(n => n.team == cm.playerTeamIndex && n.week < season.clubWeek);
                    break;
                case Championships.LateClub:
                    ahead.inContention = !InField(Championships.World) && facts.book.nights.Exists(
                        n => n.team == cm.playerTeamIndex && n.week > season.clubWeek && n.week < season.lateWeek);
                    break;
                case Championships.National:
                    ahead.inContention = InField(Championships.Club);
                    break;
                case Championships.World:
                    ahead.inContention = InField(Championships.National);
                    break;
                case Championships.Tour:
                    ahead.inContention = cm.provQual;
                    ahead.placesShort = global::Standings.Place(global::Standings.Tour(cm.tourTeams), cm.playerTeamIndex)
                                        - Championships.Size(slot.id);
                    break;
                case Championships.Players:
                    int place = global::Standings.Place(global::Standings.Money(cm.teams), cm.playerTeamIndex);
                    ahead.inContention = place <= 2 * Championships.Size(slot.id);
                    ahead.placesShort = place - Championships.Size(slot.id);
                    break;
            }
            facts.ahead.Add(ahead);
        }

        foreach (var slot in WeekSlots(cm.week + 1))
            if (slot.championship && (slot.id == Championships.Club || slot.id == Championships.LateClub ||
                                      slot.id == Championships.Tour || slot.id == Championships.Players))
                facts.closing.Add(slot.id);
        return facts;
    }

    IEnumerable<Tourny> WeekSlots(int week)
    {
        if (week < 1 || week > calendar.Length) yield break;
        foreach (var slot in calendar[week - 1].Slots)
            if (SeasonCalendar.Scheduled(slot)) yield return slot;
    }

    Championships.Season SeasonSoFar()
    {
        int WeekOf(int id)
        {
            for (int i = 0; i < calendar.Length; i++)
                if (System.Array.Exists(calendar[i].Slots, t => SeasonCalendar.Scheduled(t) && t.championship && t.id == id))
                    return i + 1;
            return calendar.Length + 1;
        }

        // the event screens have no calendar: leave them the championship weeks
        cm.championshipBook.clubWeek = WeekOf(Championships.Club);
        cm.championshipBook.lateWeek = WeekOf(Championships.LateClub);

        return new Championships.Season
        {
            league = cm.teams,
            tourTeams = cm.tourTeams,
            book = cm.championshipBook,
            playerId = cm.playerTeamIndex,
            tourQualified = cm.provQual,
            clubWeek = cm.championshipBook.clubWeek,
            lateWeek = cm.championshipBook.lateWeek,
            rating = Championships.TeamRating,
        };
    }

    /// <summary>A club night at the home club is on offer every week after the first.</summary>
    void OfferClubNight(int select)
    {
        if (cm.week <= 1 || locals == null || locals.Length == 0) return;
        foreach (var offered in activeTournies)
            if (offered != null && offered.clubNight) return;

        // not in a championship week, so nobody gives up a championship by picking it; unless none can be afforded
        bool championship = false;
        foreach (var offered in activeTournies)
            championship |= offered != null && offered.championship;
        if (championship && TournyFees.AnyAffordable(activeTournies, emptyTourny, cm.costPerWeek, cm.cash)) return;

        bool Empty(int i) => activeTournies[i] == null || activeTournies[i].name == emptyTourny.name;
        activeTournies[ClubNight.Slot(Empty(0), Empty(1), Empty(2))] = locals[select];
    }

    public void SetActiveTournies()
    {
        weekText.text = "Week " + cm.week.ToString();
        mode = cm.debug;
        foreach (var club in locals)
        {
            ClubNight.Prepare(club);
            ClubNight.At(club, cm.homeClub);
        }
        if (calendar != null)
            foreach (var seasonWeek in calendar)
                foreach (var slot in seasonWeek.Slots)
                    Championships.Prepare(slot, cm.homeCountry, cm.homeClub);
        
        // CRITICAL FIX: Use seeded random based on week number
        // This ensures the same week always generates the same tournaments
        UnityEngine.Random.InitState(cm.week * 1000 + cm.season);
        
        bool tourniesComplete = false;
        bool tourComplete = false;
        bool provQualComplete = false;
        bool skoComplete = false;

        int nextTourny = 0;
        int nextTour = 0;
        int nextProvQual = 0;
        int nextTourny2 = 0;
        int nextTourny3 = 0;
        int nextSKO = 0;

        int[] rnd = new int[3] { 0, 1, 2 };
        Shuffle(null, rnd);

        int tCount = 0;

        for (int i = 0; i < tournies.Length; i++)
        {
            if (tournies[i] == null) continue;  // Skip null tournaments
            
            //Debug.Log("tournies[" + i + "].complete = " + tournies[i].complete);
            if (tournies[i].complete)
            {
                tourniesComplete = true;
            }
            else
            {
                if (tCount == 1)
                {
                    nextTourny2 = i;
                    //Debug.Log("TSel nextTourny2 is " + nextTourny2);
                    tourniesComplete = false;
                    tCount = 2;
                }
                else if (tCount == 2)
                {
                    nextTourny3 = i;
                    //Debug.Log("TSel nextTourny2 is " + nextTourny2);
                    tourniesComplete = false;
                    break;
                }
                else
                {
                    nextTourny = i;
                    //Debug.Log("TSel nextTourny is " + nextTourny);
                    tourniesComplete = false;
                    tCount = 1;
                }
            }
        }

        for (int i = 0; i < tour.Length; i++)
        {
            if (tour[i] == null) continue;  // Skip null tournaments
            
            if (tour[i].complete)
            {
                tourComplete = true;
            }
            else
            {
                nextTour = i;
                //Debug.Log("TSel nextTour is " + nextTour);
                tourComplete = false;
                break;
            }
        }

        for (int i = 0; i < singleKOs.Length; i++)
        {
            if (singleKOs[i] == null) continue;  // Skip null tournaments
            
            if (singleKOs[i].complete)
            {
                skoComplete = true;
            }
            else
            {
                nextSKO = i;
                //Debug.Log("TSel nextTour is " + nextTour);
                skoComplete = false;
                break;
            }
        }

        for (int i = 0; i < provQual.Length; i++)
        {
            if (provQual[i] == null) continue;  // Skip null tournaments
            
            if (provQual[i].complete)
            {
                provQualComplete = true;
            }
            else
            {
                nextProvQual = i;
                //Debug.Log("TSel nextProvQual is " + nextProvQual);
                provQualComplete = false;
                break;
            }
        }

        StorylineManager slm = FindFirstObjectByType<StorylineManager>();

        int localSelect = ClubNight.Pick(cm.week, locals.Length);   // the club nights take turns
        //Debug.Log("local Select is " + localSelect);

        if (cm.provQual)
            provQualComplete = true;
        if (FollowsCalendar())
            OfferCalendarWeek(localSelect, slm);
        else switch (mode)
        {
            case "cash":
                #region Cash
                if (cm.week == 1)
                {
                    slm.FirstFiveTrigger();
                }

                if (cm.week == 1)
                {
                    cm.cash = 100000;
                    slm.skipTutorials = true;
                    slm.FirstFiveTrigger();
                    //tournies[0].complete = true;
                    activeTournies[0] = emptyTourny;
                    activeTournies[1] = tournies[nextTourny];
                    activeTournies[2] = emptyTourny;

                }
                else if (cm.week == 2)
                {
                    slm.FirstFiveTrigger();
                    activeTournies[0] = emptyTourny;
                    activeTournies[1] = provQual[nextProvQual];
                    activeTournies[2] = tournies[nextTourny];
                }
                else if (cm.week == 3)
                {
                    slm.FirstFiveTrigger();
                    activeTournies[0] = emptyTourny;
                    if (provQualComplete)
                        activeTournies[1] = tournies[nextTourny];
                    else
                        activeTournies[1] = provQual[nextProvQual];
                    activeTournies[2] = emptyTourny;
                }
                else if (cm.week == 4)
                {
                    slm.FirstFiveTrigger();
                    activeTournies[0] = locals[localSelect];
                    if (provQualComplete)
                        activeTournies[1] = tournies[nextTourny2];
                    else
                        activeTournies[1] = provQual[nextProvQual];
                    activeTournies[2] = tournies[nextTourny];
                }
                else if (cm.week == 5)
                {
                    slm.FirstFiveTrigger();
                    activeTournies[0] = locals[localSelect];
                    activeTournies[1] = tournies[nextTourny];
                    if (provQualComplete)
                        activeTournies[2] = tournies[nextTourny2];
                    else
                        activeTournies[2] = provQual[nextProvQual];
                }
                else if (cm.week == 6)
                {
                    slm.FirstFiveTrigger();
                    activeTournies[0] = locals[localSelect];
                    if (cm.provQual)
                        activeTournies[1] = tour[nextTour];
                    else
                        activeTournies[1] = tournies[nextTourny];
                    if (cm.provQual)
                        activeTournies[2] = emptyTourny;
                    else
                        activeTournies[2] = tournies[nextTourny2];
                }
                else
                {
                    GameLog.Info("tourniesComplete - " + tourniesComplete + " | tourComplete - " + tourComplete + " | provQualComplete - " + provQualComplete);
                    if (!cm.provQual)
                        tourComplete = true;

                    if (tourChampionship.complete & provChampionship.complete)
                    {
                        BeginEnding(SeasonEnding(EndingPicker.BothChamps));
                    }
                    else if (tourniesComplete && tourComplete)
                    {
                        if (cm.provQual)
                        {
                            for (int i = 0; i < cm.tourRankList.Count; i++)
                            {
                                if (cm.playerTeam.id == cm.tourRankList[i].team.id)
                                {
                                    if (i < 6)
                                        cm.tourQual = true;
                                }
                            }
                        }
                        else tourChampionship.complete = true;

                        // the top 16 on the money list
                        int place = global::Standings.Place(global::Standings.Money(cm.teams), cm.playerTeamIndex);
                        bool champQual = place > 0 && place <= 16;

                        // a championship stays open only for a team that qualified for it
                        tourChampionship.complete = !cm.tourQual;
                        provChampionship.complete = !champQual;

                        if (tourChampionship.complete & provChampionship.complete)
                        {
                            BeginEnding(SeasonEnding(EndingPicker.Qualification(cm.provQual, cm.tourQual, champQual)));
                        }

                        if (!tourChampionship.complete)
                            activeTournies[rnd[0]] = tourChampionship;
                        else
                            activeTournies[rnd[0]] = emptyTourny;

                        activeTournies[rnd[1]] = emptyTourny;

                        if (!provChampionship.complete)
                            activeTournies[rnd[2]] = provChampionship;
                        else
                            activeTournies[rnd[2]] = emptyTourny;
                    }
                    else if (tourniesComplete && !tourComplete)
                    {
                        activeTournies[rnd[0]] = emptyTourny;
                        activeTournies[rnd[1]] = tour[nextTour];
                        activeTournies[rnd[2]] = emptyTourny;
                    }
                    else if (!tourniesComplete && tourComplete)
                    {
                        activeTournies[rnd[0]] = emptyTourny;
                        activeTournies[rnd[1]] = tournies[nextTourny];
                        if (nextTourny2 == 0)
                            activeTournies[rnd[2]] = emptyTourny;
                        else
                            activeTournies[rnd[2]] = tournies[nextTourny2];
                    }
                    else
                    {
                        if (week % 2 == 0)
                        {
                            activeTournies[0] = tournies[nextTourny];
                            activeTournies[1] = tour[nextTour];
                            if (nextTourny2 == 0)
                                activeTournies[2] = emptyTourny;
                            else
                                activeTournies[2] = tournies[nextTourny2];
                        }
                        else
                        {
                            activeTournies[0] = emptyTourny;
                            activeTournies[1] = tour[nextTour];
                            activeTournies[2] = tournies[nextTourny];
                        }
                    }


                }

                OfferClubNight(localSelect);

                // Only check for bankruptcy if the game has progressed (not a fresh start).
                // Game over when nothing on offer is affordable (fee + weekly cost); anything affordable keeps the run alive.
                if (cm.week > 1 && !TournyFees.AnyAffordable(activeTournies, emptyTourny, cm.costPerWeek, cm.cash))
                {
                    BeginEnding(5);

                }
                #endregion
                break;
            case "tour":
                #region Tour
                if (cm.week == 1)
                {
                    cm.cash = 100000;
                    slm.skipTutorials = true;
                    slm.FirstFiveTrigger();
                }
                //tournies[0].complete = true;
                if (!tourComplete)
                {
                    activeTournies[0] = emptyTourny;
                    activeTournies[1] = tour[nextTour];
                    activeTournies[2] = emptyTourny;
                }
                else
                {
                    BeginEnding(6);

                }
                #endregion
                break;

            case "singleKO":
                #region SingleKO
                if (cm.week == 1)
                {
                    cm.cash = 100000;
                    slm.skipTutorials = true;
                    slm.FirstFiveTrigger();
                }
                //tournies[0].complete = true;
                if (!skoComplete)
                {
                    activeTournies[0] = emptyTourny;
                    activeTournies[1] = singleKOs[nextSKO];
                    activeTournies[2] = emptyTourny;
                }
                else
                {
                    BeginEnding(7);

                }
                #endregion
                break;
            case "tournies":
                #region Tournies
                if (cm.week == 1)
                {
                    cm.cash = 100000;
                    slm.skipTutorials = true;
                    slm.FirstFiveTrigger();
                }
                //tournies[0].complete = true;
                if (!tourniesComplete)
                {
                    activeTournies[1] = tournies[nextTourny];
                    if (nextTourny2 == 0)
                        activeTournies[0] = emptyTourny;
                    else
                        activeTournies[0] = tournies[nextTourny2];
                    if (nextTourny3 == 0)
                        activeTournies[2] = emptyTourny;
                    else
                        activeTournies[2] = tournies[nextTourny3];
                }
                else
                {
                    BeginEnding(8);

                }
                #endregion
                break;

            case "provQual":
                #region Tournies
                if (cm.week == 1)
                {
                    cm.cash = 100000;
                    slm.skipTutorials = true;
                    slm.FirstFiveTrigger();
                }
                //tournies[0].complete = true;
                if (!provQualComplete)
                {
                    activeTournies[0] = emptyTourny;
                    activeTournies[1] = provQual[nextProvQual];
                    activeTournies[2] = emptyTourny;
                }
                else
                {
                    BeginEnding(9);

                }
                #endregion
                break;
            default:
                #region Regular
                if (cm.week == 1)
                {
                    slm.FirstFiveTrigger();
                    //tournies[0].complete = true;
                    activeTournies[0] = emptyTourny;
                    activeTournies[1] = tournies[nextTourny];
                    activeTournies[2] = emptyTourny;

                }
                else if (cm.week == 2)
                {
                    slm.FirstFiveTrigger();
                    activeTournies[0] = emptyTourny;
                    activeTournies[1] = provQual[nextProvQual];
                    activeTournies[2] = tournies[nextTourny];
                }
                else if (cm.week == 3)
                {
                    slm.FirstFiveTrigger();
                    activeTournies[0] = emptyTourny;
                    if (provQualComplete)
                        activeTournies[1] = tournies[nextTourny];
                    else
                        activeTournies[1] = provQual[nextProvQual];
                    activeTournies[2] = emptyTourny;
                }
                else if (cm.week == 4)
                {
                    slm.FirstFiveTrigger();
                    activeTournies[0] = locals[localSelect];
                    if (provQualComplete)
                        activeTournies[1] = tournies[nextTourny2];
                    else
                        activeTournies[1] = provQual[nextProvQual];
                    activeTournies[2] = tournies[nextTourny];
                }
                else if (cm.week == 5)
                {
                    slm.FirstFiveTrigger();
                    activeTournies[0] = locals[localSelect];
                    activeTournies[1] = tournies[nextTourny];
                    if (provQualComplete)
                        activeTournies[2] = tournies[nextTourny2];
                    else
                        activeTournies[2] = provQual[nextProvQual];
                }
                else if (cm.week == 6)
                {
                    slm.FirstFiveTrigger();
                    activeTournies[0] = locals[localSelect];
                    if (cm.provQual)
                        activeTournies[1] = tour[nextTour];
                    else
                        activeTournies[1] = tournies[nextTourny];
                    if (cm.provQual)
                        activeTournies[2] = emptyTourny;
                    else
                        activeTournies[2] = tournies[nextTourny2];
                }
                else
                {
                    GameLog.Info("tourniesComplete - " + tourniesComplete + " | tourComplete - " + tourComplete + " | provQualComplete - " + provQualComplete);
                    if (!cm.provQual)
                        tourComplete = true;

                    if (tourChampionship.complete & provChampionship.complete)
                    {
                        BeginEnding(SeasonEnding(EndingPicker.BothChamps));
                    }
                    else if (tourniesComplete && tourComplete)
                    {
                        if (cm.provQual)
                        {
                            for (int i = 0; i < cm.tourRankList.Count; i++)
                            {
                                if (cm.playerTeam.id == cm.tourRankList[i].team.id)
                                {
                                    if (i < 6)
                                        cm.tourQual = true;
                                }
                            }
                        }
                        else tourChampionship.complete = true;

                        // the top 16 on the money list
                        int place = global::Standings.Place(global::Standings.Money(cm.teams), cm.playerTeamIndex);
                        bool champQual = place > 0 && place <= 16;

                        // a championship stays open only for a team that qualified for it
                        tourChampionship.complete = !cm.tourQual;
                        provChampionship.complete = !champQual;

                        if (tourChampionship.complete & provChampionship.complete)
                        {
                            BeginEnding(SeasonEnding(EndingPicker.Qualification(cm.provQual, cm.tourQual, champQual)));
                        }

                        if (!tourChampionship.complete)
                            activeTournies[rnd[0]] = tourChampionship;
                        else
                            activeTournies[rnd[0]] = emptyTourny;

                        activeTournies[rnd[1]] = emptyTourny;

                        if (!provChampionship.complete)
                            activeTournies[rnd[2]] = provChampionship;
                        else
                            activeTournies[rnd[2]] = emptyTourny;
                    }
                    else if (tourniesComplete && !tourComplete)
                    {
                        activeTournies[rnd[0]] = emptyTourny;
                        activeTournies[rnd[1]] = tour[nextTour];
                        activeTournies[rnd[2]] = emptyTourny;
                    }
                    else if (!tourniesComplete && tourComplete)
                    {
                        activeTournies[rnd[0]] = emptyTourny;
                        activeTournies[rnd[1]] = tournies[nextTourny];
                        if (nextTourny2 == 0)
                            activeTournies[rnd[2]] = emptyTourny;
                        else
                            activeTournies[rnd[2]] = tournies[nextTourny2];
                    }
                    else
                    {
                        if (week % 2 == 0)
                        {
                            activeTournies[0] = tournies[nextTourny];
                            activeTournies[1] = tour[nextTour];
                            if (nextTourny2 == 0)
                                activeTournies[2] = emptyTourny;
                            else
                                activeTournies[2] = tournies[nextTourny2];
                        }
                        else
                        {
                            activeTournies[0] = emptyTourny;
                            activeTournies[1] = tour[nextTour];
                            activeTournies[2] = tournies[nextTourny];
                        }
                    }


                }

                OfferClubNight(localSelect);

                // Only check for bankruptcy if the game has progressed (not a fresh start).
                // Game over when nothing on offer is affordable (fee + weekly cost); anything affordable keeps the run alive.
                if (cm.week > 1 && !TournyFees.AnyAffordable(activeTournies, emptyTourny, cm.costPerWeek, cm.cash))
                {
                    BeginEnding(5);

                }
                #endregion
                break;
        }

        SetPanels();
        cm.SaveCareer();
    }

    public void SetPanels()
    {
        for (int i = 0; i < panels.Length; i++)
        {
            if (emptyTourny.name == activeTournies[i].name)
            {
                panelGOs[i].GetComponent<Image>().color = dimmed[0];
                panels[i].location.text = "";
                panels[i].location.transform.parent.GetComponent<Image>().color = dimmed[0];
                panels[i].titleButton.interactable = false;
                panels[i].buttonText.text = activeTournies[i].name;
                panels[i].buttonText.color = dimmed[0];
                panels[i].teams.text = "";
                panels[i].format.text = "";
                panels[i].purse.text = "";
                panels[i].entry.text = "";
                panels[i].sprite.enabled = false;
                playButton.SetActive(false);
            }
            else
            {
                if (!TournyFees.CanAfford(activeTournies[i], cm.costPerWeek, cm.cash))
                {
                    panelGOs[i].GetComponent<Image>().color = dimmed[0];
                    panels[i].location.transform.parent.GetComponent<Image>().color = dimmed[0];
                    panels[i].titleButton.interactable = false;
                }
                else
                {
                    panelGOs[i].GetComponent<Image>().color = yellow[0];
                    panels[i].titleButton.interactable = true;
                }
                panels[i].location.text = activeTournies[i].location;
                panels[i].buttonText.text = activeTournies[i].name;
                panels[i].teams.text = activeTournies[i].teams.ToString();
                panels[i].format.text = activeTournies[i].format;
                panels[i].purse.text = "$" + activeTournies[i].prizeMoney.ToString("n0");
                panels[i].entry.text = "$" + activeTournies[i].entryFee.ToString("n0");
                panels[i].sprite.enabled = true;
                panels[i].sprite.sprite = activeTournies[i].image;
                playButton.SetActive(false);
            }
        }


    }

    public void EndOfGame()
    {
        cm = FindFirstObjectByType<CareerManager>();
        dialogueGO.SetActive(true);
        coachGreen.TriggerDialogue("Story", 0);

        cm.EndCareer();
    }

    // SetActiveTournies runs on every refresh (Start, Tourny button, Back, Next Week), and more than one game-over
    // check can be true in a single call. Only the first ending counts: later calls would restart EndOfSeason
    // (loading SplashMenu twice) or overwrite the ending number with a different one.
    bool endingStarted;

    void BeginEnding(int ending)
    {
        if (endingStarted) return;
        endingStarted = true;
        Debug.Log("[Ending] begins: ending " + ending + ", week " + cm.week + ", cash " + cm.cash);

        StorylineManager slm = FindFirstObjectByType<StorylineManager>();
        if (slm != null) slm.EndOfGame(ending);
        cm.gameOver = true;
        StartCoroutine(EndOfSeason());
    }

    // Gathers the facts EndingPicker needs. The leaderboard already holds snapshots of this very career (every
    // UpdateHighScore adds a row), so rows with this career's names and earnings at or below ours are skipped: they
    // can never beat us, and counting them would make "best on the board" always us.
    int SeasonEnding(int qualification)
    {
        float rival = 0f;
        if (cm.teams != null)
        {
            foreach (Team t in cm.teams)
            {
                if (t != null && !t.player && t.earnings > rival)
                    rival = t.earnings;
            }
        }

        float record = 0f;
        foreach (HighScoreEntry e in HighScoreService.LoadHighScores().entries)
        {
            if (e.playerName == cm.playerName && e.teamName == cm.teamName && e.earnings <= cm.earnings)
                continue;
            if (e.earnings > record)
                record = e.earnings;
        }

        ChampionshipBook book = cm.championshipBook ?? new ChampionshipBook();
        int me = cm.playerTeamIndex;

        return EndingPicker.Pick(new EndingPicker.Facts
        {
            qualification = qualification,
            wonTourTitle = tourChampionship != null && tourChampionship.trophyWon,
            wonProvTitle = provChampionship != null && provChampionship.trophyWon,
            wonWorldTitle = book.Champion(Championships.World) == me,
            wonNationalTitle = book.Champion(Championships.National) == me,
            wonClubTitle = book.Champion(Championships.Club) == me || book.Champion(Championships.LateClub) == me,
            playedWorld = book.Field(Championships.World)?.Contains(me) == true,
            playedNational = book.Field(Championships.National)?.Contains(me) == true,
            earnings = cm.earnings,
            bestLeagueRival = rival,
            bestRecord = record,
        });
    }

    IEnumerator EndOfSeason()
    {
        // Don't wait on any dialogue here: the game-over dialogue plays on the main menu (GameOverDialogue).
        yield return null;

        cm.EndCareer();
        Debug.Log("[Ending] career ended, loading SplashMenu (endScenario " + cm.endScenario + ")");
        SceneManager.LoadScene("SplashMenu");
    }

    public void NextWeek()
    {
        cm.NextWeek();
    }

    public void PlayTourny()
    {
        // Once the player commits to an event, the other real events offered this week are consumed too
        // (by design). Marked by object identity: ids collide across arrays (empty/tournies[0], locals/provQual).
        pendingMarked = TournyCompletion.MarkOffered(activeTournies, emptyTourny, locals);
        foreach (var t in pendingMarked)
            GameLog.Info($"[TournySelector] Marked '{t.name}' (ID {t.id}) as complete");

        if (currentTourny.championship)
        {
            if (currentTourny.name == tourChampionship.name)
            {
                tourChampionship.complete = true;
                GameLog.Info($"[TournySelector] Marked tourChampionship as complete");
            }
            if (currentTourny.name == provChampionship.name)
            {
                provChampionship.complete = true;
                GameLog.Info($"[TournySelector] Marked provChampionship as complete");
            }
        }

        GameSettingsPersist gsp = FindFirstObjectByType<GameSettingsPersist>();
        TeamMenu tm = FindFirstObjectByType<TeamMenu>();
        XPManager xpm = FindFirstObjectByType<XPManager>();

        gsp.LoadFromTournySelector();

        GameLog.Info("TSel Current Tourny Name is " + currentTourny.name);

        // CRITICAL FIX: Sync CareerManager arrays with TournySelector arrays
        // This ensures completion status is saved even when TournySelector doesn't exist later
        cm.tournies = tournies;
        cm.tour = tour;
        cm.prov = provQual;
        cm.champ = new Tourny[2];
        cm.champ[0] = tourChampionship;
        cm.champ[1] = provChampionship;
        cm.activeTournies = activeTournies;
        
        GameLog.Info($"[TournySelector] Synced CM arrays - tournies: {cm.tournies?.Length ?? 0}, tour: {cm.tour?.Length ?? 0}, prov: {cm.prov?.Length ?? 0}");
        
        // Entry fee + weekly cost are charged once, here. Start (TournySettings.LoadToGSP) must not charge again;
        // Back refunds the same total.
        float cost = TournyFees.Total(cm.currentTourny, cm.costPerWeek);
        cm.cash -= cost;
        tm.CashDeltaText(-cost);
        //xpm.SaveToCareerManager(cm);

        // Nothing is written until Start (TournySettings.LoadToGSP): killing the app on the Confirm screen must not
        // leave a save with the event marked complete and the money spent but no game to resume. Back undoes it.
        cm.saveDeferred = true;

        //SceneManager.LoadScene("Tourny_Menu_1");
        TournyMenuLoad(FindFirstObjectByType<TournySettings>());
        //StartCoroutine(TournyMenuLoad());
    }

    /// <summary>Undoes what PlayTourny marked complete (used by the Confirm screen's Back button).</summary>
    public void UndoPendingCompletion()
    {
        if (pendingMarked != null)
        {
            TournyCompletion.Undo(pendingMarked);
        }
        else if (currentTourny != null && !TournyCompletion.IsPlaceholderOrLocal(currentTourny, emptyTourny, locals))
        {
            currentTourny.complete = false;
        }
    }

    private void TournyMenuLoad(TournySettings ts)
    {
        teamNameText.text = "Confirm";
        for (int i = 0; i < menuButtons.Length; i++)
        {
            menuButtons[i].gameObject.SetActive(false);
        }
        tournyScrollGO.SetActive(false);
        skillbars.SetActive(true);
        ts.Settings();
    }

    // Undoes TournyMenuLoad (which hides every menu button and the tournament list and retitles the screen "Confirm"),
    // so Back from the Confirm screen lands on the tournament list again instead of an empty "Confirm" screen.
    public void ReturnFromConfirm()
    {
        for (int i = 0; i < menuButtons.Length; i++)
        {
            // The button that opened the tournament list stays hidden, exactly as it is while the list is showing.
            menuButtons[i].gameObject.SetActive(i != menuBut_Select);
        }
        TournyWindow(true);
    }

    public void SelectTourny(int button)
    {
        currentTourny = activeTournies[button];
        GameLog.Info("Button is " + button);
        GameSettingsPersist gsp = FindFirstObjectByType<GameSettingsPersist>();
        cm.SetupTourny(this, gsp);
        //playButton.SetActive(true);
        PlayTourny();
    }

    public void TournyWindow(bool on)
    {
        HideTraining();
        if (on)
        {
            teamNameText.text = "Available Tournies";
            mainMenuGO.SetActive(true);
            tournyScrollGO.SetActive(true);
            profPanelGO.SetActive(false);
            provStandings.gameObject.SetActive(false);
            tourStandings.gameObject.SetActive(false);
            playerMenu.SetActive(false);
            xpWindow.SetActive(false);
            teamPanel.SetActive(false);
            powerUpPanel.SetActive(false);

            //tournyBtn.SetActive(false);
            //playerBtn.SetActive(false);
            //teamBtn.SetActive(false);
            //sponsorBtn.SetActive(false);
            //standingsBtn.SetActive(false);
        }
        else
        {
            mainMenuGO.SetActive(false);
            profPanelGO.SetActive(false);
            provStandings.gameObject.SetActive(false);
            tourStandings.gameObject.SetActive(false);
            playerMenu.SetActive(false);
            xpWindow.SetActive(false);
            teamPanel.SetActive(false);
            powerUpPanel.SetActive(false);

            //tournyBtn.SetActive(true);
            //playerBtn.SetActive(true);
            //teamBtn.SetActive(true);
            //sponsorBtn.SetActive(true);
            //standingsBtn.SetActive(true);
        }
    }

    // The Standings button sits in a row that is switched off in the scene, low enough to be covered by the skill bars.
    // It is moved to the free place above Quit (the unused Options button's).
    void ShowStandingsButton()
    {
        Transform panel = profPanelGO.transform;
        Transform found = panel.Find("StandingsButton");
        if (found == null) found = panel.Find("Buttons/StandingsButton");
        RectTransform button = found as RectTransform;
        RectTransform place = panel.Find("OptionsButton") as RectTransform;
        if (button == null || place == null) return;

        button.SetParent(panel, false);
        button.anchorMin = place.anchorMin;
        button.anchorMax = place.anchorMax;
        button.pivot = place.pivot;
        button.anchoredPosition = place.anchoredPosition;
        button.sizeDelta = place.sizeDelta;
        button.gameObject.SetActive(true);
    }

    public void Profile(Button button)
    {
        cm = FindFirstObjectByType<CareerManager>();
        bool on;
        if (profPanelGO.activeSelf)
            on = false;
        else
            on = true;

        // (An early pre-pass here looped over cm.teams.Length but indexed provRankList, which throws whenever the
        // standings list is shorter than the team list. The `on` branch below sets the same text from the sorted list.)

        if (on)
        {
            teamNameText.text = cm.playerName + " " + cm.teamName;
            mainMenuGO.SetActive(false);
            profPanelGO.SetActive(true);
            provStandings.gameObject.SetActive(false);
            tourStandings.gameObject.SetActive(false);
            playerMenu.SetActive(false);
            xpWindow.SetActive(false);
            teamPanel.SetActive(false);
            powerUpPanel.SetActive(false);
            skillbars.SetActive(true);
            ShowStandingsButton();

            for (int i = 0; i < menuButtons.Length; i++)
            {
                menuButtons[i].gameObject.SetActive(false);

            }

            profPanel.earnings.text = "$ " + cm.earnings.ToString("n0");
            profPanel.record.text = cm.record.x.ToString() + " - " + cm.record.y.ToString();

            if (cm.provQual)
                profPanel.provQual.text = "Yes";
            else
                profPanel.provQual.text = "No";

            if (cm.provRankList != null && cm.provRankList.Count > 0)
            {
                cm.provRankList.Sort();
                for (int i = 0; i < cm.provRankList.Count; i++)
                {
                    if (cm.playerTeamIndex == cm.provRankList[i].team.id)
                        profPanel.provRank.text = TextReplacementUtility.FormatRank(i + 1);
                }

                if (cm.tourRankList != null)
                {
                    cm.tourRankList.Sort();

                    for (int i = 0; i < cm.tourRankList.Count; i++)
                    {
                        if (cm.playerTeamIndex == cm.tourRankList[i].team.id)
                        {
                            profPanel.tourRank.text = TextReplacementUtility.FormatRank(i + 1);
                            profPanel.tourPoints.text = cm.tourRankList[i].team.tourPoints.ToString() + " points";
                        }
                    }
                }
            }

        }
        else
        {
            for (int i = 0; i < menuButtons.Length; i++)
            {
                menuButtons[i].gameObject.SetActive(true);
                menuButtons[i].transform.GetChild(0).gameObject.SetActive(true);
                menuButtons[i].GetComponent<Image>().enabled = true;
                menuButtons[i].GetComponent<Image>().color = new Color(btnBlk.r, btnBlk.g, btnBlk.b, 1f);
                //menuButtons[i].GetComponent<Image>().color = btnBlk;
                menuButtons[i].transform.GetChild(0).GetComponent<Text>().color = btnWht;

            }
            teamNameText.text = cm.playerName + " " + cm.teamName;
            mainMenuGO.SetActive(false);
            profPanelGO.SetActive(false);
            provStandings.gameObject.SetActive(false);
            tourStandings.gameObject.SetActive(false);
            playerMenu.SetActive(false);
            teamPanel.SetActive(false);
            powerUpPanel.SetActive(false);
            skillbars.SetActive(true);

        }

    }

    public void Options(bool on)
    {
        if (options == null)
        {
            // No options panel exists in Arena_Selector (the volume/high-score options live in SplashMenu).
            Debug.LogWarning("[TournySelector] Options requested but no options panel is assigned");
            return;
        }
        options.SetActive(true);
    }

    public void QuitToMenu()
    {
        SceneManager.LoadScene("SplashMenu");
    }

    public void TrainingWindow(bool on)
    {
        Standings(false);   // every other panel off
        if (trainingManager == null) return;
        if (on)
        {
            teamNameText.text = "Training";
            trainingManager.Show();
        }
        else
        {
            trainingManager.Hide();
        }
    }

    void HideTraining()
    {
        if (trainingManager != null) trainingManager.Hide();
    }

    public void Standings(bool on)
    {
        HideTraining();

        if (on)
        {
            teamNameText.text = "Overall Standings";
            mainMenuGO.SetActive(false);
            profPanelGO.SetActive(false);
            provStandings.gameObject.SetActive(true);
            provStandings.SetUp();
            tourStandings.gameObject.SetActive(false);
            playerMenu.SetActive(false);
            xpWindow.SetActive(false);
            teamPanel.SetActive(false);
            powerUpPanel.SetActive(false);
            skillbars.SetActive(false);
        }
        else
        {
            mainMenuGO.SetActive(false);
            profPanelGO.SetActive(false);
            provStandings.gameObject.SetActive(false);
            tourStandings.gameObject.SetActive(false);
            playerMenu.SetActive(false);
            xpWindow.SetActive(false);
            teamPanel.SetActive(false);
            powerUpPanel.SetActive(false);
            skillbars.SetActive(true);
        }
    }

    public void TourStandings(bool on)
    {
        HideTraining();
        if (on)
        {
            teamNameText.text = "Tour Standings";
            mainMenuGO.SetActive(false);
            profPanelGO.SetActive(false);
            provStandings.gameObject.SetActive(false);
            tourStandings.gameObject.SetActive(true);
            playerMenu.SetActive(false);
            xpWindow.SetActive(false);
            teamPanel.SetActive(false);
            powerUpPanel.SetActive(false);
            skillbars.SetActive(false);
        }
        else
        {
            mainMenuGO.SetActive(false);
            profPanelGO.SetActive(false);
            provStandings.gameObject.SetActive(false);
            tourStandings.gameObject.SetActive(false);
            playerMenu.SetActive(false);
            xpWindow.SetActive(false);
            teamPanel.SetActive(false);
            powerUpPanel.SetActive(false);
            skillbars.SetActive(true);
        }
    }

    public void Sponsors(bool on)
    {
        HideTraining();
        if (on)
        {
            teamNameText.text = "Sponsors";
            mainMenuGO.SetActive(false);
            profPanelGO.SetActive(false);
            provStandings.gameObject.SetActive(false);
            tourStandings.gameObject.SetActive(false);
            playerMenu.SetActive(false);
            xpWindow.SetActive(false);
            teamPanel.SetActive(false);
            powerUpPanel.SetActive(true);
            skillbars.SetActive(true);

            //tournyBtn.SetActive(false);
            //playerBtn.SetActive(false);
            //teamBtn.SetActive(false);
            //sponsorBtn.SetActive(false);
            //standingsBtn.SetActive(false);
        }
        else
        {
            mainMenuGO.SetActive(false);
            profPanelGO.SetActive(false);
            provStandings.gameObject.SetActive(false);
            playerMenu.SetActive(false);
            xpWindow.SetActive(false);
            powerUpPanel.SetActive(false);
            teamPanel.SetActive(false);
            skillbars.SetActive(true);

            //tournyBtn.SetActive(true);
            //playerBtn.SetActive(true);
            //teamBtn.SetActive(true);
            //sponsorBtn.SetActive(true);
            //standingsBtn.SetActive(true);
        }
    }

    public void PlayerEquip(bool on)
    {
        HideTraining();
        em.MainMenu();
        if (on)
        {
            teamNameText.text = "Gear";
            mainMenuGO.SetActive(false);
            profPanelGO.SetActive(false);
            provStandings.gameObject.SetActive(false);
            tourStandings.gameObject.SetActive(false);
            playerMenu.SetActive(true);
            xpWindow.SetActive(false);
            teamPanel.SetActive(false);
            powerUpPanel.SetActive(false);
            skillbars.SetActive(true);

            //tournyBtn.SetActive(false);
            //playerBtn.SetActive(false);
            //teamBtn.SetActive(false);
            //sponsorBtn.SetActive(false);
            //standingsBtn.SetActive(false);
        }
        else
        {
            mainMenuGO.SetActive(false);
            profPanelGO.SetActive(false);
            provStandings.gameObject.SetActive(false);
            tourStandings.gameObject.SetActive(false);
            playerMenu.SetActive(false);
            xpWindow.SetActive(false);
            teamPanel.SetActive(false);
            powerUpPanel.SetActive(false);
            skillbars.SetActive(true);

            //tournyBtn.SetActive(true);
            //playerBtn.SetActive(true);
            //teamBtn.SetActive(true);
            //sponsorBtn.SetActive(true);
            //standingsBtn.SetActive(true);
        }
    }

    public void XP(bool on)
    {
        HideTraining();
        if (on)
        {
            teamNameText.text = "SkillPoints";
            mainMenuGO.SetActive(false);
            profPanelGO.SetActive(false);
            provStandings.gameObject.SetActive(false);
            tourStandings.gameObject.SetActive(false);
            playerMenu.SetActive(false);
            xpWindow.SetActive(true);
            teamPanel.SetActive(false);
            powerUpPanel.SetActive(false);

            //tournyBtn.SetActive(false);
            //playerBtn.SetActive(false);
            //teamBtn.SetActive(false);
            //sponsorBtn.SetActive(false);
            //standingsBtn.SetActive(false);
        }
        else
        {
            mainMenuGO.SetActive(false);
            profPanelGO.SetActive(false);
            provStandings.gameObject.SetActive(false);
            tourStandings.gameObject.SetActive(false);
            playerMenu.SetActive(false);
            xpWindow.SetActive(false);
            teamPanel.SetActive(false);
            powerUpPanel.SetActive(false);

            //tournyBtn.SetActive(true);
            //playerBtn.SetActive(true);
            //teamBtn.SetActive(true);
            //sponsorBtn.SetActive(true);
            //standingsBtn.SetActive(true);
        }
    }

    public void TeamWindow(bool on)
    {
        HideTraining();
        if (on)
        {
            teamNameText.text = "Team";
            mainMenuGO.SetActive(false);
            profPanelGO.SetActive(false);
            provStandings.gameObject.SetActive(false);
            tourStandings.gameObject.SetActive(false);
            playerMenu.SetActive(false);
            xpWindow.SetActive(false);
            teamPanel.SetActive(true);
            powerUpPanel.SetActive(false);
            skillbars.SetActive(true);

            //tournyBtn.SetActive(false);
            //playerBtn.SetActive(false);
            //teamBtn.SetActive(false);
            //sponsorBtn.SetActive(false);
            //standingsBtn.SetActive(false);
        }
        else
        {
            mainMenuGO.SetActive(false);
            profPanelGO.SetActive(false);
            provStandings.gameObject.SetActive(false);
            tourStandings.gameObject.SetActive(false);
            playerMenu.SetActive(false);
            xpWindow.SetActive(false);
            teamPanel.SetActive(false);
            powerUpPanel.SetActive(false);
            skillbars.SetActive(true);

            //tournyBtn.SetActive(true);
            //playerBtn.SetActive(true);
            //teamBtn.SetActive(true);
            //sponsorBtn.SetActive(true);
            //standingsBtn.SetActive(true);
        }
    }

    public void Expand(Button expandButton)
    {
        Animator expandAnim = expandButton.GetComponent<Animator>();

        // Turn off all panels initially  
        TournyWindow(false);
        PlayerEquip(false);
        TeamWindow(false);
        Sponsors(false);
        TrainingWindow(false);

        // Identify the selected button  
        for (int i = 0; i < menuButtons.Length; i++)
        {
            menuButtons[i].gameObject.SetActive(true);

            if (expandButton == menuButtons[i])
            {
                menuBut_Select = i;
            }
        }
        int previousExpanded = lastExpandedIndex;
        int selected = Array.IndexOf(menuButtons, expandButton);
        if (selected < 0) return; // not one of the hub's menu buttons
        menuBut_Select = selected;
        lastExpandedIndex = menuBut_Select;

        // A second tap while the first expand is still running used to start a second coroutine that could open its
        // panel over the first one's.
        if (expandRoutine != null) StopCoroutine(expandRoutine);
        expandRoutine = StartCoroutine(HandleExpandShrink(0.01f, menuBut_Select, expandButton, previousExpanded));
    }

    Coroutine expandRoutine;
    const float ExpandTimeoutSeconds = 1.5f;

    IEnumerator HandleExpandShrink(float waitTime, int menuSelector, Button expandButton, int previousExpanded)
    {
        AudioManager am = FindFirstObjectByType<AudioManager>();
        if (am != null) am.PlayBG(menuSelector);

        yield return new WaitForSeconds(waitTime);

        Animator expandAnim = expandButton.GetComponent<Animator>();
        if (!isFirstRun && previousExpanded != -1 && previousExpanded != menuSelector)
        {
            Animator shrinkAnim = menuButtons[previousExpanded].GetComponent<Animator>();
            shrinkAnim.SetBool("Expand", false);
            shrinkAnim.SetBool("Shrink", true);
            StartCoroutine(ResetShrink(shrinkAnim, 0.5f));
        }
        else
        {
            isFirstRun = false;
        }
        // Shrink previously expanded button only  
        if (!isFirstRun)
        {
            for (int i = 0; i < menuButtons.Length; i++)
            {
                if (i != menuSelector && menuButtons[i].GetComponent<Animator>().GetBool("Expand"))
                {
                    GameLog.Info("shrinking button is " + menuButtons[i].name);

                    Animator shrinkAnim = menuButtons[i].GetComponent<Animator>();

                    shrinkAnim.SetBool("Expand", false);
                    shrinkAnim.SetBool("Shrink", true);
                    // After setting shrinkAnim.SetBool("Shrink", true);
                    StartCoroutine(ResetShrink(shrinkAnim, 0.5f)); // 0.5f = duration of shrink animation
                }
            }
        }
        else
        {
            isFirstRun = false; // Set to false after the first run  
        }

        // Expand the selected button  
        expandAnim.SetBool("Shrink", false);
        expandAnim.SetBool("Expand", true);
        expandButton.transform.GetChild(0).gameObject.SetActive(false);

        // Update button visuals  
        for (int i = 0; i < menuButtons.Length; i++)
        {
            if (i == menuSelector)
            {
                menuButtons[i].GetComponent<Image>().color = btnBlk;
                menuButtons[i].transform.GetChild(0).GetComponent<Text>().color = btnBlk;
            }
            else
            {
                menuButtons[i].transform.GetChild(0).gameObject.SetActive(true);
                menuButtons[i].GetComponent<Image>().enabled = true;
                menuButtons[i].GetComponent<Image>().color = new Color(btnBlk.r, btnBlk.g, btnBlk.b, 1f);
                menuButtons[i].transform.GetChild(0).GetComponent<Text>().color = btnWht;
            }
        }

        // Wait for the expand animation to complete  
        // Bounded: on a screen where the animation never reaches exactly 799, or if time is frozen, the panel used to
        // never open and nothing told the player. Unscaled time so a leaked time scale can't stall it either.
        RectTransform expandRect = menuButtons[menuSelector].GetComponent<RectTransform>();
        float waited = 0f;
        while (expandRect.sizeDelta.y < 799f && waited < ExpandTimeoutSeconds)
        {
            waited += Time.unscaledDeltaTime;
            yield return null;
        }

        // Turn off the expanded button and activate the corresponding panel  
        menuButtons[menuSelector].gameObject.SetActive(false);
        switch (menuSelector)
        {
            case 0:
                TournyWindow(true);
                break;
            case 1:
                PlayerEquip(true);
                break;
            case 2:
                TeamWindow(true);
                break;
            case 3:
                Sponsors(true);
                break;
            case 4:
                TrainingWindow(true);   // slot 4 used to be Standings
                break;
            case 5:
                break;
        }
    }

    IEnumerator ResetShrink(Animator anim, float delay)
        {
            yield return new WaitForSeconds(delay);
            anim.SetBool("Shrink", false);
        }

    }


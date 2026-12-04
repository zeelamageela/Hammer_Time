using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using TigerForge;
using System.Net.Security;
using System;
using System.Linq;

/// <summary>
/// CareerManager - Main controller for career mode progression and save/load
/// 
/// SAVE SYSTEM:
/// - Uses JSON-based save system (CareerSaveService)
/// - Auto-save enabled by default (30-second intervals)
/// - Supports mid-game and mid-tournament saves
/// - Separate high score system (HighScoreService) for all-time leaderboards
/// 
/// Save Location: Application.persistentDataPath/career_save.json
/// High Scores: Application.persistentDataPath/high_scores.json
/// </summary>
public class CareerManager : MonoBehaviour
{
    // XP and Reward Constants
    private const float XP_TOUR_WIN = 100f;
    private const float XP_TOUR_TOP4 = 60f;
    private const float XP_TOUR_PARTICIPATION = 30f;
    private const float XP_CHAMPIONSHIP_WIN = 200f;
    private const float XP_CHAMPIONSHIP_TOP4 = 120f;
    private const float XP_CHAMPIONSHIP_PARTICIPATION = 60f;
    private const float XP_QUALIFIER_SUCCESS = 50f;
    private const float XP_QUALIFIER_PARTICIPATION = 20f;
    private const float XP_LOCAL_WIN = 40f;
    private const float XP_LOCAL_TOP4 = 20f;
    private const float XP_LOCAL_PARTICIPATION = 10f;
    private const float XP_TOP5_BONUS = 5f;
    private const float XP_QUALIFIER_BONUS = 25f;
    private const float XP_PER_WIN = 3f;
    private const float XP_PER_LOSS = 1f;
    
    // Team Generation Constants
    // DIFFICULTY TUNING: Starting opponents are harder (170 base instead of 150)
    // but progression is slower (20 points/week instead of 30)
    // This creates a challenging early game with steady difficulty ramp
    private const int BASE_STAT_TOTAL = 170;  // Harder starting opponents
    private const int MAX_STAT_TOTAL = 250;   // Slightly higher ceiling
    private const int STAT_VARIATION = 5;
    private const int PLAYERS_PER_TEAM = 4;
    private const int NUM_STATS = 6;
    
    // Starting Values
    private const float STARTING_CASH = 1000f;
    private const int STARTING_STAT_VALUE = 45;
    
    // Misc Constants
    private const int TOP_RANK_THRESHOLD = 5;
    private const int HIGH_SCORE_MAX_ENTRIES = 100;
    
    // Auto-save Configuration
    private const float AUTO_SAVE_INTERVAL = 30f; // Auto-save every 30 seconds
    private float autoSaveTimer = 0f;
    private bool enableAutoSave = true;
    
    public static CareerManager instance;
    TournySettings ts;
    CareerSettings cs;

    public string debug = "blank";
    public int week;
    public int seasonLength;
    public string playerName;
    public string teamName;
    public string homeCountry = League.DefaultCountry;   // code, see League.Countries
    public string homeClub = League.DefaultClub;
    public Color teamColour;
    public int playerTeamIndex;
    public float earnings;
    public float cash;
    public float cashDelta;
    public Vector2 record;
    public bool provQual;
    public bool tourQual;
    public Vector2 tourRecord;

    public int storyBlock;

    public Player[] activePlayers;

    public Player playerCharacter;

    public float xp;
    public int level;

    public CareerStats cStats;
    public CareerStats oppStats;
    public CareerStats modStats;

    public int skillPoints;

    public int[] cardPUIDList;
    public int[] cardSponsorIDList;
    public int[] activeCardIDList;
    public int[] playedCardIDList;
    public int[] activeCardLengthList;
    public float sponsorIncome;   // what the signed sponsors pay each week (SponsorManager keeps it; result bonuses are multiples of it)

    public int[] activeEquipID;
    public int[] inventoryID;

    // Tier (0-4) of the equipped handle, kept up to date by EquipmentManager. The match scene has no
    // EquipmentManager, so SweeperManager reads it from here to pick the broom art.
    public int activeHandleTier;

    // Levels bought in the Training menu, one entry per TrainingTrack (0-4 each). See TrainingCatalog.
    public int[] trainingLevels;

    /// <summary>What the bought training gives on top of the base stats (see TrainingCatalog).</summary>
    public CareerStats TrainingBonus { get { return TrainingCatalog.StatBonus(trainingLevels); } }

    /// <summary>
    /// What the equipped gear gives, worked out fresh from the four equipped items whenever they change (EquipmentManager.RefreshEquipmentBonus).
    /// Not saved: it is rebuilt when a career loads. (modStats is a running total that is only for the Team screen; do not use it for play.)
    /// </summary>
    [System.NonSerialized] public CareerStats equipmentBonus = new CareerStats();

    /// <summary>Gear plus training: what a match adds to the player team's skills (the sweepers, and the shooter's aim and weight).</summary>
    public CareerStats SkillBonus { get { return SkillBonuses.Combine(equipmentBonus, TrainingBonus); } }

    // what gives this career's venues their own ice (see VenueIce); 0 until first needed
    [SerializeField] int iceSeed;
    public int IceSeed { get { if (iceSeed == 0) iceSeed = UnityEngine.Random.Range(1, int.MaxValue); return iceSeed; } }

    public bool inProgress;
    public int season;
    public bool loadedFromSave;

    // The shop/owned equipment collections live on the arena's EquipmentManager, which doesn't exist in match scenes.
    // The last copy seen is kept here so a save made from a match scene doesn't erase it.
    [System.NonSerialized] EquipmentCollectionData lastEquipmentSnapshot;

    static EquipmentCollectionData ReadEquipmentFromDisk()
    {
        var onDisk = CareerSaveService.LoadCareer();
        var eq = onDisk != null ? onDisk.allEquipment : null;
        return eq != null && eq.handles != null && eq.handles.Count > 0 ? eq : null;
    }
    public List<int> tournyResults;

    [SerializeField]
    public Player[] playerPool; // Editable in the Inspector
    [SerializeField]
    public Team[] teamPool;

    public int totalTeams;
    public int totalTourTeams;
    public int provTeams;

    public Vector4[] teamRecords;
    public Vector4[] tourRecords;
    public Team playerTeam;
    public Team[] teams;
    public Team[] tourTeams;
    public Team[] currentTournyTeams;
    public Tourny currentTourny;

    public CashGamePlayers[] cgp;

    public List<Standings_List> provRankList;
    public List<TourStandings_List> tourRankList;

    public Tourny[] tournies;
    public Tourny[] tour;
    public Tourny[] prov;
    public Tourny[] champ;
    public Tourny[] activeTournies;

    public bool[] coachDialogue;

    public bool[] qualDialogue;
    public bool[] reviewDialogue;
    public bool[] introDialogue;
    public bool[] helpDialogue;
    public bool[] strategyDialogue;
    public bool[] storyDialogue;

    public float costPerWeek;
    public bool teamPaid;
    List<Standings_List> allTimeList;
    public List<bool> allTimeTrophyList;
    public List<bool> currentTrophyList;

    public bool gameOver = false;

    // club night results, championship fields and winners for the season
    [System.NonSerialized] public ChampionshipBook championshipBook = new ChampionshipBook();

    // Which ending (index into GameOverDialogue.endings) the main menu should play. Not saved: gameOver isn't either,
    // so after a relaunch the ending is simply re-detected when the career is continued.
    [System.NonSerialized] public int endScenario = -1;

    // CRITICAL: Preserve completion IDs between load and TournySelector creation
    // These are populated on load and consumed by TournySelector.SetUp()
    private List<int> pendingCompletedTournamentIDs = new List<int>();
    private List<int> pendingTrophyWonIDs = new List<int>();
    private bool pendingTourChampionshipComplete = false;
    private bool pendingProvChampionshipComplete = false;
    private bool pendingTourChampionshipTrophy = false;
    private bool pendingProvChampionshipTrophy = false;

    // While true, SaveCareer does nothing. Set when an event is picked (fee paid, event marked complete) and cleared
    // when the game actually starts or the player backs out, so a pause/autosave on the Confirm screen can't persist
    // that half-finished state. Also cleared on every scene load so it can never stay stuck.
    [System.NonSerialized] public bool saveDeferred;

    private void OnEnable()
    {
        UnityEngine.SceneManagement.SceneManager.sceneLoaded += ClearSaveDeferred;
    }

    private void OnDisable()
    {
        UnityEngine.SceneManagement.SceneManager.sceneLoaded -= ClearSaveDeferred;
    }

    private void ClearSaveDeferred(UnityEngine.SceneManagement.Scene scene, UnityEngine.SceneManagement.LoadSceneMode mode)
    {
        saveDeferred = false;
    }

    private void Awake()
    {
        DontDestroyOnLoad(gameObject);

        if (instance == null)
        {
            instance = this;
        }
        else
        {
            // Switched off at once: Destroy waits until the end of the frame, and until then another object's
            // Start could find this blank copy and use it instead of the real one.
            gameObject.SetActive(false);
            Destroy(gameObject);
            return;
        }

        // Add debug quick test game component (press Q anywhere to test)
        if (GetComponent<QuickTestGame>() == null)
        {
            gameObject.AddComponent<QuickTestGame>();
        }
    }

    private void Start()
    {
        tourRankList = new List<TourStandings_List>();
        provRankList = new List<Standings_List>();
        tournyResults = new List<int>();
        
        // CRITICAL FIX: Don't auto-load career here
        // Let TournySelector.SetUp() handle loading when it's ready
        // This prevents trying to load before save is deleted for new careers
        GameLog.Info("[CareerManager] Start() - initialization complete, waiting for TournySelector");
    }

    private void Update()
    {
        // Auto-save timer
        if (enableAutoSave)
        {
            autoSaveTimer += Time.deltaTime;
            
            if (autoSaveTimer >= AUTO_SAVE_INTERVAL)
            {
                autoSaveTimer = 0f;
                AutoSave();
            }
        }
    }
    
    /// <summary>
    /// iOS lifecycle handler - called when app is backgrounded or resumed
    /// </summary>
    private void OnApplicationPause(bool pauseStatus)
    {
        if (pauseStatus)
        {
            // App going to background on iOS - save immediately
            GameLog.Info("[CareerManager] App pausing - forcing save");
            SaveCareer();
            
            // Disable auto-save while backgrounded to save battery
            SetAutoSave(false);
        }
        else
        {
            // App resumed - re-enable auto-save
            GameLog.Info("[CareerManager] App resumed - enabling auto-save");
            SetAutoSave(true);
            autoSaveTimer = 0f; // Reset timer
        }
    }
    
    /// <summary>
    /// iOS lifecycle handler - called when app is closing
    /// </summary>
    private void OnApplicationQuit()
    {
        // Final save before app closes
        GameLog.Info("[CareerManager] App quitting - final save");
        SaveCareer();
    }
    private void UpdateCharacter()
    {
        if (playerCharacter == null)
            return;

        playerCharacter.name = playerName;
        // id is not stored in CareerManager, but you can add it if needed
        // description is not stored in CareerManager, but you can add it if needed
        // cost, image, active, view are not typically stored in CareerManager

        // Main stats
        playerCharacter.weight = cStats.weightAccuracy;
        playerCharacter.finesse = cStats.finesseAccuracy;
        playerCharacter.aim = cStats.aimAccuracy;
        playerCharacter.sweepStrength = cStats.sweepStrength;
        playerCharacter.sweepEnduro = cStats.sweepEndurance;
        playerCharacter.sweepCohesion = cStats.sweepCohesion;

        // Opponent stats
        playerCharacter.oppDraw = oppStats.weightAccuracy;
        playerCharacter.oppGuard = oppStats.finesseAccuracy;
        playerCharacter.oppTakeOut = oppStats.aimAccuracy;
        playerCharacter.oppStrength = oppStats.sweepStrength;
        playerCharacter.oppEnduro = oppStats.sweepEndurance;
        playerCharacter.oppCohesion = oppStats.sweepCohesion;
    }

    public void LoadSettings()
    {
        cs = FindFirstObjectByType<CareerSettings>();

        playerName = cs.playerName;
        teamName = cs.teamName;
        homeCountry = League.ValidCountry(cs.homeCountry);
        homeClub = cs.homeClub;
        teamColour = cs.teamColour;
        season = cs.season;
        week = cs.week;
        seasonLength = 36;
        totalTeams = 32;
        tourRecord = cs.tourRecord;
        record = cs.record;
        totalTourTeams = 16;
        provTeams = 16;
        
        // CRITICAL FIX: Don't save here! This was overwriting the save file with empty tournament data
        // LoadSettings() is called from CareerSettings.LoadToCM() BEFORE entering the arena
        // At this point, TournySelector doesn't exist yet, so ToSaveData() gets zero tournaments
        // The save will happen naturally when entering the arena scene
        GameLog.Info("[CareerManager] LoadSettings complete - NOT saving (to preserve tournament data)");
    }

    public void LoadCareer(
    GameSettingsPersist gsp = null,
    TournySelector tSel = null,
    StorylineManager slm = null,
    TeamMenu teamSel = null,
    SponsorManager pUpM = null,
    GameManager gm = null,
    EquipmentManager em = null)
    {
        // Auto-find if not provided
        if (gsp == null) gsp = FindFirstObjectByType<GameSettingsPersist>();
        if (tSel == null) tSel = FindFirstObjectByType<TournySelector>();
        if (slm == null) slm = FindFirstObjectByType<StorylineManager>();
        if (teamSel == null) teamSel = FindFirstObjectByType<TeamMenu>();
        if (pUpM == null) pUpM = FindFirstObjectByType<SponsorManager>();
        if (gm == null) gm = FindFirstObjectByType<GameManager>();
        if (em == null) em = FindFirstObjectByType<EquipmentManager>();

        GameLog.Info("Loading in CM 2");
        GameLog.Info(Application.persistentDataPath);

        ClearRankLists();
        
        // Use JSON save system
        LoadCareerJSON(gsp, tSel, slm, teamSel, pUpM, em);
    }
    
    /// <summary>
    /// New JSON-based save loading
    /// </summary>
    private void LoadCareerJSON(
        GameSettingsPersist gsp,
        TournySelector tSel,
        StorylineManager slm,
        TeamMenu teamSel,
        SponsorManager pUpM,
        EquipmentManager em)
    {
        try
        {
            // Load from JSON
            CareerSaveData saveData = CareerSaveService.LoadCareer();
            
            if (saveData == null)
            {
                Debug.LogWarning("[CareerManager] No save data found - starting fresh career");
                return;
            }
            
            // Validate save data version
            if (saveData.version != 1)
            {
                Debug.LogError($"[CareerManager] Unsupported save version {saveData.version}. Expected version 1.");
                CareerSaveService.PreserveFailedLoad();
                Debug.LogWarning("[CareerManager] Save file may be corrupted or from incompatible version");
                return;
            }
            
            GameLog.Info($"[CareerManager] Loading career save from {saveData.saveDate}");
            
        // CRITICAL FIX: Apply tournament data to TournySelector FIRST
        // This ensures tournament completion status is restored before SetActiveTournies() is called
        if (tSel != null)
        {
            GameLog.Info($"[CareerManager] Applying tournament completion data to TournySelector BEFORE any other loading");
            ApplyTournamentData(tSel, saveData);
            GameLog.Info($"[CareerManager] Tournament completion data applied successfully");
        }
        else
        {
            Debug.LogWarning($"[CareerManager] TournySelector is NULL - storing completion IDs for later sync");
            // CRITICAL: Store completion IDs temporarily until TournySelector exists
            // Don't try to restore to CM arrays - they're stale/reset!
            StorePendingCompletionData(saveData);
        }
            
            // Apply save data to CareerManager
            LoadFromSaveData(saveData);
            
            // Apply dialogue data to StorylineManager
            if (slm != null && saveData.dialogueFlags != null)
            {
                slm.blockIndex = saveData.dialogueFlags.storyBlockIndex;
            }
            
            // Equipment data is already restored from save file directly into EquipmentManager
            // Now sync the equipment UI and stats
            if (em != null)
            {
                GameLog.Info("[CareerManager] Refreshing equipment manager after load");
                em.SetInventory(); // This will rebuild inventory and apply equipment stats
            }
            
            // Refresh SponsorManager with loaded card/sponsor data
            if (pUpM != null)
            {
                GameLog.Info("[CareerManager] Refreshing sponsor manager after load");
                pUpM.SetUp(); // This will rebuild active cards and available sponsors from loaded IDs
            }
            
            // Refresh TeamMenu with loaded team data
            if (teamSel != null && activePlayers != null && activePlayers.Length > 0)
            {
                GameLog.Info("[CareerManager] Refreshing team menu after load");
                teamSel.activePlayers = activePlayers; // Sync the active players
                // TeamMenu will refresh itself when the menu is opened via TeamMenuOpen()
            }
            
            // Restore tournament state if tournament was in progress
            if (saveData.currentTournamentState != null && saveData.currentGameState != null && saveData.currentGameState.tournyInProgress)
            {
                RestoreTournamentState(saveData.currentTournamentState, gsp);
            }
            
            // CRITICAL FIX: Always restore game state flags, even if game is not in progress
            // This ensures tournyInProgress and justFinishedGame are restored correctly
            if (saveData.currentGameState != null && gsp != null)
            {
                // CRITICAL: Null-safe flag restoration
                try
                {
                    gsp.gameInProgress = saveData.currentGameState.gameInProgress;
                    gsp.tournyInProgress = saveData.currentGameState.tournyInProgress;
                    gsp.justFinishedGame = saveData.currentGameState.justFinishedGame;
                    gsp.inEndMenu = saveData.currentGameState.inEndMenu;
                    
                    GameLog.Info($"[CareerManager] Restored flags from save - gameInProgress: {gsp.gameInProgress}, tournyInProgress: {gsp.tournyInProgress}, justFinishedGame: {gsp.justFinishedGame}, inEndMenu: {gsp.inEndMenu}");
                    GameLog.Info($"[CareerManager] Save data had - gameInProgress: {saveData.currentGameState.gameInProgress}, tournyInProgress: {saveData.currentGameState.tournyInProgress}, justFinishedGame: {saveData.currentGameState.justFinishedGame}");
                    
                    // Always restore saved game state whenever it exists.
                    // This covers tournament games that are set up but not yet actively in progress,
                    // as well as games loaded from the End Menu or mid-game resumes.
                    RestoreGameState(saveData.currentGameState, gsp);
                }
                catch (Exception flagEx)
                {
                    Debug.LogError($"[CareerManager] Error restoring game state flags: {flagEx.Message}");
                    Debug.LogWarning("[CareerManager] Clearing all game state flags to prevent corruption");
                    // Graceful fallback - clear all game flags
                    gsp.gameInProgress = false;
                    gsp.inEndMenu = false;
                    gsp.justFinishedGame = false;
                }
            }
            else
            {
                Debug.LogWarning($"[CareerManager] Could not restore flags - currentGameState is null: {saveData.currentGameState == null}, gsp is null: {gsp == null}");
                if (gsp != null)
                {
                    // Ensure flags are cleared if no game state data
                    gsp.gameInProgress = false;
                    gsp.inEndMenu = false;
                    gsp.justFinishedGame = false;
                }
            }
            
            GameLog.Info("[CareerManager] Career loaded successfully from JSON");
        }
        catch (Exception ex)
        {
            Debug.LogError($"[CareerManager] Failed to load career from JSON: {ex.Message}");
            CareerSaveService.PreserveFailedLoad();
            Debug.LogError($"[CareerManager] Stack trace: {ex.StackTrace}");
            Debug.LogWarning("[CareerManager] Career load failed - starting fresh or check save file integrity");
        }
    }
    
    /// <summary>
    /// Applies tournament completion data using simple ID lists
    /// Source of truth: TournySelector arrays (fresh ScriptableObjects each time)
    /// </summary>
    private void ApplyTournamentData(TournySelector tSel, CareerSaveData saveData)
    {
        if (tSel == null)
        {
            Debug.LogWarning("[CareerManager] TournySelector is null in ApplyTournamentData");
            return;
        }
        
        GameLog.Info($"[CareerManager] ApplyTournamentData - Restoring from ID lists (completed: {saveData.completedTournamentIDs?.Count ?? 0}, trophies: {saveData.trophyWonIDs?.Count ?? 0})");
        
        // Restore completed tournaments
        if (saveData.completedTournamentIDs != null && saveData.completedTournamentIDs.Count > 0)
        {
            // Check tour tournaments
            if (tSel.tour != null)
            {
                foreach (var tourny in tSel.tour)
                {
                    if (tourny != null && saveData.completedTournamentIDs.Contains(tourny.id))
                    {
                        tourny.complete = true;
                        GameLog.Info($"  ? Marked tour '{tourny.name}' (ID {tourny.id}) as complete");
                    }
                }
            }
            
            // Check provincial tournaments
            if (tSel.provQual != null)
            {
                foreach (var tourny in tSel.provQual)
                {
                    if (tourny != null && saveData.completedTournamentIDs.Contains(tourny.id))
                    {
                        tourny.complete = true;
                        GameLog.Info($"  ? Marked qualifier '{tourny.name}' (ID {tourny.id}) as complete");
                    }
                }
            }
            
            // Check regular tournaments
            if (tSel.tournies != null)
            {
                foreach (var tourny in tSel.tournies)
                {
                    if (tourny != null && saveData.completedTournamentIDs.Contains(tourny.id))
                    {
                        tourny.complete = true;
                        GameLog.Info($"  ? Marked tournament '{tourny.name}' (ID {tourny.id}) as complete");
                    }
                }
            }
        }
        
        // Restore trophy wins
        if (saveData.trophyWonIDs != null && saveData.trophyWonIDs.Count > 0)
        {
            // Check tour tournaments
            if (tSel.tour != null)
            {
                foreach (var tourny in tSel.tour)
                {
                    if (tourny != null && saveData.trophyWonIDs.Contains(tourny.id))
                    {
                        tourny.trophyWon = true;
                        GameLog.Info($"  ?? Marked tour '{tourny.name}' (ID {tourny.id}) trophy won");
                    }
                }
            }
            
            // Check provincial tournaments
            if (tSel.provQual != null)
            {
                foreach (var tourny in tSel.provQual)
                {
                    if (tourny != null && saveData.trophyWonIDs.Contains(tourny.id))
                    {
                        tourny.trophyWon = true;
                        GameLog.Info($"  ?? Marked qualifier '{tourny.name}' (ID {tourny.id}) trophy won");
                    }
                }
            }
            
            // Check regular tournaments
            if (tSel.tournies != null)
            {
                foreach (var tourny in tSel.tournies)
                {
                    if (tourny != null && saveData.trophyWonIDs.Contains(tourny.id))
                    {
                        tourny.trophyWon = true;
                        GameLog.Info($"  ?? Marked tournament '{tourny.name}' (ID {tourny.id}) trophy won");
                    }
                }
            }
        }
        
        // Apply championship completion
        if (tSel.tourChampionship != null)
        {
            tSel.tourChampionship.complete = saveData.tourChampionshipComplete;
            tSel.tourChampionship.trophyWon = saveData.tourChampionshipTrophy;
            GameLog.Info($"[CareerManager] Tour Championship: complete={saveData.tourChampionshipComplete}");
        }
        if (tSel.provChampionship != null)
        {
            tSel.provChampionship.complete = saveData.provChampionshipComplete;
            tSel.provChampionship.trophyWon = saveData.provChampionshipTrophy;
            GameLog.Info($"[CareerManager] Prov Championship: complete={saveData.provChampionshipComplete}");
        }
        
        GameLog.Info("[CareerManager] ? Tournament completion restored from ID lists");
    }

    /// <summary>The money list and tour list the profile and the championship places are read from.</summary>
    public void RebuildRankLists()
    {
        provRankList = Standings.Money(teams).Select(t => new Standings_List(t)).ToList();
        tourRankList = Standings.Tour(tourTeams).Select(t => new TourStandings_List(t)).ToList();
    }

    private void ClearRankLists()
    {
        provRankList?.Clear();
        tourRankList?.Clear();
    }
    
    /// <summary>
    /// Stores completion IDs temporarily when TournySelector doesn't exist yet
    /// These will be consumed by TournySelector.SetUp() or ApplyPendingCompletionData()
    /// </summary>
    private void StorePendingCompletionData(CareerSaveData saveData)
    {
        GameLog.Info($"[CareerManager] StorePendingCompletionData - Preserving completion IDs until TournySelector loads");
        
        // Store completion IDs
        pendingCompletedTournamentIDs = new List<int>(saveData.completedTournamentIDs ?? new List<int>());
        pendingTrophyWonIDs = new List<int>(saveData.trophyWonIDs ?? new List<int>());
        pendingTourChampionshipComplete = saveData.tourChampionshipComplete;
        pendingProvChampionshipComplete = saveData.provChampionshipComplete;
        pendingTourChampionshipTrophy = saveData.tourChampionshipTrophy;
        pendingProvChampionshipTrophy = saveData.provChampionshipTrophy;
        
        GameLog.Info($"  Stored {pendingCompletedTournamentIDs.Count} completed IDs: [{string.Join(", ", pendingCompletedTournamentIDs)}]");
        GameLog.Info($"  Stored {pendingTrophyWonIDs.Count} trophy IDs: [{string.Join(", ", pendingTrophyWonIDs)}]");
        GameLog.Info($"  Tour Championship: {pendingTourChampionshipComplete}, Prov Championship: {pendingProvChampionshipComplete}");
        GameLog.Info($"[CareerManager] ? Completion IDs preserved - will be applied when TournySelector loads");
    }
    
    /// <summary>
    /// Applies pending completion data to TournySelector when it becomes available
    /// Called by TournySelector.SetUp() after LoadCareer()
    /// </summary>
    public void ApplyPendingCompletionData(TournySelector tSel)
    {
        if (tSel == null)
        {
            Debug.LogWarning("[CareerManager] Cannot apply pending completion - TournySelector is null");
            return;
        }
        
        if (pendingCompletedTournamentIDs.Count == 0 && pendingTrophyWonIDs.Count == 0 && 
            !pendingTourChampionshipComplete && !pendingProvChampionshipComplete)
        {
            GameLog.Info("[CareerManager] No pending completion data to apply");
            return;
        }
        
        GameLog.Info($"[CareerManager] ApplyPendingCompletionData - Applying stored completion IDs to TournySelector");
        GameLog.Info($"  Completed IDs to apply: {pendingCompletedTournamentIDs.Count}");
        GameLog.Info($"  Trophy IDs to apply: {pendingTrophyWonIDs.Count}");
        
        int restoredCount = 0;
        int trophyCount = 0;
        
        // Restore completed tournaments
        if (pendingCompletedTournamentIDs.Count > 0)
        {
            // Check tour tournaments
            if (tSel.tour != null)
            {
                foreach (var tourny in tSel.tour)
                {
                    if (tourny != null && pendingCompletedTournamentIDs.Contains(tourny.id))
                    {
                        tourny.complete = true;
                        restoredCount++;
                        GameLog.Info($"    ? Marked tour '{tourny.name}' (ID {tourny.id}) as complete");
                    }
                }
            }
            
            // Check provincial tournaments
            if (tSel.provQual != null)
            {
                foreach (var tourny in tSel.provQual)
                {
                    if (tourny != null && pendingCompletedTournamentIDs.Contains(tourny.id))
                    {
                        tourny.complete = true;
                        restoredCount++;
                        GameLog.Info($"    ? Marked qualifier '{tourny.name}' (ID {tourny.id}) as complete");
                    }
                }
            }
            
            // Check regular tournaments
            if (tSel.tournies != null)
            {
                foreach (var tourny in tSel.tournies)
                {
                    if (tourny != null && pendingCompletedTournamentIDs.Contains(tourny.id))
                    {
                        tourny.complete = true;
                        restoredCount++;
                        GameLog.Info($"    ? Marked tournament '{tourny.name}' (ID {tourny.id}) as complete");
                    }
                }
            }
        }
        
        // Restore trophy wins
        if (pendingTrophyWonIDs.Count > 0)
        {
            if (tSel.tour != null)
            {
                foreach (var tourny in tSel.tour)
                {
                    if (tourny != null && pendingTrophyWonIDs.Contains(tourny.id))
                    {
                        tourny.trophyWon = true;
                        trophyCount++;
                        GameLog.Info($"    ?? Marked tour '{tourny.name}' (ID {tourny.id}) trophy won");
                    }
                }
            }
            
            if (tSel.provQual != null)
            {
                foreach (var tourny in tSel.provQual)
                {
                    if (tourny != null && pendingTrophyWonIDs.Contains(tourny.id))
                    {
                        tourny.trophyWon = true;
                        trophyCount++;
                        GameLog.Info($"    ?? Marked qualifier '{tourny.name}' (ID {tourny.id}) trophy won");
                    }
                }
            }
            
            if (tSel.tournies != null)
            {
                foreach (var tourny in tSel.tournies)
                {
                    if (tourny != null && pendingTrophyWonIDs.Contains(tourny.id))
                    {
                        tourny.trophyWon = true;
                        trophyCount++;
                        GameLog.Info($"    ?? Marked tournament '{tourny.name}' (ID {tourny.id}) trophy won");
                    }
                }
            }
        }
        
        // Apply championships
        if (tSel.tourChampionship != null)
        {
            tSel.tourChampionship.complete = pendingTourChampionshipComplete;
            tSel.tourChampionship.trophyWon = pendingTourChampionshipTrophy;
            if (pendingTourChampionshipComplete)
            {
                restoredCount++;
                GameLog.Info($"    ? Marked Tour Championship as complete");
            }
        }
        
        if (tSel.provChampionship != null)
        {
            tSel.provChampionship.complete = pendingProvChampionshipComplete;
            tSel.provChampionship.trophyWon = pendingProvChampionshipTrophy;
            if (pendingProvChampionshipComplete)
            {
                restoredCount++;
                GameLog.Info($"    ? Marked Prov Championship as complete");
            }
        }
        
        GameLog.Info($"[CareerManager] ? Pending completion applied: {restoredCount} tournaments, {trophyCount} trophies");
        
        // Clear pending data after applying
        pendingCompletedTournamentIDs.Clear();
        pendingTrophyWonIDs.Clear();
        pendingTourChampionshipComplete = false;
        pendingProvChampionshipComplete = false;
        pendingTourChampionshipTrophy = false;
        pendingProvChampionshipTrophy = false;
    }


    // Continue with other helper methods like LoadGameProgress, LoadDialogueStatus, etc.

    // Define all the helper methods with specific loading logic

    /// <summary>
    /// Save high score to persistent leaderboard (survives career deletion)
    /// This is called both during career progression AND at career end
    /// </summary>
    IEnumerator SaveHighScore()
    {
        yield return new WaitForEndOfFrame();
        
        // Find player team
        Team playerTeamData = null;
        for (int i = 0; i < teams.Length; i++)
        {
            if (teams[i].id == playerTeamIndex)
            {
                playerTeamData = teams[i];
                break;
            }
        }
        
        if (playerTeamData == null)
        {
            Debug.LogWarning("[CareerManager] Player team not found in SaveHighScore");
            yield break;
        }
        
        // Format full name
        string fullName = $"{playerName} {teamName}";
        
        // Add to high score service
        HighScoreService.AddCareerEntry(
            playerName: playerName,
            teamName: teamName,
            earnings: earnings,
            season: season,
            wins: (int)record.x,
            losses: (int)record.y,
            trophies: currentTrophyList
        );
        
        GameLog.Info($"[CareerManager] High score saved: {fullName} - ${earnings:N0}");
    }
    
    /// <summary>
    /// Update high score immediately (called after tournaments, week progression, etc.)
    /// This allows players to appear on the leaderboard even if they don't finish their career
    /// </summary>
    public void UpdateHighScore()
    {
        // Don't save if career hasn't really started yet
        if (week < 1 || earnings <= 0)
        {
            return;
        }
        
        // Update current trophy list from tournaments
        UpdateCurrentTrophyList();
        
        // Save to high score service immediately (no coroutine needed)
        HighScoreService.AddCareerEntry(
            playerName: playerName,
            teamName: teamName,
            earnings: earnings,
            season: season,
            wins: (int)record.x,
            losses: (int)record.y,
            trophies: currentTrophyList
        );
        
        GameLog.Info($"[CareerManager] High score updated: {playerName} {teamName} - ${earnings:N0}, {record.x}-{record.y}");
    }
    
    /// <summary>
    /// Update current trophy list from tournament completion status
    /// </summary>
    private void UpdateCurrentTrophyList()
    {
        currentTrophyList = new List<bool>();
        
        // Add regular tournament trophies
        if (tournies != null)
        {
            foreach (var tourny in tournies)
            {
                if (tourny != null)
                {
                    currentTrophyList.Add(tourny.trophyWon);
                }
            }
        }
        
        // Add tour tournament trophies
        if (tour != null)
        {
            foreach (var tourny in tour)
            {
                if (tourny != null)
                {
                    currentTrophyList.Add(tourny.trophyWon);
                }
            }
        }
        
        // Add championship trophies
        if (champ != null && champ.Length >= 2)
        {
            if (champ[0] != null)
            {
                currentTrophyList.Add(champ[0].trophyWon);
            }
            if (champ[1] != null)
            {
                currentTrophyList.Add(champ[1].trophyWon);
            }
        }
        
        AddChampionshipTrophies(currentTrophyList);
        
        GameLog.Info($"[CareerManager] Updated trophy list: {currentTrophyList.Count(t => t)}/{currentTrophyList.Count} won");
    }

    public void SaveTournyState(object tournyStateManager = null, GameSettingsPersist gsp = null)
    {
        // Tournament state is now saved via JSON save system in SaveCareer()
        GameLog.Info("[CareerManager] SaveTournyState called - tournament state saved via SaveCareer()");
        return;
    }

    public void SaveCareer(
    GameSettingsPersist gsp = null,
    TeamMenu teamSel = null,
    TournySelector tSel = null,
    StorylineManager slm = null,
    EquipmentManager em = null,
    SponsorManager sm = null
)
    {
        if (saveDeferred)
        {
            GameLog.Info("[CareerManager] SaveCareer skipped: an event is awaiting confirmation (saveDeferred)");
            return;
        }

        // Never write career save data during the tutorial — it would overwrite valid career state
        // with tutorial-specific game state (wrong team names, rock counts, etc.)
        TutorialGameManager tutGM = TutorialGameManager.Instance;
        if (tutGM != null && tutGM.isTutorialGame)
        {
            GameLog.Info("[CareerManager] SaveCareer skipped: tutorial mode active");
            return;
        }

        // practice stones play on borrowed game settings (see PracticeSession): the save must not see them
        if (PracticeSession.Active)
        {
            GameLog.Info("[CareerManager] SaveCareer skipped: practice stones");
            return;
        }

        // A quick test (Q) borrows the career's stats and training: never write those into the save
        if (QuickTestGame.SessionActive)
        {
            GameLog.Info("[CareerManager] SaveCareer skipped: quick test session active");
            return;
        }

        // Auto-find if not provided
        if (gsp == null) gsp = FindFirstObjectByType<GameSettingsPersist>();
        if (teamSel == null) teamSel = FindFirstObjectByType<TeamMenu>();
        if (tSel == null) tSel = FindFirstObjectByType<TournySelector>();
        if (slm == null) slm = FindFirstObjectByType<StorylineManager>();
        if (em == null) em = FindFirstObjectByType<EquipmentManager>();
        if (sm == null) sm = FindFirstObjectByType<SponsorManager>();

        SaveCareerJSON(gsp, teamSel, tSel, slm, em, sm);
        
        loadedFromSave = false;
    }
    
    /// <summary>
    /// Auto-save method called periodically
    /// </summary>
    private void AutoSave()
    {
        if (gameOver)
        {
            // Don't auto-save if career is over
            return;
        }
        
        GameLog.Info("[CareerManager] Auto-saving...");
        SaveCareer();
    }
    
    /// <summary>
    /// Public method to manually trigger save (optional)
    /// </summary>
    public void ManualSave()
    {
        GameLog.Info("[CareerManager] Manual save triggered");
        SaveCareer();
        autoSaveTimer = 0f; // Reset auto-save timer
    }
    
    /// <summary>
    /// Enable or disable auto-save
    /// </summary>
    public void SetAutoSave(bool enabled)
    {
        enableAutoSave = enabled;
        GameLog.Info($"[CareerManager] Auto-save {(enabled ? "enabled" : "disabled")}");
    }
    
    /// <summary>
    /// Deletes the current career save file
    /// </summary>
    public void DeleteCareerSave()
    {
        CareerSaveService.ArchiveSave();   // keep the previous career recoverable (career_save_replaced.json)
        CareerSaveService.DeleteSave();
        GameLog.Info("[CareerManager] Career save deleted");
    }
    
    /// <summary>
    /// Checks if a save file exists
    /// </summary>
    public bool SaveFileExists()
    {
        return CareerSaveService.SaveExists();
    }
    
    /// <summary>
    /// Gets formatted save file information
    /// </summary>
    public string GetSaveFileInfo()
    {
        return CareerSaveService.GetSaveInfo();
    }

    private bool NormalizeGameStateForSave(GameSettingsPersist gsp, out string reason)
    {
        reason = string.Empty;

        if (gsp == null)
        {
            reason = "GameSettingsPersist is null";
            return false;
        }

        gsp.ends = Mathf.Clamp(gsp.ends, 1, 16);
        gsp.rocks = Mathf.Clamp(gsp.rocks, 1, 8);
        gsp.endCurrent = Mathf.Clamp(gsp.endCurrent, 0, gsp.ends);
        gsp.rockCurrent = Mathf.Clamp(gsp.rockCurrent, -1, 15);
        gsp.redScore = Mathf.Max(0, gsp.redScore);
        gsp.yellowScore = Mathf.Max(0, gsp.yellowScore);

        if (string.IsNullOrWhiteSpace(gsp.redTeamName) && gsp.redTeam != null && !string.IsNullOrWhiteSpace(gsp.redTeam.name))
            gsp.redTeamName = gsp.redTeam.name;

        if (string.IsNullOrWhiteSpace(gsp.yellowTeamName) && gsp.yellowTeam != null && !string.IsNullOrWhiteSpace(gsp.yellowTeam.name))
            gsp.yellowTeamName = gsp.yellowTeam.name;

        if (string.IsNullOrWhiteSpace(gsp.redTeamName))
            gsp.redTeamName = "Red";

        if (string.IsNullOrWhiteSpace(gsp.yellowTeamName))
            gsp.yellowTeamName = "Yellow";

        if (gsp.score == null)
        {
            gsp.score = new Vector2Int[gsp.ends];
            for (int i = 0; i < gsp.score.Length; i++)
                gsp.score[i] = new Vector2Int(0, 0);
        }
        else if (gsp.score.Length < gsp.ends)
        {
            Vector2Int[] expanded = new Vector2Int[gsp.ends];
            for (int i = 0; i < expanded.Length; i++)
                expanded[i] = i < gsp.score.Length ? gsp.score[i] : new Vector2Int(0, 0);
            gsp.score = expanded;
        }

        if (gsp.gameInProgress)
        {
            if (string.IsNullOrWhiteSpace(gsp.redTeamName) || string.IsNullOrWhiteSpace(gsp.yellowTeamName))
            {
                reason = "team names are still empty";
                return false;
            }

            if (gsp.rockCurrent > 15)
            {
                reason = $"invalid rockCurrent {gsp.rockCurrent}";
                return false;
            }
        }

        return true;
    }

    private bool IsTutorialStateStableForSave(GameSettingsPersist gsp)
    {
        TutorialGameManager tutorialGameManager = TutorialGameManager.Instance;
        if (tutorialGameManager == null || !tutorialGameManager.isTutorialGame)
            return true;

        bool hasTeamNames = !string.IsNullOrWhiteSpace(gsp.redTeamName) && !string.IsNullOrWhiteSpace(gsp.yellowTeamName);
        bool hasValidRocks = gsp.rocks >= 1 && gsp.rocks <= 8;
        bool hasValidRockCurrent = gsp.rockCurrent >= -1 && gsp.rockCurrent <= 15;
        bool hasScoreArray = gsp.score != null && gsp.score.Length >= gsp.ends;

        return hasTeamNames && hasValidRocks && hasValidRockCurrent && hasScoreArray;
    }
    
    /// <summary>
    /// New JSON-based save
    /// </summary>
    private void SaveCareerJSON(
        GameSettingsPersist gsp,
        TeamMenu teamSel,
        TournySelector tSel,
        StorylineManager slm,
        EquipmentManager em,
        SponsorManager sm)
    {
        try
        {
            // Convert current state to save data
            CareerSaveData saveData = ToSaveData();
            
            // CRITICAL FIX: Save game state if EITHER game is in progress OR tournament is in progress
            // This ensures we save justFinishedGame and tournyInProgress flags even after game ends
            if (gsp != null && (gsp.gameInProgress || gsp.tournyInProgress))
            {
                // Normalize all game state fields before saving so we never write garbage values.
                // This runs every save; it corrects bad values in-place rather than blocking the save.
                NormalizeGameStateForSave(gsp, out _);

                // CRITICAL: Validate rocks value before saving
                if (gsp.rocks <= 0 || gsp.rocks > 8)
                {
                    Debug.LogWarning($"[CareerManager] Invalid gsp.rocks={gsp.rocks} detected before save! This should be 1-8. Correcting to 8.");
                    gsp.rocks = 8;
                }
                
                GameLog.Info($"[CareerManager] Saving game state - gameInProgress:{gsp.gameInProgress}, tournyInProgress:{gsp.tournyInProgress}, rocks:{gsp.rocks}, score array length:{(gsp.score != null ? gsp.score.Length : 0)}");
                
                saveData.currentGameState = new GameStateData
                {
                    gameInProgress = gsp.gameInProgress,
                    tournyInProgress = gsp.tournyInProgress,
                    justFinishedGame = gsp.justFinishedGame,  // CRITICAL: Save justFinishedGame flag!
                    inEndMenu = gsp.inEndMenu,  // CRITICAL: Save inEndMenu flag!
                    tournyIntroShown = gsp.tournyIntroShown,  // Save whether intro has been shown
                    isTournyGame = gsp.tourny,
                    ends = gsp.ends,
                    currentEnd = gsp.endCurrent,
                    rocks = gsp.rocks > 0 ? gsp.rocks : 8,  // Safety: Never save 0 or negative rocks
                    currentRock = gsp.rockCurrent,
                    redHammer = gsp.redHammer,
                    aiYellow = gsp.aiYellow,
                    aiRed = gsp.aiRed,
                    yellowScore = gsp.yellowScore,
                    redScore = gsp.redScore,
                    yellowTeamName = gsp.yellowTeamName,
                    redTeamName = gsp.redTeamName
                };
                
                // Save rock positions
                if (gsp.rockPos != null)
                {
                    foreach (var pos in gsp.rockPos)
                    {
                        saveData.currentGameState.rockPositions.Add(new Vector2Data(pos));
                    }
                }
                
                if (gsp.rockInPlay != null)
                {
                    saveData.currentGameState.rockInPlay.AddRange(gsp.rockInPlay);
                }
                
                
                if (gsp.score != null)
                {
                    GameLog.Info($"[CareerManager] Saving {gsp.score.Length} end scores to game state");
                    for (int i = 0; i < gsp.score.Length; i++)
                    {
                        saveData.currentGameState.endScores.Add(new Vector2IntData(gsp.score[i]));
                        GameLog.Info($"[CareerManager]   Saving End {i+1}: Red={gsp.score[i].x}, Yellow={gsp.score[i].y}");
                    }
                }
                else
                {
                    Debug.LogWarning("[CareerManager] gsp.score is NULL - no end scores saved!");
                }
            }
            
            // Add tournament state if tournament is in progress
            if (gsp != null && gsp.tournyInProgress && currentTourny != null)
            {
                saveData.currentTournamentState = CaptureTournamentState(gsp);
            }
            
            // Save using the service
            bool success = CareerSaveService.SaveCareer(saveData);
            
            if (success)
            {
                GameLog.Info($"[CareerManager] Career saved successfully to JSON (Week {week}, Season {season})");
            }
            else
            {
                Debug.LogError("[CareerManager] Failed to save career to JSON - CareerSaveService returned false");
            }
        }
        catch (Exception ex)
        {
            Debug.LogError($"[CareerManager] Exception during JSON save: {ex.Message}");
            Debug.LogError($"[CareerManager] Stack trace: {ex.StackTrace}");
            Debug.LogError("[CareerManager] Save operation failed - career progress may not be saved!");
        }
    }
    
    public void SetupTourny(TournySelector tSel, GameSettingsPersist gsp)
    {
        if (tSel != null)
        {
            currentTourny = tSel.currentTourny;
        }

        if (currentTourny == null)
        {
            Debug.LogError("[CareerManager] SetupTourny called without a current tournament selected");
            return;
        }

        gsp.tournyIntroShown = false;  // Reset flag for new tournament
        Standings.MarkPlayer(playerTeamIndex, teams, tourTeams);
        teamRecords = new Vector4[0];   // the event sets its teams' histories aside when it starts
        Shuffle(teams);
        currentTournyTeams = new Team[currentTourny.teams];

        bool inList = false;
        
        // ? FIX: World Tour events are NO LONGER KO3 format!
        // They now use Page Playoff system like regular tournaments
        if (currentTourny.clubNight)
        {
            // the player and three others from the home club
            gsp.KO3 = false;
            gsp.KO1 = false;
            gsp.cashGame = false;
            var away = championshipBook.InChampionship(week);      // clubmates playing for a title tonight
            currentTournyTeams = ClubNight.Field(teams.Where(t => t != null && !away.Contains(t.id)).ToList(),
                                                 playerTeamIndex, currentTourny.teams, n => UnityEngine.Random.Range(0, n));
        }
        else if (currentTourny.championship && championshipBook.Field(currentTourny.id) != null)
        {
            // the teams that qualified (see Championships)
            gsp.KO3 = false;
            gsp.KO1 = false;
            gsp.cashGame = false;
            currentTournyTeams = championshipBook.Field(currentTourny.id)
                .Select(id => System.Array.Find(teams, t => t != null && t.id == id))
                .Where(t => t != null).ToArray();
        }
        else if (currentTourny.qualifier)
        {
            // the player and teams that are not on tour yet
            gsp.KO3 = false;
            gsp.KO1 = false;
            gsp.cashGame = false;
            currentTournyTeams = teams.Where(t => t.id == playerTeamIndex || !t.onTour)
                .OrderByDescending(t => t.id == playerTeamIndex)
                .Take(currentTourny.teams).ToArray();
        }
        else if (currentTourny.tour)
        {
            // World Tour events - use tourTeams array
            gsp.KO3 = false;  // ? Tour events are NOT Triple Knockout anymore!
            gsp.KO1 = false;
            
            // the tour teams who turn up, and the best of the rest invited to fill the places (see TourCards)
            currentTournyTeams = TourCards.Stop(tourTeams, teams, playerTeamIndex, currentTourny.teams,
                t => t.strength, () => UnityEngine.Random.value);
        }
        else
        {
            // Regular tournaments or knockouts
            gsp.KO3 = false;  // Triple KO format removed

            if (currentTourny.ko1)
                gsp.KO1 = true;
            else
                gsp.KO1 = false;

            gsp.cashGame = false;   // cash games are gone: the locals are club nights (see ClubNight)

            // local events are mostly teams off the tour; the big purses take the better teams (see EventFields)
            var away = championshipBook != null ? championshipBook.InChampionship(week) : null;
            var pool = teams.Where(t => t != null && (away == null || !away.Contains(t.id))).ToList();
            currentTournyTeams = EventFields.Field(pool, playerTeamIndex, currentTourny, t => t.strength,
                                                   n => UnityEngine.Random.Range(0, n));
        }
        
        //Shuffle(currentTournyTeams);
        GameLog.Info("Player Team is " + playerTeamIndex);
        gsp.teams = currentTournyTeams;
        SaveCareer();
    }

    public void PrepareFirstTournyForWeekOne(GameSettingsPersist gsp)
    {
        if (gsp == null)
            gsp = FindFirstObjectByType<GameSettingsPersist>();

        if (gsp == null)
        {
            Debug.LogError("[CareerManager] Cannot prepare first week tournament - GameSettingsPersist missing");
            return;
        }

        if (currentTourny == null)
        {
            if (tournies != null && tournies.Length > 0)
            {
                currentTourny = tournies[0];
                GameLog.Info($"[CareerManager] Selected first tournament for week 1: {currentTourny.name} (ID {currentTourny.id})");
            }
            else
            {
                Debug.LogError("[CareerManager] No tournament definitions available to start week 1");
                Debug.LogError("[CareerManager] Aborting PrepareFirstTournyForWeekOne because the tournament list has not been initialized yet");
                gsp.tournyInProgress = false;
                gsp.tourny = false;
                return;
            }
        }

        gsp.tourny = true;
        gsp.tournyInProgress = true;
        gsp.KO1 = currentTourny.ko1;
        gsp.KO3 = currentTourny.ko3;
        gsp.cashGame = false;
        gsp.numberOfTeams = currentTourny.teams;
        gsp.prize = currentTourny.prizeMoney;
        gsp.draw = 0;
        gsp.playoffRound = 0;
        gsp.tournyEarnings = 0;
        gsp.tournyCash = 0;
        gsp.tournyRecord = Vector2.zero;

        if (gsp.ends <= 0)
            gsp.ends = 8;
        gsp.eventEnds = gsp.ends;
        if (gsp.rocks <= 0)
            gsp.rocks = 8;

        SetupTourny(null, gsp);
        GameLog.Info("[CareerManager] Prepared week 1 direct tournament state and synced team list");
    }

    public void TournyResults()
    {
        GameLog.Info("Tourny Results in CM");
        GameSettingsPersist gsp = FindFirstObjectByType<GameSettingsPersist>();
        IceKnowledge.NoteEventFinished();   // while currentTourny still names the event
        TournyManager tm = FindFirstObjectByType<TournyManager>();
        
        // CRITICAL FIX: Mark tournament as complete in CM arrays IMMEDIATELY
        // This must happen BEFORE any other logic to ensure it's saved
        bool clubNight = currentTourny != null && currentTourny.clubNight;

        // club nights come round again, so they are never marked complete
        if (clubNight) { }
        else if (currentTourny != null)
        {
            GameLog.Info($"[CareerManager] TournyResults - Marking tournament '{currentTourny.name}' (ID {currentTourny.id}) as complete in CM arrays");
            
            bool marked = false;
            
            // Mark in the appropriate CM array based on tournament type
            if (currentTourny.tour && tour != null)
            {
                for (int i = 0; i < tour.Length; i++)
                {
                    if (tour[i] != null && tour[i].id == currentTourny.id)
                    {
                        tour[i].complete = true;
                        marked = true;
                        GameLog.Info($"  ? Marked tour[{i}] '{tour[i].name}' as complete");
                        break;
                    }
                }
            }
            else if (currentTourny.qualifier && prov != null)
            {
                for (int i = 0; i < prov.Length; i++)
                {
                    if (prov[i] != null && prov[i].id == currentTourny.id)
                    {
                        prov[i].complete = true;
                        marked = true;
                        GameLog.Info($"  ? Marked prov[{i}] '{prov[i].name}' as complete");
                        break;
                    }
                }
            }
            else if (currentTourny.championship && System.Array.IndexOf(Championships.Added, currentTourny.id) >= 0)
            {
                marked = true;   // these are remembered by their winner (RecordChampionshipResults)
            }
            else if (currentTourny.championship && champ != null)
            {
                for (int i = 0; i < champ.Length; i++)
                {
                    if (champ[i] != null && champ[i].id == currentTourny.id)
                    {
                        champ[i].complete = true;
                        marked = true;
                        GameLog.Info($"  ? Marked champ[{i}] '{champ[i].name}' as complete");
                        break;
                    }
                }
            }
            else if (tournies != null)
            {
                for (int i = 0; i < tournies.Length; i++)
                {
                    if (tournies[i] != null && tournies[i].id == currentTourny.id)
                    {
                        tournies[i].complete = true;
                        marked = true;
                        GameLog.Info($"  ? Marked tournies[{i}] '{tournies[i].name}' as complete");
                        break;
                    }
                }
            }
            
            if (!marked)
            {
                Debug.LogError($"[CareerManager] ? Failed to mark tournament '{currentTourny.name}' (ID {currentTourny.id}) - not found in any CM array!");
                Debug.LogError($"  tour: {tour?.Length ?? 0}, prov: {prov?.Length ?? 0}, champ: {champ?.Length ?? 0}, tournies: {tournies?.Length ?? 0}");
            }
        }
        else
        {
            Debug.LogError("[CareerManager] ? currentTourny is NULL in TournyResults - cannot mark complete!");
        }

        cashDelta = gsp.tournyEarnings;
        cash += cashDelta;
        earnings += cashDelta;

        float xpChange = 0f;
        if (!gsp.cashGame)
        {
            currentTournyTeams = gsp.teams;

            // Update cm.record from the player's team in currentTournyTeams
            // This team has the cumulative wins/losses after TournyComplete() restored them
            for (int i = 0; i < currentTournyTeams.Length; i++)
            {
                if (playerTeamIndex == currentTournyTeams[i].id)
                {
                    // Set record to the team's cumulative stats (which include pre-tournament + tournament)
                    record.x = currentTournyTeams[i].seasonWins;
                    record.y = currentTournyTeams[i].seasonLosses;
                    
                    GameLog.Info($"[CareerManager] Updated cm.record to {record.x}-{record.y} from team {currentTournyTeams[i].name}");
                    break;
                }
            }

            for (int i = 0; i < currentTournyTeams.Length; i++)
            {
                if (playerTeamIndex == currentTournyTeams[i].id)
                {
                    tournyResults.Add(currentTournyTeams[i].rank);
                    xpChange = currentTournyTeams.Length - currentTournyTeams[i].rank;
                    xpChange += currentTournyTeams[i].wins * 3f;
                    xpChange += currentTournyTeams[i].loss;

                    if (currentTournyTeams[i].rank == 1 && !clubNight)
                    {
                        if (currentTourny.tour)
                        {
                            for (int j = 0; j < tour.Length; j++)
                            {
                                if (currentTourny.id == tour[j].id)
                                {
                                    tour[j].trophyWon = true;
                                }
                            }
                        }
                        else if (currentTourny.championship)
                        {
                            for (int j = 0; j < champ.Length; j++)
                            {
                                if (currentTourny.id == champ[j].id)
                                {
                                    champ[j].trophyWon = true;
                                }
                            }
                        }
                        else
                        {
                            for (int j = 0; j < tournies.Length; j++)
                            {
                                if (currentTourny.id == tournies[j].id)
                                {
                                    tournies[j].trophyWon = true;
                                }
                            }
                        }

                        currentTourny.trophyWon = true;
                    }

                    if (currentTournyTeams[i].rank < TOP_RANK_THRESHOLD)
                    {
                        xpChange += XP_TOP5_BONUS;
                    }
                }
            }
        }

        if (currentTourny.qualifier)
        {
            for (int i = 0; i < currentTournyTeams.Length; i++)
            {
                if (playerTeamIndex == currentTournyTeams[i].id)
                {
                    if (currentTournyTeams[i].rank < TOP_RANK_THRESHOLD)
                    {
                        provQual = true;
                        xpChange += XP_QUALIFIER_BONUS;
                    }
                }
            }

            // the best AI team at the qualifier earns a tour card too
            var cardWinner = TourCards.BestAi(currentTournyTeams.Where(t => t != null).OrderBy(t => t.rank <= 0 ? int.MaxValue : t.rank),
                playerTeamIndex);
            if (cardWinner != null && TourCards.Award(teams, cardWinner.id, playerTeamIndex, t => t.strength) != null)
                RefreshTour();
        }

        if (currentTourny.tour)
        {
            for (int i = 0; i < currentTournyTeams.Length; i++)
            {
                currentTournyTeams[i].tourPoints += LeagueWeek.TourPoints(currentTournyTeams[i].rank);
            }

            GameLog.Info("Team Record - " + teams[0].name + " - " + teamRecords[0]);
        }

        for (int i = 0; i < teams.Length; i++)
        {
            if (teams[i].id == playerTeamIndex)
            {
                playerTeam = teams[i];
            }
        }

        currentTrophyList = new List<bool>();

        for (int i = 0; i < tournies.Length; i++)
        {
            if (tournies[i].trophyWon)
                currentTrophyList.Add(true);
            else
                currentTrophyList.Add(false);
        }

        for (int i = 0; i < tour.Length; i++)
        {
            if (tour[i].trophyWon)
                currentTrophyList.Add(true);
            else
                currentTrophyList.Add(false);
        }

        for (int i = 0; i < champ.Length; i++)
        {
            if (champ[i].trophyWon)
                currentTrophyList.Add(true);
            else
                currentTrophyList.Add(false);
        }
        AddChampionshipTrophies(currentTrophyList);

        if (currentTourny.tour)
        {
            // Tour event
            if (playerTeamIndex == GetPlayerRankedTeamId())
            {
                if (GetPlayerRank() == 1)
                    xpChange += XP_TOUR_WIN;
                else if (GetPlayerRank() <= 4)
                    xpChange += XP_TOUR_TOP4;
                else
                    xpChange += XP_TOUR_PARTICIPATION;
            }
        }
        else if (currentTourny.championship)
        {
            // Championship event
            if (playerTeamIndex == GetPlayerRankedTeamId())
            {
                if (GetPlayerRank() == 1)
                    xpChange += XP_CHAMPIONSHIP_WIN;
                else if (GetPlayerRank() <= 4)
                    xpChange += XP_CHAMPIONSHIP_TOP4;
                else
                    xpChange += XP_CHAMPIONSHIP_PARTICIPATION;
            }
        }
        else if (currentTourny.qualifier)
        {
            // Qualifier event
            if (playerTeamIndex == GetPlayerRankedTeamId())
            {
                if (GetPlayerRank() < TOP_RANK_THRESHOLD)
                    xpChange += XP_QUALIFIER_SUCCESS;
                else
                    xpChange += XP_QUALIFIER_PARTICIPATION;
            }
        }
        else
        {
            // Local or regular tournament
            if (playerTeamIndex == GetPlayerRankedTeamId())
            {
                if (GetPlayerRank() == 1)
                    xpChange += XP_LOCAL_WIN;
                else if (GetPlayerRank() <= 4)
                    xpChange += XP_LOCAL_TOP4;
                else
                    xpChange += XP_LOCAL_PARTICIPATION;
            }
        }

        // Optionally, add XP for wins/losses
        if (playerTeamIndex == GetPlayerRankedTeamId())
        {
            xpChange += GetPlayerWins() * XP_PER_WIN;
            xpChange += GetPlayerLosses() * XP_PER_LOSS;
        }
        //if (allTimeTrophyList.Count <= 0)
        //    allTimeTrophyList = new List<bool>();

        GameLog.Info("allTimeTrophyList2 Count - " + currentTrophyList.Count);
        xp += xpChange;

        // the event may have been played on copies of the teams: copy their season records into the league
        if (!gsp.cashGame)
        {
            Standings.Merge(currentTournyTeams, teams, tourTeams);
            RebuildRankLists();
        }
        provRankList.Sort();
        if (!gsp.cashGame && !clubNight)
        {
            float bonus = SponsorRules.ResultBonus(sponsorIncome, GetPlayerRank());
            if (bonus > 0f)
            {
                cash += bonus;
                earnings += bonus;
                cashDelta += bonus;   // shown with the winnings on the hub
                GameLog.Info($"[CareerManager] Sponsor bonus ${bonus:N0} for finishing {GetPlayerRank()}");
            }
        }
        RecordChampionshipResults();
        teamRecords = new Vector4[0];   // added back into the season records
        week++;
        CountDownSponsors();
        RebalanceTeamStrength();
        GameLog.Info("CM Tourny Results week is " + week);
        
        // CRITICAL: Update high score after tournament completion
        // This ensures players appear on leaderboard even if they don't finish their career
        UpdateHighScore();
        
        SaveCareer();
    }

    public void PlayTourny()
    {
        GameSettingsPersist gsp = FindFirstObjectByType<GameSettingsPersist>();
        GameLog.Info("CM Play Tourny");

        teamRecords = new Vector4[totalTeams];
        tourRecords = new Vector4[totalTourTeams];

        for (int i = 0; i < totalTourTeams; i++)
        {
            tourRecords[i].x = tourTeams[i].tourRecord.x;
            tourRecords[i].y = tourTeams[i].tourRecord.y;
            tourRecords[i].z = tourTeams[i].tourPoints;
            tourRecords[i].w = tourTeams[i].id;
        }

        for (int i = 0; i < totalTeams; i++)
        {
            teamRecords[i].x = teams[i].wins;
            teamRecords[i].y = teams[i].loss;
            teamRecords[i].z = teams[i].earnings;
            teamRecords[i].w = teams[i].id;
        }

        GameLog.Info("Tour Record is " + tourRecords + " - Team Record is " + teamRecords);

        //earnings = gsp.earnings;
        SaveCareer();
    }

    /// <summary>A week has passed: signed sponsors have one less to run (50+ weeks means permanent).</summary>
    void CountDownSponsors()
    {
        if (activeCardLengthList == null) return;
        for (int i = 0; i < activeCardLengthList.Length; i++)
        {
            if (activeCardLengthList[i] > 0 && activeCardLengthList[i] < 50)
            {
                activeCardLengthList[i]--;
                GameLog.Info($"[CareerManager] Sponsor {i} has {activeCardLengthList[i]} weeks left");
            }
        }
    }

    public void NextWeek()
    {
        week++;
        
        CountDownSponsors();
        
        // Update high score after progressing to next week
        // This ensures continuous leaderboard updates
        UpdateHighScore();
        
        SaveCareer();
        //tSel.SetUp();
    }

    public void ContinueSeason()
    {
        GameLog.Info("CM - Continue Season");

        GameSettingsPersist gsp = FindFirstObjectByType<GameSettingsPersist>();
        season++;

        Shuffle(teamPool);

        teams = new Team[totalTeams];
        //tourRankList = new List<Team_List>();
        //provQualList = new List<Team_List>();

        for (int i = 0; i < totalTeams; i++)
        {
            teams[i] = teamPool[i];
        }
        teams[0].name = teamName;
        teams[0].player = true;
        playerTeamIndex = teams[0].id;
        gsp.playerTeamIndex = playerTeamIndex;
        week++;
    }

    /// <summary>The tour list after cards change hands: the player first, then the tour teams.</summary>
    public void RefreshTour()
    {
        if (teams == null) return;
        tourTeams = teams.Where(t => t != null && t.onTour).OrderByDescending(t => t.id == playerTeamIndex)
                         .Take(League.TourTeams).ToArray();
        Standings.MarkPlayer(playerTeamIndex, teams, tourTeams);
        RebuildRankLists();
    }

    public void NewSeason()
    {
        GameSettingsPersist gsp = FindFirstObjectByType<GameSettingsPersist>();
        TournySelector tSel = FindFirstObjectByType<TournySelector>();
        EquipmentManager em = FindFirstObjectByType<EquipmentManager>();

        // Reset progression
        provRankList = new List<Standings_List>();
        tourRankList = new List<TourStandings_List>();
        
        xp = 0f;
        skillPoints = 0;
        level = 0;
        
        loadedFromSave = false;
        gameOver = false;
        endScenario = -1;
        record = new Vector2(0f, 0f);
        tourRecord = new Vector2(0f, 0f);
        
        // Reset qualifications
        provQual = false;
        tourQual = false;
        championshipBook = new ChampionshipBook();
        
        // CRITICAL FIX: Clear pending completion data for new career
        // Without this, old tournament completion data persists across careers
        pendingCompletedTournamentIDs = new List<int>();
        pendingTrophyWonIDs = new List<int>();
        pendingTourChampionshipComplete = false;
        pendingProvChampionshipComplete = false;
        pendingTourChampionshipTrophy = false;
        pendingProvChampionshipTrophy = false;
        GameLog.Info("[CareerManager] Cleared pending completion data for new career");

        // Reset player character stats to starting values
        cStats.weightAccuracy = STARTING_STAT_VALUE;
        cStats.finesseAccuracy = STARTING_STAT_VALUE;
        cStats.aimAccuracy = STARTING_STAT_VALUE;
        cStats.sweepStrength = STARTING_STAT_VALUE;
        cStats.sweepEndurance = STARTING_STAT_VALUE;
        cStats.sweepCohesion = STARTING_STAT_VALUE;
        
        // Reset modifier stats (from equipment/sponsors)
        modStats.weightAccuracy = 0;
        modStats.finesseAccuracy = 0;
        modStats.aimAccuracy = 0;
        modStats.sweepStrength = 0;
        modStats.sweepEndurance = 0;
        modStats.sweepCohesion = 0;
        
        // Reset opponent modifier stats
        oppStats.weightAccuracy = 0;
        oppStats.finesseAccuracy = 0;
        oppStats.aimAccuracy = 0;
        oppStats.sweepStrength = 0;
        oppStats.sweepEndurance = 0;
        oppStats.sweepCohesion = 0;

        season++;

        // Reset team to starting players
        activePlayers = new Player[3];
        for (int i = 0; i < activePlayers.Length; i++)
        {
            activePlayers[i] = playerPool[i];
        }
        
        // Clear equipment
        activeEquipID = null;
        inventoryID = null;
        lastEquipmentSnapshot = null;
        activeHandleTier = 0;
        trainingLevels = null;
        iceSeed = 0;

        // Clear all sponsor/card data
        activeCardIDList = null;
        cardPUIDList = null;
        cardSponsorIDList = null;
        playedCardIDList = null;
        activeCardLengthList = null;
        sponsorIncome = 0f;

        if (em != null)
        {
            em.EnsureDefaultActiveEquip();
        }
        
        teams = new Team[totalTeams];
        tourTeams = new Team[totalTourTeams];
        GameLog.Info("provRankList Count is " + provRankList.Count);

        string[] firstNames = { "Alex", "Jamie", "Taylor", "Jordan", "Morgan", "Casey", "Riley", "Drew", "Sam", "Cameron", "Karun", "Avery", "Blake", "Cameron", "Dakota", "Emerson", "Finley", "Gray", "Harper", "Indigo" };
        string[] lastNames = { "Smith", "Johnson", "Lee", "Brown", "Wilson", "Moore", "Clark", "Hall", "Young", "King", "Little", "O'Connor", "Peterson", "Reed", "Harris", "Lewis", "Walker", "Robinson", "Wright", "Scott" };

        int playersPerTeam = PLAYERS_PER_TEAM;

        int baseStatTotal = BASE_STAT_TOTAL;
        int maxStatTotal = MAX_STAT_TOTAL;

        System.Random rand = new System.Random();

        // Define weights for each role: [weight, aim, finesse, sweepStrength, sweepEnduro, sweepCohesion]
        float[][] roleWeights = new float[][]
        {
        // Lead: heavy sweeping
        new float[] { 0.10f, 0.10f, 0.10f, 0.23f, 0.23f, 0.24f },
        // Second: balanced, but still sweeping focused
        new float[] { 0.13f, 0.13f, 0.13f, 0.20f, 0.20f, 0.21f },
        // Third: shooting focused, but still good at sweeping
        new float[] { 0.18f, 0.18f, 0.18f, 0.15f, 0.15f, 0.16f },
        // Skip: captain, best shooter
        new float[] { 0.22f, 0.22f, 0.22f, 0.11f, 0.11f, 0.12f }
        };

        var league = League.Build(teamName, homeCountry, homeClub, rand.Next);
        totalTeams = league.Count;
        teams = new Team[totalTeams];
        for (int i = 0; i < totalTeams; i++)
        {
            var entry = league[i];
            teams[i] = new Team
            {
                id = i,
                name = entry.name,
                country = entry.country,
                club = entry.club,
                onTour = entry.onTour || entry.kind == League.Kind.Player,
                strength = Mathf.Max(entry.strength, 10),
                players = new List<Player>()
            };
        }
        homeClub = league[0].club;

        // Find min and max strength in the league for scaling
        int minStrength = teams.Min(t => t.strength);
        int maxStrength = teams.Max(t => t.strength);

        for (int i = 0; i < totalTeams; i++)
        {
            float normalized = (maxStrength > minStrength) ? (float)(teams[i].strength - minStrength) / (maxStrength - minStrength) : 0.5f;

            // Calculate stat total based on normalized strength
            int statTotal = Mathf.RoundToInt(baseStatTotal + normalized * (maxStatTotal - baseStatTotal));

            // Add a random weekly variation
            statTotal += rand.Next(-STAT_VARIATION, STAT_VARIATION + 1);

            // Clamp to valid range
            statTotal = Mathf.Clamp(statTotal, baseStatTotal, maxStatTotal);

            // Now use statTotal for this team's stat assignment
            // Example: assign to all players on the team, or store for later
            GameLog.Info($"Team {teams[i].name} (strength {teams[i].strength}) statTotal: {statTotal}");

            for (int p = 0; p < playersPerTeam; p++)
            {
                Player player = new Player();
                string firstName = firstNames[rand.Next(firstNames.Length)];
                string lastName = (p == 3) ? teams[i].name : lastNames[rand.Next(lastNames.Length)];
                player.name = firstName + " " + lastName;
                player.id = p;

                float[] weights = roleWeights[p];
                int[] stats = new int[NUM_STATS];
                int assigned = 0;

                // Assign stats based on weights, rounding down
                for (int s = 0; s < NUM_STATS; s++)
                {
                    stats[s] = (int)(statTotal * weights[s]);
                    assigned += stats[s];
                }
                // Distribute any remaining points randomly
                int remaining = statTotal - assigned;
                for (int r = 0; r < remaining; r++)
                {
                    int idx = rand.Next(NUM_STATS);
                    stats[idx]++;
                }

                player.weight = stats[0];
                player.aim = stats[1];
                player.finesse = stats[2];
                player.sweepStrength = stats[3];
                player.sweepEnduro = stats[4];
                player.sweepCohesion = stats[5];
                teams[i].player = false;
                teams[i].players.Add(player);
            }

            teams[i].UpdateTeamSkillsFromPlayers();
            GameLog.Info("Team Strength - " + teams[i].name + " - " + teams[i].strength);
            provRankList.Add(new Standings_List(teams[i]));
        }

        provQual = false;
        tourQual = false;
        championshipBook = new ChampionshipBook();

        earnings = 0f;
        teams[0].name = teamName;
        teams[0].player = true;
        teams[0].players.Clear();

        foreach (var p in activePlayers)
        {
            teams[0].players.Add(p);
        }
        UpdateCharacter();
        teams[0].players.Add(playerCharacter);
        
        // Update team skills from player stats
        teams[0].UpdateTeamSkillsFromPlayers();
        GameLog.Info($"[CareerManager] Player team skills: weight={teams[0].weight}, strength={teams[0].strength}");
        
        teams[0].earnings = earnings;
        cash = STARTING_CASH;
        playerTeamIndex = teams[0].id;
        gsp.playerTeamIndex = playerTeamIndex;
        playerTeam = teams[0];
        Shuffle(teams);
        
        // CRITICAL FIX: After shuffle, find player team again and ensure strength is updated
        for (int i = 0; i < teams.Length; i++)
        {
            if (teams[i] != null && teams[i].id == playerTeamIndex)
            {
                playerTeam = teams[i];
                GameLog.Info($"[CareerManager] Found player team after shuffle at index {i}, strength: {playerTeam.strength}");
                break;
            }
        }
        
        // the player first, then the tour teams
        tourTeams = teams.Where(t => t.onTour).OrderByDescending(t => t.id == playerTeamIndex)
                         .Take(League.TourTeams).ToArray();
        RebuildRankLists();

        activeCardIDList = null;
        cardPUIDList = null;
        cardSponsorIDList = null;
        week++;
        //inProgress = true;
        SaveCareer();
    }

    public void EndCareer()
    {
        GameLog.Info("Ending Career");
        gameOver = true;
        SaveCareer();
        StartCoroutine(SaveHighScore());
    }

    void Shuffle(Team[] a)
    {
        // Loops through array
        for (int i = a.Length - 1; i > 0; i--)
        {
            // Randomize a number between 0 and i (so that the range decreases each time)
            int rnd = UnityEngine.Random.Range(0, i);

            // Save the value of the current i, otherwise it'll overright when we swap the values
            Team temp = a[i];

            // Swap the new and old values
            a[i] = a[rnd];
            a[rnd] = temp;
        }
    }

    public void RebalanceTeamStrength()
    {
        System.Random rand = new System.Random();

        // DIFFICULTY CURVE: Steady ramp-up with championship spike
        // Week 1-6: Gradual increase (+20 stats/week = slower progression)
        // Championship weeks: +50 stat spike for elite competition
        bool isChampionshipWeek = (currentTourny != null && currentTourny.championship);
        
        int weeklyIncrease = isChampionshipWeek ? 50 : 20;  // Championship spike!
        int baseStatTotal = 170 + (week * weeklyIncrease);
        int maxStatTotal = 250 + (week * weeklyIncrease);
        
        GameLog.Info($"[CareerManager] Week {week} opponent stats: {baseStatTotal}-{maxStatTotal} (Championship: {isChampionshipWeek})");

        // Find min and max strength in the league for scaling
        float minStrength = teams.Min(t => TeamGrowth.Base(t));
        float maxStrength = teams.Max(t => TeamGrowth.Base(t));

        // Define weights for each role: [weight, aim, finesse, sweepStrength, sweepEnduro, sweepCohesion]
        float[][] roleWeights = new float[][]
        {
        new float[] { 0.10f, 0.10f, 0.10f, 0.23f, 0.23f, 0.24f },
        new float[] { 0.13f, 0.13f, 0.13f, 0.20f, 0.20f, 0.21f },
        new float[] { 0.18f, 0.18f, 0.18f, 0.15f, 0.15f, 0.16f },
        new float[] { 0.22f, 0.22f, 0.22f, 0.11f, 0.11f, 0.12f }
        };

        for (int i = 0; i < teams.Length; i++)
        {
            if (teams[i] == null || teams[i].players == null || teams[i].players.Count != 4)
                continue;

            float normalized = (maxStrength > minStrength)
                ? (TeamGrowth.Base(teams[i]) - minStrength) / (maxStrength - minStrength)
                : 0.5f;

            // Calculate stat total based on normalized strength
            int statTotal = Mathf.RoundToInt(baseStatTotal + normalized * (maxStatTotal - baseStatTotal));
            statTotal += rand.Next(-5, 6);
            statTotal = Mathf.Clamp(statTotal, baseStatTotal, maxStatTotal);
            statTotal += Mathf.RoundToInt(teams[i].growth);   // what the team has learned this season (see TeamGrowth)

            // Redistribute statTotal among all players using the same logic as NewSeason
            int[] allStats = new int[4 * 6];
            int assigned = 0;

            // First, assign base stats using weights
            for (int p = 0; p < 4; p++)
            {
                float[] weights = roleWeights[p];
                for (int s = 0; s < 6; s++)
                {
                    int idx = p * 6 + s;
                    allStats[idx] = (int)(statTotal * weights[s]);
                    assigned += allStats[idx];
                }
            }

            // Distribute any remaining points randomly
            int remaining = statTotal - assigned;
            for (int r = 0; r < remaining; r++)
            {
                int idx = rand.Next(4 * 6);
                allStats[idx]++;
            }

            // Now assign the stats back to the players
            for (int p = 0; p < 4; p++)
            {
                Player player = teams[i].players[p];
                player.weight = allStats[p * 6 + 0];
                player.aim = allStats[p * 6 + 1];
                player.finesse = allStats[p * 6 + 2];
                player.sweepStrength = allStats[p * 6 + 3];
                player.sweepEnduro = allStats[p * 6 + 4];
                player.sweepCohesion = allStats[p * 6 + 5];
            }

            teams[i].UpdateTeamSkillsFromPlayers();
            GameLog.Info("Team Strength - " + teams[i].name + " - " + teams[i].strength);
        }
    }

    /// <summary>Keeps what the championships are decided by: club night results, and who won each championship.</summary>
    void RecordChampionshipResults()
    {
        if (currentTourny == null || currentTournyTeams == null) return;

        // the player's event, so its teams are not entered anywhere else this week
        var order = currentTournyTeams.Where(t => t != null).OrderBy(t => t.rank <= 0 ? int.MaxValue : t.rank).ToList();
        championshipBook.AddResult(week, currentTourny, order, LeagueWeek.WinnerShare(currentTourny));

        foreach (var team in currentTournyTeams)
        {
            if (team == null) continue;
            if (currentTourny.championship && team.rank == 1)
                championshipBook.SetChampion(currentTourny.id, team.id);
            if (!currentTourny.clubNight || teamRecords == null) continue;
            foreach (var before in teamRecords)
            {
                // the season record now includes this event; what it was before is in teamRecords
                if ((int)before.w != team.id) continue;
                championshipBook.RecordNight(week, team.id, team.seasonWins - (int)before.x, team.seasonLosses - (int)before.y,
                    team.pointDifferential);
                break;
            }
        }
    }

    // the championships after the first two take the next places in the trophy list
    void AddChampionshipTrophies(List<bool> trophies)
    {
        foreach (int id in Championships.Added)
            trophies.Add(championshipBook.Champion(id) == playerTeamIndex);
    }

    int GetPlayerRankedTeamId()
    {
        foreach (var team in currentTournyTeams)
            if (team.id == playerTeamIndex)
                return team.id;
        return -1;
    }

    int GetPlayerRank()
    {
        foreach (var team in currentTournyTeams)
            if (team.id == playerTeamIndex)
                return team.rank;
        return -1;
    }

    int GetPlayerWins()
    {
        foreach (var team in currentTournyTeams)
            if (team.id == playerTeamIndex)
                return team.wins;
        return 0;
    }

    int GetPlayerLosses()
    {
        foreach (var team in currentTournyTeams)
            if (team.id == playerTeamIndex)
                return team.loss;
        return 0;
    }
    
    /// <summary>
    /// Recalculates player team strength from current stats + equipment
    /// Call this whenever equipment/players change!
    /// </summary>
    public void UpdatePlayerTeamStrength()
    {
        if (teams == null || teams.Length == 0)
        {
            Debug.LogWarning("[CareerManager] Cannot update player team - teams array is null/empty");
            return;
        }
        
        // Find player team
        Team playerTeamData = null;
        for (int i = 0; i < teams.Length; i++)
        {
            if (teams[i] != null && teams[i].player)
            {
                playerTeamData = teams[i];
                break;
            }
        }
        
        if (playerTeamData == null)
        {
            Debug.LogWarning("[CareerManager] Could not find player team to update strength");
            return;
        }
        
        // Update player character stats (includes equipment bonuses)
        UpdateCharacter();
        
        // Recalculate team strength from all players
        playerTeamData.UpdateTeamSkillsFromPlayers();
        
        GameLog.Info($"[CareerManager] Updated player team strength: {playerTeamData.strength} (after equipment/upgrades)");
    }
    
    /// <summary>
    /// Rebuilds the teams and tourTeams arrays from teamPool without resetting any career progress.
    /// Called when an old save file loaded successfully but had no team data.
    /// </summary>
    public void RebuildTeamsFromPool()
    {
        if (teamPool == null || teamPool.Length < totalTeams)
        {
            Debug.LogError($"[CareerManager] RebuildTeamsFromPool: teamPool too small ({teamPool?.Length ?? 0} < {totalTeams})");
            return;
        }

        Debug.LogWarning("[CareerManager] RebuildTeamsFromPool: old save had no team data — rebuilding from pool");

        Shuffle(teamPool);
        teams = new Team[totalTeams];
        provRankList = new List<Standings_List>();

        System.Random rand = new System.Random();
        string[] firstNames = { "Alex", "Jamie", "Taylor", "Jordan", "Morgan", "Casey", "Riley", "Drew", "Sam", "Cameron" };
        string[] lastNames  = { "Smith", "Johnson", "Lee", "Brown", "Wilson", "Moore", "Clark", "Hall", "Young", "King" };

        for (int i = 0; i < totalTeams; i++)
        {
            teams[i] = teamPool[i];
            teams[i].player = false;
            teams[i].players = new List<Player>();

            for (int p = 0; p < 4; p++)
            {
                teams[i].players.Add(new Player
                {
                    id = p,
                    name = firstNames[rand.Next(firstNames.Length)] + " " + lastNames[rand.Next(lastNames.Length)],
                    weight = 50, aim = 50, finesse = 50,
                    sweepStrength = 50, sweepEnduro = 50, sweepCohesion = 50
                });
            }

            teams[i].UpdateTeamSkillsFromPlayers();
            provRankList.Add(new Standings_List(teams[i]));
        }

        // Restore player team identity
        teams[0].name = teamName;
        teams[0].player = true;
        playerTeamIndex = teams[0].id;

        if (activePlayers != null && activePlayers.Length > 0)
        {
            teams[0].players = new List<Player>(activePlayers);
            if (playerCharacter != null)
                teams[0].players.Add(playerCharacter);
            teams[0].UpdateTeamSkillsFromPlayers();
        }

        // Rebuild tour teams slice
        tourTeams = new Team[totalTourTeams];
        for (int i = 0; i < totalTourTeams; i++)
            tourTeams[i] = teams[i];

        GameLog.Info($"[CareerManager] RebuildTeamsFromPool complete: {teams.Length} teams, player={teams[0].name}");
    }

    #region JSON SAVE/LOAD CONVERSION METHODS
    
    /// <summary>
    /// Converts current CareerManager state to CareerSaveData
    /// </summary>
    private CareerSaveData ToSaveData()
    {
        CareerSaveData data = new CareerSaveData();
        
        // Player Identity
        data.playerName = playerName;
        data.teamName = teamName;
        data.homeCountry = homeCountry;
        data.homeClub = homeClub;
        data.teamColour = new SerializableColor(teamColour);
        data.playerTeamIndex = playerTeamIndex;
        
        // Progress & Resources
        data.week = week;
        data.season = season;
        data.cash = cash;
        data.earnings = earnings;
        data.xp = xp;
        data.level = level;
        data.skillPoints = skillPoints;
        
        // Career Record
        data.careerWins = (int)record.x;
        data.careerLosses = (int)record.y;
        
        // Career Stats
        data.careerStats = new CareerStatsData
        {
            weightAccuracy = cStats.weightAccuracy,
            finesseAccuracy = cStats.finesseAccuracy,
            aimAccuracy = cStats.aimAccuracy,
            sweepStrength = cStats.sweepStrength,
            sweepEndurance = cStats.sweepEndurance,
            sweepCohesion = cStats.sweepCohesion
        };
        
        data.oppStats = new CareerStatsData
        {
            weightAccuracy = oppStats.weightAccuracy,
            finesseAccuracy = oppStats.finesseAccuracy,
            aimAccuracy = oppStats.aimAccuracy,
            sweepStrength = oppStats.sweepStrength,
            sweepEndurance = oppStats.sweepEndurance,
            sweepCohesion = oppStats.sweepCohesion
        };
        
        // Qualifications
        data.provQual = provQual;
        data.tourQual = tourQual;
        data.championships = championshipBook;
        
        // Teams
        if (teams != null && teams.Length > 0)
        {
            foreach (var team in teams)
            {
                if (team != null)
                {
                    data.teams.Add(TeamToData(team));
                }
            }
        }
        
        if (tourTeams != null && tourTeams.Length > 0)
        {
            foreach (var team in tourTeams)
            {
                if (team != null)
                {
                    data.tourTeams.Add(TeamToData(team));
                }
            }
        }
        
        // Team Records
        if (teamRecords != null && teamRecords.Length > 0)
        {
            foreach (var record in teamRecords)
            {
                data.teamRecords.Add(new TeamRecordData
                {
                    teamId = (int)record.w,
                    wins = (int)record.x,
                    losses = (int)record.y,
                    earnings = record.z
                });
            }
        }
        
        if (tourRecords != null && tourRecords.Length > 0)
        {
            foreach (var record in tourRecords)
            {
                data.tourRecords.Add(new TeamRecordData
                {
                    teamId = (int)record.w,
                    wins = (int)record.x,
                    losses = (int)record.y,
                    earnings = record.z
                });
            }
        }
        
        // Active Players
        if (activePlayers != null && activePlayers.Length > 0)
        {
            foreach (var player in activePlayers)
            {
                if (player != null)
                {
                    data.activePlayers.Add(PlayerToData(player));
                }
            }
        }
        
        // Equipment
        if (activeEquipID != null) data.activeEquipIDs.AddRange(activeEquipID);
        if (inventoryID != null) data.inventoryIDs.AddRange(inventoryID);
        data.activeHandleTier = activeHandleTier;
        if (trainingLevels != null) data.trainingLevels.AddRange(trainingLevels);
        data.iceSeed = IceSeed;

        // Serialize all equipment if EquipmentManager exists
        EquipmentManager em = FindFirstObjectByType<EquipmentManager>();
        if (em == null)
        {
            // Match scenes have no EquipmentManager. Writing an empty collection here used to wipe the owned items
            // from the save, so the arena fell back to its built-in defaults on return.
            data.allEquipment = lastEquipmentSnapshot ?? ReadEquipmentFromDisk();
            if (data.allEquipment != null)
                GameLog.Info("[CareerManager] No EquipmentManager in this scene - keeping the last known equipment in the save");
        }
        if (em != null)
        {
            data.allEquipment = new EquipmentCollectionData();

            // Serialize handles
            if (em.handles != null)
            {
                foreach (var eq in em.handles)
                {
                    if (eq != null)
                    {
                        data.allEquipment.handles.Add(EquipmentToData(eq));
                    }
                }
            }
            
            // Serialize heads
            if (em.heads != null)
            {
                foreach (var eq in em.heads)
                {
                    if (eq != null)
                    {
                        data.allEquipment.heads.Add(EquipmentToData(eq));
                    }
                }
            }
            
            // Serialize footwear
            if (em.footwear != null)
            {
                foreach (var eq in em.footwear)
                {
                    if (eq != null)
                    {
                        data.allEquipment.footwear.Add(EquipmentToData(eq));
                    }
                }
            }
            
            // Serialize apparel
            if (em.apparel != null)
            {
                foreach (var eq in em.apparel)
                {
                    if (eq != null)
                    {
                        data.allEquipment.apparel.Add(EquipmentToData(eq));
                    }
                }
            }
            lastEquipmentSnapshot = data.allEquipment;
        }
        else if (data.allEquipment == null)
        {
            Debug.LogWarning("[CareerManager] EquipmentManager not found during save and no earlier equipment to keep - saving empty");
            data.allEquipment = new EquipmentCollectionData();
        }

        // Cards/Sponsors
        if (cardPUIDList != null) data.cardPowerUpIDs.AddRange(cardPUIDList);
        if (cardSponsorIDList != null) data.cardSponsorIDs.AddRange(cardSponsorIDList);
        if (activeCardIDList != null) data.activeCardIDs.AddRange(activeCardIDList);
        if (playedCardIDList != null) data.playedCardIDs.AddRange(playedCardIDList);
        if (activeCardLengthList != null) data.activeCardLengths.AddRange(activeCardLengthList);
        data.sponsorIncome = sponsorIncome;
        
        // Tournament completion - Save as simple ID lists!
        // Try TournySelector first, fall back to CM arrays if in tournament scene
        TournySelector tSel = FindFirstObjectByType<TournySelector>();
        
        GameLog.Info($"[SAVE DEBUG] Starting tournament completion save - TournySelector exists: {tSel != null}");
        
        if (tSel != null)
        {
            GameLog.Info("[CareerManager] TournySelector found - saving tournament completion IDs from TournySelector");
            GameLog.Info($"[SAVE DEBUG] TournySelector arrays - provQual: {tSel.provQual?.Length ?? 0}, tour: {tSel.tour?.Length ?? 0}, tournies: {tSel.tournies?.Length ?? 0}");
            
            // Collect completed tournament IDs from TournySelector
            if (tSel.provQual != null)
            {
                foreach (var tourny in tSel.provQual)
                {
                    if (tourny != null && tourny.complete)
                    {
                        data.completedTournamentIDs.Add(tourny.id);
                        GameLog.Info($"  ? Saved completed: '{tourny.name}' (ID {tourny.id})");
                    }
                    if (tourny != null && tourny.trophyWon)
                    {
                        data.trophyWonIDs.Add(tourny.id);
                        GameLog.Info($"  ?? Saved trophy: '{tourny.name}' (ID {tourny.id})");
                    }
                }
            }
            
            if (tSel.tour != null)
            {
                foreach (var tourny in tSel.tour)
                {
                    if (tourny != null && tourny.complete)
                    {
                        data.completedTournamentIDs.Add(tourny.id);
                        GameLog.Info($"  ? Saved completed: '{tourny.name}' (ID {tourny.id})");
                    }
                    if (tourny != null && tourny.trophyWon)
                    {
                        data.trophyWonIDs.Add(tourny.id);
                        GameLog.Info($"  ?? Saved trophy: '{tourny.name}' (ID {tourny.id})");
                    }
                }
            }
            
            if (tSel.tournies != null)
            {
                foreach (var tourny in tSel.tournies)
                {
                    if (tourny != null && tourny.complete)
                    {
                        data.completedTournamentIDs.Add(tourny.id);
                        GameLog.Info($"  ? Saved completed: '{tourny.name}' (ID {tourny.id})");
                    }
                    if (tourny != null && tourny.trophyWon)
                    {
                        data.trophyWonIDs.Add(tourny.id);
                        GameLog.Info($"  ?? Saved trophy: '{tourny.name}' (ID {tourny.id})");
                    }
                }
            }
            
            // Save championships
            if (tSel.tourChampionship != null && tSel.tourChampionship.complete)
            {
                data.tourChampionshipComplete = true;
            }
            if (tSel.provChampionship != null && tSel.provChampionship.complete)
            {
                data.provChampionshipComplete = true;
            }
            data.tourChampionshipTrophy = tSel.tourChampionship != null && tSel.tourChampionship.trophyWon;
            data.provChampionshipTrophy = tSel.provChampionship != null && tSel.provChampionship.trophyWon;
            
            GameLog.Info($"[CareerManager] ? Saved from TournySelector: {data.completedTournamentIDs.Count} completed IDs, {data.trophyWonIDs.Count} trophy IDs");
            GameLog.Info($"[SAVE DEBUG] Completed IDs saved: [{string.Join(", ", data.completedTournamentIDs)}]");
            GameLog.Info($"[SAVE DEBUG] Trophy IDs saved: [{string.Join(", ", data.trophyWonIDs)}]");
        }
        else
        {
            // CRITICAL FIX: TournySelector doesn't exist (we're in tournament scene)
            // PRIORITY 1: Use pending completion data (from previous save) if available
            // PRIORITY 2: Fall back to CM arrays (only valid if just completed tournament)
            GameLog.Info("[CareerManager] TournySelector not found - checking pending data vs CM arrays");
            
            bool usedPendingData = false;
            
            // Check if we have pending data from the load
            if (pendingCompletedTournamentIDs.Count > 0 || pendingTrophyWonIDs.Count > 0 ||
                pendingTourChampionshipComplete || pendingProvChampionshipComplete)
            {
                GameLog.Info($"[CareerManager] ? Using PENDING data from previous save");
                GameLog.Info($"  Pending completed: {pendingCompletedTournamentIDs.Count} IDs: [{string.Join(", ", pendingCompletedTournamentIDs)}]");
                GameLog.Info($"  Pending trophies: {pendingTrophyWonIDs.Count} IDs: [{string.Join(", ", pendingTrophyWonIDs)}]");
                
                // Copy pending data to save
                data.completedTournamentIDs.AddRange(pendingCompletedTournamentIDs);
                data.trophyWonIDs.AddRange(pendingTrophyWonIDs);
                data.tourChampionshipComplete = pendingTourChampionshipComplete;
                data.provChampionshipComplete = pendingProvChampionshipComplete;
                data.tourChampionshipTrophy = pendingTourChampionshipTrophy;
                data.provChampionshipTrophy = pendingProvChampionshipTrophy;

                usedPendingData = true;
                
                GameLog.Info($"[CareerManager] ? Preserved pending data: {data.completedTournamentIDs.Count} completed, {data.trophyWonIDs.Count} trophies");
            }
            
            // ALSO check CM arrays and MERGE any NEW completions (from TournyResults)
            List<int> cmCompletedIDs = new List<int>();
            List<int> cmTrophyIDs = new List<int>();
            
            if (prov != null)
            {
                foreach (var tourny in prov)
                {
                    if (tourny != null && tourny.complete && !data.completedTournamentIDs.Contains(tourny.id))
                    {
                        cmCompletedIDs.Add(tourny.id);
                        data.completedTournamentIDs.Add(tourny.id);
                        GameLog.Info($"  ? NEW from CM prov: '{tourny.name}' (ID {tourny.id})");
                    }
                    if (tourny != null && tourny.trophyWon && !data.trophyWonIDs.Contains(tourny.id))
                    {
                        cmTrophyIDs.Add(tourny.id);
                        data.trophyWonIDs.Add(tourny.id);
                        GameLog.Info($"  ?? NEW trophy from CM prov: '{tourny.name}' (ID {tourny.id})");
                    }
                }
            }
            
            if (tour != null)
            {
                foreach (var tourny in tour)
                {
                    if (tourny != null && tourny.complete && !data.completedTournamentIDs.Contains(tourny.id))
                    {
                        cmCompletedIDs.Add(tourny.id);
                        data.completedTournamentIDs.Add(tourny.id);
                        GameLog.Info($"  ? NEW from CM tour: '{tourny.name}' (ID {tourny.id})");
                    }
                    if (tourny != null && tourny.trophyWon && !data.trophyWonIDs.Contains(tourny.id))
                    {
                        cmTrophyIDs.Add(tourny.id);
                        data.trophyWonIDs.Add(tourny.id);
                        GameLog.Info($"  ?? NEW trophy from CM tour: '{tourny.name}' (ID {tourny.id})");
                    }
                }
            }
            
            if (tournies != null)
            {
                foreach (var tourny in tournies)
                {
                    if (tourny != null && tourny.complete && !data.completedTournamentIDs.Contains(tourny.id))
                    {
                        cmCompletedIDs.Add(tourny.id);
                        data.completedTournamentIDs.Add(tourny.id);
                        GameLog.Info($"  ? NEW from CM tournies: '{tourny.name}' (ID {tourny.id})");
                    }
                    if (tourny != null && tourny.trophyWon && !data.trophyWonIDs.Contains(tourny.id))
                    {
                        cmTrophyIDs.Add(tourny.id);
                        data.trophyWonIDs.Add(tourny.id);
                        GameLog.Info($"  ?? NEW trophy from CM tournies: '{tourny.name}' (ID {tourny.id})");
                    }
                }
            }
            
            // Merge championships
            if (champ != null && champ.Length >= 2)
            {
                if (champ[0] != null && champ[0].complete)
                {
                    data.tourChampionshipComplete = true;
                }
                if (champ[1] != null && champ[1].complete)
                {
                    data.provChampionshipComplete = true;
                }
                // Merge, don't overwrite: a trophy restored from pending data must not be cleared by an unset copy.
                if (champ[0] != null && champ[0].trophyWon)
                {
                    data.tourChampionshipTrophy = true;
                }
                if (champ[1] != null && champ[1].trophyWon)
                {
                    data.provChampionshipTrophy = true;
                }
            }
            
            //if (cmCompletedIDs.Count > 0 || cmTrophyIDs.Count > 0)
            //{
            //    Debug.Log($"[CareerManager] ? MERGED {cmCompletedIDs.Count} new completions from CM arrays: [{string.Join(", ", cmCompletedIDs)}]");
            //    Debug.Log($"[CareerManager] ? MERGED {cmTrophyIDs.Count} new trophies from CM arrays: [{string.Join(", ", cmTrophyIDs)}]");
            //}
            
            //Debug.Log($"[CareerManager] ? FINAL save data: {data.completedTournamentIDs.Count} completed IDs, {data.trophyWonIDs.Count} trophy IDs");
            //Debug.Log($"[SAVE DEBUG] Completed IDs saved (MERGED): [{string.Join(", ", data.completedTournamentIDs)}]");
            //Debug.Log($"[SAVE DEBUG] Trophy IDs saved (MERGED): [{string.Join(", ", data.trophyWonIDs)}]");
        }
        
        // Tournament Results
        if (tournyResults != null) data.tournamentResults.AddRange(tournyResults);
        
        // Active Tournaments (offered this week)
        if (activeTournies != null && activeTournies.Length > 0)
        {
            foreach (var tourny in activeTournies)
            {
                if (tourny != null)
                {
                    data.activeTournamentIDs.Add(tourny.id);
                }
                else
                {
                    data.activeTournamentIDs.Add(-1); // Empty slot
                }
            }
        }
        
        // Dialogue Flags
        data.dialogueFlags = new DialogueFlagsData
        {
            coachDialogue = coachDialogue ?? new bool[0],
            qualDialogue = qualDialogue ?? new bool[0],
            reviewDialogue = reviewDialogue ?? new bool[0],
            introDialogue = introDialogue ?? new bool[0],
            helpDialogue = helpDialogue ?? new bool[0],
            strategyDialogue = strategyDialogue ?? new bool[0],
            storyDialogue = storyDialogue ?? new bool[0],
            storyBlockIndex = storyBlock
        };
        
        // Trophies
        if (allTimeTrophyList != null) data.allTimeTrophies.AddRange(allTimeTrophyList);
        if (currentTrophyList != null) data.currentSeasonTrophies.AddRange(currentTrophyList);
        
        return data;
    }
    
    /// <summary>
    /// Restores CareerManager state from CareerSaveData
    /// </summary>
    private void LoadFromSaveData(CareerSaveData data)
    {
        if (data == null)
        {
            Debug.LogError("[CareerManager] Cannot load from null save data");
            return;
        }
        
        // Player Identity
        playerName = data.playerName;
        teamName = data.teamName;
        homeCountry = data.homeCountry;
        homeClub = data.homeClub;
        teamColour = data.teamColour.ToColor();
        playerTeamIndex = data.playerTeamIndex;
        
        // Progress & Resources
        week = data.week;
        season = data.season;
        cash = data.cash;
        earnings = data.earnings;
        xp = data.xp;
        level = data.level;
        skillPoints = data.skillPoints;
        
        // Career Record
        record = new Vector2(data.careerWins, data.careerLosses);
        GameLog.Info($"[CareerManager] Loaded career record from save: {record.x}-{record.y}");
        
        // Career Stats
        cStats.weightAccuracy = data.careerStats.weightAccuracy;
        cStats.finesseAccuracy = data.careerStats.finesseAccuracy;
        cStats.aimAccuracy = data.careerStats.aimAccuracy;
        cStats.sweepStrength = data.careerStats.sweepStrength;
        cStats.sweepEndurance = data.careerStats.sweepEndurance;
        cStats.sweepCohesion = data.careerStats.sweepCohesion;
        
        oppStats.weightAccuracy = data.oppStats.weightAccuracy;
        oppStats.finesseAccuracy = data.oppStats.finesseAccuracy;
        oppStats.aimAccuracy = data.oppStats.aimAccuracy;
        oppStats.sweepStrength = data.oppStats.sweepStrength;
        oppStats.sweepEndurance = data.oppStats.sweepEndurance;
        oppStats.sweepCohesion = data.oppStats.sweepCohesion;
        
        // Qualifications
        provQual = data.provQual;
        tourQual = data.tourQual;
        championshipBook = data.championships ?? new ChampionshipBook();
        
        // Teams
        teams = new Team[data.teams.Count];
        for (int i = 0; i < data.teams.Count; i++)
        {
            teams[i] = DataToTeam(data.teams[i]);
        }
        
        tourTeams = new Team[data.tourTeams.Count];
        for (int i = 0; i < data.tourTeams.Count; i++)
        {
            tourTeams[i] = DataToTeam(data.tourTeams[i]);
        }
        Standings.Link(teams, tourTeams);
        Standings.MarkPlayer(playerTeamIndex, teams, tourTeams);
        RebuildRankLists();
        
        // Team Records
        teamRecords = new Vector4[data.teamRecords.Count];
        for (int i = 0; i < data.teamRecords.Count; i++)
        {
            var record = data.teamRecords[i];
            teamRecords[i] = new Vector4(record.wins, record.losses, record.earnings, record.teamId);
        }
        
        tourRecords = new Vector4[data.tourRecords.Count];
        for (int i = 0; i < data.tourRecords.Count; i++)
        {
            var record = data.tourRecords[i];
            tourRecords[i] = new Vector4(record.wins, record.losses, record.earnings, record.teamId);
        }
        
        // Active Players
        activePlayers = new Player[data.activePlayers.Count];
        for (int i = 0; i < data.activePlayers.Count; i++)
        {
            activePlayers[i] = DataToPlayer(data.activePlayers[i]);
        }
        
        // Equipment
        activeEquipID = data.activeEquipIDs.ToArray();
        inventoryID = data.inventoryIDs.ToArray();
        activeHandleTier = data.activeHandleTier;
        iceSeed = data.iceSeed; // 0 in saves from before venue ice: a seed is picked when first needed
        trainingLevels = data.trainingLevels != null ? TrainingCatalog.MigrateLegacy(data.trainingLevels.ToArray()) : null; // absent in saves from before training existed

        // Restore equipment collections if available
        if (data.allEquipment != null && data.allEquipment.handles != null && data.allEquipment.handles.Count > 0)
            lastEquipmentSnapshot = data.allEquipment;
        if (data.allEquipment != null)
        {
            EquipmentManager em = FindFirstObjectByType<EquipmentManager>();
            if (em != null)
            {
                // Restore handles
                if (data.allEquipment.handles != null && data.allEquipment.handles.Count > 0)
                {
                    em.handles = new Equipment[data.allEquipment.handles.Count];
                    for (int i = 0; i < data.allEquipment.handles.Count; i++)
                    {
                        em.handles[i] = DataToEquipment(data.allEquipment.handles[i]);
                    }
                }
                
                // Restore heads
                if (data.allEquipment.heads != null && data.allEquipment.heads.Count > 0)
                {
                    em.heads = new Equipment[data.allEquipment.heads.Count];
                    for (int i = 0; i < data.allEquipment.heads.Count; i++)
                    {
                        em.heads[i] = DataToEquipment(data.allEquipment.heads[i]);
                    }
                }
                
                // Restore footwear
                if (data.allEquipment.footwear != null && data.allEquipment.footwear.Count > 0)
                {
                    em.footwear = new Equipment[data.allEquipment.footwear.Count];
                    for (int i = 0; i < data.allEquipment.footwear.Count; i++)
                    {
                        em.footwear[i] = DataToEquipment(data.allEquipment.footwear[i]);
                    }
                }
                
                // Restore apparel
                if (data.allEquipment.apparel != null && data.allEquipment.apparel.Count > 0)
                {
                    em.apparel = new Equipment[data.allEquipment.apparel.Count];
                    for (int i = 0; i < data.allEquipment.apparel.Count; i++)
                    {
                        em.apparel[i] = DataToEquipment(data.allEquipment.apparel[i]);
                    }
                }
            }
        }
        
        // Cards/Sponsors
        cardPUIDList = data.cardPowerUpIDs.ToArray();
        cardSponsorIDList = data.cardSponsorIDs.ToArray();
        activeCardIDList = data.activeCardIDs.ToArray();
        playedCardIDList = data.playedCardIDs.ToArray();
        activeCardLengthList = data.activeCardLengths.ToArray();
        sponsorIncome = data.sponsorIncome;
        
        // Tournament Results
        tournyResults = new List<int>(data.tournamentResults);
        
        // Active Tournaments - will be restored by TournySelector.SetActiveTournies()
        activeTournies = new Tourny[data.activeTournamentIDs.Count];
        // Tournament arrays (tournies, tour, prov) are restored by TournySelector
        
        // Dialogue Flags — null-guard for saves created before DialogueFlagsData was added
        if (data.dialogueFlags != null)
        {
            coachDialogue = data.dialogueFlags.coachDialogue;
            qualDialogue = data.dialogueFlags.qualDialogue;
            reviewDialogue = data.dialogueFlags.reviewDialogue;
            introDialogue = data.dialogueFlags.introDialogue;
            helpDialogue = data.dialogueFlags.helpDialogue;
            strategyDialogue = data.dialogueFlags.strategyDialogue;
            storyDialogue = data.dialogueFlags.storyDialogue;
            storyBlock = data.dialogueFlags.storyBlockIndex;
        }
        else
        {
            coachDialogue = new bool[0];
            qualDialogue = new bool[0];
            reviewDialogue = new bool[0];
            introDialogue = new bool[0];
            helpDialogue = new bool[0];
            strategyDialogue = new bool[0];
            storyDialogue = new bool[0];
            storyBlock = 0;
            Debug.LogWarning("[CareerManager] dialogueFlags missing from save (old format) — initialized to defaults");
        }
        
        // Trophies
        allTimeTrophyList = new List<bool>(data.allTimeTrophies);
        currentTrophyList = new List<bool>(data.currentSeasonTrophies);
        
        loadedFromSave = true;
        
        GameLog.Info($"[CareerManager] Loaded save from {data.saveDate}");
    }
    
    /// <summary>
    /// Converts Team to TeamData
    /// </summary>
    private TeamData TeamToData(Team team)
    {
        TeamData data = new TeamData
        {
            id = team.id,
            name = team.name,
            isPlayer = team.player,
            
            // Tournament state
            tournamentWins = team.tournamentWins,
            tournamentLosses = team.tournamentLosses,
            tournamentEarnings = team.tournamentEarnings,
            rank = team.rank,
            nextOpp = team.nextOpp,
            poolId = team.poolId,
            pointDifferential = team.pointDifferential,
            pointsFor = team.pointsFor,
            country = team.country,
            club = team.club,
            onTour = team.onTour,
            
            // Season cumulative
            seasonWins = team.seasonWins,
            seasonLosses = team.seasonLosses,
            seasonEarnings = team.seasonEarnings,
            
            // Tour
            tourPoints = team.tourPoints,
            growth = team.growth,
            
            // Skills
            strength = team.strength,
            draw = team.weight,
            guard = team.finesse,
            takeOut = team.aim,
            sweepStrength = team.sweepStrength,
            sweepEnduro = team.sweepEnduro,
            sweepCohesion = team.sweepCohesion,
            
            // Legacy compatibility
            tourRecordX = team.tourRecord.x,
            tourRecordY = team.tourRecord.y
        };
        
        if (team.players != null)
        {
            foreach (var player in team.players)
            {
                data.players.Add(PlayerToData(player));
            }
        }
        
        return data;
    }
    
    /// <summary>
    /// Converts TeamData to Team
    /// </summary>
    public Team DataToTeam(TeamData data)
    {
        Team team = new Team
        {
            id = data.id,
            name = data.name,
            player = data.isPlayer,
            country = data.country,
            club = data.club,
            onTour = data.onTour,
            
            // Tournament state
            tournamentWins = data.tournamentWins,
            tournamentLosses = data.tournamentLosses,
            tournamentEarnings = data.tournamentEarnings,
            rank = data.rank,
            nextOpp = data.nextOpp ?? "",
            poolId = data.poolId,
            pointDifferential = data.pointDifferential,
            pointsFor = data.pointsFor,
            
            // Season cumulative
            seasonWins = data.seasonWins,
            seasonLosses = data.seasonLosses,
            seasonEarnings = data.seasonEarnings,
            growth = data.growth,
            
            // Tour
            tourPoints = data.tourPoints,
            
            // Skills
            strength = data.strength,
            weight = data.draw,
            finesse = data.guard,
            aim = data.takeOut,
            sweepStrength = data.sweepStrength,
            sweepEnduro = data.sweepEnduro,
            sweepCohesion = data.sweepCohesion,
            
            // Legacy compatibility
            tourRecord = new Vector2(data.tourRecordX, data.tourRecordY),
            
            players = new List<Player>()
        };
        
        foreach (var playerData in data.players)
        {
            team.players.Add(DataToPlayer(playerData));
        }
        
        return team;
    }
    
    /// <summary>
    /// Converts Player to PlayerData
    /// </summary>
    private PlayerData PlayerToData(Player player)
    {
        return new PlayerData
        {
            id = player.id,
            name = player.name,
            draw = player.weight,
            guard = player.finesse,
            takeOut = player.aim,
            sweepStrength = player.sweepStrength,
            sweepEnduro = player.sweepEnduro,
            sweepCohesion = player.sweepCohesion,
            oppDraw = player.oppDraw,
            oppGuard = player.oppGuard,
            oppTakeOut = player.oppTakeOut,
            oppStrength = player.oppStrength,
            oppEnduro = player.oppEnduro,
            oppCohesion = player.oppCohesion,
            cost = player.cost,
            description = player.description
            // Note: image (Sprite) will be restored from playerPool reference
        };
    }
    
    /// <summary>
    /// Converts PlayerData to Player, restoring image from playerPool by ID
    /// </summary>
    private Player DataToPlayer(PlayerData data)
    {
        Player player = new Player
        {
            id = data.id,
            name = data.name,
            weight = data.draw,
            finesse = data.guard,
            aim = data.takeOut,
            sweepStrength = data.sweepStrength,
            sweepEnduro = data.sweepEnduro,
            sweepCohesion = data.sweepCohesion,
            oppDraw = data.oppDraw,
            oppGuard = data.oppGuard,
            oppTakeOut = data.oppTakeOut,
            oppStrength = data.oppStrength,
            oppEnduro = data.oppEnduro,
            oppCohesion = data.oppCohesion,
            cost = data.cost,
            description = data.description
        };
        
        // Restore image (Sprite) from playerPool by matching ID
        if (playerPool != null)
        {
            foreach (var poolPlayer in playerPool)
            {
                if (poolPlayer.id == data.id)
                {
                    player.image = poolPlayer.image;
                    //Debug.Log($"[CareerManager] Restored image for player {data.name} (ID: {data.id})");
                    break;
                }
            }
        }
        
        if (player.image == null)
        {
            Debug.LogWarning($"[CareerManager] Could not restore image for player {data.name} (ID: {data.id}) - not found in playerPool");
        }
        
        return player;
    }
    
    /// <summary>
    /// Captures current tournament state for saving
    /// </summary>
    private TournamentStateData CaptureTournamentState(GameSettingsPersist gsp)
    {
        var tournamentState = new TournamentStateData();
        
        // Find the active tournament manager
        object manager = FindFirstObjectByType<TournyManager>() ??
                        (object)FindFirstObjectByType<PlayoffManager>() ??
                        (object)FindFirstObjectByType<PlayoffManager_SingleK>() ??
                        (object)FindFirstObjectByType<PlayoffManager_TripleK>();
        
        // Save current tournament info
        if (currentTourny != null)
        {
            tournamentState.currentTournamentName = currentTourny.name;
            tournamentState.currentTournamentId = currentTourny.id;
            tournamentState.isTourEvent = currentTourny.tour;
            tournamentState.isQualifier = currentTourny.qualifier;
            tournamentState.isChampionship = currentTourny.championship;
            tournamentState.isClubNight = currentTourny.clubNight;
            tournamentState.prizeMoney = currentTourny.prizeMoney;
            tournamentState.backgroundId = currentTourny.BG;
            tournamentState.crowdDensity = currentTourny.crowdDensity;
        }
        else
        {
            Debug.LogWarning("[CareerManager] currentTourny is null during CaptureTournamentState - using defaults");
            tournamentState.currentTournamentName = "Unknown Tournament";
            tournamentState.currentTournamentId = -1;
        }
        
        // Save manager-specific state
        if (manager is TournyManager tm)
        {
            tournamentState.managerType = "TournyManager";
            tournamentState.draw = tm.draw;
            tournamentState.numberOfTeams = tm.numberOfTeams;
            tournamentState.prize = tm.prize;
            tournamentState.oppTeam = tm.oppTeam;
            tournamentState.playoffRound = tm.playoffRound;
            tournamentState.games = gsp.games;  // CRITICAL: Save games parameter for DrawFormat!
            tournamentState.ends = gsp.ends;    // CRITICAL: Save ends for tournament settings!
            tournamentState.rocks = gsp.rocks;  // CRITICAL: Save rocks for tournament settings!
            
            if (tm.teams != null && tm.teams.Length > 0)
            {
                foreach (var team in tm.teams)
                {
                    if (team != null)
                    {
                        tournamentState.teams.Add(TeamToData(team));
                    }
                }
            }
        }
        else if (manager is PlayoffManager pm)
        {
            tournamentState.managerType = "PlayoffManager";
            tournamentState.oppTeam = pm.oppTeam;
            tournamentState.playoffRound = pm.playoffRound;
            
            // CRITICAL FIX: Save playoff bracket to playoffTeams list (not regular teams list)
            // This matches the fix for Single-K/Triple-K and ensures playoffTeams can be restored
            if (pm.playoffTeams != null && pm.playoffTeams.Length > 0)
            {
                GameLog.Info($"[CareerManager] Found pm.playoffTeams with {pm.playoffTeams.Length} slots");
                int nonNullCount = 0;
                foreach (var team in pm.playoffTeams)
                {
                    if (team != null)
                    {
                        tournamentState.playoffTeams.Add(TeamToData(team));
                        nonNullCount++;
                    }
                }
                GameLog.Info($"[CareerManager] Saved {nonNullCount}/{pm.playoffTeams.Length} playoff bracket teams for Page Playoff");
            }
            else
            {
                Debug.LogWarning($"[CareerManager] pm.playoffTeams is null or empty! Cannot save bracket.");
            }
        }
        else if (manager is PlayoffManager_SingleK pmSingle)
        {
            tournamentState.managerType = "PlayoffManager_SingleK";
            tournamentState.oppTeam = pmSingle.oppTeam;
            tournamentState.playoffRound = pmSingle.playoffRound;
            tournamentState.KO1 = true; // CRITICAL: Save Single-K flag!
            
            // CRITICAL FIX: Save playoff bracket to playoffTeams list (not regular teams list)
            if (pmSingle.playoffTeams != null && pmSingle.playoffTeams.Length > 0)
            {
                GameLog.Info($"[CareerManager] Found pmSingle.playoffTeams with {pmSingle.playoffTeams.Length} slots");
                int nonNullCount = 0;
                foreach (var team in pmSingle.playoffTeams)
                {
                    if (team != null)
                    {
                        tournamentState.playoffTeams.Add(TeamToData(team));
                        nonNullCount++;
                    }
                }
                GameLog.Info($"[CareerManager] Saved {nonNullCount}/{pmSingle.playoffTeams.Length} playoff bracket teams for Single-K");
            }
            else
            {
                Debug.LogWarning($"[CareerManager] pmSingle.playoffTeams is null or empty! Cannot save bracket.");
            }
        }
        else if (manager is PlayoffManager_TripleK pmTriple)
        {
            tournamentState.managerType = "PlayoffManager_TripleK";
            tournamentState.playoffRound = pmTriple.playoffRound;
            tournamentState.KO3 = true; // CRITICAL: Save Triple-K flag!
            
            
            if (pmTriple.teams != null && pmTriple.teams.Length > 0)
            {
                foreach (var team in pmTriple.teams)
                {
                    if (team != null)
                    {
                        tournamentState.teams.Add(TeamToData(team));
                    }
                }
            }
            
            if (pmTriple.gameList != null && pmTriple.gameList.Length > 0)
            {
                foreach (var game in pmTriple.gameList)
                {
                    tournamentState.gameList.Add(new Vector2Data(game));
                }
            }
        }
        
        // Save participating teams from currentTournyTeams as fallback
        if (currentTournyTeams != null && currentTournyTeams.Length > 0 && tournamentState.teams.Count == 0)
        {
            foreach (var team in currentTournyTeams)
            {
                if (team != null)
                {
                    tournamentState.teams.Add(TeamToData(team));
                }
            }
        }
        
        // CRITICAL FIX: If we're in playoffs and no manager exists (saving from game scene),
        // save gsp.playoffTeams to preserve the playoff bracket!
        if (gsp != null && gsp.playoffRound > 0 && tournamentState.playoffTeams.Count == 0)
        {
            if (gsp.playoffTeams != null && gsp.playoffTeams.Length > 0)
            {
                GameLog.Info($"[CareerManager] Saving playoff bracket from gsp.playoffTeams ({gsp.playoffTeams.Length} teams)");
                int nonNullCount = 0;
                foreach (var team in gsp.playoffTeams)
                {
                    if (team != null)
                    {
                        tournamentState.playoffTeams.Add(TeamToData(team));
                        nonNullCount++;
                    }
                }
                GameLog.Info($"[CareerManager] Saved {nonNullCount}/{gsp.playoffTeams.Length} playoff bracket teams from gsp");
            }
            else
            {
                Debug.LogWarning($"[CareerManager] playoffRound={gsp.playoffRound} but gsp.playoffTeams is null/empty!");
            }
        }
        
        // Save weight and playoff round from GameSettingsPersist
        if (gsp != null)
        {
            tournamentState.draw = gsp.draw;
            tournamentState.playoffRound = gsp.playoffRound;
            
            // CRITICAL FIX: Also save games, ends, rocks when no manager exists!
            // This happens when SaveCareer() is called from TournySettings.LoadToGSP()
            // BEFORE the tournament home scene loads (no TournyManager/PlayoffManager exists yet)
            tournamentState.games = gsp.games;
            tournamentState.ends = gsp.ends;
            tournamentState.rocks = gsp.rocks;
            
            // CRITICAL FIX: Also save KO1/KO3 flags from GSP!
            // These are set when entering a tournament and must be preserved
            tournamentState.KO1 = gsp.KO1;
            tournamentState.KO3 = gsp.KO3;
            
            GameLog.Info($"[CareerManager] No tournament manager found - saved from gsp: games={gsp.games}, ends={gsp.ends}, rocks={gsp.rocks}, KO1={gsp.KO1}, KO3={gsp.KO3}");
        }
        
        if (gsp != null) tournamentState.eventEnds = gsp.eventEnds;

        GameLog.Info($"[CareerManager] Captured tournament state: {tournamentState.managerType}, {tournamentState.teams.Count} teams");
        
        return tournamentState;
    }
    
    /// <summary>
    /// Restores tournament state from save data
    /// </summary>
    private void RestoreTournamentState(TournamentStateData tournamentState, GameSettingsPersist gsp)
    {
        if (tournamentState == null)
        {
            Debug.LogWarning("[CareerManager] No tournament state to restore");
            return;
        }
        
        GameLog.Info($"[CareerManager] Restoring tournament state: {tournamentState.managerType}");
        
        // Restore current tournament info
        if (currentTourny == null)
        {
            currentTourny = new Tourny();
        }
        
        currentTourny.name = tournamentState.currentTournamentName;
        currentTourny.id = tournamentState.currentTournamentId;
        currentTourny.tour = tournamentState.isTourEvent;
        currentTourny.qualifier = tournamentState.isQualifier;
        currentTourny.championship = tournamentState.isChampionship;
        currentTourny.clubNight = tournamentState.isClubNight;
        currentTourny.prizeMoney = tournamentState.prizeMoney;
        currentTourny.BG = tournamentState.backgroundId;
        currentTourny.crowdDensity = tournamentState.crowdDensity;
        
        // Restore tournament teams
        if (tournamentState.teams != null && tournamentState.teams.Count > 0)
        {
            currentTournyTeams = new Team[tournamentState.teams.Count];
            for (int i = 0; i < tournamentState.teams.Count; i++)
            {
                currentTournyTeams[i] = DataToTeam(tournamentState.teams[i]);
            }
        }
        
        // CRITICAL FIX: Restore playoff bracket teams for Single-K/Triple-K
        Team[] restoredPlayoffTeams = null;
        if (tournamentState.playoffTeams != null && tournamentState.playoffTeams.Count > 0)
        {
            restoredPlayoffTeams = new Team[tournamentState.playoffTeams.Count];
            for (int i = 0; i < tournamentState.playoffTeams.Count; i++)
            {
                restoredPlayoffTeams[i] = DataToTeam(tournamentState.playoffTeams[i]);
            }
            GameLog.Info($"[CareerManager] Restored {restoredPlayoffTeams.Length} playoff bracket teams");
        }
        Standings.MarkPlayer(playerTeamIndex, currentTournyTeams, restoredPlayoffTeams);
        
        // Restore GameSettingsPersist values
        if (gsp != null)
        {
            gsp.KO3 = tournamentState.KO3; // CRITICAL: Restore Triple-K flag from save!
            gsp.KO1 = tournamentState.KO1; // CRITICAL: Restore Single-K flag from save!
            gsp.draw = tournamentState.draw;
            gsp.playoffRound = tournamentState.playoffRound;
            gsp.games = tournamentState.games;  // CRITICAL: Restore games parameter!
            gsp.ends = tournamentState.ends;    // CRITICAL: Restore ends for tournament!
            gsp.eventEnds = tournamentState.eventEnds;
            gsp.rocks = tournamentState.rocks;  // CRITICAL: Restore rocks for tournament!
            gsp.teams = currentTournyTeams;
            gsp.playoffTeams = restoredPlayoffTeams;  // CRITICAL: Restore playoff bracket!
            
            GameLog.Info($"[CareerManager] Restored tournament settings - games={gsp.games}, ends={gsp.ends}, rocks={gsp.rocks}, playoffTeams={gsp.playoffTeams?.Length ?? 0}");
        }
        
        GameLog.Info($"[CareerManager] Tournament state restored: {currentTournyTeams?.Length ?? 0} teams, playoff round {tournamentState.playoffRound}");
    }
    
    /// <summary>
    /// Restores game state from save data (for mid-game resume)
    /// </summary>
    public void RestoreGameState(GameStateData gameState, GameSettingsPersist gsp)
    {
        if (gameState == null || gsp == null)
        {
            Debug.LogWarning("[CareerManager] Cannot restore game state: null data");
            return;
        }
        
        GameLog.Info("[CareerManager] Restoring game state...");
        
        try
        {
            // CRITICAL FIX: DON'T restore workflow flags (gameInProgress, inEndMenu) from save!
            // These flags are set by scene transition logic (Continue, SimEnd, etc.)
            // Restoring them from save would overwrite the correct values
            // Only restore the actual game state data below
            
            // Note: tourny and loadGame CAN be restored safely
            gsp.tourny = gameState.isTournyGame;
            gsp.loadGame = true; // Signal to GameManager to load the saved game
            gsp.tournyIntroShown = gameState.tournyIntroShown;  // Restore intro shown flag
            
            GameLog.Info($"[CareerManager] Preserved workflow flags - gameInProgress: {gsp.gameInProgress}, inEndMenu: {gsp.inEndMenu}");
            
            // CRITICAL: Validate and restore game settings
            gsp.ends = gameState.ends > 0 ? gameState.ends : 8;
            gsp.endCurrent = Mathf.Clamp(gameState.currentEnd, 0, gsp.ends);
            
            // CRITICAL FIX: Preserve gsp.rocks if gameState.rocks is invalid (0 or negative)
            // This can happen if the save data is corrupted or from an older save version
            int restoredRocks = gameState.rocks;
            if (restoredRocks <= 0 || restoredRocks > 8)
            {
                // Invalid rocks value - try to preserve existing gsp.rocks or default to 8
                int existingRocks = gsp.rocks;
                if (existingRocks > 0 && existingRocks <= 8)
                {
                    restoredRocks = existingRocks;
                    Debug.LogWarning($"[CareerManager] Invalid gameState.rocks={gameState.rocks}, preserving existing gsp.rocks={existingRocks}");
                }
                else
                {
                    restoredRocks = 8;
                    Debug.LogWarning($"[CareerManager] Invalid gameState.rocks={gameState.rocks} and gsp.rocks={existingRocks}, defaulting to 8");
                }
            }
            gsp.rocks = restoredRocks;
            GameLog.Info($"[CareerManager] Restored rocks={gsp.rocks} from save (gameState.rocks was {gameState.rocks})");
            
            // CRITICAL FIX: When starting a new end, recalculate rockCurrent based on gsp.rocks
            // rockCurrent = 16 - (rocks * 2) is the starting rock index for each end
            // If saved rockCurrent is 0 or < expected starting position, we're starting a new end
            int expectedStartRock = 16 - (gsp.rocks * 2);
            int savedRockCurrent = gameState.currentRock;
            
            if (savedRockCurrent >= 0 && savedRockCurrent < expectedStartRock)
            {
                // Saved value suggests we're at start of end - recalculate for this rock count
                gsp.rockCurrent = expectedStartRock;
                GameLog.Info($"[CareerManager] Recalculated rockCurrent={gsp.rockCurrent} for {gsp.rocks} rocks/team (saved was {savedRockCurrent})");
            }
            else
            {
                // Mid-end or valid position - restore as-is
                gsp.rockCurrent = Mathf.Clamp(savedRockCurrent, -1, 15);
                GameLog.Info($"[CareerManager] Restored rockCurrent={gsp.rockCurrent} from save (mid-end continuation)");
            }
            
            gsp.redHammer = gameState.redHammer;
            gsp.aiYellow = gameState.aiYellow;
            gsp.aiRed = gameState.aiRed;
            
            // Restore team names with priority: gsp (set by TournySetup) > save > fallback
            // "Red"/"Yellow" in either gsp or save are generic placeholders, not real team names.
            // TournySetup always sets real names in gsp before the game scene loads, so we prefer
            // gsp's current value. Only fall back to save if gsp has no real name (e.g. mid-game
            // resume after app restart where TournySetup hasn't run yet).
            bool gspRedReal    = !string.IsNullOrEmpty(gsp.redTeamName)          && gsp.redTeamName          != "Red"    && gsp.redTeamName    != "Yellow";
            bool gspYellowReal = !string.IsNullOrEmpty(gsp.yellowTeamName)       && gsp.yellowTeamName       != "Yellow" && gsp.yellowTeamName != "Red";
            bool saveRedReal   = !string.IsNullOrEmpty(gameState.redTeamName)    && gameState.redTeamName    != "Red"    && gameState.redTeamName    != "Yellow";
            bool saveYellowReal= !string.IsNullOrEmpty(gameState.yellowTeamName) && gameState.yellowTeamName != "Yellow" && gameState.yellowTeamName != "Red";

            if (!gspRedReal)
                gsp.redTeamName    = saveRedReal    ? gameState.redTeamName    : "Red";
            if (!gspYellowReal)
                gsp.yellowTeamName = saveYellowReal ? gameState.yellowTeamName : "Yellow";
            GameLog.Info($"[CareerManager.RestoreGameState] Team names — red='{gsp.redTeamName}' yellow='{gsp.yellowTeamName}' (save had red='{gameState.redTeamName}' yellow='{gameState.yellowTeamName}')");
            gsp.yellowScore = Mathf.Max(0, gameState.yellowScore);
            gsp.redScore = Mathf.Max(0, gameState.redScore);
            
            // CRITICAL: Null-safe rock positions restoration
            if (gameState.rockPositions != null && gameState.rockPositions.Count > 0)
            {
                try
                {
                    gsp.rockPos = new Vector2[gameState.rockPositions.Count];
                    for (int i = 0; i < gameState.rockPositions.Count; i++)
                    {
                        if (gameState.rockPositions[i] != null)
                        {
                            gsp.rockPos[i] = gameState.rockPositions[i].ToVector2();
                        }
                    }
                }
                catch (Exception rockPosEx)
                {
                    Debug.LogWarning($"[CareerManager] Failed to restore rock positions: {rockPosEx.Message}");
                    gsp.rockPos = new Vector2[0]; // Empty array as fallback
                }
            }
            
            // CRITICAL: Null-safe rock in-play status
            if (gameState.rockInPlay != null && gameState.rockInPlay.Count > 0)
            {
                try
                {
                    gsp.rockInPlay = gameState.rockInPlay.ToArray();
                }
                catch (Exception rockInPlayEx)
                {
                    Debug.LogWarning($"[CareerManager] Failed to restore rockInPlay: {rockInPlayEx.Message}");
                    gsp.rockInPlay = new bool[0]; // Empty array as fallback
                }
            }
            
            // CRITICAL: Null-safe end scores restoration with auto-repair
            if (gameState.endScores != null && gameState.endScores.Count > 0)
            {
                try
                {
                    GameLog.Info($"[CareerManager] Restoring {gameState.endScores.Count} end scores to gsp.score");
                    gsp.score = new Vector2Int[gameState.endScores.Count];
                    for (int i = 0; i < gameState.endScores.Count; i++)
                    {
                        if (gameState.endScores[i] != null)
                        {
                            gsp.score[i] = gameState.endScores[i].ToVector2Int();
                            GameLog.Info($"[CareerManager]   End {i+1}: Red={gsp.score[i].x}, Yellow={gsp.score[i].y}");
                        }
                        else
                        {
                            gsp.score[i] = new Vector2Int(0, 0);
                            Debug.LogWarning($"[CareerManager]   End {i+1}: NULL - initialized to 0-0");
                        }
                    }
                }
                catch (Exception scoreEx)
                {
                    Debug.LogError($"[CareerManager] Failed to restore end scores: {scoreEx.Message}");
                    // Create empty score array as fallback
                    gsp.score = new Vector2Int[gsp.ends];
                    for (int i = 0; i < gsp.score.Length; i++)
                    {
                        gsp.score[i] = new Vector2Int(0, 0);
                    }
                    Debug.LogWarning("[CareerManager] Initialized score array with zeros as fallback");
                }
            }
            else
            {
                Debug.LogWarning($"[CareerManager] No end scores in save data - gameState.endScores is {(gameState.endScores == null ? "NULL" : "empty")}");
                // Auto-repair: Create score array if missing
                if (gsp.endCurrent > 0)
                {
                    Debug.LogWarning($"[CareerManager] Auto-repair: Creating score array for {gsp.ends} ends");
                    gsp.score = new Vector2Int[gsp.ends];
                    for (int i = 0; i < gsp.score.Length; i++)
                    {
                        gsp.score[i] = new Vector2Int(0, 0);
                    }
                }
            }
        }
        catch (Exception restoreEx)
        {
            Debug.LogError($"[CareerManager] Critical error during game state restoration: {restoreEx.Message}");
            Debug.LogError($"[CareerManager] Stack trace: {restoreEx.StackTrace}");
            Debug.LogWarning("[CareerManager] Clearing game state to prevent crash");
            // Last resort fallback
            gsp.gameInProgress = false;
            gsp.loadGame = false;
        }
        
        GameLog.Info($"[CareerManager] Game state restored: End {gameState.currentEnd}/{gameState.ends}, Rock {gameState.currentRock}/{gameState.rocks}");
    }
    
    /// <summary>
    /// Converts Equipment to EquipmentData
    /// </summary>
    private EquipmentData EquipmentToData(Equipment equipment)
    {
        EquipmentData data = new EquipmentData
        {
            id = equipment.id,
            cost = equipment.cost,
            color = new SerializableColor(equipment.color),
            duration = equipment.duration,
            stats = equipment.stats != null ? (int[])equipment.stats.Clone() : new int[6],
            oppStats = equipment.oppStats != null ? (int[])equipment.oppStats.Clone() : new int[6]
        };
        
        return data;
    }
    
    /// <summary>
    /// Converts EquipmentData to Equipment
    /// </summary>
    private Equipment DataToEquipment(EquipmentData data)
    {
        Equipment equipment = new Equipment
        {
            id = data.id,
            cost = data.cost,
            color = data.color.ToColor(),
            duration = data.duration,
            stats = data.stats != null ? (int[])data.stats.Clone() : new int[6],
            oppStats = data.oppStats != null ? (int[])data.oppStats.Clone() : new int[6]
        };
        
        // The name, img, text, and type flags (handle, head, footwear, apparel) 
        // will be set by EquipmentManager based on id and cost when loading
        
        return equipment;
    }
    
    #endregion
}


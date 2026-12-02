using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Lofelt.NiceVibrations;
using MoreMountains.Feedbacks;

public class SweeperManager : MonoBehaviour
{
    public TeamManager tm;

    public bool isSweeping;
    public bool isTeeSweeping;  // Track if T-line sweeper is active
    public SweeperParent sweeperL;
    public SweeperParent sweeperR;
    public SweeperParent sweeperT;

    public SweeperParent sweeperRedL;
    public SweeperParent sweeperRedR;
    public SweeperParent sweeperRedTee;

    public SweeperParent sweeperYellowL;
    public SweeperParent sweeperYellowR;
    public SweeperParent sweeperYellowTee;

    [Header("Broom overlay (standalone prefabs, reused for both teams - color/AOC set at runtime via SetBroom)")]
    public SweeperParent broomLeftPrefab;
    public SweeperParent broomRightPrefab;
    private SweeperParent broomLeft;
    private SweeperParent broomRight;

    private SweeperParent activeTeeSweeper;  // Current active T-line sweeper

    public CharacterStats swprLStats;
    public CharacterStats swprRStats;
    public CharacterStats swprRTStats;  // Red Tee sweeper stats (skip)
    public CharacterStats swprYTStats;  // Yellow Tee sweeper stats (skip)

    public Sweep sweep;

    public SweeperSelector sweepSel;
    public TeeSweeperController teeController;  // New: Independent T-line sweeper system
    
    public GameObject sweepButton;
    public GameObject hardButton;
    public GameObject whoaButton;
    public RockManager rm;
    public AudioManager am;
    public bool inturn;

    AudioSource[] rockSounds;
    AudioSource[] skipSounds;
    public GameObject audioShoot;
    public GameObject audioHouse;

    GameSettingsPersist gsp;
    float timeLeft;
    float sweepTimer;

    public GameObject aimCircle;
    public HapticClip sweepHap;
    public MMF_Player fltFdbk;
    public MMF_FloatingText fltText;

    void Awake()
    {
        //am = GameObject.FindGameObjectWithTag("AudioManager").GetComponent<AudioManager>();
        //if (am == null)
        //{
        //    Debug.Log("Audio Manager not loaded");
        //}
        gsp = FindFirstObjectByType<GameSettingsPersist>();
        rockSounds = sweepSel.GetComponents<AudioSource>();
        fltText = fltFdbk.GetFeedbackOfType<MMF_FloatingText>();
        //float sweepEndur = swprLStats.sweepEndurance.GetValue() + swprRStats.sweepEndurance.GetValue();
        //sweepTimer = sweepEndur * 0.02f;
    }

    bool wasSpentL, wasSpentR;
    bool SpentL { get { return swprLStats != null && swprLStats.spent; } }
    bool SpentR { get { return swprRStats != null && swprRStats.spent; } }

    private void Update()
    {
        if (sweeperL && sweeperL.transform.parent.gameObject.activeSelf)
        {
            swprLStats = sweeperL.gameObject.GetComponent<CharacterStats>();
            swprRStats = sweeperR.gameObject.GetComponent<CharacterStats>();

            // a sweeper who has just worn out stops the sweep (once), including a tapped one
            bool woreOut = (swprLStats.spent && !wasSpentL) || (swprRStats.spent && !wasSpentR);
            wasSpentL = swprLStats.spent;
            wasSpentR = swprRStats.spent;
            if (woreOut)
            {
                if (isSweeping) HapticController.Stop();
                isSweeping = false;
                SweepWhoa(false);
            }

        }

        if (isSweeping)
        {
            timeLeft -= Time.deltaTime;
            if (timeLeft < 0)
            {
                //timeLeft = 0f;
                GameLog.Info("Whoa called in Tap Timer");
                rockSounds[0].enabled = false;
                rockSounds[1].enabled = false;
                HapticController.Stop();
                SweepL_Whoa();
                SweepR_Whoa();
                sweep.OnWhoa();
                whoaButton.SetActive(false);
                isSweeping = false;
            }
        }
    }

    public void SetupSweepers(bool redTurn)
    {
        //sweeperRedL.gameObject.SetActive(false);
        //sweeperRedR.gameObject.SetActive(false);
        //sweeperYellowL.gameObject.SetActive(false);
        //sweeperYellowR.gameObject.SetActive(false);
        GameManager gm = FindFirstObjectByType<GameManager>();
        CareerManager cm = FindFirstObjectByType<CareerManager>();
        EquipmentManager em = FindFirstObjectByType<EquipmentManager>();
        if (redTurn)
        {
            if (sweeperRedL != null)
                sweeperL = Instantiate(sweeperRedL, sweepSel.gameObject.transform);
            else
                Debug.LogError("[SweeperManager] sweeperRedL prefab is missing.");

            if (sweeperRedR != null)
                sweeperR = Instantiate(sweeperRedR, sweepSel.gameObject.transform);
            else
                Debug.LogError("[SweeperManager] sweeperRedR prefab is missing.");

            if (sweeperRedTee != null)
                sweeperRedTee = Instantiate(sweeperRedTee, sweepSel.tSweepParent.transform);
            else
                Debug.LogError("[SweeperManager] sweeperRedTee prefab is missing.");

            if (sweeperYellowTee != null)
                sweeperYellowTee = Instantiate(sweeperYellowTee, sweepSel.tSweepParent.transform);
            else
                Debug.LogError("[SweeperManager] sweeperYellowTee prefab is missing.");
            bool redIsPlayerTeam = cm != null ? (gsp.redTeamName == cm.teamName) : !gm.aiTeamRed;

            // Broom overlay: standalone prefab, instantiated fresh each turn alongside
            // sweeperL/sweeperR (same parent, same pattern), not a field on the character
            // rig itself. Player's own team shows their actually-equipped handle tier; the
            // opponent (no tracked equipment) defaults to tier 0 (Wooden/white). Color is
            // whichever SIDE (red/yellow) is sweeping, matching the existing
            // TeamManager.SetSweepers() convention for shooter/roster tinting.
            int redHandleTier = redIsPlayerTeam ? PlayerHandleTier(em, cm) : 0;
            SetupBroomOverlay(redHandleTier, tm.teamRedColour);

            if (redIsPlayerTeam)
            {
                tm.SetSweepers(sweeperL.GetComponent<CharacterStats>(), sweeperR.GetComponent<CharacterStats>(), sweeperYellowTee.GetComponent<CharacterStats>(), gm.rockCurrent, false);
            }
            else
            {
                tm.SetSweepers(sweeperL.GetComponent<CharacterStats>(), sweeperR.GetComponent<CharacterStats>(), sweeperRedTee.GetComponent<CharacterStats>(), gm.rockCurrent, true);
            }
        }
        else
        {
            if (sweeperYellowL != null)
                sweeperL = Instantiate(sweeperYellowL, sweepSel.gameObject.transform);
            else
                Debug.LogError("[SweeperManager] sweeperYellowL prefab is missing.");

            if (sweeperYellowR != null)
                sweeperR = Instantiate(sweeperYellowR, sweepSel.gameObject.transform);
            else
                Debug.LogError("[SweeperManager] sweeperYellowR prefab is missing.");

            if (sweeperRedTee != null)
                sweeperRedTee = Instantiate(sweeperRedTee, sweepSel.tSweepParent.transform);
            else
                Debug.LogError("[SweeperManager] sweeperRedTee prefab is missing.");

            if (sweeperYellowTee != null)
                sweeperYellowTee = Instantiate(sweeperYellowTee, sweepSel.tSweepParent.transform);
            else
                Debug.LogError("[SweeperManager] sweeperYellowTee prefab is missing.");
            bool yellowIsPlayerTeam = cm != null ? (gsp.redTeamName != cm.teamName) : !gm.aiTeamYellow;

            // See matching comment in the redTurn branch above.
            int yellowHandleTier = yellowIsPlayerTeam ? PlayerHandleTier(em, cm) : 0;
            SetupBroomOverlay(yellowHandleTier, tm.teamYellowColour);

            if (yellowIsPlayerTeam)
            {
                tm.SetSweepers(sweeperL.GetComponent<CharacterStats>(), sweeperR.GetComponent<CharacterStats>(), sweeperRedTee.GetComponent<CharacterStats>(), gm.rockCurrent, false);
            }
            else
            {
                tm.SetSweepers(sweeperL.GetComponent<CharacterStats>(), sweeperR.GetComponent<CharacterStats>(), sweeperYellowTee.GetComponent<CharacterStats>(), gm.rockCurrent, true);
            }
        }

        if (sweeperL == null || sweeperR == null)
        {
            Debug.LogError("[SweeperManager] Missing instantiated sweepers, aborting SetupSweepers.");
            return;
        }

        sweeperL.gameObject.SetActive(true);
        sweeperR.gameObject.SetActive(true);
        swprLStats = sweeperL.gameObject.GetComponent<CharacterStats>();
        swprRStats = sweeperR.gameObject.GetComponent<CharacterStats>();
        
        // Determine if it's AI turn
        GameManager gmRef = FindFirstObjectByType<GameManager>();
        bool isAITurn = (redTurn && gmRef != null && gmRef.aiTeamRed) || 
                        (!redTurn && gmRef != null && gmRef.aiTeamYellow);
        
        // Disable regular sweeper colliders during AI turns (they don't need tap detection)
        if (isAITurn)
        {
            Collider2D sweeperLCol = sweeperL.GetComponent<Collider2D>();
            Collider2D sweeperRCol = sweeperR.GetComponent<Collider2D>();
            if (sweeperLCol != null) sweeperLCol.enabled = false;
            if (sweeperRCol != null) sweeperRCol.enabled = false;
            GameLog.Info("[SweeperManager] AI turn - regular sweeper colliders DISABLED");
        }
        else
        {
            Collider2D sweeperLCol = sweeperL.GetComponent<Collider2D>();
            Collider2D sweeperRCol = sweeperR.GetComponent<Collider2D>();
            if (sweeperLCol != null) sweeperLCol.enabled = true;
            if (sweeperRCol != null) sweeperRCol.enabled = true;
            GameLog.Info("[SweeperManager] Player turn - regular sweeper colliders ENABLED");
        }

        sweepSel.SetColliders();
        sweepSel.gameObject.SetActive(false);
        
        // CRITICAL: Keep tSweepParent ACTIVE so TeeSweeperController Update() runs!
        // TeeSweeperController needs Update() to detect player taps on rocks
        sweepSel.tSweepParent.SetActive(true);
        GameLog.Info("[SweeperManager] tSweepParent ACTIVE for tap detection");
        
        // Initialize TeeSweeperController
        if (teeController == null)
        {
            teeController = sweepSel.tSweepParent.GetComponent<TeeSweeperController>();
            if (teeController == null)
            {
                teeController = sweepSel.tSweepParent.AddComponent<TeeSweeperController>();
            }
        }
        
        // Set up controller using Initialize method
        teeController.Initialize(
            this,
            rm,
            FindFirstObjectByType<GameManager>(),
            sweep,
            sweeperRedTee,
            sweeperYellowTee,
            rockSounds,
            sweepButton,
            whoaButton
        );
        
        // Use the isAITurn variable from above (already calculated)
        if (isAITurn)
        {
            teeController.DisableColliders();
            GameLog.Info("[SweeperManager] AI turn - tee sweeper colliders DISABLED");
        }
        else
        {
            teeController.EnableColliders();
            GameLog.Info("[SweeperManager] Player turn - tee sweeper colliders ENABLED");
        }
        
        GameLog.Info("[SweeperManager] TeeSweeperController initialized");
        
        sweeperL.sweep = false;
        sweeperL.hard = false;
        sweeperL.whoa = true;

        sweeperR.sweep = false;
        sweeperR.hard = false;
        sweeperR.whoa = true;

        // nobody sweeps in practice: the T-line sweepers go too (the others stay off until Release, which practice skips)
        if (PracticeSession.Active) sweepSel.tSweepParent.SetActive(false);
    }

    // EquipmentManager only exists in the Arena_Selector scene, so during a match `em` is null and the tier has to
    // come from CareerManager (published by EquipmentManager and saved). Reading only `em` made every match show
    // the wooden handle no matter what had been bought.
    private static int PlayerHandleTier(EquipmentManager em, CareerManager cm)
    {
        if (em != null) return em.GetActiveHandleTierIndex();
        return cm != null ? cm.activeHandleTier : 0;
    }

    // Instantiates the broom overlay prefabs fresh each turn (same pattern as
    // sweeperL/sweeperR above) and applies the correct AOC/color for this turn's side.
    private void SetupBroomOverlay(int handleTier, Color sideColor)
    {
        if (broomLeftPrefab != null)
        {
            broomLeft = Instantiate(broomLeftPrefab, sweepSel.gameObject.transform);
            broomLeft.SetBroom(handleTier, sideColor);
        }
        if (broomRightPrefab != null)
        {
            broomRight = Instantiate(broomRightPrefab, sweepSel.gameObject.transform);
            broomRight.SetBroom(handleTier, sideColor);
        }

        // Broom-only setup: when the sweeper prefabs are themselves the brooms (no separate overlay assigned),
        // swap the handle art and tint on the sweepers actually in play. SetBroom does nothing for a sweeper
        // prefab that has no broomLayer, so character sweepers are unaffected.
        if (broomLeftPrefab == null && sweeperL != null) sweeperL.SetBroom(handleTier, sideColor);
        if (broomRightPrefab == null && sweeperR != null) sweeperR.SetBroom(handleTier, sideColor);
    }

    // These wrap sweeperL/sweeperR's Sweep()/Hard()/Whoa() so the broom overlay (a
    // separate SweeperParent instance, not a layer on the character rig - see
    // SetupBroomOverlay) always animates in sync with the character sweeper it sits
    // over. Every call site below was updated to go through these instead of calling
    // sweeperL/sweeperR directly, so the broom doesn't need touching at every one of
    // them individually.
    private void SweepL_Sweep() { sweeperL.Sweep(); broomLeft?.Sweep(); }
    private void SweepL_Hard() { sweeperL.Hard(); broomLeft?.Hard(); }
    private void SweepL_Whoa() { sweeperL.Whoa(); broomLeft?.Whoa(); }
    private void SweepR_Sweep() { sweeperR.Sweep(); broomRight?.Sweep(); }
    private void SweepR_Hard() { sweeperR.Hard(); broomRight?.Hard(); }
    private void SweepR_Whoa() { sweeperR.Whoa(); broomRight?.Whoa(); }

    public void ResetSweepers()
    {

        //sweeperRedL.gameObject.SetActive(false);
        //sweeperRedR.gameObject.SetActive(false);
        //sweeperYellowL.gameObject.SetActive(false);
        //sweeperYellowR.gameObject.SetActive(false);

        Destroy(sweeperL.gameObject);
        Destroy(sweeperR.gameObject);
        Destroy(sweeperRedTee.gameObject);
        Destroy(sweeperYellowTee.gameObject);
        if (broomLeft != null) Destroy(broomLeft.gameObject);
        if (broomRight != null) Destroy(broomRight.gameObject);

        rockSounds[0].enabled = false;
        rockSounds[1].enabled = false;
        //am.Stop("Sweep");
        //am.Stop("Hard");
        sweepSel.gameObject.SetActive(false);
        
        // Keep tSweepParent active for tap detection in next shot
        // sweepSel.tSweepParent.SetActive(false);  ? DON'T disable!
        
        sweeperL.sweep = false;
        sweeperL.hard = false;
        sweeperL.whoa = true;

        sweeperR.sweep = false;
        sweeperR.hard = false;
        sweeperR.whoa = true;
        
        // Reset T-line sweeping state
        isTeeSweeping = false;
        activeTeeSweeper = null;
        
        // Force detach TeeSweeperController
        if (teeController != null)
        {
            teeController.ForceDetach();
        }
    }

    public void Release(GameObject rock, bool aiTurn)
    {
        if (PracticeSession.Active) return;   // a practice rock is left alone, to show what the ice does

        sweepSel.gameObject.SetActive(true);

        // Keep tSweepParent active for tap detection
        // sweepSel.tSweepParent.SetActive(false);  ? DON'T disable!
        
        sweepSel.AttachToRock(rock);
        
        inturn = rm.inturn;
        //sweep.OnWhoa();
        if (!aiTurn)
        {
            sweepButton.SetActive(false);
            hardButton.SetActive(false);
            whoaButton.SetActive(false);
        }
        else
        {
            sweepButton.SetActive(false);
            hardButton.SetActive(false);
            whoaButton.SetActive(false);
        }

        if (inturn)
        {
            sweeperL.yOffset = 0.69f;
            sweeperR.yOffset = 0.39f;
            //sweeperL.gameObject.transform.localPosition = new Vector3(0f, 0.9f, 0f);

            //sweeperR.gameObject.transform.localPosition = new Vector3(0f, 0.6f, 0f);
        }
        else
        {
            sweeperL.yOffset = 0.39f;
            sweeperR.yOffset = 0.69f;
            //sweeperL.gameObject.transform.localPosition = new Vector3(0f, 0.6f, 0f);

            //sweeperR.gameObject.transform.localPosition = new Vector3(0f, 0.9f, 0f);
        }

        ShotLocation();
    }

    public void SweepTap()
    {
        if (SpentL || SpentR) return;   // worn out
        //Tap on the sweep target
        float sweepTimer = 0.25f;  // Match sweepTapDuration from Sweep.cs

        if (timeLeft < sweepTimer)
            timeLeft = sweepTimer;
        GameLog.Info("Sweep Timer is " + sweepTimer + " seconds, and isSweeping is " + isSweeping);

        if (Random.Range(0f, 1f) < 0.25f)
            CallOut("Sweep");

        if (isSweeping == false)
        {
            CallOut("Sweep");
            //fltText.Value = "SWEEP!";
            //fltText.TargetTransform = sweepSel.transform;
            //fltText.Play(sweepSel.transform.position);
            isSweeping = true;
            rockSounds[0].enabled = true;
            rockSounds[1].enabled = true;
            rockSounds[0].pitch = 1f;
            rockSounds[1].pitch = 1f;
            HapticController.Load(sweepHap);
            HapticController.Loop(true);
            HapticController.Play();
            //HapticController.clipFrequencyShift = 1f;
            SweepL_Sweep();
            SweepR_Sweep();
            sweep.OnSweep();
        }

        //set the buttons
        sweepButton.SetActive(false);
        hardButton.SetActive(false);
        whoaButton.SetActive(false);

        //StartCoroutine(TapTimer());
    }

    public void SweepTapLeft()
    {
        // Carving (tapping one sweeper) is learned in Sweep Training (level 1); until then a tap on a sweeper is the ordinary both-sweepers sweep
        if (!TrainingAids.CarvingUnlocked) { SweepTap(); return; }
        if (SpentL) return;   // worn out
        sweep.CarveScale = 1f;
        //Tap on the sweep target

        float sweepTimer = 0.45f;  // Match sweepTapDuration from Sweep.cs

        if (timeLeft < sweepTimer)
            timeLeft = sweepTimer;
        GameLog.Info("Sweep Timer is " + sweepTimer + " seconds, and isSweeping is " + isSweeping);

        if (Random.Range(0f, 1f) < 0.25f)
            CallOut("Sweep");

        if (isSweeping == false)
        {
            CallOut("Sweep");
            isSweeping = true;
            rockSounds[0].enabled = true;
            rockSounds[1].enabled = false;
            rockSounds[0].pitch = 1f;
            rockSounds[1].pitch = 1f;
            HapticController.Load(sweepHap);
            HapticController.Loop(true);
            HapticController.Play();
            //HapticController.clipFrequencyShift = 1f;
            sweep.OnLeft();
            //sweeperL.gameObject.transform.localPosition = new Vector3(0f, 0.6f, 0f);
            SweepL_Sweep();

            //sweeperR.gameObject.transform.localPosition = new Vector3(0f, 0.9f, 0f);
            SweepR_Whoa();

            sweeperL.yOffset = 0.39f;
            //sweeperL.yOffset = 0.6f;
            sweeperR.yOffset = 0.69f;
            //sweeperR.yOffset = 1.2f;
        }

        //set the buttons
        sweepButton.SetActive(false);
        hardButton.SetActive(false);
        whoaButton.SetActive(false);
    }

    public void SweepTapRight()
    {
        // Carving (tapping one sweeper) is learned in Sweep Training (level 1); until then a tap on a sweeper is the ordinary both-sweepers sweep
        if (!TrainingAids.CarvingUnlocked) { SweepTap(); return; }
        if (SpentR) return;   // worn out
        sweep.CarveScale = 1f;
        //Tap on the sweep target
        float sweepTimer = 0.25f;  // Match sweepTapDuration from Sweep.cs

        if (timeLeft < sweepTimer)
            timeLeft = sweepTimer;
        GameLog.Info("Sweep Timer is " + sweepTimer + " seconds, and isSweeping is " + isSweeping);

        if (Random.Range(0f, 1f) < 0.25f)
            CallOut("Sweep");

        if (isSweeping == false)
        {
            CallOut("Sweep");
            isSweeping = true;
            //isSweeping = true;
            //am.Play("Sweep");
            rockSounds[0].enabled = false;
            rockSounds[1].enabled = true;
            rockSounds[0].pitch = 1f;
            rockSounds[1].pitch = 1f;
            HapticController.Load(sweepHap);
            HapticController.Loop(true);
            HapticController.Play();
            //HapticController.clipFrequencyShift = 1f;

            sweep.OnRight();
            //sweeperL.gameObject.transform.localPosition = new Vector3(0f, 0.9f, 0f);
            SweepL_Whoa();

            //sweeperR.gameObject.transform.localPosition = new Vector3(0f, 0.6f, 0f);
            SweepR_Sweep();

            sweeperL.yOffset = 0.69f;
            sweeperR.yOffset = 0.39f;
        }

        //set the buttons
        sweepButton.SetActive(false);
        hardButton.SetActive(false);
        whoaButton.SetActive(false);
    }

    IEnumerator TapTimer()
    {
        float sweepEndur = swprLStats.sweepEndurance.GetValue() + swprRStats.sweepEndurance.GetValue();
        float sweepTimer = sweepEndur * 0.02f;
        GameLog.Info("Sweep Timer is " + sweepTimer + " seconds, and isSweeping is " + isSweeping);
        yield return new WaitForSeconds(sweepTimer);

        if (isSweeping == false)
        {
            GameLog.Info("Whoa called in Tap Timer");
            rockSounds[0].enabled = false;
            rockSounds[1].enabled = false;
            SweepL_Whoa();
            SweepR_Whoa();
            sweep.OnWhoa();
            whoaButton.SetActive(false);
        }
    }

    public void SweepWeight(bool aiTurn)
    {
        if (SpentL || SpentR) return;   // worn out
        CallOut("Sweep");

        rockSounds[0].enabled = true;
        rockSounds[1].enabled = true;
        rockSounds[0].pitch = 1f;
        rockSounds[1].pitch = 1f;
        SweepL_Sweep();
        SweepR_Sweep();
        sweep.OnSweep();

        if (!aiTurn)
        {
            sweepButton.SetActive(false);
            hardButton.SetActive(true);
            whoaButton.SetActive(true);
        }
    }

    public void SweepHard(bool aiTurn)
    {
        if (SpentL || SpentR) return;   // worn out
        CallOut("Hard");

        rockSounds[0].enabled = true;
        rockSounds[1].enabled = true;
        rockSounds[0].pitch = 1.4f;
        rockSounds[1].pitch = 1.4f;
        SweepL_Hard();
        SweepR_Hard();
        sweep.OnHard();

        if (!aiTurn)
        {
            hardButton.SetActive(false);
            sweepButton.SetActive(false);
            whoaButton.SetActive(true);
        }
    }

    public void SweepHit(bool aiTurn)
    {
        rockSounds[0].enabled = false;
        rockSounds[1].enabled = false;
        rockSounds[0].pitch = 1f;
        rockSounds[1].pitch = 1f;

        if (sweeperL != null)
            SweepL_Whoa();
        if (sweeperR != null)
            SweepR_Whoa();
        sweep.OnWhoa();

        if (!aiTurn)
        {
            whoaButton.SetActive(false);
            sweepButton.SetActive(false);
            hardButton.SetActive(false);
        }
    }

    public void SweepWhoa(bool aiTurn)
    {
        //am.Stop("Sweep");
        //am.Stop("Hard");
        rockSounds[0].enabled = false;
        rockSounds[1].enabled = false;
        rockSounds[0].pitch = 1f;
        rockSounds[1].pitch = 1f;

        CallOut("Whoa");
        SweepL_Whoa();
        SweepR_Whoa();
        sweep.OnWhoa();

        if (!aiTurn)
        {
            whoaButton.SetActive(false);
            sweepButton.SetActive(false);
            hardButton.SetActive(false);
        }
    }

    public void SweepLeft(bool aiTurn)
    {
        if (SpentL) return;   // worn out
        sweep.CarveScale = 1f;

        rockSounds[0].enabled = true;
        rockSounds[1].enabled = false;
        rockSounds[0].pitch = 1f;
        rockSounds[1].pitch = 1f;
        sweep.OnLeft();
        //sweeperL.gameObject.transform.localPosition = new Vector3(0f, 0.6f, 0f);
        SweepL_Sweep();

        //sweeperR.gameObject.transform.localPosition = new Vector3(0f, 0.9f, 0f);
        SweepR_Whoa();

        sweeperL.yOffset = Mathf.Lerp(1.2f, 0.6f, (1 - Time.deltaTime));
        sweeperL.yOffset = 0.6f;
        sweeperR.yOffset = Mathf.Lerp(0.6f, 1.2f, (1 - Time.deltaTime));
        sweeperR.yOffset = 1.2f;
        if (!aiTurn)
        {
            sweepButton.SetActive(true);
            hardButton.SetActive(false);
            whoaButton.SetActive(true);
        }
    }

    public void SweepRight(bool aiTurn)
    {
        if (SpentR) return;   // worn out
        sweep.CarveScale = 1f;
        rockSounds[0].enabled = false;
        rockSounds[1].enabled = true;
        rockSounds[0].pitch = 1f;
        rockSounds[1].pitch = 1f;

        sweep.OnRight();
        //sweeperL.gameObject.transform.localPosition = new Vector3(0f, 0.9f, 0f);
        SweepL_Whoa();

        //sweeperR.gameObject.transform.localPosition = new Vector3(0f, 0.6f, 0f);
        SweepR_Sweep();

        sweeperL.yOffset = 1.2f;
        sweeperR.yOffset = 0.6f;
        if (!aiTurn)
        {
            sweepButton.SetActive(true);
            hardButton.SetActive(false);
            whoaButton.SetActive(true);
        }
    }

    public void CallOut(string call)
    {
        am = FindFirstObjectByType<AudioManager>();

        //Debug.Log("Sweeping " + call);
        if (Random.Range(0f, 1f) < 0.5f)
            skipSounds = audioHouse.transform.Find("Audio" + call).GetComponents<AudioSource>();
        else
            skipSounds = audioShoot.transform.Find("Audio" + call).GetComponents<AudioSource>();

        for (int i = 0; i < skipSounds.Length; i++)
            skipSounds[i].enabled = false;

        int rndCall = Random.Range(0, skipSounds.Length);
        skipSounds[rndCall].volume = am.maxVol;
        skipSounds[rndCall].enabled = true;
    }


    void ShotLocation()
    {
        AI_Sweeper aiSweep = FindFirstObjectByType<AI_Sweeper>();
        AI_Shooter aiShoot = FindFirstObjectByType<AI_Shooter>();
        RockManager rm = FindFirstObjectByType<RockManager>();
        Vector3 aimPos = aimCircle.transform.position;

        string shotType;

        //aim circle is in the house
        if (Vector2.Distance(new Vector2(0f, 6.5f), new Vector2(aimPos.x, aimPos.y)) < 1.5f)
        {
            //Button
            if (Vector2.Distance(new Vector2(0f, 6.5f), new Vector2(aimPos.x, aimPos.y)) < 0.25f)
            {
                shotType = "Button";
            }
            //in the centre
            else if (Mathf.Abs(aimPos.x) < 0.25f)
            {
                //in the front of the house
                if (aimPos.y < 6.5f)
                {
                    //in the four foot
                    if (aimPos.y < 6f)
                    {
                        shotType = "Top Four Foot";
                    }
                    else
                    {
                        shotType = "Top Twelve Foot";
                    }
                }
                else
                {
                    //in the four foot
                    if (aimPos.y < 7f)
                    {
                        shotType = "Back Four Foot";
                    }
                    else
                    {
                        shotType = "Back Twelve Foot";
                    }
                }
            }
            //on the left
            else if (aimPos.x < 0f)
            {
                //in the four foot
                if (Vector2.Distance(new Vector2(0f, 6.5f), new Vector2(aimPos.x, aimPos.y)) < 0.75f)
                {
                    shotType = "Left Four Foot";
                }
                else
                {
                    shotType = "Left Twelve Foot";
                }
            }
            //on the right
            else if (aimPos.x > 0f)
            {
                //in the four foot
                if (Vector2.Distance(new Vector2(0f, 6.5f), new Vector2(aimPos.x, aimPos.y)) < 0.75f)
                {
                    shotType = "Right Four Foot";
                }
                else
                {
                    shotType = "Right Twelve Foot";
                }
            }
            //something has gone wrong
            else
            {
                shotType = "Default - No Shot";
            }
        }
        //outside the house
        else
        {
            //in the centre
            if (Mathf.Abs(aimPos.x) < 0.35f)
            {
                if (aimPos.y < 2f)
                {
                    if (aimPos.y < 4f)
                    {
                        shotType = "High Centre Guard";
                    }
                    else
                    {
                        shotType = "Centre Guard";
                    }
                }
                else
                {
                    shotType = "Tight Centre Guard";
                }
            }
            //on the left
            else if (aimPos.x < 0f)
            {
                if (aimPos.y < 2f)
                {
                    if (aimPos.y < 4f)
                    {
                        shotType = "Left High Corner Guard";
                    }
                    else
                    {
                        shotType = "Left Corner Guard";
                    }
                }
                else
                {
                    shotType = "Left Tight Corner Guard";
                }
            }
            //on the right
            else if (aimPos.x > 0f)
            {
                if (aimPos.y < 2f)
                {
                    if (aimPos.y < 4f)
                    {
                        shotType = "Right High Corner Guard";
                    }
                    else
                    {
                        shotType = "Right Corner Guard";
                    }
                }
                else
                {
                    shotType = "Right Tight Corner Guard";
                }
            }
            else
            {
                shotType = "Default - No Shot";
            }
        }


        aiSweep.OnSweep(false, shotType, new Vector2(aimPos.x, aimPos.y), rm.inturn);
    }
    
    // ========== T-LINE SWEEPING (OPPONENT ROCKS) ==========
    
    /// <summary>
    /// Activate T-line sweepers when opponent rock crosses Y=6.5
    /// LEGACY METHOD: Redirects to TeeSweeperController for backwards compatibility
    /// New code should use TeeSweeperController directly
    /// </summary>
    public void ActivateTeeSweepers(GameObject opponentRock, bool isRedRock)
    {
        GameLog.Info("[SweeperManager] ActivateTeeSweepers called - redirecting to TeeSweeperController");
        
        // This method kept for backwards compatibility
        // TeeSweeperController now handles all T-line sweeping via tap detection
    }
    
    /// <summary>
    /// Deactivate T-line sweepers when rock stops or goes out of play
    /// </summary>
    public void DeactivateTeeSweepers()
    {
        if (activeTeeSweeper != null)
        {
            activeTeeSweeper.Whoa();
            activeTeeSweeper.gameObject.SetActive(false);
        }
        
        sweepSel.tSweepParent.SetActive(false);
        isTeeSweeping = false;
        activeTeeSweeper = null;
        
        // Hide sweep buttons
        sweepButton.SetActive(false);
        whoaButton.SetActive(false);
        
        GameLog.Info("[T-Line Sweep] Deactivated T-line sweepers");
    }
    
    /// <summary>
    /// Player taps to sweep opponent rock behind T-line
    /// Uses skip's sweeping stats (single sweeper only)
    /// </summary>
    public void SweepTeeTap()
    {
        if (activeTeeSweeper == null)
        {
            Debug.LogWarning("[T-Line Sweep] No active tee sweeper to tap!");
            return;
        }
        
        // Get sweeper stats (skip's stats)
        CharacterStats teeStats = activeTeeSweeper.GetComponent<CharacterStats>();
        if (teeStats == null)
        {
            Debug.LogError("[T-Line Sweep] Tee sweeper has no CharacterStats!");
            return;
        }
        
        // Calculate sweep duration based on skip's endurance
        float sweepEndur = teeStats.sweepEndurance.GetValue();
        float sweepTimer = sweepEndur * 0.02f;
        
        if (timeLeft < sweepTimer)
            timeLeft = sweepTimer;
        
        GameLog.Info($"[T-Line Sweep] Sweep Timer is {sweepTimer} seconds, isTeeSweeping={isTeeSweeping}");
        
        // Random callout
        if (Random.Range(0f, 1f) < 0.25f)
            CallOut("Sweep");
        
        if (!isTeeSweeping)
        {
            CallOut("Sweep");
            isTeeSweeping = true;
            
            // Enable sweeping sound (single sweeper)
            rockSounds[0].enabled = true;
            rockSounds[1].enabled = false;  // Only one sweeper for T-line
            rockSounds[0].pitch = 1f;
            
            // Haptics
            HapticController.Load(sweepHap);
            HapticController.Loop(true);
            HapticController.Play();
            
            // Activate sweeper animation
            activeTeeSweeper.Sweep();
            
            // Apply sweep physics to opponent rock
            sweep.OnSweep();
        }
        
        // Update button states
        sweepButton.SetActive(false);
        whoaButton.SetActive(true);
        hardButton.SetActive(false);
    }
    
    /// <summary>
    /// Stop sweeping opponent rock behind T-line
    /// </summary>
    public void SweepTeeWhoa()
    {
        if (activeTeeSweeper == null) return;
        
        rockSounds[0].enabled = false;
        rockSounds[1].enabled = false;
        HapticController.Stop();
        
        CallOut("Whoa");
        activeTeeSweeper.Whoa();
        sweep.OnWhoa();
        
        isTeeSweeping = false;
        
        // Update buttons
        whoaButton.SetActive(false);
        sweepButton.SetActive(true);
        hardButton.SetActive(false);
        
        GameLog.Info("[T-Line Sweep] Player called Whoa on T-line sweep");
    }
}

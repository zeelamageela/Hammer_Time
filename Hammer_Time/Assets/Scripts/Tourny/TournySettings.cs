using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using TigerForge;

public class TournySettings : MonoBehaviour
{
    GameSettingsPersist gsp;
    CareerManager cm;
    public TournySelector tSel;

    public Text tournyName;

    public int rocks;
    public int ends;
    public int teams;
    public int prize;
    public string format;
    public string location;
    public Image trophy;
    public int games;
    public float earnings;
    public float entryFee;

    public GameObject tournyGO;
    public GameObject expandButton;
    public GameObject settings;
    public Slider gameSlider;
    public Text gameText;
    public Slider rockSlider;
    public Text rockText;
    public Slider endSlider;
    public Text endText;

    public Text[] tournyInfoText;

    public DialogueTrigger coachGreen;
    public GameObject dialogueGO;


    void Start()
    {
        cm = FindFirstObjectByType<CareerManager>();
        gsp = FindFirstObjectByType<GameSettingsPersist>();

        rockSlider.interactable = false;
        
        //else
        //    StartCoroutine(LoadFromFile());

    }

    // Update is called once per frame
    void Update()
    {
        if (settings.activeSelf)
        {
            if (endSlider.value <= 2)
                endSlider.value = 2;
            ends = (int)endSlider.value;

            if (rockSlider.value <= 2)
                gameSlider.value = 2;
            rocks = (int)rockSlider.value;

            if (gameSlider.value <= (gameSlider.minValue + 1))
                gameSlider.value = gameSlider.minValue + 1;
            games = (int)gameSlider.value;

            endText.text = ends.ToString();
            rockText.text = rocks.ToString();
            gameText.text = games.ToString();

        }
    }

    public void LoadToGSP()
    {
        gsp = FindFirstObjectByType<GameSettingsPersist>();
        //if (!gsp.inProgress)
        //    earnings -= entryFee;

        // Entry fee was already charged when the event was picked (TournySelector.PlayTourny).
        // The pick's save was held back until now: this is the one point where the game really starts.
        if (cm != null)
        {
            cm.saveDeferred = false;
            cm.SaveCareer();
        }

        //for (int i = 0; i < gsp.teams.Length; i++)
        //{
        //    gsp.teams[i].earnings -= entryFee;
        //}
        //Debug.Log("Career Earnings after Fee - $" + earnings);
        gsp.LoadTournySettings(this);

        //myFile = new EasyFileSave("my_player_data");

        //myFile.Add("Player Name", playerName);
        //myFile.Add("Team Name", teamName);
        //myFile.Add("Team Colour", teamColour);
        //myFile.Add("Career Earnings", career);
        //myFile.Add("Career Record", new Vector2(0, 0));

        //myFile.Save();
        
        // TOUR EVENTS: Respect tournament settings for team count
        // Previously hardcoded to 4 teams (Page Playoff) - now uses actual tournament team count
        if (gsp.KO3)
        {
            GameLog.Info($"[TournySettings] Triple-K format with {gsp.numberOfTeams} teams");
            SceneManager.LoadScene("Tourny_Home_1");
        }
        else if (gsp.KO1)
        {
            GameLog.Info($"[TournySettings] Single-K format with {gsp.numberOfTeams} teams");
            SceneManager.LoadScene("Tourny_Home_SingleK");
        }
        else if (gsp.cashGame)
        {
            GameLog.Info($"[TournySettings] Cash game");
            SceneManager.LoadScene("Tourny_Home_2");
        }
        else
        {
            GameLog.Info($"[TournySettings] Standard tournament with {gsp.numberOfTeams} teams");
            SceneManager.LoadScene("Tourny_Home_1");
        }
    }

    public void Player()
    {
        settings.SetActive(false);
    }

    public void Settings()
	{
		tournyGO.SetActive(true);
		if (cm)
		{
			gsp.tournyEarnings = 0;

			// Use tournament's team count from Tourny scriptable object
			teams = cm.currentTourny.teams;
			format = cm.currentTourny.format;
			entryFee = cm.currentTourny.entryFee;
			prize = cm.currentTourny.prizeMoney;
			trophy.sprite = cm.currentTourny.image;
			location = cm.currentTourny.location;
			
			GameLog.Info($"[TournySettings] Tournament '{cm.currentTourny.name}' has {teams} teams (from Tourny.teams)");
		}

		// CRITICAL FIX: If tournament is in progress, restore settings from save
		// Otherwise, settings get reset to slider defaults
		if (gsp.tournyInProgress)
		{
			// Restore tournament settings from save
			ends = gsp.ends;
			rocks = gsp.rocks;
			games = gsp.games;
			
			// Update sliders to match saved values
			endSlider.value = ends;
			rockSlider.value = rocks;
			gameSlider.value = games;
			
			GameLog.Info($"[TournySettings] Restored tournament settings from save - ends={ends}, rocks={rocks}, games={games}");
		}
		else if (gsp.cashGame)
		{
			endSlider.value = gsp.ends;
			rockSlider.value = 2;
			gameSlider.value = 1;
			endSlider.transform.parent.gameObject.SetActive(false);
			rockSlider.interactable = false;
			gameSlider.transform.parent.gameObject.SetActive(false);
        }
        //if (cm.week == 1)
        //{
        //    //Help();
        //}

        if (gsp.KO3)
        {
            endSlider.minValue = 4;
            endSlider.value = 4;
        }

        // a knockout and a four-team event (club nights, club championships) have a set number of games
        bool fourTeams = cm != null && cm.currentTourny != null && cm.currentTourny.teams == ClubNight.Teams;
        bool fixedGames = gsp.KO1 || fourTeams;
        gameText.gameObject.SetActive(!fixedGames);
        gameSlider.gameObject.SetActive(!fixedGames);
        gameSlider.transform.parent.gameObject.SetActive(!fixedGames && !gsp.cashGame);

        if (fourTeams)
        {
            games = ClubNight.Draws;
            gameSlider.minValue = ClubNight.Draws - 1;
            gameSlider.maxValue = ClubNight.Draws;
            gameSlider.value = ClubNight.Draws;
        }
        else if (!gsp.KO1)
        {
            // Set slider min/max values and DEFAULT games value
            // CRITICAL: Only set the DEFAULT if tournament is NOT in progress!
            // If tournament is in progress, games was already restored above
            if (teams > 12)
            {
                gameSlider.minValue = 4;
                if (!gsp.tournyInProgress) // Only set default for NEW tournament
                    games = 5;
            }
            else if (teams > 8)
            {
                gameSlider.minValue = 3;
                if (!gsp.tournyInProgress) // Only set default for NEW tournament
                    games = 4;
            }
            else
            {
                gameSlider.minValue = 2;
                if (!gsp.tournyInProgress) // Only set default for NEW tournament
                    games = 3;
            }
            gameSlider.maxValue = teams - 1;
            
            // SAFETY CHECK: If games is still 0 or invalid after restore, calculate it
            if (gsp.tournyInProgress && games <= 0)
            {
                Debug.LogWarning($"[TournySettings] Restored games={games} is invalid! Calculating from team count {teams}");
                
                if (teams > 12)
                    games = 5;
                else if (teams > 8)
                    games = 4;
                else
                    games = 3;
                
                gsp.games = games; // Update gsp with corrected value
                GameLog.Info($"[TournySettings] Corrected games to {games}");
            }
        }

        tournyName.text = cm.currentTourny.name;
        tournyInfoText[0].text = teams.ToString();
        tournyInfoText[1].text = format;
        tournyInfoText[2].text = "$" + prize.ToString("n0");
        tournyInfoText[3].text = "$" + entryFee.ToString("n0");
        tournyInfoText[4].text = location;

        if (gsp.ends <= 0)
            ends = 2;
        else
            ends = gsp.ends;

        rocks = gsp.rocks;
        rockSlider.interactable = true;
        endSlider.interactable = true;
    }

    public void Help()
    {
        dialogueGO.SetActive(true);
        coachGreen.TriggerDialogue("Help", 0);
    }

    IEnumerator WaitForClick()
    {
        while (!Input.GetMouseButtonDown(0))
        {
            yield return null;
        }
        //Debug.Log("Clickeddd");
    }

    public void Expand(bool active)
    {
        Animator expandAnim = expandButton.GetComponent<Animator>();
        //Animator panelAnim = tournyName.transform.parent.gameObject.GetComponent<Animator>();

        if (active)
        {
            expandAnim.SetBool("Expand", true);
            expandButton.gameObject.SetActive(false);
            settings.gameObject.SetActive(true);
        }
        else
        {
            expandAnim.SetBool("Expand", false);
            expandButton.gameObject.SetActive(true);
        }
    }

    IEnumerator WaitForTime(float waitTime)
    {
        yield return new WaitForSeconds(waitTime);

        settings.SetActive(true);
    }
    public void Back()
    {
        cm.cash += TournyFees.Total(cm.currentTourny, cm.costPerWeek);   // refund entry fee + weekly cost taken by PlayTourny
        tSel.UndoPendingCompletion();

        cm.saveDeferred = false;
        cm.SaveCareer();
        tournyGO.SetActive(false);

        tSel.ReturnFromConfirm();
        tSel.SetActiveTournies();
        //SceneManager.LoadScene("Arena_Selector");
    }
    public void MainMenu()
    {
        SceneManager.LoadScene("SplashMenu");
    }
}

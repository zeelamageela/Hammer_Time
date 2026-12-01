using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;
using UnityEngine.UI;
using Lofelt.NiceVibrations;

public class Button_Colour : MonoBehaviour
{
    public Selectable AnySelectable;
    private PropertyInfo _selectableStateInfo = null;

    AudioManager am;

    Button button;

    public Color colour1;
    public Color colour2;
    public Color colour3;
    public Text main;

    Vector2 mainPos1;
    Vector2 mainPos2;
    Vector2 shadowPos;

    public float waitTime;
    public int orderNo;
    public bool writeOn;
    [Tooltip("Leave the label's own colour alone (for a solid button, where a label tinted to match would vanish).")]
    public bool keepLabelColour;
    [Tooltip("Go back to the resting look when the button is hidden (for a button that is hidden by its own click).")]
    public bool resetWhenHidden;

    bool started, waiting;

    private void Awake()
    {
        button = GetComponent<Button>();
        _selectableStateInfo = typeof(Selectable).GetProperty("currentSelectionState", BindingFlags.NonPublic | BindingFlags.Instance);
        button.interactable = false;

        // TODO: add optional delay when to start
        if (writeOn)
        {
            string story = main.text;
            main.text = "";
            StartCoroutine(PlayText(story));
        }

        button.interactable = true;
        GameLog.Info("button is interactable? - " + button.interactable);
    }

    IEnumerator PlayText(string story)
    {
        yield return new WaitForSeconds(0.125f * orderNo);

        foreach (char c in story)
        {
            main.text += c;
            yield return new WaitForSeconds(0.75f / story.Length);
        }
        yield return new WaitForSeconds(0.125f);
    }

    // Start is called before the first frame update
    void Start()
    {
        am = FindObjectOfType<AudioManager>();
        button.image.color = colour1;
        started = true;
        shadowPos = new Vector2(-15f, -15f);
        if (main == null) return;

        mainPos1 = main.rectTransform.anchoredPosition;
        mainPos2 = new Vector2(main.rectTransform.anchoredPosition.x - 15f, main.rectTransform.anchoredPosition.y - 15f);
        // such a button keeps the shadow it was given in the editor
        if (resetWhenHidden && main.TryGetComponent(out Shadow drop)) shadowPos = drop.effectDistance;
    }

    void OnDisable()
    {
        // hiding the button stops the wait below before it can unlock the button again
        if (waiting)
        {
            waiting = false;
            button.interactable = true;
        }
        if (!resetWhenHidden || !started) return;
        button.image.color = colour1;
        Label(mainPos1, shadowPos);
        Tint(colour1);
    }

    // the label and its shadow are both optional
    void Label(Vector2 position, Vector2 shadow)
    {
        if (main == null) return;
        main.rectTransform.anchoredPosition = position;
        if (main.TryGetComponent(out Shadow drop)) drop.effectDistance = shadow;
    }

    void Tint(Color colour)
    {
        if (main != null && !keepLabelColour) main.color = colour;
    }

    private void Update()
    {
        
    }

    public void ClickButton ()
    {

        int selectableState = (int)_selectableStateInfo.GetValue(button);
        switch (selectableState)
        {
            case 0:
                //Normal Selection State
                button.image.color = colour1;
                Label(mainPos1, shadowPos);
                Tint(colour1);
                break;
            case 1:
                //Highlighted Selection State
                button.image.color = colour1;
                Label(mainPos1, shadowPos);
                break;
            case 2:
                //Pressed Selection State
                button.image.color = colour2;
                Label(mainPos2, Vector2.zero);
                Tint(colour2);
                HapticPatterns.PlayPreset(HapticPatterns.PresetType.Selection);
                if (am != null)
                    am.Play("Button");
                break;
            case 3:
                //Selected Selection State
                button.image.color = colour2;
                Label(mainPos1, shadowPos);
                break;
            case 4:
                //Disabled Selection State
                button.image.color = colour3;
                Label(mainPos1, shadowPos);
                break;
        }

        if (isActiveAndEnabled)
            StartCoroutine(EnableButtonAfterDelay(1f));
    }

    IEnumerator EnableButtonAfterDelay(float delay)
    {
        button.interactable = false;
        waiting = true;
        yield return new WaitForSeconds(delay);
        waiting = false;
        button.interactable = true;
    }

    public void ChangeColour()
    {
        ClickButton();
        if (button.image.color == colour1)
        {
            button.image.color = colour2;
            Label(mainPos2, Vector2.zero);
            Tint(colour2);
        }

        //if (!button.isActiveAndEnabled)
        //    button.gameObject.SetActive(true);
        button.interactable = false;
        waiting = true;

        if (button.isActiveAndEnabled)
            StartCoroutine(ButtonWait());
        else
        {
            waiting = false;
            button.interactable = true;
        }
    }

    IEnumerator ButtonWait()
    {
        yield return new WaitForSeconds(waitTime);
        waiting = false;
        button.interactable = true;
    }

    
}

// ============ UI/DialogueUI.cs ============
using Ink.Runtime;
using System.Collections;
using System.Collections.Generic;
using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;

public class DialogueUI : MonoBehaviour
{
    public static DialogueUI Instance;

    [Header("Panel")]
    public GameObject panel;
    public TMP_Text speakerText;
    public TMP_Text contentText;
    public GameObject continueIndicator;
    public GameObject choiceContainer;

    [Header("Choice")]
    public Button choiceButtonPrefab;

    [Header("Press continue")]
    [SerializeField] private InputActionReference clickCatcher;
    [SerializeField] private Button tapAdvanceButton;

    [Header("Highlighting")]
    [SerializeField] private Color highlightColor = new Color(1f, 0.8f, 0.2f);

    
    [Tooltip("Seconds between each character")]
    public float charInterval = 0.03f;

    
    private bool advanceRequested;      
    private Coroutine typeRoutine;
    private readonly List<Button> choiceButtons = new();

    void Awake()
    {
        if(Instance !=null)
            return;
        Instance = this;
        panel.SetActive(false);

        if (tapAdvanceButton != null)
            tapAdvanceButton.onClick.AddListener(RequestAdvance);
    }

    void OnEnable()
    {
        if (clickCatcher != null)
        {
            clickCatcher.action.Enable();
            clickCatcher.action.performed += OnClickCatcher;
        }
    }
    void OnDisable()
    {
        if (clickCatcher != null)
        {
            clickCatcher.action.Disable();
            clickCatcher.action.performed -= OnClickCatcher;
        }
    }

    public void SetVisible(bool shouldShow)
    {
        if (panel != null)
            panel.SetActive(shouldShow);
    }




    // ============ 单行显示 ============
   public IEnumerator ShowLine(string line, List<string> currentTags, bool waitForClick)
    {
        if (panel != null && !panel.activeSelf)
            panel.SetActive(true);

        ClearChoices();
        speakerText.text = ExtractSpeaker(currentTags) ?? "";

        string formattedText = TextHighlightUtil.Format(line, highlightColor);
        if (IsLineHighlighted(currentTags))
        {
            string hex = ColorUtility.ToHtmlStringRGB(highlightColor);
            formattedText = $"<color=#{hex}><b>{formattedText}</b></color>";
        }

        contentText.text = formattedText;
        contentText.maxVisibleCharacters = 0;
        // contentText.ForceMeshUpdate();
        // just wait a frame to updata mesh
        yield return null;
        int total = contentText.textInfo.characterCount;

        advanceRequested = false;
        continueIndicator.SetActive(false);

        
        float timer = 0f;
        int shown = 0;
        while (shown < total)
        {
            if (advanceRequested)          
            {
                shown = total;
                advanceRequested = false;  // Consume this click so that it does not trigger a "page turn" again.
            }
            else
            {
                timer += Time.deltaTime;
                while (timer >= charInterval && shown < total)
                {
                    timer -= charInterval;
                    shown++;
                }
            }
            contentText.maxVisibleCharacters = shown;
            yield return null;
        }
        contentText.maxVisibleCharacters = total;

        if (!waitForClick) yield break;

        continueIndicator.SetActive(true);
        advanceRequested = false;
        yield return new WaitUntil(() => advanceRequested);
        continueIndicator.SetActive(false);
    }


    public IEnumerator ShowChoices(List<Choice> choices, Action<int> onPicked)
    {
        ClearChoices();
        choiceContainer.SetActive(true);

        int picked = -1;
        for (int i = 0; i < choices.Count; i++)
        {
            int index = i;
            var btn = Instantiate(choiceButtonPrefab, choiceContainer.transform);
            btn.GetComponentInChildren<TMP_Text>().text = choices[i].text;
            btn.onClick.AddListener(() => picked = index);
            choiceButtons.Add(btn);
        }

        yield return new WaitUntil(() => picked >= 0);

        choiceContainer.SetActive(false);
        ClearChoices();
        onPicked(picked);

    }

    private void ClearChoices()
    {
        choiceContainer.SetActive(false);

        foreach (var b in choiceButtons)
            if (b != null) Destroy(b.gameObject);
        choiceButtons.Clear();
    }


    private void OnClickCatcher(InputAction.CallbackContext context)
    {
        if (context.control?.device is UnityEngine.InputSystem.Pointer) return;
        RequestAdvance();
    }

    public void RequestAdvance()
    {
        if (panel == null || !panel.activeInHierarchy || choiceContainer.activeSelf) return;

        advanceRequested = true;
    }

    private string ExtractSpeaker(List<string> tags)
    {
        foreach (var t in tags)
        {
            var trim = t.Trim();
            if (trim.StartsWith("speaker:"))
                return trim.Substring("speaker:".Length).Trim();
        }
        return null;
    }

    private bool IsLineHighlighted(List<string> tags)
    {
        if (tags == null) return false;
        foreach (var t in tags)
        {
            var trim = t.Trim();
            if (trim.Equals("highlight", StringComparison.OrdinalIgnoreCase) ||
                trim.Equals("important", StringComparison.OrdinalIgnoreCase))
                return true;
        }
        return false;
    }
}
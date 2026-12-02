// ============ UI/NoteUI.cs ============
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

/// <summary>
/// 侦探笔记本界面逻辑控制器。
/// 支持按章节隔离显示、游戏现象/真实知识双分类切换、阶段性推演笔记置顶与插图自适应折叠排版。
/// </summary>
public class NoteUI : MonoBehaviour
{
    [Header("Panel Root")]
    [SerializeField] private GameObject panel;
    [SerializeField] private GameObject hudButton;

    [Header("Chapter Navigation")]
    [SerializeField] private TMP_Text chapterLabel;
    [SerializeField] private Button prevChapterButton;
    [SerializeField] private Button nextChapterButton;

    [Header("Category Tabs")]
    [SerializeField] private Button tabPhenomenon;
    [SerializeField] private Button tabRealKnowledge;
    [SerializeField] private GameObject tabPhenomenonActive;
    [SerializeField] private GameObject tabRealKnowledgeActive;

    [Header("Note List")]
    [SerializeField] private RectTransform noteListContent;
    [SerializeField] private Button noteButtonPrefab;
    [SerializeField] private GameObject emptyStateTip;

    [Header("Detail Panel")]
    [SerializeField] private TMP_Text noteTitle;
    [SerializeField] private TMP_Text categoryBadge;
    [SerializeField] private GameObject milestoneBadge;

    [Header("Illustration (Adaptive)")]
    [SerializeField] private GameObject imageContainer;
    [SerializeField] private Image illustrationImage;
    [SerializeField] private TMP_Text captionText;

    [Header("Content")]
    [SerializeField] private TMP_Text contentText;

    [Header("Styles")]
    [SerializeField] private Color highlightColor = new Color(1f, 0.8f, 0.2f);

    private NoteCategory currentCategory = NoteCategory.Phenomenon;
    private int currentChapter = 1;
    private readonly List<Button> spawnedButtons = new();
    private NoteDefinition currentSelectedNote;
    private bool hudButtonUnlocked;

    private GameObject PanelRoot => panel != null ? panel : gameObject;
    public bool IsVisible => PanelRoot != null && PanelRoot.activeSelf;

    private void Awake()
    {
        if (PanelRoot != null)
            PanelRoot.SetActive(false);

        if (hudButton != null)
        {
            hudButton.SetActive(false);
            if (hudButton.TryGetComponent<Button>(out var btn))
                btn.onClick.AddListener(OpenFromHudButton);
        }

        if (tabPhenomenon != null)
            tabPhenomenon.onClick.AddListener(() => SwitchCategory(NoteCategory.Phenomenon));

        if (tabRealKnowledge != null)
            tabRealKnowledge.onClick.AddListener(() => SwitchCategory(NoteCategory.RealKnowledge));

        if (prevChapterButton != null)
            prevChapterButton.onClick.AddListener(PrevChapter);

        if (nextChapterButton != null)
            nextChapterButton.onClick.AddListener(NextChapter);
    }

    private void OnEnable()
    {
        GameEvents.NoteUnlocked += OnNoteUnlocked;
        SpeakerInputLock.OnLockChanged += OnLockChanged;
        RefreshHudButtonVisibility();
    }

    private void OnDisable()
    {
        GameEvents.NoteUnlocked -= OnNoteUnlocked;
        SpeakerInputLock.OnLockChanged -= OnLockChanged;
    }

    private void OnLockChanged(bool _) => RefreshHudButtonVisibility();

    private void RefreshHudButtonVisibility()
    {
        if (hudButton != null)
            hudButton.SetActive(hudButtonUnlocked && !SpeakerInputLock.IsLocked);
    }

    private void OnNoteUnlocked(NoteDefinition note)
    {
        if (IsVisible)
            Refresh();
    }

    private void Update()
    {
        if (!IsVisible) return;

        bool qPressed = (Keyboard.current != null && Keyboard.current.qKey.wasPressedThisFrame) || Input.GetKeyDown(KeyCode.Q);
        bool ePressed = (Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame) || Input.GetKeyDown(KeyCode.E);
        bool aPressed = (Keyboard.current != null && Keyboard.current.aKey.wasPressedThisFrame) || Input.GetKeyDown(KeyCode.A);
        bool dPressed = (Keyboard.current != null && Keyboard.current.dKey.wasPressedThisFrame) || Input.GetKeyDown(KeyCode.D);

        if (qPressed)
            SwitchCategory(NoteCategory.Phenomenon);
        else if (ePressed)
            SwitchCategory(NoteCategory.RealKnowledge);

        if (aPressed)
            PrevChapter();
        else if (dPressed)
            NextChapter();
    }

    public void SetHudButtonVisible(bool visible)
    {
        hudButtonUnlocked = visible;
        RefreshHudButtonVisibility();
    }

    public void OpenFromHudButton()
    {
        if (UIController.Instance != null)
            UIController.Instance.OpenNote();
        else
            SetVisible(true);
    }

    public void SetVisible(bool visible)
    {
        if (PanelRoot != null)
            PanelRoot.SetActive(visible);

        if (visible)
            Refresh();

        GameEvents.RaiseUIVisibilityChanged();
    }

    public void SwitchCategory(NoteCategory category)
    {
        if (currentCategory == category && IsVisible) return;
        currentCategory = category;
        Refresh();
    }

    public void NextChapter()
    {
        var chapters = NotebookSystem.Instance != null
            ? NotebookSystem.Instance.GetUnlockedChapters()
            : new List<int> { 1 };

        int idx = chapters.IndexOf(currentChapter);
        if (idx >= 0 && idx + 1 < chapters.Count)
        {
            currentChapter = chapters[idx + 1];
            Refresh();
        }
    }

    public void PrevChapter()
    {
        var chapters = NotebookSystem.Instance != null
            ? NotebookSystem.Instance.GetUnlockedChapters()
            : new List<int> { 1 };

        int idx = chapters.IndexOf(currentChapter);
        if (idx > 0)
        {
            currentChapter = chapters[idx - 1];
            Refresh();
        }
    }

    public void SetChapter(int chapter)
    {
        currentChapter = Mathf.Max(1, chapter);
        if (IsVisible)
            Refresh();
    }

    public void Refresh()
    {
        UpdateHeaderAndTabs();
        ClearButtons();

        if (NotebookSystem.Instance == null)
        {
            ShowDetails(null);
            return;
        }

        List<NoteDefinition> notes = NotebookSystem.Instance.GetUnlockedNotes(currentCategory, currentChapter);

        if (notes.Count == 0)
        {
            if (emptyStateTip != null)
                emptyStateTip.SetActive(true);
            ShowDetails(null);
            return;
        }

        if (emptyStateTip != null)
            emptyStateTip.SetActive(false);

        foreach (var note in notes)
        {
            if (note == null) continue;
            CreateNoteButton(note);
        }

        if (spawnedButtons.Count > 0)
        {
            EventSystem.current?.SetSelectedGameObject(spawnedButtons[0].gameObject);
            ShowDetails(notes[0]);
        }
    }

    private void UpdateHeaderAndTabs()
    {
        if (chapterLabel != null)
            chapterLabel.text = $"Chapter {currentChapter}";

        var chapters = NotebookSystem.Instance != null
            ? NotebookSystem.Instance.GetUnlockedChapters()
            : new List<int> { 1 };

        int idx = chapters.IndexOf(currentChapter);
        if (prevChapterButton != null)
            prevChapterButton.interactable = idx > 0;
        if (nextChapterButton != null)
            nextChapterButton.interactable = idx >= 0 && idx + 1 < chapters.Count;

        if (tabPhenomenonActive != null)
            tabPhenomenonActive.SetActive(currentCategory == NoteCategory.Phenomenon);
        if (tabRealKnowledgeActive != null)
            tabRealKnowledgeActive.SetActive(currentCategory == NoteCategory.RealKnowledge);
    }

    private void ClearButtons()
    {
        foreach (var btn in spawnedButtons)
        {
            if (btn != null)
                Destroy(btn.gameObject);
        }
        spawnedButtons.Clear();
    }

    private void CreateNoteButton(NoteDefinition note)
    {
        if (noteButtonPrefab == null || noteListContent == null) return;

        var btn = Instantiate(noteButtonPrefab, noteListContent);
        string displayTitle = !string.IsNullOrWhiteSpace(note.title) ? note.title : note.name;

        // 如果是阶段性总结笔记，在按钮文字添加高亮前缀
        if (note.isMilestone)
            displayTitle = $"* {displayTitle}";

        var label = btn.GetComponentInChildren<TMP_Text>();
        if (label != null)
            label.text = displayTitle;

        BindSelection(btn, () => ShowDetails(note));
        spawnedButtons.Add(btn);
    }

    private static void BindSelection(Button button, UnityEngine.Events.UnityAction show)
    {
        var relay = button.gameObject.AddComponent<SelectableNotifyRelay>();
        relay.onSelected = show;

        button.onClick.AddListener(show);
    }

    private void ShowDetails(NoteDefinition note)
    {
        currentSelectedNote = note;

        if (note == null)
        {
            if (noteTitle != null) noteTitle.text = "";
            if (categoryBadge != null) categoryBadge.text = "";
            if (milestoneBadge != null) milestoneBadge.SetActive(false);
            if (imageContainer != null) imageContainer.SetActive(false);
            if (contentText != null) contentText.text = "";
            return;
        }

        string rawTitle = !string.IsNullOrWhiteSpace(note.title) ? note.title : note.name;
        if (noteTitle != null)
            noteTitle.text = TextHighlightUtil.Format(rawTitle, highlightColor);

        if (categoryBadge != null)
        {
            categoryBadge.text = note.category == NoteCategory.Phenomenon
                ? "[Phenomenon]"
                : "[Medical Knowledge]";
        }

        if (milestoneBadge != null)
            milestoneBadge.SetActive(note.isMilestone);

        // 自适应插图展示：有图则显示容器并赋图，无图则彻底折叠隐藏容器
        if (imageContainer != null)
        {
            bool hasImage = note.illustration != null;
            imageContainer.SetActive(hasImage);

            if (hasImage)
            {
                if (illustrationImage != null)
                    illustrationImage.sprite = note.illustration;

                if (captionText != null)
                {
                    bool hasCaption = !string.IsNullOrWhiteSpace(note.caption);
                    captionText.gameObject.SetActive(hasCaption);
                    if (hasCaption)
                        captionText.text = note.caption;
                }
            }
        }

        if (contentText != null)
            contentText.text = TextHighlightUtil.Format(note.content, highlightColor);
    }
}

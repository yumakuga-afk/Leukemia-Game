
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

/// <summary>
/// 负责打开/关闭 TaskUI 与 NoteUI（NoteUI 暂为占位）。
/// 输入沿用 InputActionReference，参照 PlayerInteraction / DialogueUI 的写法。
/// </summary>
public class UIController : MonoBehaviour
{
    public static UIController Instance;

    //Got Prefab get TaskUICanva
    [SerializeField] private TaskUI taskUI;
    [SerializeField] private NoteUI noteUI;
    [SerializeField] private GameObject notebookButton; // 笔记本入口按钮
    [SerializeField] private InteractableDefinition notebookOpenedInteractable; // 首次打开笔记本时记录的标记

    [SerializeField] private InputActionReference taskToggle;
    [SerializeField] private InputActionReference noteToggle;

    public bool IsNoteOpen => (noteUI != null && noteUI.IsVisible) ;

    private void Awake()
    {
        Instance = this;

        if (notebookButton != null && notebookButton.TryGetComponent<Button>(out var nbBtn))
            nbBtn.onClick.AddListener(ToggleNoteUI);
    }

    private void OnEnable()
    {
        GameEvents.UIVisibilityChanged += UpdateUILockState;

        if (taskToggle != null)
        {
            taskToggle.action.Enable();
            taskToggle.action.performed += OnTaskToggle;
        }

        if (noteToggle != null)
        {
            noteToggle.action.Enable();
            noteToggle.action.performed += OnNoteToggle;
        }
    }

    private void OnDisable()
    {
        GameEvents.UIVisibilityChanged -= UpdateUILockState;

        if (taskToggle != null)
        {
            taskToggle.action.performed -= OnTaskToggle;
            taskToggle.action.Disable();
        }

        if (noteToggle != null)
        {
            noteToggle.action.performed -= OnNoteToggle;
            noteToggle.action.Disable();
        }

        if (isUILocked)
        {
            isUILocked = false;
            SpeakerInputLock.Unlock();
        }
    }

    private bool isUILocked = false;

    private void UpdateUILockState()
    {
        bool anyOpen = (taskUI != null && taskUI.IsVisible) || IsNoteOpen;
        if (anyOpen && !isUILocked)
        {
            isUILocked = true;
            SpeakerInputLock.Lock();
        }
        else if (!anyOpen && isUILocked)
        {
            isUILocked = false;
            SpeakerInputLock.Unlock();
        }
    }

    private void OnTaskToggle(InputAction.CallbackContext context)
    {
        if (!context.performed || taskUI == null) return;

        if (taskUI.IsVisible)
            CloseAll();
        else
            OpenTask();
    }

    private void OnNoteToggle(InputAction.CallbackContext context)
    {
        if (!context.performed) return;

        if (noteUI == null)
        {
            Debug.Log("[UIController] NoteUI 尚未在场景中挂载配置");
            return;
        }

        if (IsNoteOpen)
            CloseAll();
        else
            OpenNote();
    }

    public void ToggleTaskUI()
    {
        if (taskUI == null) return;
        if (taskUI.IsVisible)
            CloseAll();
        else
            OpenTask();
    }

    public void ToggleNoteUI()
    {
        if (noteUI == null) return;
        if (IsNoteOpen)
            CloseAll();
        else
            OpenNote();
    }

    public void ShowNotebookButton(bool show = true)
    {
        if (notebookButton != null)
            notebookButton.SetActive(show);
        else
            noteUI?.SetHudButtonVisible(show);
    }

    public void OpenTask()
    {
        if (taskUI == null) return;

        // 先开新界面再关旧界面，确保切换期间输入锁不会中断
        taskUI.SetVisible(true);
        if (noteUI != null && noteUI.IsVisible)
            noteUI.SetVisible(false);
    }

    public void OpenNote()
    {
        if (noteUI == null) return;

        if (notebookOpenedInteractable != null)
            InteractableRegistry.Instance?.MarkInteracted(notebookOpenedInteractable);

        // 先开新界面再关旧界面，确保切换期间输入锁不会中断
        noteUI.SetVisible(true);
        if (taskUI != null && taskUI.IsVisible)
            taskUI.SetVisible(false);
    }

    public void CloseAll()
    {
        if (taskUI != null && taskUI.IsVisible)
            taskUI.SetVisible(false);
        if (noteUI != null && noteUI.IsVisible)
            noteUI.SetVisible(false);
    }
}

using UnityEngine;
using UnityEngine.InputSystem.OnScreen;
using UnityEngine.UI;

/// <summary>
/// 手机/平板触控 HUD 控制器。
/// 复用 Unity Input System 原生 OnScreenStick，联动 SpeakerInputLock 与 PlayerInteraction。
/// </summary>
public class MobileControlsUI : MonoBehaviour
{
    [Header("Controls")]
    [SerializeField] private OnScreenStick onScreenStick;
    [SerializeField] private GameObject gameplayControlsRoot;
    [SerializeField] private Button interactButton;
    [SerializeField] private Button taskButton;
    [SerializeField] private Button noteButton;

    [Header("Optional Jump (Hidden By Default)")]
    [SerializeField] private GameObject jumpButton;
    [SerializeField] private bool showJumpButton = false;

    private RectTransform stickRect;
    private Vector2 stickRestPos;
    private bool stickPosCached;
    private bool hasTarget;

    private void Awake()
    {
        if (TryGetComponent<Canvas>(out var canvas) &&
            canvas.renderMode == RenderMode.ScreenSpaceCamera &&
            canvas.worldCamera == null)
        {
            canvas.worldCamera = Camera.main;
        }

        if (onScreenStick != null && onScreenStick.transform is RectTransform rt)
        {
            stickRect = rt;
            stickRestPos = rt.anchoredPosition;
            stickPosCached = true;
        }

        if (interactButton != null)
        {
            interactButton.onClick.AddListener(OnInteractClicked);
            interactButton.gameObject.SetActive(false);
        }

        if (taskButton != null)
            taskButton.onClick.AddListener(OnTaskClicked);

        if (noteButton != null)
            noteButton.onClick.AddListener(OnNoteClicked);

        if (jumpButton != null)
            jumpButton.SetActive(showJumpButton);
    }

    private void OnEnable()
    {
        SpeakerInputLock.OnLockChanged += OnLockChanged;
        PlayerInteraction.OnTargetChanged += OnTargetChanged;
        RefreshVisibility();
    }

    private void OnDisable()
    {
        SpeakerInputLock.OnLockChanged -= OnLockChanged;
        PlayerInteraction.OnTargetChanged -= OnTargetChanged;
    }

    private void OnLockChanged(bool locked)
    {
        if (locked && stickPosCached && stickRect != null)
            stickRect.anchoredPosition = stickRestPos;

        RefreshVisibility();
    }

    private void OnTargetChanged(InteractableObject target)
    {
        hasTarget = target != null;
        RefreshInteractButton();
    }

    public void RefreshVisibility()
    {
        bool unlocked = !SpeakerInputLock.IsLocked;

        if (gameplayControlsRoot != null)
            gameplayControlsRoot.SetActive(unlocked);

        if (taskButton != null)
            taskButton.gameObject.SetActive(unlocked);

        if (noteButton != null)
            noteButton.gameObject.SetActive(unlocked);

        if (jumpButton != null)
            jumpButton.SetActive(unlocked && showJumpButton);

        if (PlayerInteraction.Instance != null)
            hasTarget = PlayerInteraction.Instance.CurrentTarget != null;

        RefreshInteractButton();
    }

    private void RefreshInteractButton()
    {
        if (interactButton != null)
            interactButton.gameObject.SetActive(!SpeakerInputLock.IsLocked && hasTarget);
    }

    private void OnInteractClicked()
    {
        PlayerInteraction.Instance?.PerformInteract();
    }

    private void OnTaskClicked()
    {
        UIController.Instance?.ToggleTaskUI();
    }

    private void OnNoteClicked()
    {
        UIController.Instance?.ToggleNoteUI();
    }
}

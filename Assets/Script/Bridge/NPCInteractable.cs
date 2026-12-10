// ============ Bridge/NPCInteractable.cs ============
using System.Collections.Generic;
using Ink.Runtime;
using UnityEngine;

public enum WorldFlagType
{
    TaskAccepted,
    TaskCompleted,
    ItemGained,
    Interacted
}

[System.Serializable]
public class FlagCondition
{
    public WorldFlagType flagType;
    public bool mustExist = true;
    public TaskDefinition task;
    public ItemDefinition item;
    public InteractableDefinition interactable;

    public bool IsMet()
    {
        if (!TryGetFlag(out bool hasFlag))
            return false;

        return mustExist ? hasFlag : !hasFlag;
    }

    public static bool AreAllMet(IReadOnlyList<FlagCondition> conditions)
    {
        if (conditions == null) return true;
        foreach (var condition in conditions)
        {
            if (condition != null && !condition.IsMet())
                return false;
        }
        return true;
    }

    private bool TryGetFlag(out bool hasFlag)
    {
        hasFlag = false;
        if (WorldState.Instance == null) return false;

        switch (flagType)
        {
            case WorldFlagType.TaskAccepted:
                if (task == null) return false;
                hasFlag = WorldState.Instance.HasTaskAccepted(task);
                return true;
            case WorldFlagType.TaskCompleted:
                if (task == null) return false;
                hasFlag = WorldState.Instance.HasTaskCompleted(task);
                return true;
            case WorldFlagType.ItemGained:
                if (item == null) return false;
                hasFlag = WorldState.Instance.HasItemFlag(item);
                return true;
            case WorldFlagType.Interacted:
                if (interactable == null) return false;
                hasFlag = WorldState.Instance.HasInteractedFlag(interactable);
                return true;
            default:
                return false;
        }
    }
}

[System.Serializable]
public class DialogueEntry
{
    [Header("Condition (WorldState Flags)")]
    public List<FlagCondition> conditions = new();

    [Header("Dialogue & Task")]
    public TextAsset inkJSON;
    public TaskDefinition task;

    [Header("Polymorphic Interaction (Optional)")]
    [Tooltip("本条对话结束后自动标记为已交互的资产，用于后续分支判断是否已触发过该段对话")]
    public InteractableDefinition stageInteractable;

    public bool IsMatch()
    {
        if (inkJSON == null) return false;
        return FlagCondition.AreAllMet(conditions);
    }
}

[System.Serializable]
public class StagePlacement
{
    [Header("Condition (WorldState Flags)")]
    public List<FlagCondition> conditions = new();

    [Header("Visibility & Position")]
    public bool visible = true;
    [Tooltip("可选：该阶段出现时移动到的目标位置；留空则保持初始位置")]
    public Transform targetPoint;

    public bool IsMatch() => FlagCondition.AreAllMet(conditions);
}

public class NPCInteractable : InteractableObject
{
    [Header("The NPC itself as an interactive object")]
    public InteractableDefinition selfInteractable;

    [Header("Conditional Dialogues (Bottom to Top, Last Match Wins)")]
    public List<DialogueEntry> dialogues = new();

    [Header("Default / Fallback")]
    public TaskDefinition task;
    public TextAsset inkJSON;

    [Header("Stage Placement & Visibility (Bottom to Top, Last Match Wins)")]
    public bool defaultVisible = true;
    public List<StagePlacement> placements = new();

    private readonly Dictionary<TextAsset, Story> storyCache = new();
    private bool isTalking;
    private bool isCurrentlyVisible = true;
    private Vector3 initialPosition;
    private Renderer[] cachedRenderers;
    private Collider2D[] cachedColliders;

    private void Awake()
    {
        cachedRenderers = GetComponentsInChildren<Renderer>(true);
        cachedColliders = GetComponentsInChildren<Collider2D>(true);
        initialPosition = transform.position;
        isCurrentlyVisible = defaultVisible;
    }

    private void OnEnable()
    {
        GameEvents.TaskAccepted  += OnWorldFlagEvent;
        GameEvents.TaskCompleted += OnWorldFlagEvent;
        GameEvents.ItemGained    += OnWorldFlagEvent;
        GameEvents.Interacted    += OnWorldFlagEvent;
        WorldState.OnFlagChanged += OnFlagChanged;

        if (WorldState.Instance != null)
            RefreshStage();
    }

    private void OnDisable()
    {
        GameEvents.TaskAccepted  -= OnWorldFlagEvent;
        GameEvents.TaskCompleted -= OnWorldFlagEvent;
        GameEvents.ItemGained    -= OnWorldFlagEvent;
        GameEvents.Interacted    -= OnWorldFlagEvent;
        WorldState.OnFlagChanged -= OnFlagChanged;
    }

    protected override void Start()
    {
        base.Start();

        if (inkJSON != null)
            GetOrCreateStory(inkJSON);

        if (dialogues != null)
        {
            foreach (var entry in dialogues)
            {
                if (entry != null && entry.inkJSON != null)
                    GetOrCreateStory(entry.inkJSON);
            }
        }

        RefreshStage();
    }

    private void OnWorldFlagEvent(TaskDefinition _) => RefreshStage();
    private void OnWorldFlagEvent(ItemDefinition _) => RefreshStage();
    private void OnWorldFlagEvent(InteractableDefinition _) => RefreshStage();
    private void OnFlagChanged(string _) => RefreshStage();

    /// <summary>按当前 WorldState 倒序匹配阶段站位，更新 NPC 显隐与位置。</summary>
    public void RefreshStage()
    {
        bool hasPlacements = placements != null && placements.Count > 0;
        if (!hasPlacements && defaultVisible) return;
        if (WorldState.Instance == null || isTalking) return;

        bool visible = defaultVisible;
        Vector3 targetPos = initialPosition;

        if (hasPlacements)
        {
            for (int i = placements.Count - 1; i >= 0; i--)
            {
                var p = placements[i];
                if (p != null && p.IsMatch())
                {
                    visible = p.visible;
                    if (p.visible && p.targetPoint != null)
                        targetPos = p.targetPoint.position;
                        transform.rotation = p.targetPoint.rotation;
                    break;
                }
            }
        }

        isCurrentlyVisible = visible;
        transform.position = targetPos;

        if (cachedRenderers == null) cachedRenderers = GetComponentsInChildren<Renderer>(true);
        if (cachedColliders == null) cachedColliders = GetComponentsInChildren<Collider2D>(true);

        foreach (var r in cachedRenderers)
            if (r != null) r.enabled = visible;

        foreach (var c in cachedColliders)
            if (c != null) c.enabled = visible;
    }

    public override void Interact()
    {
        if (isTalking || !isCurrentlyVisible) return;

        if (!ResolveDialogue(out var selectedInk, out var selectedTask, out var stageInteractable))
        {
            Debug.LogWarning($"[NPCInteractable] {name} 没有可播放的对话文件。", this);
            return;
        }

        if (DialogueRunner.Instance == null)
        {
            Debug.LogWarning("[NPCInteractable] DialogueRunner.Instance 为空，无法播放对话。", this);
            return;
        }

        isTalking = true;

        if (selfInteractable != null)
            InteractableRegistry.Instance?.MarkInteracted(selfInteractable);

        Story currentStory = GetOrCreateStory(selectedInk);
        InkDialogueHelper.Play(currentStory, selectedTask, stageInteractable, () =>
        {
            isTalking = false;
            RefreshStage();
        });
    }

    /// <summary>倒序匹配 dialogues，未命中时回退到底部默认 inkJSON/task。</summary>
    public bool ResolveDialogue(
        out TextAsset selectedInk,
        out TaskDefinition selectedTask,
        out InteractableDefinition stageInteractable)
    {
        if (dialogues != null)
        {
            for (int i = dialogues.Count - 1; i >= 0; i--)
            {
                var entry = dialogues[i];
                if (entry != null && entry.IsMatch())
                {
                    selectedInk = entry.inkJSON;
                    selectedTask = entry.task;
                    stageInteractable = entry.stageInteractable;
                    return true;
                }
            }
        }

        if (inkJSON != null)
        {
            selectedInk = inkJSON;
            selectedTask = task;
            stageInteractable = null;
            return true;
        }

        selectedInk = null;
        selectedTask = null;
        stageInteractable = null;
        return false;
    }

    private Story GetOrCreateStory(TextAsset asset)
        => InkDialogueHelper.GetOrCreateStory(storyCache, asset);

    private void OnDialogueEnd(
        Story currentStory,
        TaskDefinition selectedTask,
        InteractableDefinition stageInteractable,
        TaskState stateBefore)
        => InkDialogueHelper.ApplyDialogueEnd(currentStory, selectedTask, stageInteractable, stateBefore);
}
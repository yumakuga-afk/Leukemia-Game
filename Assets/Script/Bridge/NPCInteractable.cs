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
        if (conditions == null) return true;

        foreach (var condition in conditions)
        {
            if (condition != null && !condition.IsMet())
                return false;
        }
        return true;
    }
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

    private readonly Dictionary<TextAsset, Story> storyCache = new();
    private bool isTalking;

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
    }

    public override void Interact()
    {
        if (isTalking) return;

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
        TaskState stateBefore = TaskManager.Instance != null
            ? TaskManager.Instance.GetState(selectedTask)
            : TaskState.NotStarted;

        InkStateBinder.Write(currentStory, selectedTask);
        currentStory.ChoosePathString("talk");

        DialogueRunner.Instance.Run(currentStory, () =>
        {
            try
            {
                OnDialogueEnd(currentStory, selectedTask, stageInteractable, stateBefore);
            }
            finally
            {
                isTalking = false;
            }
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
    {
        if (storyCache.TryGetValue(asset, out var cached))
            return cached;

        var created = new Story(asset.text);

        //This 2 line not import, is when ink use hasFlag, just check which sentence need to say
        created.BindExternalFunction("hasFlag",
            (string flag) => (object)(WorldState.Instance != null && WorldState.Instance.HasFlag(flag)));

        
        storyCache[asset] = created;
        return created;
    }

    private void OnDialogueEnd(
        Story currentStory,
        TaskDefinition selectedTask,
        InteractableDefinition stageInteractable,
        TaskState stateBefore)
    {
        if (selectedTask != null && TaskManager.Instance != null)
        {
            TaskState stateAfter = InkStateBinder.ReadTaskState(currentStory);

            // want take the task
            if (stateBefore == TaskState.NotStarted && stateAfter == TaskState.Accepted)
            {
                TaskManager.Instance.AcceptTask(selectedTask);
            }
            else if (stateBefore == TaskState.Accepted && stateAfter == TaskState.Completed)
            {
                TaskManager.Instance.CompleteTask(selectedTask);
            }
        }

        if (stageInteractable != null)
            InteractableRegistry.Instance?.MarkInteracted(stageInteractable);
    }
}
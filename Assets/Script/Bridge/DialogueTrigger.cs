// ============ Bridge/DialogueTrigger.cs ============
using System.Collections.Generic;
using Ink.Runtime;
using UnityEngine;

/// <summary>
/// 玩家走入触发区域时自动执行的对话/标记触发器（替代旧系统的 Driver 与 Despawner）。
/// 若 inkJSON 留空，则仅作为静默区域标记（例如离开站台隐藏 Rie 1）。
/// </summary>
public class DialogueTrigger : MonoBehaviour
{
    [Header("Trigger Settings")]
    public bool triggerOnce = true;
    public List<FlagCondition> conditions = new();

    [Header("State & Flags")]
    public InteractableDefinition selfInteractable;
    [Header("After Dialogue")]
    public InteractableDefinition stageInteractable;

    [Header("Dialogue & Task (Optional if Flag-Only)")]
    public TaskDefinition task;
    public TextAsset inkJSON;

    private Story cachedStory;
    private bool hasTriggered;
    private bool isRunning;

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (!other.CompareTag("Player")) return;
        TryTrigger();
    }

    public bool TryTrigger()
    {
        if (triggerOnce && hasTriggered) return false;
        if (!FlagCondition.AreAllMet(conditions)) return false;

        if (inkJSON == null)
        {
            hasTriggered = true;
            if (selfInteractable != null)
                InteractableRegistry.Instance?.MarkInteracted(selfInteractable);
            if (stageInteractable != null)
                InteractableRegistry.Instance?.MarkInteracted(stageInteractable);
            return true;
        }

        if (isRunning || SpeakerInputLock.IsLocked || DialogueRunner.Instance == null)
            return false;

        hasTriggered = true;
        isRunning = true;

        if (selfInteractable != null)
            InteractableRegistry.Instance?.MarkInteracted(selfInteractable);

        if (cachedStory == null)
            cachedStory = InkDialogueHelper.GetOrCreateStory(null, inkJSON);

        InkDialogueHelper.Play(cachedStory, task, stageInteractable, () => isRunning = false);
        return true;
    }
}

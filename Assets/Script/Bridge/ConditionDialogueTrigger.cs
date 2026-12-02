// ============ Bridge/ConditionDialogueTrigger.cs ============
using System.Collections;
using System.Collections.Generic;
using Ink.Runtime;
using UnityEngine;

/// <summary>
/// 条件达成后自动触发对话的监听器（替代旧系统的 CheatDriver 轮询）。
/// 例如当全部调查线索完成后，自动等待当前对话结束并播报推理对话（Chat 7）。
/// </summary>
public class ConditionDialogueTrigger : MonoBehaviour
{
    [Header("Trigger Conditions (All Must Be Met)")]
    public List<FlagCondition> conditions = new();
    public bool triggerOnce = true;

    [Header("State & Flags")]
    public InteractableDefinition selfInteractable;
    public InteractableDefinition stageInteractable;

    [Header("Dialogue & Task")]
    public TaskDefinition task;
    public TextAsset inkJSON;

    private Story cachedStory;
    private bool hasTriggered;
    private Coroutine waitRoutine;

    private void OnEnable()
    {
        GameEvents.TaskAccepted  += OnTaskEvent;
        GameEvents.TaskCompleted += OnTaskEvent;
        GameEvents.ItemGained    += OnItemEvent;
        GameEvents.Interacted    += OnInteractEvent;
        GameEvents.NoteUnlocked  += OnNoteEvent;
        WorldState.OnFlagChanged += OnFlagChanged;
    }

    private void OnDisable()
    {
        GameEvents.TaskAccepted  -= OnTaskEvent;
        GameEvents.TaskCompleted -= OnTaskEvent;
        GameEvents.ItemGained    -= OnItemEvent;
        GameEvents.Interacted    -= OnInteractEvent;
        GameEvents.NoteUnlocked  -= OnNoteEvent;
        WorldState.OnFlagChanged -= OnFlagChanged;

        if (waitRoutine != null)
        {
            StopCoroutine(waitRoutine);
            waitRoutine = null;
        }
    }

    private void Start() => TrySchedule();

    private void OnTaskEvent(TaskDefinition _) => TrySchedule();
    private void OnItemEvent(ItemDefinition _) => TrySchedule();
    private void OnInteractEvent(InteractableDefinition _) => TrySchedule();
    private void OnNoteEvent(NoteDefinition _) => TrySchedule();
    private void OnFlagChanged(string _) => TrySchedule();

    public void TrySchedule()
    {
        if (triggerOnce && hasTriggered) return;
        if (waitRoutine != null) return;
        if (conditions == null || conditions.Count == 0) return;
        if (!FlagCondition.AreAllMet(conditions)) return;

        waitRoutine = StartCoroutine(WaitForUnlockAndPlay());
    }

    private IEnumerator WaitForUnlockAndPlay()
    {
        // 等当前对话或界面完全解锁并完成收尾帧再接续播放
        while (SpeakerInputLock.IsLocked)
            yield return null;

        yield return null;

        waitRoutine = null;

        if (triggerOnce && hasTriggered) yield break;
        if (SpeakerInputLock.IsLocked) { TrySchedule(); yield break; }
        if (!FlagCondition.AreAllMet(conditions)) yield break;
        if (inkJSON == null || DialogueRunner.Instance == null) yield break;

        hasTriggered = true;

        if (selfInteractable != null)
            InteractableRegistry.Instance?.MarkInteracted(selfInteractable);

        if (cachedStory == null)
            cachedStory = InkDialogueHelper.GetOrCreateStory(null, inkJSON);

        InkDialogueHelper.Play(cachedStory, task, stageInteractable);
    }
}

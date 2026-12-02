// ============ Bridge/InkDialogueHelper.cs ============
using System;
using System.Collections.Generic;
using Ink.Runtime;
using UnityEngine;

/// <summary>
/// 复用 Ink Story 创建、外部函数绑定、变量注入与对话结束任务结算逻辑。
/// 供 NPCInteractable、DialogueTrigger 与 ConditionDialogueTrigger 共享。
/// </summary>
public static class InkDialogueHelper
{
    public static Story GetOrCreateStory(Dictionary<TextAsset, Story> cache, TextAsset asset)
    {
        if (asset == null) return null;
        if (cache != null && cache.TryGetValue(asset, out var cached))
            return cached;

        var created = new Story(asset.text);
        created.BindExternalFunction("hasFlag",
            (string flag) => (object)(WorldState.Instance != null && WorldState.Instance.HasFlag(flag)));

        if (cache != null)
            cache[asset] = created;

        return created;
    }

    public static void Play(
        Story story,
        TaskDefinition selectedTask,
        InteractableDefinition stageInteractable,
        Action onFinished = null)
    {
        if (story == null || DialogueRunner.Instance == null)
        {
            onFinished?.Invoke();
            return;
        }

        TaskState stateBefore = TaskManager.Instance != null
            ? TaskManager.Instance.GetState(selectedTask)
            : TaskState.NotStarted;

        InkStateBinder.Write(story, selectedTask);
        if (story.KnotContainerWithName("talk") != null)
            story.ChoosePathString("talk");
        else
            story.ResetCallstack();

        DialogueRunner.Instance.Run(story, () =>
        {
            try
            {
                ApplyDialogueEnd(story, selectedTask, stageInteractable, stateBefore);
            }
            finally
            {
                onFinished?.Invoke();
            }
        });
    }

    public static void ApplyDialogueEnd(
        Story currentStory,
        TaskDefinition selectedTask,
        InteractableDefinition stageInteractable,
        TaskState stateBefore)
    {
        if (selectedTask != null && TaskManager.Instance != null)
        {
            TaskState stateAfter = InkStateBinder.ReadTaskState(currentStory);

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

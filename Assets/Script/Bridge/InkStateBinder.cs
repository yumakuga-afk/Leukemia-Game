// ============ Bridge/InkStateBinder.cs ============
using Ink.Runtime;
using System;

/// <summary>The sole transition boundary between Ink and C# states</summary>
public static class InkStateBinder
{
    public const string TaskIdVar            = "task_id";
    public const string TaskStateVar         = "task_state";
    public const string HasRequiredItemsVar  = "has_required_items";
    public const string HasRequiredObjectsVar = "has_required_objects";

    /// <summary>C# → Ink</summary>
    public static void Write(Story story, TaskDefinition task)
    {
        if (story == null) return;

        if (task != null)
        {
            var state = TaskManager.Instance.GetState(task);
            SetVarIfExists(story, TaskIdVar, task.Id); // GUID；当前 Ink 尚未读取此值
            SetVarIfExists(story, TaskStateVar, (float)state);
            SetVarIfExists(story, HasRequiredItemsVar,
                TaskManager.Instance.HasRequiredItems(task) ? 1f : 0f);
            SetVarIfExists(story, HasRequiredObjectsVar,
                TaskManager.Instance.HasRequiredInteractions(task) ? 1f : 0f);
            return;
        }

        // 重置变量，避免多个条目复用同一 TextAsset 时残留上一任务的变量状态
        SetVarIfExists(story, TaskIdVar, string.Empty);
        SetVarIfExists(story, TaskStateVar, 0f);
        SetVarIfExists(story, HasRequiredItemsVar, 0f);
        SetVarIfExists(story, HasRequiredObjectsVar, 0f);
    }

    private static void SetVarIfExists(Story story, string name, object value)
    {
        if (story.variablesState.GlobalVariableExistsWithName(name))
            story.variablesState[name] = value;
    }

    /// <summary>Ink → C#</summary>
    public static TaskState ReadTaskState(Story story)
    {
        if (story == null || !story.variablesState.GlobalVariableExistsWithName(TaskStateVar))
            return TaskState.NotStarted;

        object v = story.variablesState[TaskStateVar];
        int i = Convert.ToInt32(v);
        if (i <= 0) return TaskState.NotStarted;
        if (i == 1) return TaskState.Accepted;
        return TaskState.Completed;
    }
}
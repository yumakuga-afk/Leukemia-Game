// ============ Core/WorldState.cs ============
using System;
using System.Collections.Generic;
using UnityEngine;

public class WorldState : MonoBehaviour
{
    public static WorldState Instance;
    public static event Action<string> OnFlagChanged;

    private readonly HashSet<string> flags = new();

    void Awake() => Instance = this;

    void OnEnable()
    {
        GameEvents.TaskAccepted  += OnTaskAccepted;
        GameEvents.TaskCompleted += OnTaskCompleted;
        GameEvents.ItemGained    += OnItemGained;
        GameEvents.Interacted    += OnInteracted;
    }

    void OnDisable()
    {
        GameEvents.TaskAccepted  -= OnTaskAccepted;
        GameEvents.TaskCompleted -= OnTaskCompleted;
        GameEvents.ItemGained    -= OnItemGained;
        GameEvents.Interacted    -= OnInteracted;
    }


//Just kind just check if it null 
    public static string GetTaskAcceptedFlag(TaskDefinition task)
        => task != null && task.HasId ? "task_accepted_" + task.Id : null;

    public static string GetTaskCompletedFlag(TaskDefinition task)
        => task != null && task.HasId ? "task_completed_" + task.Id : null;

    public static string GetItemFlag(ItemDefinition item)
        => item != null && item.HasId ? "item_" + item.Id : null;

    public static string GetInteractedFlag(InteractableDefinition interactable)
        => interactable != null && interactable.HasId ? "interacted_" + interactable.Id : null;


//-----------------------------------------------
//Add Flag
    private void SetFlag(string flag)
    {
        if (!string.IsNullOrEmpty(flag) && flags.Add(flag))
        {
            OnFlagChanged?.Invoke(flag);
        }
    }

    private void OnTaskAccepted(TaskDefinition t)
        => SetFlag(GetTaskAcceptedFlag(t));

    private void OnTaskCompleted(TaskDefinition t)
    {
        SetFlag(GetTaskCompletedFlag(t));
        if (t != null && t.changesMap) SetFlag(t.mapFlagKey);
    }

    private void OnItemGained(ItemDefinition i)
        => SetFlag(GetItemFlag(i));

    private void OnInteracted(InteractableDefinition i)
        => SetFlag(GetInteractedFlag(i));

    //-------------------------------
    //Check flag
    public bool HasFlag(string flag) => !string.IsNullOrEmpty(flag) && flags.Contains(flag);

    public bool HasTaskAccepted(TaskDefinition task) => HasFlag(GetTaskAcceptedFlag(task));

    public bool HasTaskCompleted(TaskDefinition task) => HasFlag(GetTaskCompletedFlag(task));

    public bool HasItemFlag(ItemDefinition item) => HasFlag(GetItemFlag(item));

    public bool HasInteractedFlag(InteractableDefinition interactable) => HasFlag(GetInteractedFlag(interactable));
}
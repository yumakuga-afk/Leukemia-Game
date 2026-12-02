// ============ Condition/NotesUnlockedCondition.cs ============
using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(menuName = "Game/Condition/Notes Unlocked", fileName = "Cond_NotesUnlocked")]
public class NotesUnlockedCondition : NoteCondition
{
    [Tooltip("需要解锁的前置笔记列表")]
    public List<NoteDefinition> requiredNotes = new();

    public override bool IsMet()
    {
        if (NotebookSystem.Instance == null) return false;
        foreach (var note in requiredNotes)
        {
            if (note == null) continue;
            if (!NotebookSystem.Instance.IsUnlocked(note))
                return false;
        }
        return true;
    }
}

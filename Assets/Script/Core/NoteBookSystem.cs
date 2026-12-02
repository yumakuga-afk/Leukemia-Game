// ============ Core/NotebookSystem.cs ============
using System.Collections.Generic;
using UnityEngine;

public class NotebookSystem : MonoBehaviour
{
    public static NotebookSystem Instance;

    private readonly HashSet<NoteDefinition> unlocked = new();

    void Awake() => Instance = this;

    public bool IsUnlocked(NoteDefinition note) => unlocked.Contains(note);

    /// <summary>获取已解锁的所有笔记。</summary>
    public IReadOnlyCollection<NoteDefinition> AllUnlocked => unlocked;

    /// <summary>按分类获取已解锁的笔记列表。</summary>
    public List<NoteDefinition> GetUnlockedNotes(NoteCategory category)
    {
        var result = new List<NoteDefinition>();
        foreach (var note in unlocked)
        {
            if (note != null && note.category == category)
                result.Add(note);
        }
        return result;
    }

    /// <summary>按分类与章节获取已解锁的笔记列表（阶段推演笔记置顶）。</summary>
    public List<NoteDefinition> GetUnlockedNotes(NoteCategory category, int chapter)
    {
        var result = new List<NoteDefinition>();
        foreach (var note in unlocked)
        {
            if (note != null && note.category == category && note.chapter == chapter)
                result.Add(note);
        }

        result.Sort((a, b) =>
        {
            if (a.isMilestone != b.isMilestone)
                return b.isMilestone ? 1 : -1;
            string titleA = string.IsNullOrEmpty(a.title) ? a.name : a.title;
            string titleB = string.IsNullOrEmpty(b.title) ? b.name : b.title;
            return string.Compare(titleA, titleB, System.StringComparison.Ordinal);
        });

        return result;
    }

    /// <summary>获取已解锁笔记中所包含的章节列表（升序排列，默认保底第 1 章）。</summary>
    public List<int> GetUnlockedChapters()
    {
        var chapters = new SortedSet<int>();
        foreach (var note in unlocked)
        {
            if (note != null && note.chapter > 0)
                chapters.Add(note.chapter);
        }
        if (chapters.Count == 0)
            chapters.Add(1);
        return new List<int>(chapters);
    }

    /// <summary>Full re-run; any operation that "might affect notes" should trigger it.</summary>
    public void RefreshAllNotes()
    {
        var db = GameRoot.Instance != null ? GameRoot.Instance.database : null;
        if (db == null) return;

        foreach (var note in db.notes)
        {
            if (note == null || unlocked.Contains(note)) continue;
            if (!AreConditionsMet(note)) continue;

            unlocked.Add(note);
            GameEvents.RaiseNoteUnlocked(note);
            Debug.Log($"[笔记解锁] {note.name}");
        }
    }

    private bool AreConditionsMet(NoteDefinition note)
    {
        foreach (var c in note.conditions)
        {
            if (c == null) continue;
            if (!c.IsMet()) return false;
        }
        return true;
    }
}
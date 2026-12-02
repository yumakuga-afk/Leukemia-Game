// ============ Data/NoteDefinition.cs ============
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 笔记分类：区分游戏内观察到的表面现象与背后的真实医学/科学知识。
/// </summary>
public enum NoteCategory
{
    /// <summary>游戏现象（游戏使用中观察到的表面现象/线索）</summary>
    Phenomenon = 0,

    /// <summary>真实知识（现象背后真实的医学/生物学科学知识）</summary>
    RealKnowledge = 1
}

[CreateAssetMenu(menuName = "Game/Note Definition", fileName = "Note_New")]
public class NoteDefinition : ScriptableGuidObject
{
    [Header("Chapter & Type")]
    [Tooltip("所属章节/阶段（从1开始）")]
    public int chapter = 1;

    [Tooltip("是否为阶段性推演总结笔记（解锁后置顶高亮展示）")]
    public bool isMilestone = false;

    [Tooltip("笔记分类：区分游戏现象与背后真实知识")]
    public NoteCategory category = NoteCategory.Phenomenon;

    [Header("Content")]
    [Tooltip("笔记标题")]
    public string title;

    [TextArea(4, 12)]
    [Tooltip("笔记正文内容")]
    public string content;

    [Header("Visual (Optional)")]
    [Tooltip("可选配图，无配图时 UI 会自适应隐藏图片容器")]
    public Sprite illustration;

    [Tooltip("可选图注说明")]
    public string caption;

    [Header("Unlock Conditions")]
    [Tooltip("Conditions for unlocking")]
    public List<NoteCondition> conditions = new();
}

using System;
using UnityEngine;

/// <summary>
/// 全局输入锁定（支持引用计数）。
/// 在对话进行、打开笔记本或任务界面时锁定玩家控制（移动、跳跃与交互）。
/// </summary>
public static class SpeakerInputLock
{
    private static int lockCount = 0;

    public static bool IsLocked => lockCount > 0;
    public static event Action<bool> OnLockChanged;

    public static void Lock()
    {
        lockCount++;
        if (lockCount == 1)
        {
            PlayerController2D.playeractive = false;
            OnLockChanged?.Invoke(true);
        }
    }

    public static void Unlock()
    {
        if (lockCount <= 0) return;
        lockCount--;
        if (lockCount == 0)
        {
            PlayerController2D.playeractive = true;
            OnLockChanged?.Invoke(false);
        }
    }

    /// <summary>强制重置锁状态（场景切换或异常保护用）</summary>
    public static void ResetLock()
    {
        if (lockCount > 0)
        {
            lockCount = 0;
            PlayerController2D.playeractive = true;
            OnLockChanged?.Invoke(false);
        }
    }
}
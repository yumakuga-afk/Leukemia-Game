// ============ Core/MapObstacle.cs ============
using UnityEngine;

/// <summary>
/// 根据 WorldState 中的 mapFlagKey 控制障碍物（如空气墙/门）的显隐。
/// 默认 activeWhenFlagPresent = false：当获得指定 flag 时销毁或禁用该障碍物。
/// </summary>
public class MapObstacle : MonoBehaviour
{
    [Tooltip("WorldState 中的目标 flag 字符串（与 TaskDefinition.mapFlagKey 一致）")]
    [SerializeField] private string targetFlagKey;

    [Tooltip("true: flag 存在时激活；false: flag 存在时隐藏/解除障碍")]
    [SerializeField] private bool activeWhenFlagPresent = false;

    private void OnEnable()
    {
        WorldState.OnFlagChanged += OnFlagChanged;
        Refresh();
    }

    private void OnDisable()
    {
        WorldState.OnFlagChanged -= OnFlagChanged;
    }

    private void Start()
    {
        Refresh();
    }

    private void OnFlagChanged(string flag)
    {
        if (flag == targetFlagKey)
            Refresh();
    }

    public void Refresh()
    {
        if (WorldState.Instance == null || string.IsNullOrEmpty(targetFlagKey)) return;
        bool hasFlag = WorldState.Instance.HasFlag(targetFlagKey);
        gameObject.SetActive(hasFlag == activeWhenFlagPresent);
    }
}

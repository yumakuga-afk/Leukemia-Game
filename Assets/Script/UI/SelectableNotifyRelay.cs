using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;

/// <summary>
/// 轻量级选中通知组件（仅实现 ISelectHandler），
/// 替代 EventTrigger 以免吞噬 ScrollRect 在移动端的触屏滑动事件。
/// </summary>
public class SelectableNotifyRelay : MonoBehaviour, ISelectHandler
{
    public UnityAction onSelected;

    public void OnSelect(BaseEventData eventData)
    {
        onSelected?.Invoke();
    }
}

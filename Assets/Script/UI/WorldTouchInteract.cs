using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

/// <summary>
/// 支持手机/平板多指直接点击画面中的可交互物体（NPC/线索）触发交互。
/// 独立挂载于触控 HUD 或场景管理器上，避免耦合进 PlayerInteraction。
/// </summary>
public class WorldTouchInteract : MonoBehaviour
{
    private void Update()
    {
        if (SpeakerInputLock.IsLocked || PlayerInteraction.Instance == null)
            return;

        Camera cam = Camera.main;
        if (cam == null) return;

        bool processedTouch = false;
        if (Touchscreen.current != null)
        {
            foreach (var touch in Touchscreen.current.touches)
            {
                if (!touch.press.wasPressedThisFrame)
                    continue;

                processedTouch = true;
                int touchId = touch.touchId.ReadValue();
                if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject(touchId))
                    continue;

                if (TryInteractAtScreenPosition(cam, touch.position.ReadValue()))
                    return;
            }
        }

        if (!processedTouch && Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame)
        {
            if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject())
                return;

            TryInteractAtScreenPosition(cam, Mouse.current.position.ReadValue());
        }
    }

    private bool TryInteractAtScreenPosition(Camera cam, Vector2 screenPos)
    {
        PlayerInteraction player = PlayerInteraction.Instance;
        Vector2 worldPoint = cam.ScreenToWorldPoint(screenPos);
        Collider2D[] hits = Physics2D.OverlapPointAll(worldPoint, player.InteractableLayer);

        foreach (Collider2D col in hits)
        {
            if (col == null || col.transform.IsChildOf(player.transform))
                continue;

            if (!col.TryGetComponent<InteractableObject>(out var interactable))
                continue;

            if (player.IsWithinReach(col, interactable))
            {
                interactable.Interact();
                return true;
            }
        }

        return false;
    }
}

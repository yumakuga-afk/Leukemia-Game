using System.Reflection;
using NUnit.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem.OnScreen;
using UnityEngine.UI;
using Object = UnityEngine.Object;

public class MobileControlsTests
{
    [TearDown]
    public void TearDown()
    {
        SpeakerInputLock.ResetLock();
        PlayerInteraction.OnTargetChanged -= null;
    }

    [Test]
    public void MobileControlsUI_HidesControlsAndResetsStickPos_WhenLocked()
    {
        GameObject root = new GameObject("MobileControlsTest");
        GameObject gameplay = new GameObject("Gameplay", typeof(RectTransform));
        gameplay.transform.SetParent(root.transform, false);

        GameObject stickGo = new GameObject("Stick", typeof(RectTransform), typeof(OnScreenStick));
        stickGo.transform.SetParent(gameplay.transform, false);
        RectTransform stickRt = stickGo.GetComponent<RectTransform>();
        stickRt.anchoredPosition = new Vector2(100f, 100f);

        GameObject interactGo = new GameObject("InteractBtn", typeof(RectTransform), typeof(Image), typeof(Button));
        interactGo.transform.SetParent(gameplay.transform, false);

        GameObject taskBtnGo = new GameObject("TaskBtn", typeof(RectTransform), typeof(Image), typeof(Button));
        taskBtnGo.transform.SetParent(root.transform, false);

        GameObject noteBtnGo = new GameObject("NoteBtn", typeof(RectTransform), typeof(Image), typeof(Button));
        noteBtnGo.transform.SetParent(root.transform, false);

        MobileControlsUI controls = root.AddComponent<MobileControlsUI>();
        SetField(controls, "onScreenStick", stickGo.GetComponent<OnScreenStick>());
        SetField(controls, "gameplayControlsRoot", gameplay);
        SetField(controls, "interactButton", interactGo.GetComponent<Button>());
        SetField(controls, "taskButton", taskBtnGo.GetComponent<Button>());
        SetField(controls, "noteButton", noteBtnGo.GetComponent<Button>());

        try
        {
            Invoke(controls, "Awake");
            Invoke(controls, "OnEnable");

            Assert.IsTrue(gameplay.activeSelf);
            Assert.IsTrue(taskBtnGo.activeSelf);
            Assert.IsTrue(noteBtnGo.activeSelf);

            // 模拟拖拽位移后触发对话锁定
            stickRt.anchoredPosition = new Vector2(260f, 180f);
            SpeakerInputLock.Lock();

            Assert.IsFalse(gameplay.activeSelf);
            Assert.IsFalse(taskBtnGo.activeSelf);
            Assert.IsFalse(noteBtnGo.activeSelf);
            Assert.AreEqual(new Vector2(100f, 100f), stickRt.anchoredPosition);

            SpeakerInputLock.Unlock();
            Assert.IsTrue(gameplay.activeSelf);
            Assert.IsTrue(taskBtnGo.activeSelf);
            Assert.IsTrue(noteBtnGo.activeSelf);
        }
        finally
        {
            Invoke(controls, "OnDisable");
            Object.DestroyImmediate(root);
        }
    }

    [Test]
    public void TaskUI_ClearsPlaceholder_WhenNoTasksAndClosesViaCloseButton()
    {
        GameObject root = new GameObject("TaskUITest");
        GameObject panel = new GameObject("Panel");
        panel.transform.SetParent(root.transform, false);

        GameObject closeGo = new GameObject("CloseButton", typeof(RectTransform), typeof(Image), typeof(Button));
        closeGo.transform.SetParent(panel.transform, false);

        var title = new GameObject("Title").AddComponent<TextMeshProUGUI>();
        var desc = new GameObject("Desc").AddComponent<TextMeshProUGUI>();
        var target = new GameObject("Target").AddComponent<TextMeshProUGUI>();
        title.text = "Placeholder";
        desc.text = "Placeholder";
        target.text = "Placeholder";
        title.transform.SetParent(panel.transform, false);
        desc.transform.SetParent(panel.transform, false);
        target.transform.SetParent(panel.transform, false);

        TaskUI taskUI = root.AddComponent<TaskUI>();
        SetField(taskUI, "panel", panel);
        SetField(taskUI, "closeButton", closeGo.GetComponent<Button>());
        SetField(taskUI, "title", title);
        SetField(taskUI, "description", desc);
        SetField(taskUI, "target", target);

        try
        {
            Invoke(taskUI, "Awake");
            Assert.IsFalse(taskUI.IsVisible);
            Assert.AreEqual(string.Empty, title.text);
            Assert.AreEqual(string.Empty, desc.text);
            Assert.AreEqual(string.Empty, target.text);

            taskUI.SetVisible(true);
            Assert.IsTrue(taskUI.IsVisible);

            closeGo.GetComponent<Button>().onClick.Invoke();
            Assert.IsFalse(taskUI.IsVisible);
        }
        finally
        {
            Object.DestroyImmediate(root);
        }
    }

    [Test]
    public void PlayerInteraction_PerformInteract_RespectsSpeakerInputLock()
    {
        GameObject playerGo = new GameObject("PlayerTest");
        PlayerInteraction interaction = playerGo.AddComponent<PlayerInteraction>();

        GameObject targetGo = new GameObject("TargetTest", typeof(BoxCollider2D));
        DummyInteractable dummy = targetGo.AddComponent<DummyInteractable>();

        try
        {
            Invoke(interaction, "Awake");

            InteractableObject changedTarget = null;
            void Handler(InteractableObject t) => changedTarget = t;
            PlayerInteraction.OnTargetChanged += Handler;

            Invoke(interaction, "SetTarget", dummy);
            Assert.AreEqual(dummy, interaction.CurrentTarget);
            Assert.AreEqual(dummy, changedTarget);

            SpeakerInputLock.Lock();
            interaction.PerformInteract();
            Assert.AreEqual(0, dummy.InteractCount);

            SpeakerInputLock.Unlock();
            interaction.PerformInteract();
            Assert.AreEqual(1, dummy.InteractCount);

            PlayerInteraction.OnTargetChanged -= Handler;
        }
        finally
        {
            Object.DestroyImmediate(targetGo);
            Object.DestroyImmediate(playerGo);
        }
    }

    [Test]
    public void DialogueUI_RequestAdvance_OnlySetsFlagWhenPanelActiveAndChoicesHidden()
    {
        GameObject root = new GameObject("DialogueUITest");
        GameObject panel = new GameObject("Panel");
        GameObject choices = new GameObject("Choices");
        GameObject btnGo = new GameObject("TapAdvance", typeof(RectTransform), typeof(Image), typeof(Button));
        panel.transform.SetParent(root.transform, false);
        choices.transform.SetParent(panel.transform, false);
        btnGo.transform.SetParent(panel.transform, false);

        DialogueUI dialogueUI = root.AddComponent<DialogueUI>();
        SetField(dialogueUI, "panel", panel);
        SetField(dialogueUI, "choiceContainer", choices);
        SetField(dialogueUI, "tapAdvanceButton", btnGo.GetComponent<Button>());

        try
        {
            Invoke(dialogueUI, "Awake");
            btnGo.GetComponent<Button>().onClick.Invoke();
            Assert.IsFalse(GetField<bool>(dialogueUI, "advanceRequested"));

            panel.SetActive(true);
            choices.SetActive(true);
            btnGo.GetComponent<Button>().onClick.Invoke();
            Assert.IsFalse(GetField<bool>(dialogueUI, "advanceRequested"));

            choices.SetActive(false);
            btnGo.GetComponent<Button>().onClick.Invoke();
            Assert.IsTrue(GetField<bool>(dialogueUI, "advanceRequested"));
        }
        finally
        {
            DialogueUI.Instance = null;
            Object.DestroyImmediate(root);
        }
    }

    private class DummyInteractable : InteractableObject
    {
        public int InteractCount { get; private set; }
        public override void Interact() => InteractCount++;
    }

    private static void SetField(object target, string fieldName, object value)
    {
        FieldInfo field = target.GetType().GetField(fieldName, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
        Assert.IsNotNull(field, $"Field '{fieldName}' not found on {target.GetType().Name}");
        field.SetValue(target, value);
    }

    private static T GetField<T>(object target, string fieldName)
    {
        FieldInfo field = target.GetType().GetField(fieldName, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
        Assert.IsNotNull(field, $"Field '{fieldName}' not found on {target.GetType().Name}");
        return (T)field.GetValue(target);
    }

    private static void Invoke(object target, string methodName, params object[] args)
    {
        MethodInfo method = target.GetType().GetMethod(methodName, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
        Assert.IsNotNull(method, $"Method '{methodName}' not found on {target.GetType().Name}");
        method.Invoke(target, args);
    }
}

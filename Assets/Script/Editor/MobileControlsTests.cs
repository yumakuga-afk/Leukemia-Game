using System.Reflection;
using NUnit.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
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

    [Test]
    public void DialogueUI_ConfigureTapAdvanceButton_DisablesNonChoiceRaycastsAndOrdersBeforeChoices()
    {
        GameObject root = new GameObject("DialogueUIConfigTest");
        GameObject panel = new GameObject("Panel", typeof(RectTransform), typeof(Image));
        GameObject btnGo = new GameObject("TapAdvanceOverlay", typeof(RectTransform), typeof(Image), typeof(Button));
        GameObject contentGo = new GameObject("ContentText", typeof(RectTransform), typeof(TextMeshProUGUI));
        GameObject speakerGo = new GameObject("Speaker", typeof(RectTransform), typeof(Image));
        GameObject choices = new GameObject("ChoiceRoot", typeof(RectTransform), typeof(Image));
        GameObject choiceItem = new GameObject("ChoiceBtn", typeof(RectTransform), typeof(Image));

        panel.transform.SetParent(root.transform, false);
        btnGo.transform.SetParent(panel.transform, false);
        choices.transform.SetParent(panel.transform, false);
        contentGo.transform.SetParent(panel.transform, false);
        speakerGo.transform.SetParent(panel.transform, false);
        choiceItem.transform.SetParent(choices.transform, false);

        DialogueUI dialogueUI = root.AddComponent<DialogueUI>();
        SetField(dialogueUI, "panel", panel);
        SetField(dialogueUI, "choiceContainer", choices);
        SetField(dialogueUI, "tapAdvanceButton", btnGo.GetComponent<Button>());

        try
        {
            Invoke(dialogueUI, "Awake");

            Assert.IsFalse(panel.GetComponent<Image>().raycastTarget);
            Assert.IsFalse(contentGo.GetComponent<TextMeshProUGUI>().raycastTarget);
            Assert.IsFalse(speakerGo.GetComponent<Image>().raycastTarget);
            Assert.IsTrue(choices.GetComponent<Image>().raycastTarget);
            Assert.IsTrue(choiceItem.GetComponent<Image>().raycastTarget);
            Assert.IsTrue(btnGo.GetComponent<Image>().raycastTarget);
            Assert.AreEqual(Navigation.Mode.None, btnGo.GetComponent<Button>().navigation.mode);
            Assert.Less(btnGo.transform.GetSiblingIndex(), choices.transform.GetSiblingIndex());
        }
        finally
        {
            DialogueUI.Instance = null;
            Object.DestroyImmediate(root);
        }
    }

    [Test]
    public void DialogueUI_PointerDown_AdvancesImmediatelyWithoutDoubleTriggeringOnClick()
    {
        GameObject root = new GameObject("DialogueUIPointerTest");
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
            panel.SetActive(true);
            choices.SetActive(false);

            // 右键按下不应推进
            var rightDown = new PointerEventData(null)
            {
                button = PointerEventData.InputButton.Right,
                pointerId = -2
            };
            ExecuteEvents.Execute(btnGo, rightDown, ExecuteEvents.pointerDownHandler);
            Assert.IsFalse(GetField<bool>(dialogueUI, "advanceRequested"));

            // 左键按下立即推进
            var leftDown = new PointerEventData(null)
            {
                button = PointerEventData.InputButton.Left,
                pointerId = -1
            };
            ExecuteEvents.Execute(btnGo, leftDown, ExecuteEvents.pointerDownHandler);
            Assert.IsTrue(GetField<bool>(dialogueUI, "advanceRequested"));

            // 同一次点击随后的 onClick 应被抑制，防止连跳
            SetField(dialogueUI, "advanceRequested", false);
            btnGo.GetComponent<Button>().onClick.Invoke();
            Assert.IsFalse(GetField<bool>(dialogueUI, "advanceRequested"));
        }
        finally
        {
            DialogueUI.Instance = null;
            Object.DestroyImmediate(root);
        }
    }

    [Test]
    public void DialogueUI_OnDisable_KeepsSharedClickActionEnabled()
    {
        var asset = ScriptableObject.CreateInstance<InputActionAsset>();
        var map = new InputActionMap("UI");
        var clickAction = map.AddAction("Click", InputActionType.Button, "<Mouse>/leftButton");
        asset.AddActionMap(map);
        var actionRef = InputActionReference.Create(clickAction);

        GameObject root = new GameObject("DialogueUIActionTest");
        GameObject panel = new GameObject("Panel");
        panel.transform.SetParent(root.transform, false);

        DialogueUI dialogueUI = root.AddComponent<DialogueUI>();
        SetField(dialogueUI, "panel", panel);
        SetField(dialogueUI, "clickCatcher", actionRef);

        try
        {
            Invoke(dialogueUI, "Awake");
            Invoke(dialogueUI, "OnEnable");
            Assert.IsTrue(clickAction.enabled);

            Invoke(dialogueUI, "OnDisable");
            Assert.IsTrue(clickAction.enabled);
        }
        finally
        {
            DialogueUI.Instance = null;
            clickAction.Disable();
            Object.DestroyImmediate(root);
            Object.DestroyImmediate(actionRef);
            Object.DestroyImmediate(asset);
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

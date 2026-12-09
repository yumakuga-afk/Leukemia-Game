using System.Collections.Generic;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.OnScreen;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

/// <summary>
/// 一次性编辑器装配工具：创建 MobileControlsCanvas.prefab、统一各 UI Prefab 的横屏触控缩放与热区，
/// 并将 mapWithNewSystem.unity 的 EventSystem 升级为 InputSystemUIInputModule。
/// </summary>
public static class MobileControlsSetupTools
{
    private const string MobilePrefabPath = "Assets/Prefabs/UI/MobileControlsCanvas.prefab";
    private const string NotePrefabPath = "Assets/Prefabs/UI/NoteUICanvas.prefab";
    private const string TaskPrefabPath = "Assets/Prefabs/UI/TaskUICanvas.prefab";
    private const string DialoguePrefabPath = "Assets/Prefabs/UI/DialogueUICanvas.prefab";
    private const string ChoicePrefabPath = "Assets/Prefabs/Choice.prefab";
    private const string ScenePath = "Assets/Scenes/mapWithNewSystem.unity";
    private const string InputActionsPath = "Assets/PlayerController.inputactions";

    [MenuItem("Game/Mobile/Apply Mobile UI Setup")]
    public static void ApplyAll()
    {
        EnsureFolder("Assets/Prefabs/UI");

        GameObject mobilePrefab = CreateOrUpdateMobileControlsPrefab();
        UpdateNoteUICanvasPrefab();
        UpdateTaskUICanvasPrefab();
        UpdateChoicePrefab();
        UpdateDialogueUICanvasPrefab();
        UpdateMapWithNewSystemScene(mobilePrefab);

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log("[MobileControlsSetupTools] 已完成触屏 UI Prefab 与 mapWithNewSystem.unity 装配。");
    }

    private static GameObject CreateOrUpdateMobileControlsPrefab()
    {
        GameObject root = new GameObject(
            "MobileControlsCanvas",
            typeof(RectTransform),
            typeof(Canvas),
            typeof(CanvasScaler),
            typeof(GraphicRaycaster),
            typeof(MobileControlsUI),
            typeof(WorldTouchInteract));

        try
        {
            ConfigureCanvas(root, sortingOrder: 5);

            // 安全区容器
            GameObject safeArea = CreateUIObject("SafeArea", root.transform);
            StretchFull(safeArea.GetComponent<RectTransform>());
            safeArea.AddComponent<SafeAreaFitter>();

            // 游戏内控制根节点（锁定时隐藏）
            GameObject gameplayRoot = CreateUIObject("GameplayControlsRoot", safeArea.transform);
            StretchFull(gameplayRoot.GetComponent<RectTransform>());

            Sprite knobSprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Knob.psd");
            Sprite uiSprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");
            TMP_FontAsset fontAsset = FindDefaultTMPFont();

            // 左下角动态虚拟摇杆（挂载 Unity 原生 OnScreenStick）
            // OnScreenStick 会将父节点中心作为 (0,0) 写入 anchoredPosition，
            // 因此父节点 JoystickOrigin 必须 pivot=(0.5,0.5)，且 VirtualStick 必须锚定在中心 (0.5,0.5)。
            GameObject joystickOrigin = CreateUIObject("JoystickOrigin", gameplayRoot.transform);
            RectTransform originRt = joystickOrigin.GetComponent<RectTransform>();
            originRt.anchorMin = Vector2.zero;
            originRt.anchorMax = Vector2.zero;
            originRt.pivot = new Vector2(0.5f, 0.5f);
            originRt.anchoredPosition = new Vector2(220f, 220f);
            originRt.sizeDelta = new Vector2(360f, 360f);

            GameObject joystickHintRing = CreateUIObject("JoystickZoneHint", joystickOrigin.transform);
            StretchFull(joystickHintRing.GetComponent<RectTransform>());
            Image ringImg = joystickHintRing.AddComponent<Image>();
            ringImg.sprite = knobSprite;
            ringImg.color = new Color(1f, 1f, 1f, 0.12f);
            ringImg.raycastTarget = false;

            GameObject stickGo = CreateUIObject("VirtualStick", joystickOrigin.transform);
            RectTransform stickRt = stickGo.GetComponent<RectTransform>();
            stickRt.anchorMin = new Vector2(0.5f, 0.5f);
            stickRt.anchorMax = new Vector2(0.5f, 0.5f);
            stickRt.pivot = new Vector2(0.5f, 0.5f);
            stickRt.anchoredPosition = Vector2.zero;
            stickRt.sizeDelta = new Vector2(120f, 120f);
            Image stickImg = stickGo.AddComponent<Image>();
            stickImg.sprite = knobSprite;
            stickImg.color = new Color(1f, 1f, 1f, 0.78f);
            stickImg.raycastTarget = true;

            OnScreenStick onScreenStick = stickGo.AddComponent<OnScreenStick>();
            SerializedObject stickSo = new SerializedObject(onScreenStick);
            stickSo.FindProperty("m_ControlPath").stringValue = "<Gamepad>/leftStick";
            stickSo.FindProperty("m_MovementRange").floatValue = 90f;
            stickSo.FindProperty("m_Behaviour").enumValueIndex = (int)OnScreenStick.Behaviour.ExactPositionWithDynamicOrigin;
            stickSo.FindProperty("m_DynamicOriginRange").floatValue = 220f;
            stickSo.FindProperty("m_UseIsolatedInputActions").boolValue = false;
            stickSo.ApplyModifiedPropertiesWithoutUndo();

            // 右下角交互按钮（靠近目标时显示）
            GameObject interactGo = CreateStyledButton(
                "InteractButton",
                gameplayRoot.transform,
                knobSprite,
                fontAsset,
                "Interact",
                28f,
                new Color(0.18f, 0.55f, 0.92f, 0.92f),
                new Vector2(1f, 0f),
                new Vector2(1f, 0f),
                new Vector2(0.5f, 0.5f),
                new Vector2(-150f, 150f),
                new Vector2(160f, 160f));
            Button interactButton = interactGo.GetComponent<Button>();

            // 右上角任务入口与笔记入口按钮（并排位于安全区右上角）
            GameObject taskBtnGo = CreateStyledButton(
                "TaskButton",
                safeArea.transform,
                uiSprite,
                fontAsset,
                "Tasks",
                24f,
                new Color(0.16f, 0.22f, 0.34f, 0.95f),
                new Vector2(1f, 1f),
                new Vector2(1f, 1f),
                new Vector2(1f, 1f),
                new Vector2(-230f, -30f),
                new Vector2(180f, 64f));
            Button taskButton = taskBtnGo.GetComponent<Button>();

            GameObject noteBtnGo = CreateStyledButton(
                "NoteButton",
                safeArea.transform,
                uiSprite,
                fontAsset,
                "Notes",
                24f,
                new Color(0.16f, 0.22f, 0.34f, 0.95f),
                new Vector2(1f, 1f),
                new Vector2(1f, 1f),
                new Vector2(1f, 1f),
                new Vector2(-30f, -30f),
                new Vector2(180f, 64f));
            Button noteButton = noteBtnGo.GetComponent<Button>();

            // 绑定 MobileControlsUI 字段
            MobileControlsUI controlsUI = root.GetComponent<MobileControlsUI>();
            SerializedObject uiSo = new SerializedObject(controlsUI);
            uiSo.FindProperty("onScreenStick").objectReferenceValue = onScreenStick;
            uiSo.FindProperty("gameplayControlsRoot").objectReferenceValue = gameplayRoot;
            uiSo.FindProperty("interactButton").objectReferenceValue = interactButton;
            uiSo.FindProperty("taskButton").objectReferenceValue = taskButton;
            uiSo.FindProperty("noteButton").objectReferenceValue = noteButton;
            uiSo.FindProperty("showJumpButton").boolValue = false;
            uiSo.ApplyModifiedPropertiesWithoutUndo();

            return PrefabUtility.SaveAsPrefabAsset(root, MobilePrefabPath);
        }
        finally
        {
            Object.DestroyImmediate(root);
        }
    }

    private static void UpdateNoteUICanvasPrefab()
    {
        GameObject root = PrefabUtility.LoadPrefabContents(NotePrefabPath);
        try
        {
            ConfigureCanvas(root, sortingOrder: 20);

            Transform hudBtn = root.transform.Find("NotebookHudButton") ?? root.transform.Find("HudSafeArea/NotebookHudButton");
            if (hudBtn != null)
            {
                // 笔记入口按钮已统一放到 MobileControlsCanvas 右上角，禁用旧 HUD 按钮防止重复
                hudBtn.gameObject.SetActive(false);
            }

            NoteUI noteUI = root.GetComponent<NoteUI>();
            if (noteUI != null)
            {
                SerializedObject noteSo = new SerializedObject(noteUI);
                noteSo.FindProperty("hudButton").objectReferenceValue = null;
                noteSo.ApplyModifiedPropertiesWithoutUndo();
            }

            // 放大关闭按钮触控热区
            Transform closeBtn = root.transform.Find("NotePanel/HeaderBar/CloseButton");
            if (closeBtn != null)
            {
                RectTransform closeRt = closeBtn.GetComponent<RectTransform>();
                closeRt.sizeDelta = new Vector2(76f, 76f);
                TMP_Text closeTmp = closeBtn.GetComponentInChildren<TMP_Text>(true);
                if (closeTmp != null) closeTmp.fontSize = 36f;
            }

            // 替换底部键盘快捷键提示为触控提示
            Transform footer = root.transform.Find("NotePanel/FooterHint");
            if (footer != null && footer.TryGetComponent<TMP_Text>(out var footerTmp))
            {
                footerTmp.text = "Tap tabs or arrows to switch  |  Swipe list to scroll  |  Tap X to close";
            }

            PrefabUtility.SaveAsPrefabAsset(root, NotePrefabPath);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
    }

    private static void UpdateTaskUICanvasPrefab()
    {
        GameObject root = PrefabUtility.LoadPrefabContents(TaskPrefabPath);
        try
        {
            ConfigureCanvas(root, sortingOrder: 20);

            Transform taskPanel = root.transform.Find("TaskPanel");
            if (taskPanel != null)
            {
                // 确保 TaskPanel 居中且在安全区内
                RectTransform panelRt = taskPanel.GetComponent<RectTransform>();
                panelRt.anchorMin = new Vector2(0.5f, 0.5f);
                panelRt.anchorMax = new Vector2(0.5f, 0.5f);
                panelRt.anchoredPosition = Vector2.zero;
                panelRt.sizeDelta = new Vector2(1720f, 880f);

                // 添加或更新右上角关闭按钮
                Transform existingClose = taskPanel.Find("CloseButton");
                Button closeButton;
                if (existingClose == null)
                {
                    Sprite uiSprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");
                    TMP_FontAsset fontAsset = FindDefaultTMPFont();
                    GameObject closeGo = CreateStyledButton(
                        "CloseButton",
                        taskPanel,
                        uiSprite,
                        fontAsset,
                        "X",
                        36f,
                        new Color(0.7f, 0.25f, 0.25f, 1f),
                        new Vector2(1f, 1f),
                        new Vector2(1f, 1f),
                        new Vector2(1f, 1f),
                        new Vector2(-18f, -18f),
                        new Vector2(76f, 76f));
                    closeButton = closeGo.GetComponent<Button>();
                }
                else
                {
                    closeButton = existingClose.GetComponent<Button>();
                }

                TaskUI taskUI = root.GetComponent<TaskUI>();
                if (taskUI != null)
                {
                    SerializedObject taskSo = new SerializedObject(taskUI);
                    taskSo.FindProperty("closeButton").objectReferenceValue = closeButton;

                    ClearTmpField(taskSo.FindProperty("title").objectReferenceValue as TMP_Text);
                    ClearTmpField(taskSo.FindProperty("description").objectReferenceValue as TMP_Text);

                    TMP_Text targetTmp = taskSo.FindProperty("target").objectReferenceValue as TMP_Text;
                    if (targetTmp != null)
                    {
                        targetTmp.margin = Vector4.zero;
                        targetTmp.text = string.Empty;
                    }

                    taskSo.ApplyModifiedPropertiesWithoutUndo();
                }
            }

            PrefabUtility.SaveAsPrefabAsset(root, TaskPrefabPath);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
    }

    private static void UpdateChoicePrefab()
    {
        GameObject root = PrefabUtility.LoadPrefabContents(ChoicePrefabPath);
        try
        {
            RectTransform rt = root.GetComponent<RectTransform>();
            rt.localScale = Vector3.one;
            rt.sizeDelta = new Vector2(580f, 82f);

            TMP_Text tmp = root.GetComponentInChildren<TMP_Text>(true);
            if (tmp != null)
            {
                tmp.fontSize = 28f;
                tmp.enableWordWrapping = true;
                tmp.margin = new Vector4(20f, 8f, 20f, 8f);
            }

            PrefabUtility.SaveAsPrefabAsset(root, ChoicePrefabPath);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
    }

    private static void UpdateDialogueUICanvasPrefab()
    {
        GameObject root = PrefabUtility.LoadPrefabContents(DialoguePrefabPath);
        try
        {
            ConfigureCanvas(root, sortingOrder: 10);

            Transform dlgPanel = root.transform.Find("DialoguePanel");
            if (dlgPanel != null)
            {
                RectTransform panelRt = dlgPanel.GetComponent<RectTransform>();
                panelRt.anchorMin = new Vector2(0.5f, 1f);
                panelRt.anchorMax = new Vector2(0.5f, 1f);
                panelRt.pivot = new Vector2(0.5f, 1f);
                panelRt.anchoredPosition = new Vector2(0f, -40f);
                panelRt.sizeDelta = new Vector2(1280f, 320f);

                // 添加全屏透明轻触遮罩（置于 ChoiceRoot 紧前方，避免被正文文本/名牌遮挡且不挡住选项）
                Transform tapOverlay = dlgPanel.Find("TapAdvanceOverlay");
                Button tapButton;
                if (tapOverlay == null)
                {
                    GameObject tapGo = CreateUIObject("TapAdvanceOverlay", dlgPanel);
                    RectTransform tapRt = tapGo.GetComponent<RectTransform>();
                    tapRt.anchorMin = new Vector2(0.5f, 0.5f);
                    tapRt.anchorMax = new Vector2(0.5f, 0.5f);
                    tapRt.pivot = new Vector2(0.5f, 0.5f);
                    tapRt.anchoredPosition = Vector2.zero;
                    tapRt.sizeDelta = new Vector2(4000f, 4000f);

                    Image tapImg = tapGo.AddComponent<Image>();
                    tapImg.color = new Color(0f, 0f, 0f, 0f);
                    tapImg.raycastTarget = true;

                    tapButton = tapGo.AddComponent<Button>();
                    tapButton.transition = Selectable.Transition.None;
                    tapOverlay = tapGo.transform;
                }
                else
                {
                    tapButton = tapOverlay.GetComponent<Button>();
                }

                if (tapButton != null)
                {
                    Navigation nav = tapButton.navigation;
                    nav.mode = Navigation.Mode.None;
                    tapButton.navigation = nav;
                }

                Transform choiceRoot = dlgPanel.Find("ChoiceRoot");
                foreach (Graphic graphic in dlgPanel.GetComponentsInChildren<Graphic>(true))
                {
                    if (graphic == null) continue;
                    Transform t = graphic.transform;
                    if (choiceRoot != null && t.IsChildOf(choiceRoot)) continue;
                    if (tapOverlay != null && t.IsChildOf(tapOverlay)) continue;
                    graphic.raycastTarget = false;
                }

                if (tapOverlay != null)
                    tapOverlay.SetAsLastSibling();

                if (choiceRoot != null)
                {
                    choiceRoot.SetAsLastSibling();
                    RectTransform choiceRt = choiceRoot.GetComponent<RectTransform>();
                    choiceRt.anchorMin = new Vector2(0.5f, 0f);
                    choiceRt.anchorMax = new Vector2(0.5f, 0f);
                    choiceRt.pivot = new Vector2(0.5f, 1f);
                    choiceRt.anchoredPosition = new Vector2(0f, -24f);
                    choiceRt.sizeDelta = new Vector2(640f, 360f);

                    if (choiceRoot.TryGetComponent<VerticalLayoutGroup>(out var vlg))
                    {
                        vlg.spacing = 16f;
                        vlg.childControlWidth = true;
                        vlg.childControlHeight = false;
                        vlg.childForceExpandWidth = true;
                        vlg.childForceExpandHeight = false;
                    }
                }

                DialogueUI dialogueUI = root.GetComponent<DialogueUI>();
                if (dialogueUI != null)
                {
                    SerializedObject dlgSo = new SerializedObject(dialogueUI);
                    dlgSo.FindProperty("tapAdvanceButton").objectReferenceValue = tapButton;
                    dlgSo.ApplyModifiedPropertiesWithoutUndo();
                }
            }

            PrefabUtility.SaveAsPrefabAsset(root, DialoguePrefabPath);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
    }

    private static void UpdateMapWithNewSystemScene(GameObject mobilePrefab)
    {
        var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);

        // 1. 将 EventSystem 从 StandaloneInputModule 升级为 InputSystemUIInputModule
        EventSystem eventSystem = Object.FindObjectOfType<EventSystem>(true);
        if (eventSystem != null)
        {
            StandaloneInputModule legacyModule = eventSystem.GetComponent<StandaloneInputModule>();
            if (legacyModule != null)
                Object.DestroyImmediate(legacyModule);

            InputSystemUIInputModule uiModule = eventSystem.GetComponent<InputSystemUIInputModule>();
            if (uiModule == null)
                uiModule = eventSystem.gameObject.AddComponent<InputSystemUIInputModule>();

            BindUIInputActions(uiModule);
            EditorUtility.SetDirty(eventSystem.gameObject);
        }

        // 2. 重建场景中的 MobileControlsCanvas（清除旧的 WorldSpace / RectTransform 覆盖）
        MobileControlsUI existingControls = Object.FindObjectOfType<MobileControlsUI>(true);
        if (existingControls != null)
            Object.DestroyImmediate(existingControls.gameObject);

        PrefabUtility.InstantiatePrefab(mobilePrefab, scene);

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
    }

    private static void BindUIInputActions(InputSystemUIInputModule uiModule)
    {
        InputActionAsset actionsAsset = AssetDatabase.LoadAssetAtPath<InputActionAsset>(InputActionsPath);
        if (actionsAsset == null)
        {
            uiModule.AssignDefaultActions();
            return;
        }

        Object[] allAssets = AssetDatabase.LoadAllAssetsAtPath(InputActionsPath);
        var refs = new Dictionary<string, InputActionReference>();
        foreach (Object obj in allAssets)
        {
            if (obj is InputActionReference actionRef && actionRef.action != null && actionRef.action.actionMap != null)
            {
                string key = $"{actionRef.action.actionMap.name}/{actionRef.action.name}";
                refs[key] = actionRef;
            }
        }

        uiModule.actionsAsset = actionsAsset;
        if (refs.TryGetValue("UI/Point", out var point)) uiModule.point = point;
        if (refs.TryGetValue("UI/Click", out var click)) uiModule.leftClick = click;
        if (refs.TryGetValue("UI/MiddleClick", out var mid)) uiModule.middleClick = mid;
        if (refs.TryGetValue("UI/RightClick", out var right)) uiModule.rightClick = right;
        if (refs.TryGetValue("UI/ScrollWheel", out var scroll)) uiModule.scrollWheel = scroll;
        if (refs.TryGetValue("UI/Navigate", out var nav)) uiModule.move = nav;
        if (refs.TryGetValue("UI/Submit", out var submit)) uiModule.submit = submit;
        if (refs.TryGetValue("UI/Cancel", out var cancel)) uiModule.cancel = cancel;
        if (refs.TryGetValue("UI/TrackedDevicePosition", out var tPos)) uiModule.trackedDevicePosition = tPos;
        if (refs.TryGetValue("UI/TrackedDeviceOrientation", out var tRot)) uiModule.trackedDeviceOrientation = tRot;
    }

    private static void ConfigureCanvas(GameObject canvasGo, int sortingOrder)
    {
        if (canvasGo.TryGetComponent<Canvas>(out var canvas))
        {
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = sortingOrder;
        }

        if (canvasGo.TryGetComponent<CanvasScaler>(out var scaler))
        {
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;
        }
    }

    private static GameObject CreateUIObject(string name, Transform parent)
    {
        GameObject go = new GameObject(name, typeof(RectTransform));
        go.layer = 5; // UI
        go.transform.SetParent(parent, false);
        return go;
    }

    private static void StretchFull(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
    }

    private static GameObject CreateStyledButton(
        string name,
        Transform parent,
        Sprite sprite,
        TMP_FontAsset fontAsset,
        string label,
        float fontSize,
        Color bgColor,
        Vector2 anchorMin,
        Vector2 anchorMax,
        Vector2 pivot,
        Vector2 anchoredPos,
        Vector2 sizeDelta)
    {
        GameObject go = CreateUIObject(name, parent);
        RectTransform rt = go.GetComponent<RectTransform>();
        rt.anchorMin = anchorMin;
        rt.anchorMax = anchorMax;
        rt.pivot = pivot;
        rt.anchoredPosition = anchoredPos;
        rt.sizeDelta = sizeDelta;

        Image img = go.AddComponent<Image>();
        img.sprite = sprite;
        img.type = sprite != null && sprite.border != Vector4.zero ? Image.Type.Sliced : Image.Type.Simple;
        img.color = bgColor;

        Button btn = go.AddComponent<Button>();
        btn.targetGraphic = img;
        Navigation nav = btn.navigation;
        nav.mode = Navigation.Mode.None;
        btn.navigation = nav;

        GameObject textGo = CreateUIObject("Text", go.transform);
        StretchFull(textGo.GetComponent<RectTransform>());
        TextMeshProUGUI tmp = textGo.AddComponent<TextMeshProUGUI>();
        if (fontAsset != null) tmp.font = fontAsset;
        tmp.text = label;
        tmp.fontSize = fontSize;
        tmp.color = Color.white;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.fontStyle = FontStyles.Bold;
        tmp.raycastTarget = false;

        return go;
    }

    private static void ClearTmpField(TMP_Text tmp)
    {
        if (tmp != null)
            tmp.text = string.Empty;
    }

    private static TMP_FontAsset FindDefaultTMPFont()
    {
        if (TMP_Settings.defaultFontAsset != null)
            return TMP_Settings.defaultFontAsset;

        string[] guids = AssetDatabase.FindAssets("t:TMP_FontAsset");
        if (guids.Length > 0)
            return AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(AssetDatabase.GUIDToAssetPath(guids[0]));

        return null;
    }

    private static void EnsureFolder(string path)
    {
        if (AssetDatabase.IsValidFolder(path)) return;
        string[] parts = path.Split('/');
        string current = parts[0];
        for (int i = 1; i < parts.Length; i++)
        {
            string next = $"{current}/{parts[i]}";
            if (!AssetDatabase.IsValidFolder(next))
                AssetDatabase.CreateFolder(current, parts[i]);
            current = next;
        }
    }
}

// ============ Editor/NPCInteractableTests.cs ============
using System.Reflection;
using Ink.Runtime;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

public class NPCInteractableTests
{
    private GameObject rootGo;
    private GameObject npcGo;

    private WorldState worldState;
    private TaskManager taskManager;
    private InteractableRegistry interactableRegistry;
    private NotebookSystem notebookSystem;
    private Inventory inventory;
    private NPCInteractable npc;

    private TextAsset chat1;
    private TextAsset chat2;
    private TextAsset chat3;

    [SetUp]
    public void SetUp()
    {
        rootGo = new GameObject("TestGameRoot");
        worldState = rootGo.AddComponent<WorldState>();
        taskManager = rootGo.AddComponent<TaskManager>();
        interactableRegistry = rootGo.AddComponent<InteractableRegistry>();
        notebookSystem = rootGo.AddComponent<NotebookSystem>();
        inventory = rootGo.AddComponent<Inventory>();

        InvokeLifecycle(worldState, "Awake");
        InvokeLifecycle(worldState, "OnEnable");
        InvokeLifecycle(taskManager, "Awake");
        InvokeLifecycle(interactableRegistry, "Awake");
        InvokeLifecycle(notebookSystem, "Awake");
        InvokeLifecycle(inventory, "Awake");

        npcGo = new GameObject("TestNPC");
        npc = npcGo.AddComponent<NPCInteractable>();

        chat1 = AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/Ink Dialogue/Chat1.json");
        chat2 = AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/Ink Dialogue/Chat2.json");
        chat3 = AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/Ink Dialogue/Chat3.json");
        Assert.IsNotNull(chat1, "Chat1.json should exist");
        Assert.IsNotNull(chat2, "Chat2.json should exist");
        Assert.IsNotNull(chat3, "Chat3.json should exist");
    }

    [TearDown]
    public void TearDown()
    {
        InvokeLifecycle(worldState, "OnDisable");

        WorldState.Instance = null;
        TaskManager.Instance = null;
        InteractableRegistry.Instance = null;
        NotebookSystem.Instance = null;
        Inventory.Instance = null;

        if (npcGo != null) Object.DestroyImmediate(npcGo);
        if (rootGo != null) Object.DestroyImmediate(rootGo);
    }

    [Test]
    public void WorldState_TracksTypedEvents_AndGuardsNullOrMissingId()
    {
        var task = CreateGuidAsset<TaskDefinition>("guid-task-1");
        var item = CreateGuidAsset<ItemDefinition>("guid-item-1");
        var interactable = CreateGuidAsset<InteractableDefinition>("guid-int-1");
        var noIdTask = ScriptableObject.CreateInstance<TaskDefinition>();

        try
        {
            Assert.IsFalse(worldState.HasTaskAccepted(null));
            Assert.IsFalse(worldState.HasTaskAccepted(noIdTask));
            Assert.IsFalse(worldState.HasItemFlag(null));
            Assert.IsFalse(worldState.HasInteractedFlag(null));

            taskManager.AcceptTask(task);
            Assert.IsTrue(worldState.HasTaskAccepted(task));
            Assert.IsFalse(worldState.HasTaskCompleted(task));

            taskManager.CompleteTask(task);
            Assert.IsTrue(worldState.HasTaskCompleted(task));

            inventory.AddItem(item);
            Assert.IsTrue(worldState.HasItemFlag(item));

            interactableRegistry.MarkInteracted(interactable);
            Assert.IsTrue(worldState.HasInteractedFlag(interactable));
        }
        finally
        {
            Object.DestroyImmediate(task);
            Object.DestroyImmediate(item);
            Object.DestroyImmediate(interactable);
            Object.DestroyImmediate(noIdTask);
        }
    }

    [Test]
    public void ResolveDialogue_MatchesReverseOrder_AndFallsBackToDefault()
    {
        var taskA = CreateGuidAsset<TaskDefinition>("guid-task-a");
        var taskB = CreateGuidAsset<TaskDefinition>("guid-task-b");
        var fallbackInk = chat1;

        try
        {
            npc.inkJSON = fallbackInk;
            npc.task = taskA;

            // 无条件条目未命中时回退默认配置
            npc.dialogues.Add(new DialogueEntry
            {
                inkJSON = chat2,
                task = taskB,
                conditions = { new FlagCondition { flagType = WorldFlagType.TaskAccepted, task = taskA } }
            });
            npc.dialogues.Add(new DialogueEntry
            {
                inkJSON = chat3,
                task = taskB,
                conditions = { new FlagCondition { flagType = WorldFlagType.TaskCompleted, task = taskA } }
            });

            Assert.IsTrue(npc.ResolveDialogue(out var ink0, out var t0, out _));
            Assert.AreEqual(fallbackInk, ink0);
            Assert.AreEqual(taskA, t0);

            // 接取 taskA -> 命中第一条 (chat2)
            taskManager.AcceptTask(taskA);
            Assert.IsTrue(npc.ResolveDialogue(out var ink1, out var t1, out _));
            Assert.AreEqual(chat2, ink1);
            Assert.AreEqual(taskB, t1);

            // 完成 taskA -> 两条均满足，倒序优先命中靠后的第二条 (chat3)
            taskManager.CompleteTask(taskA);
            Assert.IsTrue(npc.ResolveDialogue(out var ink2, out _, out _));
            Assert.AreEqual(chat3, ink2);
        }
        finally
        {
            Object.DestroyImmediate(taskA);
            Object.DestroyImmediate(taskB);
        }
    }

    [Test]
    public void StageInteractable_PreventsRepeatingPostTaskDialogue()
    {
        var taskA = CreateGuidAsset<TaskDefinition>("guid-task-a");
        var afterTaskAInt = CreateGuidAsset<InteractableDefinition>("guid-int-after-a");

        try
        {
            // Element 0: 初始对话
            npc.dialogues.Add(new DialogueEntry { inkJSON = chat1, task = taskA });
            // Element 1: 完成 taskA 后首次播报，结束后标记 afterTaskAInt
            npc.dialogues.Add(new DialogueEntry
            {
                inkJSON = chat2,
                stageInteractable = afterTaskAInt,
                conditions = { new FlagCondition { flagType = WorldFlagType.TaskCompleted, task = taskA } }
            });
            // Element 2: 播报过 Element 1 后的日常对话
            npc.dialogues.Add(new DialogueEntry
            {
                inkJSON = chat3,
                conditions = { new FlagCondition { flagType = WorldFlagType.Interacted, interactable = afterTaskAInt } }
            });

            // 推进 taskA 至完成
            taskManager.AcceptTask(taskA);
            taskManager.CompleteTask(taskA);

            // 首次交互命中 Element 1 (chat2)
            Assert.IsTrue(npc.ResolveDialogue(out var firstInk, out var firstTask, out var stageInt));
            Assert.AreEqual(chat2, firstInk);
            Assert.AreEqual(afterTaskAInt, stageInt);

            var story = new Story(firstInk.text);
            InvokeMethod(npc, "OnDialogueEnd", story, firstTask, stageInt, TaskState.NotStarted);

            // 标记已写入 WorldState，再次交互命中 Element 2 (chat3)，不再重复 Element 1
            Assert.IsTrue(worldState.HasInteractedFlag(afterTaskAInt));
            Assert.IsTrue(npc.ResolveDialogue(out var nextInk, out _, out _));
            Assert.AreEqual(chat3, nextInk);
        }
        finally
        {
            Object.DestroyImmediate(taskA);
            Object.DestroyImmediate(afterTaskAInt);
        }
    }

    [Test]
    public void FlagCondition_MustExistFalse_RejectsNullTarget_AndInkStateBinderResetsNullTask()
    {
        var item = CreateGuidAsset<ItemDefinition>("guid-item-key");

        try
        {
            var validNegated = new FlagCondition
            {
                flagType = WorldFlagType.ItemGained,
                mustExist = false,
                item = item
            };
            Assert.IsTrue(validNegated.IsMet());

            inventory.AddItem(item);
            Assert.IsFalse(validNegated.IsMet());

            // 未配置 Target 时即使 mustExist = false 也不应误判通过
            var missingTarget = new FlagCondition
            {
                flagType = WorldFlagType.ItemGained,
                mustExist = false,
                item = null
            };
            Assert.IsFalse(missingTarget.IsMet());

            var story = new Story(chat1.text);
            story.variablesState[InkStateBinder.TaskIdVar] = "dirty";
            story.variablesState[InkStateBinder.TaskStateVar] = 2f;
            story.variablesState[InkStateBinder.HasRequiredItemsVar] = 1f;
            story.variablesState[InkStateBinder.HasRequiredObjectsVar] = 1f;

            InkStateBinder.Write(story, null);
            Assert.AreEqual(string.Empty, story.variablesState[InkStateBinder.TaskIdVar]);
            Assert.AreEqual(TaskState.NotStarted, InkStateBinder.ReadTaskState(story));
            Assert.AreEqual(0f, System.Convert.ToSingle(story.variablesState[InkStateBinder.HasRequiredItemsVar]));
            Assert.AreEqual(0f, System.Convert.ToSingle(story.variablesState[InkStateBinder.HasRequiredObjectsVar]));
        }
        finally
        {
            Object.DestroyImmediate(item);
        }
    }

    [Test]
    public void NPCInteractable_StagePlacements_ToggleVisibilityAndMovePosition()
    {
        var moveInt = CreateGuidAsset<InteractableDefinition>("guid-int-move");
        var hideInt = CreateGuidAsset<InteractableDefinition>("guid-int-hide");
        var spriteRenderer = npcGo.AddComponent<SpriteRenderer>();
        var collider = npcGo.AddComponent<BoxCollider2D>();
        var stagePointGo = new GameObject("StagePoint");
        stagePointGo.transform.position = new Vector3(12f, 3f, 0f);

        try
        {
            npcGo.transform.position = new Vector3(1f, 2f, 0f);
            npc.defaultVisible = true;
            npc.placements.Add(new StagePlacement
            {
                conditions = new System.Collections.Generic.List<FlagCondition>
                {
                    new FlagCondition
                    {
                        flagType = WorldFlagType.Interacted,
                        mustExist = true,
                        interactable = moveInt
                    }
                },
                visible = true,
                targetPoint = stagePointGo.transform
            });
            npc.placements.Add(new StagePlacement
            {
                conditions = new System.Collections.Generic.List<FlagCondition>
                {
                    new FlagCondition
                    {
                        flagType = WorldFlagType.Interacted,
                        mustExist = true,
                        interactable = hideInt
                    }
                },
                visible = false
            });

            InvokeLifecycle(npc, "Awake");
            InvokeLifecycle(npc, "OnEnable");
            npc.RefreshStage();

            Assert.IsTrue(spriteRenderer.enabled);
            Assert.IsTrue(collider.enabled);
            Assert.AreEqual(new Vector3(1f, 2f, 0f), npcGo.transform.position);

            interactableRegistry.MarkInteracted(moveInt);
            Assert.IsTrue(spriteRenderer.enabled);
            Assert.IsTrue(collider.enabled);
            Assert.AreEqual(new Vector3(12f, 3f, 0f), npcGo.transform.position);

            // 对话期间不瞬移
            var isTalkingField = typeof(NPCInteractable).GetField(
                "isTalking",
                System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
            isTalkingField.SetValue(npc, true);
            interactableRegistry.MarkInteracted(hideInt);
            Assert.IsTrue(spriteRenderer.enabled);
            Assert.AreEqual(new Vector3(12f, 3f, 0f), npcGo.transform.position);

            isTalkingField.SetValue(npc, false);
            npc.RefreshStage();
            Assert.IsFalse(spriteRenderer.enabled);
            Assert.IsFalse(collider.enabled);
        }
        finally
        {
            InvokeLifecycle(npc, "OnDisable");
            Object.DestroyImmediate(stagePointGo);
            Object.DestroyImmediate(moveInt);
            Object.DestroyImmediate(hideInt);
        }
    }

    [Test]
    public void DialogueTrigger_SilentMode_MarksInteractable()
    {
        var exitInt = CreateGuidAsset<InteractableDefinition>("guid-int-silent");
        var triggerGo = new GameObject("TestTrigger");
        var trigger = triggerGo.AddComponent<DialogueTrigger>();

        try
        {
            trigger.selfInteractable = exitInt;
            trigger.inkJSON = null;

            Assert.IsTrue(trigger.TryTrigger());
            Assert.IsTrue(worldState.HasInteractedFlag(exitInt));
            Assert.IsFalse(trigger.TryTrigger()); // triggerOnce = true
        }
        finally
        {
            Object.DestroyImmediate(triggerGo);
            Object.DestroyImmediate(exitInt);
        }
    }

    [Test]
    public void TaskCompletion_SetsMapFlagKey_AndDisablesMapObstacle()
    {
        var task = CreateGuidAsset<TaskDefinition>("guid-task-case2");
        task.changesMap = true;
        task.mapFlagKey = "WindworksPathUnlocked";

        var wallGo = new GameObject("TestWall");
        var obstacle = wallGo.AddComponent<MapObstacle>();
        typeof(MapObstacle)
            .GetField("targetFlagKey", BindingFlags.NonPublic | BindingFlags.Instance)
            .SetValue(obstacle, "WindworksPathUnlocked");

        try
        {
            InvokeLifecycle(obstacle, "OnEnable");
            obstacle.Refresh();
            Assert.IsTrue(wallGo.activeSelf);

            taskManager.AcceptTask(task);
            Assert.IsTrue(wallGo.activeSelf);

            taskManager.CompleteTask(task);
            Assert.IsTrue(worldState.HasFlag("WindworksPathUnlocked"));
            Assert.IsFalse(wallGo.activeSelf);
        }
        finally
        {
            InvokeLifecycle(obstacle, "OnDisable");
            Object.DestroyImmediate(wallGo);
            Object.DestroyImmediate(task);
        }
    }

    [Test]
    public void TextHighlightUtil_FormatsMarkdownAndTags()
    {
        var color = new Color(1f, 0.8f, 0.2f);
        string formatted = TextHighlightUtil.Format("Go to ==Outpost 6== and check <hl>RBR</hl>.", color);
        Assert.AreEqual("Go to <color=#FFCC33><b>Outpost 6</b></color> and check <color=#FFCC33><b>RBR</b></color>.", formatted);
    }

    private static T CreateGuidAsset<T>(string guid) where T : ScriptableGuidObject
    {
        var asset = ScriptableObject.CreateInstance<T>();
        typeof(ScriptableGuidObject)
            .GetField("id", BindingFlags.NonPublic | BindingFlags.Instance)
            .SetValue(asset, guid);
        return asset;
    }

    private static void InvokeLifecycle(object target, string methodName)
        => InvokeMethod(target, methodName);

    private static void InvokeMethod(object target, string methodName, params object[] args)
    {
        var method = target.GetType().GetMethod(methodName, BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance);
        method?.Invoke(target, args);
    }
}

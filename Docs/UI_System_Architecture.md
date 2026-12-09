# UI 系统架构与运作原理详解

本文档梳理项目中所有活跃 UI 模块（`Assets/Script/UI/`、`Assets/Prefabs/UI/`、`Assets/Scenes/mapWithNewSystem.unity`）的层级结构、事件流转、输入锁定、Note 笔记分类切换机制、以及手机/平板触控系统的实现原理。

---

## 1. 整体架构与分层总览

### 1.1 四层 Canvas 结构与渲染顺序

在 `Assets/Scenes/mapWithNewSystem.unity` 中，所有 UI 均采用 `RenderMode.ScreenSpaceOverlay` 与 `CanvasScaler`（`ScaleWithScreenSize`，参考分辨率 `1920x1080`，`matchWidthOrHeight = 0.5`），按 `sortingOrder` 从低到高叠加：

| Canvas 名称 | 对应 Prefab | Sorting Order | 核心脚本 | 职责 |
| :--- | :--- | :---: | :--- | :--- |
| `MobileControlsCanvas` | `Assets/Prefabs/UI/MobileControlsCanvas.prefab` | `5` | `MobileControlsUI`、`WorldTouchInteract`、`SafeAreaFitter`、`OnScreenStick` | 虚拟摇杆、交互按钮、Task/Note 入口按钮、安全区适配、世界物体点触 |
| `Dialogue` | `Assets/Prefabs/UI/DialogueUICanvas.prefab` | `10` | `DialogueUI` | 对话文本框、打字机效果、分支选项、全屏点击推进 |
| `TaskUICanvas` | `Assets/Prefabs/UI/TaskUICanvas.prefab` | `20` | `TaskUI`、`ScrollToSelected` | 已接取任务列表与任务详情 |
| `NoteUICanvas` | `Assets/Prefabs/UI/NoteUICanvas.prefab` | `20` | `NoteUI`、`SafeAreaFitter` | 分章双栏侦探笔记本（Phenomenon / Medical）与自适应插图 |

### 1.2 全局输入底座（EventSystem + Input System）

- 场景 `EventSystem` 挂载 `InputSystemUIInputModule`（由 `MobileControlsSetupTools` 将旧的 `StandaloneInputModule` 升级替换并绑定 `Assets/PlayerController.inputactions` 中的 `UI` ActionMap）。
- `Assets/PlayerController.inputactions` 定义了两套 ActionMap：
  - **`Player`**：
    - `Move`（Value / Vector2）：`<Gamepad>/leftStick`、`WASD`、方向键、`<Joystick>/stick`
    - `Jump`（Button）：`<Keyboard>/space`
    - `Interact`（Button）：`<Keyboard>/e`
    - `TaskUI`（Button）：`<Keyboard>/j`
    - `NoteUI`（Button）：`<Keyboard>/t`
  - **`UI`**：`Navigate`、`Submit`、`Cancel`、`Point`（鼠标/触控位置）、`Click`（鼠标左键/触屏按压/空格）、`ScrollWheel` 等。

### 1.3 总控 `UIController` 与输入锁 `SpeakerInputLock`

```
[键盘 J / T] 或 [MobileControlsUI TaskButton / NoteButton] 或 [Ink tag #action: open_notebook]
        │
        ▼
   UIController (挂在 Player 上，Scene 中绑定了 taskUI / noteUI / notebookOpenedInteractable)
        │
        ├── OpenTask() ──► taskUI.SetVisible(true) ──► 关闭 noteUI
        ├── OpenNote() ──► 标记 Int_NotebookOpened ──► noteUI.SetVisible(true) ──► 关闭 taskUI
        └── CloseAll() ──► 关闭两者
                │
                ▼ (TaskUI / NoteUI 的 SetVisible 结尾触发)
        GameEvents.RaiseUIVisibilityChanged()
                │
                ▼
        UIController.UpdateUILockState()
                │
                ▼
        SpeakerInputLock.Lock() / Unlock()  ◄──►  DialogueRunner.RunRoutine() 也会成对调用
                │ (引用计数 lockCount: 0 ↔ 1)
                ├── PlayerController2D.playeractive = !IsLocked
                └── SpeakerInputLock.OnLockChanged?.Invoke(IsLocked)
                        ├── MobileControlsUI：隐藏/显示摇杆与 HUD 按钮，复位摇杆坐标
                        ├── NoteUI：刷新旧 HudButton 可见性
                        ├── PlayerInteraction：IsLocked 时跳过 PerformInteract()
                        ├── WorldTouchInteract：IsLocked 时跳过世界点触检测
                        └── ConditionDialogueTrigger：等待 !IsLocked 后再播放后续触发对话
```

- **切面板防断锁细节**：`UIController.OpenTask()` 与 `OpenNote()` 均采取“**先开新界面、再关旧界面**”的顺序。因为 `SetVisible` 会立刻触发 `UIVisibilityChanged`，先开新界面可保证 `(taskUI.IsVisible || IsNoteOpen)` 在切换瞬间始终为 `true`，不会发生锁计数归零再加一导致的瞬时解锁。
- **引用计数机制**：`SpeakerInputLock` 使用 `lockCount` 计数，允许“对话期间”和“面板打开期间”独立加锁解锁而不互相覆盖。

---

## 2. 侦探笔记本（NoteUI）与“点击 Medical 更换列表”的原理

### 2.1 数据层：笔记定义与条件解锁

1. **资产结构 `NoteDefinition`（`Assets/Script/Data/NoteDefinition.cs`）**：
   - `chapter`：所属章节（整数，从 `1` 开始）。
   - `isMilestone`：是否为阶段性推演总结（为 `true` 时在列表中置顶并加 `* ` 前缀）。
   - `category`（`NoteCategory` 枚举）：
     - `NoteCategory.Phenomenon = 0`（游戏内观察到的表面现象/线索）
     - `NoteCategory.RealKnowledge = 1`（背后的真实医学/科学知识）
   - `title`、`content`、`illustration`（可选 `Sprite`）、`caption`（可选图注）、`conditions`（`List<NoteCondition>`）。
   - 所有笔记注册在 `Assets/GameData/GameDatabase.asset` 的 `notes` 列表中。例如 `Assets/GameData/Notes/Note_Leukostasis.asset` 的 `category` 为 `1`（`RealKnowledge`）、`isMilestone: 1`，条件为 `Cond_Case2_Completed`（`Task_Case2_NewInTown` 达到 `Completed` 状态）。

2. **解锁管线 `NotebookSystem`（`Assets/Script/Core/NoteBookSystem.cs`，挂在 `GameRoot` 上）**：
   - 内部维护 `HashSet<NoteDefinition> unlocked`。
   - 当任务完成/刷新或物品变动时（`TaskManager.CompleteTask`、`TaskManager.RefreshAllTasks`、`Inventory.RemoveItem`），调用 `NotebookSystem.RefreshAllNotes()` 遍历 `GameRoot.Instance.database.notes`。
   - 满足所有 `NoteCondition`（`ItemHeldCondition`、`InteractedCondition`、`TaskStateCondition`、`NotesUnlockedCondition`）且尚未解锁的笔记会加入 `unlocked`，并触发 `GameEvents.RaiseNoteUnlocked(note)`。

### 2.2 为什么点击 `Medical` 可以更换列表

#### 1) Prefab 中按钮名称与文案的对应关系
在 `Assets/Prefabs/UI/NoteUICanvas.prefab` 的 `CategoryTabs` 节点下有两个标签页按钮：
- `Tab_Phenomenon`：子物体 `Label` 文本为 **`Phenomenon`**，引用赋给 `NoteUI.tabPhenomenon`，其子物体 `ActiveIndicator`（黄色底部高亮条）赋给 `NoteUI.tabPhenomenonActive`。
- `Tab_RealKnowledge`：子物体 `Label` 文本为 **`Medical`**，引用赋给 `NoteUI.tabRealKnowledge`，其子物体 `ActiveIndicator` 赋给 `NoteUI.tabRealKnowledgeActive`。

因此，界面上的 **`Medical` 按钮在代码里就是 `tabRealKnowledge`**，对应数据枚举 `NoteCategory.RealKnowledge`（`1`）。

#### 2) 按钮事件绑定方式
`Tab_Phenomenon` 与 `Tab_RealKnowledge` 在 Prefab Inspector 的 `m_OnClick.m_PersistentCalls` 中均为空列表；事件是在运行时由 `NoteUI.Awake()` 动态注册的：
```csharp
tabPhenomenon.onClick.AddListener(() => SwitchCategory(NoteCategory.Phenomenon));
tabRealKnowledge.onClick.AddListener(() => SwitchCategory(NoteCategory.RealKnowledge));
```
同时 `NoteUI.Update()` 监听键盘快捷键：`Q` 切 `Phenomenon`、`E` 切 `RealKnowledge`、`A` 上一章、`D` 下一章。

#### 3) 点击 `Medical` 后的完整执行链
1. 用户点击 `Medical` 按钮，`InputSystemUIInputModule` 派发点击事件触发 `Tab_RealKnowledge` 的 `Button.onClick`。
2. 回调执行 `SwitchCategory(NoteCategory.RealKnowledge)`。
3. 若当前 `currentCategory != NoteCategory.RealKnowledge`，将 `currentCategory` 改为 `NoteCategory.RealKnowledge` 并调用 `Refresh()`。
4. `Refresh()` 执行以下步骤完成列表与界面更换：
   - **`UpdateHeaderAndTabs()`**：
     - 更新 `chapterLabel` 为 `Chapter {currentChapter}`；
     - 向 `NotebookSystem.Instance.GetUnlockedChapters()` 获取已解锁章节列表（无解锁时保底返回 `[1]`），控制 `prevChapterButton.interactable` 和 `nextChapterButton.interactable`；
     - 切换页签指示器：`tabPhenomenonActive.SetActive(false)`、`tabRealKnowledgeActive.SetActive(true)`。
   - **`ClearButtons()`**：销毁 `spawnedButtons` 中之前生成的所有按钮实例并清空列表。
   - **查询新列表**：调用 `NotebookSystem.Instance.GetUnlockedNotes(NoteCategory.RealKnowledge, currentChapter)`：
     - 从 `unlocked` 集合筛选出 `note.category == RealKnowledge && note.chapter == currentChapter` 的条目；
     - 排序：`isMilestone == true` 的笔记排在最前，同级按标题字典序排序。
   - **空列表分支 / 填充列表分支**：
     - 若数量为 `0`：显示 `EmptyStateTip`（`"No entries recorded in this chapter yet..."`），调用 `ShowDetails(null)` 清空右侧面板。
     - 若数量 > `0`：隐藏 `EmptyStateTip`，为每条笔记在 `noteListContent`（`LeftListPanel/Viewport/Content`，带 `VerticalLayoutGroup` 和 `ContentSizeFitter`）下实例化 `NoteButton.prefab`；若 `isMilestone` 则标题加 `* ` 前缀；用 `BindSelection` 同时绑定 `SelectableNotifyRelay.onSelected` 和 `button.onClick` 到 `ShowDetails(note)`。
   - **默认选中第一项**：调用 `EventSystem.current?.SetSelectedGameObject(spawnedButtons[0].gameObject)` 并立即调用 `ShowDetails(notes[0])` 刷新右侧详情。
5. `ShowDetails(note)` 渲染右侧详情：
   - `noteTitle` 与 `contentText` 经过 `TextHighlightUtil.Format(text, highlightColor)`，把 `==关键字==`、`<hl>关键字</hl>`、`<hl color=...>关键字</hl>` 转成 TMP 富文本颜色加粗标签；
   - `categoryBadge` 根据 `note.category` 显示 `[Phenomenon]` 或 `[Medical Knowledge]`；
   - `milestoneBadge` 根据 `note.isMilestone` 显隐；
   - `imageContainer` 自适应折叠：`note.illustration != null` 时激活并填充 `illustrationImage` 与 `captionText`，为 `null` 时整个容器 `SetActive(false)` 折叠隐藏。

### 2.3 关键组件：`SelectableNotifyRelay` 为什么不用 `EventTrigger`
`NoteUI` 与 `TaskUI` 的列表按钮都放在 `ScrollRect` 里。如果直接在按钮上添加 `EventTrigger` 监听 `Select`，`EventTrigger` 会接管指针拖拽接口，导致移动端手指在列表按钮上滑动时事件被吞噬、`ScrollRect` 无法滚动。因此项目专门实现了 `SelectableNotifyRelay`（仅实现 `ISelectHandler`），只响应选中事件而不拦截拖拽事件：
- 触屏/鼠标点击按钮 → `Button.onClick` + `OnSelect` 刷新详情；
- 键盘/手柄上下键切换焦点 → `OnSelect` 立即刷新右侧详情；
- 触屏在列表上滑动 → 正常穿透给外层 `ScrollRect` 滚动。

---

## 3. 任务界面（TaskUI）运作原理

- **挂载位置与结构**：`Assets/Prefabs/UI/TaskUICanvas.prefab`，`TaskPanel` 居中尺寸 `1720x880`，包含左侧 `TaskScroll`（`ScrollRect` + `ScrollToSelected`）、右侧标题/目标/描述文本、右上角 `CloseButton`。
- **事件驱动刷新**：
  - `OnEnable` 订阅 `GameEvents.TaskAccepted` 与 `GameEvents.TaskCompleted`。
  - `Refresh()` 调用 `TaskManager.Instance.GetTasksByState(TaskState.Accepted)` 获取所有进行中任务，并与 `lastDisplayTask` 按 `Id` 排序对比；若集合未变则直接 `return`，避免重复重建按钮。
  - 若有变化则销毁旧 `rows`，实例化 `TaskButton.prefab` 到 `taskContent`，绑定 `SelectableNotifyRelay` + `onClick` -> `ShowDetails(task)`，默认选中首项。
- **`ScrollToSelected` 自动跟随**：
  - 挂在 `TaskScroll` 上，在 `LateUpdate()` 监测 `EventSystem.current.currentSelectedGameObject` 变化。
  - 当选中目标属于 `scrollRect.content` 且其 `Bounds` 超出 `viewport.rect` 上下边界时，停止惯性滑动并直接调整 `content.anchoredPosition.y`，确保键盘/手柄导航时选中按钮始终可见。
- **任务状态流转来源**：
  1. Ink 对话结算：`InkDialogueHelper.Play()` 在对话前用 `InkStateBinder.Write(story, selectedTask)` 注入 `task_id/task_state/has_required_items/has_required_objects`；对话结束用 `InkStateBinder.ReadTaskState(story)` 读回 `task_state`，驱动 `TaskManager.AcceptTask()` 或 `CompleteTask()`。
  2. 物品与交互自动完成：`Inventory.AddItem()` 与 `InteractableRegistry.MarkInteracted()` 都会调用 `TaskManager.RefreshAllTasks()`，检查所有 `Accepted` 任务是否满足 `requiredItems` 与 `requiredInteractables`，满足即自动完成并刷新笔记。

---

## 4. 对话界面（DialogueUI）运作原理

- **调用链**：`NPCInteractable` / `DialogueTrigger` / `ConditionDialogueTrigger` → `InkDialogueHelper.Play()` → `DialogueRunner.Instance.Run(story, onEnd)` → 协程逐句驱动 `DialogueUI.ShowLine()` 与 `DialogueUI.ShowChoices()`。
- **标签解析**：
  - `# speaker: 名字` → `DialogueUI.ExtractSpeaker()` 提取并写入 `speakerText`。
  - `# highlight` / `# important` → `DialogueUI.IsLineHighlighted()` 整行包一层 `<color=#HEX><b>...</b></color>`。
  - 行内 `==文本==` / `<hl>` → `TextHighlightUtil.Format()` 局部高亮。
  - `# action: show_notebook_button` / `# action: open_notebook` → `DialogueRunner.CollectActionTags()` 收集，等整段对话结束且 `SpeakerInputLock.Unlock()` 后在 `ExecuteEndActions()` 统一执行。
- **打字机与推进逻辑**：
  1. 设置 `contentText.maxVisibleCharacters = 0`，`yield return null` 等待 1 帧让 TMP 生成网格并更新 `contentText.textInfo.characterCount`。
  2. 在 `shown < total` 循环中按 `charInterval`（默认 `0.03s`）递增 `maxVisibleCharacters`。若玩家此时触发推进请求，立刻令 `shown = total` 并复位 `advanceRequested = false`（只补全当句、不直接跳过）。
  3. 当 `waitForClick == true`（后面没有紧跟选项时），显示 `continueIndicator`，等待下一次 `advanceRequested == true`。
  4. 若后面紧跟选项（`!story.canContinue && story.currentChoices.Count > 0`），`DialogueRunner` 传入 `waitForClick = false`，直接进入 `ShowChoices()` 在 `ChoiceRoot` 下实例化 `Choice.prefab` 按钮等待玩家点击。
- **双端输入防冲突设计**：
  - **全屏轻触推进**：`DialoguePanel` 第一个子节点是 `TapAdvanceOverlay`（`4000x4000` 透明 `Image` + `Button`，绑定 `tapAdvanceButton` -> `RequestAdvance()`）。由于它是第一个子节点，渲染和射线层级位于 `ChoiceRoot` 之后（下层），不会遮挡选项按钮。
  - **过滤指针重复触发**：`clickCatcher`（`InputActionReference`）在 `OnClickCatcher` 中明确判断 `if (context.control?.device is UnityEngine.InputSystem.Pointer) return;`——鼠标和触屏推进全部走 `TapAdvanceOverlay` 按钮，`clickCatcher` 只响应键盘/手柄按键，避免点一次触发两次。
  - **选项期间保护**：`RequestAdvance()` 检查 `if (panel == null || !panel.activeInHierarchy || choiceContainer.activeSelf) return;`，确保选项弹出时点空白处不会触发推进。

---

## 5. 手机 / 平板触控系统（Mobile Controls）运作原理

由 `Assets/Script/Editor/MobileControlsSetupTools.cs`（菜单 `Game/Mobile/Apply Mobile UI Setup`）装配到 `MobileControlsCanvas.prefab` 与 `mapWithNewSystem.unity`，由五个核心部分协同实现：

### 5.1 左下角动态虚拟摇杆（如何控制人物移动）

1. **Prefab 层级与锚点约束**：
   - `GameplayControlsRoot` → `JoystickOrigin`（左下角锚点 `(0,0)`，中心轴心 `pivot=(0.5, 0.5)`，偏移 `(220, 220)`，热区 `360x360`）
     - `JoystickZoneHint`：半透明底圈（`raycastTarget = false`，仅作视觉提示）
     - `VirtualStick`：摇杆圆钮（`anchorMin/Max=(0.5, 0.5)`，`pivot=(0.5, 0.5)`，尺寸 `120x120`，`raycastTarget = true`）
   - 必需满足父节点 `pivot=(0.5, 0.5)` 与子节点中心锚定 `(0.5, 0.5)`，因为 Unity 原生 `OnScreenStick` 会把父节点中心作为原点 `(0,0)` 写入摇杆的 `anchoredPosition`。
2. **Input System 设备模拟机制**：
   - `VirtualStick` 上挂载 Unity Input System 原生组件 `OnScreenStick`：
     - `m_ControlPath = "<Gamepad>/leftStick"`
     - `m_Behaviour = OnScreenStick.Behaviour.ExactPositionWithDynamicOrigin`（枚举值 `2`，手指按下点作为动态圆心，允许动态原点跟随范围 `m_DynamicOriginRange = 220`，摇杆推杆半径 `m_MovementRange = 90`）
     - `m_UseIsolatedInputActions = false`
   - 玩家在屏幕上按住并拖动 `VirtualStick` 时，`OnScreenStick` 接收 UI 指针事件，计算归一化二维偏移量，并向 Input System 注入虚拟 `<Gamepad>/leftStick` 信号。
   - 在 `Assets/PlayerController.inputactions` 中，`Player/Move` 绑定了 `<Gamepad>/leftStick` 与键盘 `WASD/方向键`；`Player.prefab` 上的移动组件 `PlayerController2D` 读取 `moveAction`（即 `Player/Move`）。因此无需修改任何移动代码，虚拟摇杆即可直接驱动角色移动。

### 5.2 安全区适配（`SafeAreaFitter`）
- `MobileControlsCanvas/SafeArea` 与 `NoteUICanvas/HudSafeArea` 挂载了 `SafeAreaFitter`。
- 在 `Awake()`、`OnEnable()` 以及 `Update()`（检测到 `Screen.safeArea` 或 `Screen.width/height` 改变时）运行 `ApplySafeArea()`，把 `Screen.safeArea` 的像素坐标除以屏幕宽高转换成归一化 `anchorMin` / `anchorMax`（同时 `offsetMin/Max = Vector2.zero`），确保按钮与摇杆不会被异形屏刘海、圆角和底部手势条裁切。

### 5.3 HUD 按钮与状态锁联动（`MobileControlsUI`）
- **交互按钮（`InteractButton`）**：
  - 默认隐藏；`OnEnable` 订阅 `PlayerInteraction.OnTargetChanged`。
  - `PlayerInteraction.Update()` 每帧用 `Physics2D.BoxCastAll` 在面朝方向探测 `interactableLayer`；当 `currentTarget` 发生变化时触发 `OnTargetChanged`，`MobileControlsUI` 更新 `hasTarget` 并显示/隐藏右下角 `InteractButton`。
  - 点击 `InteractButton` 调用 `PlayerInteraction.Instance?.PerformInteract()`，效果等同按键盘 `E`。
- **功能面板入口（`TaskButton` / `NoteButton`）**：
  - 位于安全区右上角，点击分别调用 `UIController.Instance?.ToggleTaskUI()` 与 `ToggleNoteUI()`，效果等同按键盘 `J` / `T`。
  - 注：`MobileControlsSetupTools` 会将 `NoteUICanvas` 内旧的 `NotebookHudButton` 设为失活并清空 `NoteUI.hudButton`，把笔记本入口统一收归到 `MobileControlsCanvas` 右上角。
- **锁定隐藏与摇杆防卡死**：
  - `Awake()` 缓存 `VirtualStick` 的初始坐标 `stickRestPos`。
  - 订阅 `SpeakerInputLock.OnLockChanged(bool locked)`：当系统进入对话或打开弹窗（`locked == true`）时，强制把 `stickRect.anchoredPosition` 重置回 `stickRestPos`（防止锁定瞬间正在拖摇杆导致解锁后摇杆残留偏移），并隐藏 `GameplayControlsRoot`、`TaskButton`、`NoteButton`；解锁时恢复显示并重新同步 `PlayerInteraction.Instance.CurrentTarget`。

### 5.4 直接点击世界可交互物体（`WorldTouchInteract`）
- 挂载在 `MobileControlsCanvas` 根节点，允许玩家在移动过程中直接用手指点击画面里的 NPC 或线索：
  1. `Update()` 首先检查 `if (SpeakerInputLock.IsLocked || PlayerInteraction.Instance == null) return;`。
  2. 若存在触屏（`Touchscreen.current != null`），遍历所有当前触摸点 `touches`，筛选 `touch.press.wasPressedThisFrame`。
  3. 对每个新按下的手指，调用 `EventSystem.current.IsPointerOverGameObject(touchId)`：如果点在 UI 控件（如正在拖动的摇杆、右上角按钮）上则跳过该手指，从而支持**左手拖摇杆 + 右手点世界物体**的多指并发操作。
  4. 若无触屏输入，则回退检测鼠标左键点击（`Mouse.current.leftButton.wasPressedThisFrame` 且未悬停在 UI 上）。
  5. `TryInteractAtScreenPosition()` 用 `Camera.main.ScreenToWorldPoint` 转换世界坐标，执行 `Physics2D.OverlapPointAll(worldPoint, player.InteractableLayer)`，忽略玩家自身碰撞体，取出 `InteractableObject` 并调用 `player.IsWithinReach(col, interactable)`（判定为当前探测目标，或碰撞体最近点到玩家距离 `<= castDistance + Mathf.Max(boxSize.x, boxSize.y) * 0.5f`），在交互距离内直接触发 `interactable.Interact()`。

### 5.5 编辑器一键装配工具（`MobileControlsSetupTools`）
运行菜单 `Game/Mobile/Apply Mobile UI Setup` 时自动完成以下配置：
1. 生成或更新 `Assets/Prefabs/UI/MobileControlsCanvas.prefab`。
2. 统一 `MobileControlsCanvas`（order 5）、`DialogueUICanvas`（order 10）、`TaskUICanvas`（order 20）、`NoteUICanvas`（order 20）为 `ScreenSpaceOverlay` 与 `1920x1080` 自适应缩放。
3. 为 `NoteUICanvas` 禁用旧 `NotebookHudButton`、放大关闭按钮至 `76x76`、更新底部触控提示文案。
4. 为 `TaskUICanvas` 居中 `TaskPanel`、创建/绑定右上角 `CloseButton`（`76x76`）、清除占位文字。
5. 为 `DialogueUICanvas` 添加全屏 `TapAdvanceOverlay` 并绑定至 `tapAdvanceButton`，放大 `Choice.prefab` 至 `580x82`。
6. 打开 `Assets/Scenes/mapWithNewSystem.unity`，把 `EventSystem` 的模块升级为 `InputSystemUIInputModule` 并绑定 `PlayerController.inputactions`，重建场景中的 `MobileControlsCanvas` 实例。

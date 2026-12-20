# AistalT GO — Bug 修复全量分类、原版 Demo 对比与原作者 Agent 上游移植方案

本文档系统整理了 **AistalT GO**（基于《幼神 / Infant God》Demo）开发与实机测试过程中定位并修复的全部缺陷、系统级体验优化，以及面向原作者与其开发 Agent 的**本体源码直接移植指南**。

---

## 一、已修复 Bug 分类总览

### 1. 启动性能与场景过渡（Startup & Boot）

| 编号 | 症状与触发条件 | 原版 Demo 根因 | AistalT GO 修复方案 | 源码定位 |
|---|---|---|---|---|
| **BOOT-01** | 播放完作者 Logo 动画后出现约 **3~4 秒空白加载等待** | ① `BootstrapManager.InitializeAudioSystem` 轮询 FMOD 固定超时 `3.0s`（实机始终超时后仍正常创建音频管理器）；② `PreloadEssentialAssets` 结束后仍有 `0.5s` 死等；③ `InitializeGame` 在全部初始化（耗时 ~3.7s）完成后才开始执行 `WaitForSeconds(5.3f)`，未扣除已经播放的 Logo 时长，导致 Logo 播完后空等 3~4s | 在插件 `OnLoad` 阶段即并发启动 `YarnProjectAddressablesCache.PreloadAsync`、后台线程解析图谱与皮肤 PNG 预读；将 FMOD 等待上限收敛至 `0.25s`、移除 `0.5s` 死等；在 `InitializeGame` 扣除已耗时 `elapsed`，Logo 结束即无缝进入主菜单，并在 Logo 期间预热 `FGUIFontBootstrap` | `src/Plugin/StartupPreloader.cs`、`src/Plugin/StoryTreeModels.cs`、`src/Plugin/StoryTreeRuntime.cs` |

### 2. 显示、多屏与切屏焦点管理（Display & Focus）

| 编号 | 症状与触发条件 | 原版 Demo 根因 | AistalT GO 修复方案 | 源码定位 |
|---|---|---|---|---|
| **DISP-01** | 多显示器环境下游戏误启动在副屏，或被错误拉伸成带标题栏的最大化窗口 | Unity `UnitySelectMonitor` 缓存偏移或窗口移动时错误触发 `SWP_FRAMECHANGED` 导致退出全屏 | 启动及 `DisplaySettingsManager.ApplySavedSettings` 后按 Windows 主屏句柄对齐 `DisplayInfo` 并调用原生非窗口化全屏逻辑 | `src/Plugin/PrimaryDisplayAligner.cs` |
| **DISP-02** | 全屏下切屏（`Alt+Tab` 或点击副屏）直接导致游戏最小化；且后台持续满帧渲染占资源 | `DisplaySettingsManager.ApplyFullscreen` 使用 Windows D3D11 独占全屏 `FullScreenMode.ExclusiveFullScreen`（系统规定失焦必最小化），且缺少失焦冻结与渲染节流 | 将 `ExclusiveFullScreen` 统一映射为无边框全屏 `FullScreenWindow`（画面一致、切屏原地驻留、OBS 捕获不黑屏）；在常驻 `AlignRunner.OnApplicationFocus(false)` 中冻结 `Time.timeScale = 0`、挂起循环（`Application.runInBackground = false` + `OnDemandRendering.renderFrameInterval = 60` + `targetFrameRate = 1`），切回焦点或卸载时无损恢复 | `src/Plugin/PrimaryDisplayAligner.cs`、`src/Plugin/PersonaRenamerPlugin.cs` |

### 3. 存读档稳定性、资产引用与商店/服装状态（Save/Load & Asset Integrity）

| 编号 | 症状与触发条件 | 原版 Demo 根因 | AistalT GO 修复方案 | 源码定位 |
|---|---|---|---|---|
| **ASSET-01** | 瑠夏等角色立绘偶现黑底、部分 CG / 过场 / 装饰背景 / 硬件定义丢失或报错 | `SODefines` JSON 覆盖加载时将部分 ScriptableObject 中的 Unity Prefab / Sprite 引用（`backgroundPrefab`、`targetSpinePrefab`、CG、CutScene、Hardware、Goods）置空为 `null` | Hook `DecorationManager.RebuildCatalog`、`CharacterAnimationManager.InitializeLookups`、`CharacterDefinitionRegistry.EnsureLoaded`、`CGDefinitionRegistry.EnsureLoaded`、`CutSceneManager.LoadDefinitions`、`HardwareManager.RebuildDefinitionCache`、`GoodsManager.LoadAllGoods`，缓存并回填原版资源引用 | `src/Plugin/SaveLoadStabilityFix.cs` |
| **ASSET-02** | 商店专辑右下角封面不显示；购买专辑后音乐 App 中仍未解锁 | `Song` JSON 覆盖清除了 `Song.image` / `Song.album` 元数据，导致封面空引用且 `UnlockAlbum` 无法匹配曲目 | Hook `SongManager.LoadAllSongs` / `ReloadModSongs` 回填 `image`/`album`；Hook `UnlockAlbum` 与 `SongManager.LoadSaveData` / `GoodsManager.LoadSaveData` 按已购商品元数据对账补发专辑解锁 | `src/Plugin/SaveLoadStabilityFix.cs` |
| **ASSET-03** | 部分存档读档后服装（Skin）属性描述/特效叠加显示（新旧两套衣服 Buff 同时存在） | 装备切换或 `LoadSaveData` 后未清理同槽位互斥的旧 `Decoration` 特效 | Hook `DecorationManager.Equip`/`Unequip`/`LoadSaveData`/`SyncActiveDecorationSpecialEffects`、`SpecialEffectManager.LoadSaveData` 及 `ManagerWindowController.RefreshDecorationBuffList`，强制执行同类型装饰特效互斥清理 | `src/Plugin/SaveLoadStabilityFix.cs` |
| **SAVE-01** | 主菜单切换语言或反复进出读档时出现已销毁 FairyGUI 节点空引用异常、事件重复注册或界面错位 | `FGUIMainMenuController` 重建 UI 前未注销 `SaveSystemUI` 与 Settings 静态事件，`OnSlotsDataUpdated` / `ApplyPublishedMainNewsImageToSlot` 回调打到已释放 `GObject` | Hook `SetupEventListeners`/`ReloadUI` 清理残留委托；对 `OnSlotsDataUpdated`/`ApplyPublishedMainNewsImageToSlot` 增加存活守卫与异常兜底；在 `DestroyAllActiveUI`/`RecreateMainMenuUI` 期间保全桌面状态 | `src/Plugin/SaveLoadStabilityFix.cs` |

### 4. 脚本流程、动作状态与对话软锁（Script & Gameplay Flow）

| 编号 | 症状与触发条件 | 原版 Demo 根因 | AistalT GO 修复方案 | 源码定位 |
|---|---|---|---|---|
| **FLOW-01** | 直播对话遇到全部条件选项均不满足时界面卡死（软锁，无任何可点击选项） | `LiveStreamOptionManager.ShowNativeOptionsAsync` 未处理 0 可用选项兜底分支 | Prefix Hook `ShowNativeOptionsAsync` 检测无可选条目时自动放行安全兜底选项，并在 `CancelNativeOptionFlow` 清理强制标记 | `src/Plugin/SaveLoadStabilityFix.cs` |
| **FLOW-02** | 卡西迪（Soldier）敬礼剧情中角色动作/状态切换缺失 | Yarn 脚本中的 `Salute` 状态选择器存在拼写/空串别名不一致 | Prefix Hook `CharacterAnimationManager.TryGetCharacterState` 与 `CGDefinitionRegistry.Get/TryGet` 补全状态与 CG 别名映射 | `src/Plugin/SaveLoadStabilityFix.cs` |
| **FLOW-03** | 打开 Mod 浮层后按 `Esc` 误触原生退出弹窗；回放窗按 `Space`/`Enter` 穿透触发底层真实直播推句/发弹幕 | `OSManager.UpdateEscapeShortcut` 与 `LiveStreamSpeakerManager.TryTriggerNextLineByHotKey`/`TrySendDanmakuByEnter` 未感知上层浮窗状态 | Prefix 拦截上述三个方法，浮层打开期间及关闭后 1 帧屏蔽底层热键穿透 | `src/Plugin/StartMenuInjector.cs` |

### 5. 多语言全量本地化、字体与 UI 布局（11-Language Localization & UI）

| 编号 | 症状与触发条件 | 原版 Demo 根因 | AistalT GO 修复方案 | 源码定位 |
|---|---|---|---|---|
| **LOC-01** | 法语 (`fr`) 563 条 I2 词条误粘贴韩文谚文；韩语 (`ko`) 近百条弹幕/简介/FGUI 含下划线拼接与泰/越/土/俄混杂乱码；多语言流程大量台词/任务/设置/存档标签/结算面板残留中文、`Result_Bye` 空项或未清理的 `#line`/`<<if>>` 标记 | 官方 `I2Languages` CSV 导出串列；部分 FairyGUI 静态包与 Yarn 节点未做 11 语言覆盖；`Quest_92` 等任务描述硬编码中文 | Hook `LocalizationManager.GetTranslation`、`BuiltinLocalisedLineProvider.GetLocalizedString`、`StreamerModeService.Filter*`、`QuestDefinition.GetLocalizedDesc`、`TranslationHelper.strings`，将全部 563 条法语串列词条补全为原生法语（不再兜底英文），清理韩语 90+ 条下划线/多语混杂乱码与 FGUI 模板残留，补齐 `Result_Bye`/问号弹幕及漏翻 Yarn 台词，全量 11 语言 270,000+ 字符串验证 `EX=0` | `src/Plugin/LocalizedText.cs`、`src/Plugin/I2CleanupOverrides.cs`、`src/Plugin/I2CleanupOverrides.French.Generated.cs`、`src/Plugin/FguiLocalizationOverrides.cs`、`src/Plugin/YarnLineOverrides*.cs`、`src/Plugin/LocalizationAndLayoutFixer.cs` |
| **LOC-02** | 非中文环境下部分语言（如韩语/俄语/德语/保加利亚语）任务界面图层顺序异常、文本溢出或下划线占位（`진행_중`） | FairyGUI 静态组件尺寸/图层未针对长文本语言自适应，部分翻译带下划线或硬编码中文 | Hook `GComponent.ConstructFromResource` 与 `LanguageManager.SetFairyGUILanguage`，动态修正时钟、任务标签、骰子检定提示、加载文案、结算页与说话人动效过渡布局 | `src/Plugin/LocalizationAndLayoutFixer.cs` |
| **LOC-03** | 自定义人格名称时，中文人格简介（`Empathy_desc` 等）中「高共情/低共情」被误替换为「高this/低this」 | 词典全局替换将人格描述文本纳入了允许替换列表 | 将 `Empathy_desc`/`Tech_desc`/`Troll_desc`/`Kitsch_desc` 移出中文描述替换白名单；仅在初始人格命名标签与真实台词中生效 | `src/Plugin/PersonaNameStore.cs` |
| **LOC-04** | Mod 管理器在英文/日文等非中文界面下，Mod 描述仍固定显示中文 | `ModLoader.GetInstalledMods()` 仅读取静态 `mod.json` 单语字段 | Postfix Hook `ModLoader.GetInstalledMods()`，按当前游戏语言返回 11 语言本地化描述，并在切换语言时即时刷新 `FGUIMainMenuController.RefreshModManagerUI()` | `src/Plugin/PersonaRenamerPlugin.cs`、`src/Plugin/StoryTreeModels.cs` |

### 6. 剧情树、直播回放窗与人格区分（Flowchart & Replay）

| 编号 | 症状与触发条件 | 原版 Demo 根因 / Mod 演进问题 | AistalT GO 实现与修复 | 源码定位 |
|---|---|---|---|---|
| **UI-01** | 强跳节点污染存档、关闭剧情树误退回主页、左下角开始菜单被 `GameExitController` 劫持或遮挡 | 原版无剧情树；直接改 `m_Menu_List` 会命中退出按钮 URL 且受 `m_Mask` 裁切；直接驱动 `GameDialogueManager` 会污染当前存档 | 零侵入 `m_TaskBar` 顶部原生像素倒角扩展帽（精确采样原生色 `#363A40`/`#E8E0BE` 与四角 4px 倒角反色）；独立可复用浮窗 `MishioLive.exe`（完全隔离 `SaveSystem`/`AistaltVariableStorage`/`DialogueLog`），支持 `Space`/`Enter` 步进与再次跳转原地刷新 | `src/Plugin/StartMenuInjector.cs`、`src/Plugin/StoryTreeWindow.cs`、`src/Plugin/StorySceneViewerWindow.cs` |
| **UI-02** | 剧情树回放中爱式塔对外真实发言与四人格内部讨论全部混标为「【爱式塔】」 | 早期解析仅提取 `Speaker:` 前缀，未读取 `#Empathy`/`#Tech`/`#Troll`/`#Kitsch`（及 `#W_*`）元数据标签 | 提取并归一化 5,022 条内部讨论台词的 `PersonaTag`：内部讨论切换为对应**自定义人格 ID + 原生印象色（`#FF8266`/`#6696FF`/`#66FFCC`/`#FF66EA`）+ 初始人格立绘（`A_Empathy`~`A_Kitsch`）**；真实对外发言严格保持「爱式塔」与初始默认立绘 `A_Origin` | `src/Plugin/StorySceneViewerWindow.cs`、`src/Plugin/StoryTreeRuntime.cs` |

---

## 二、原版《幼神 Demo》 vs `AistalT GO` 对比

| 维度 | 原版《幼神 Demo》 | `AistalT GO`（v1.0.4） |
|---|---|---|
| **启动 Logo → 主菜单过渡** | 初始化（含 3s FMOD 超时 + 0.5s 睡眠）后额外空等 5.3s，Logo 播完存在 **~3~4s 空白等待** | 启动帧即并行预加载 Yarn / 图谱 / 贴图字节并预热字体，扣除已耗时，**Logo 结束即进主菜单** |
| **多屏与切屏体验** | 独占全屏下 `Alt+Tab`/点副屏**直接最小化**（OBS 黑屏）；后台仍持续渲染耗电 | 自动使用无边框全屏 `FullScreenWindow` **切屏不最小化**；失焦自动冻结时钟并挂起渲染，后台 CPU/GPU 占用趋近于 0 |
| **资源与商店/换装稳定性** | 存在立绘黑底、读档服装描述叠加、商店专辑缺封面、买后音乐未解锁、部分选项软锁 | 全量回填被 `SODefines` 置空的 Prefab/Sprite/Song/CG 引用；强制服装特效互斥；自动对账专辑解锁；0 选项防软锁 |
| **11 语言本地化完整度** | 法语 563 条韩文串列、韩语近百条下划线与多语混杂乱码；多语言下任务/设置/存档/结算/台词多处残留中文与排版错位 | 11 语言全量母语级补译与清洗（含全部 563 条法语 I2 原生翻译、韩语乱码清洗、Mod UI 与 `language.csv` 全 11 语言适配），270,000+ 字符串全管线零异常 |
| **四人格命名自定义** | 仅固定默认人格名 | 设置界面直接改名并全局同步至台词、选项、脑图、检定、直播回放与静态 UI |
| **剧情总览与分支回放** | 无内置剧情树，重看分支需反复手动 SL | 内置柚子社风格 806 节点剧情树（可拖动小地图、按存档防剧透）+ 不污染存档的可复用双屏 `MishioLive.exe` 回放窗（区分真实发言与四人格内部讨论） |

---

## 三、给原作者及开发 Agent 的上游移植简要方案

本 Mod 采用 Harmony 运行时补丁实现；**作者在 Unity 本体源码中修复时无需引入 Harmony**，直接将对应修复逻辑迁入本体类即可获得更低开销与更高可维护性。

### 推荐移植优先级与目标源码映射

| 优先级 | 模块 | 建议方式 | 本体目标类 / 方法 | 本仓库参考源码 |
|---|---|---|---|---|
| **P0（强烈建议直接合入本体）** | **1. 启动去空等与并行预加载** | 直接修改 `BootstrapManager` | `BootstrapManager.InitializeAudioSystem`（收敛 FMOD 等待或异步初始化）、`PreloadEssentialAssets`（去掉末尾 0.5s 睡眠并前置到 `Start`）、`InitializeGame`（用 `Mathf.Max(0, logoDuration - elapsed)` 替代固定后置 `WaitForSeconds`） | `src/Plugin/StartupPreloader.cs` |
| **P0（强烈建议直接合入本体）** | **2. 切屏不最小化 + 后台冻结降耗** | 直接修改 `DisplaySettingsManager` | `DisplaySettingsManager.ApplyFullscreen`（Windows 优先使用 `FullScreenWindow`，或提供「无边框全屏」为默认全屏实现）+ 新增 `OnApplicationFocus(bool)` 冻结 `Time.timeScale` 与 `OnDemandRendering.renderFrameInterval` / `Application.runInBackground` | `src/Plugin/PrimaryDisplayAligner.cs` |
| **P0（强烈建议直接合入本体）** | **3. SODefines 覆盖导致资源置空、专辑解锁、服装特效叠加与 0 选项软锁** | 修改 JSON 反序列化合并逻辑 + 业务类 | `ModDefineRegistry`（JSON 字段为 `null` 时保留原版 ScriptableObject 引用，不覆盖置空）；`SongManager.UnlockAlbum`/`LoadSaveData`；`DecorationManager.Equip`/`LoadSaveData`（同槽位特效先清理后叠加）；`LiveStreamOptionManager.ShowNativeOptionsAsync`（0 可用选项兜底）；`CharacterAnimationManager.TryGetCharacterState`（修复 `Salute` 状态拼写） | `src/Plugin/SaveLoadStabilityFix.cs` |
| **P0（强烈建议直接合入本体）** | **4. 主菜单切换语言/读档事件泄漏** | 修改控制器生命周期 | `FGUIMainMenuController.OnDestroy`/`ReloadUI` 显式反注册 `SaveSystemUI` 与 Settings 回调，回调内判空 `isDisposed` | `src/Plugin/SaveLoadStabilityFix.cs` |
| **P1（建议合并到资源表）** | **5. 11 语言 I2 CSV / Yarn / FGUI 错漏修复** | 直接导出合并进官方 CSV 与 FGUI 语言包 | 修复法语 CSV 中 563 条误粘韩文词条；合入 `Quest_92`、时钟、骰子检定、加载文案、设置页、结算页与漏翻 Yarn 节点 | `src/Plugin/I2CleanupOverrides.cs`、`src/Plugin/FguiLocalizationOverrides.cs`、`src/Plugin/LocalizedText.cs`、`src/Plugin/YarnLineOverrides*.cs` |
| **P2（按产品规划选配）** | **6. 剧情树、独立直播回放窗、自定义人格名** | 作为官方正式版特色功能或保留为社区 Mod | 复用 `tools/generate_story_graph.py` 自动化构建拓扑图谱；参考 `StorySceneViewerWindow.cs` 的双屏与 `#Empathy/#Tech/#Troll/#Kitsch` 人格印象色分离逻辑 | `tools/generate_story_graph.py`、`src/Plugin/StoryTree*.cs`、`src/Plugin/StorySceneViewerWindow.cs`、`src/Plugin/PersonaNameStore.cs` |

### 移植执行步骤（供 Agent 按步实施）

1. **先合 P0-3（数据层根修）**：修改 `ModDefineRegistry` 在加载 `SODefines` JSON 覆盖时跳过 `null` 资源字段（一次根治黑底立绘、CG/CutScene/Hardware/Goods 缺失、商店专辑封面缺失），再补 `DecorationManager` 同槽位互斥与 `SongManager` 专辑对账。
2. **再合 P0-1 & P0-2（启动与显示层）**：修改 `BootstrapManager` 实现启动帧并发预加载与 Logo 剩余时间扣除；修改 `DisplaySettingsManager` 实现 `FullScreenWindow` 防最小化与失焦冻结节流。
3. **再合 P0-4 & 0 选项防软锁**：在 `FGUIMainMenuController` 清理静态事件并在 `LiveStreamOptionManager` 增加 0 选项兜底。
4. **最后合 P1（本地化数据表）**：用脚本将本仓库 `I2CleanupOverrides.cs`、`FguiLocalizationOverrides.cs`、`YarnLineOverrides.Generated.cs` 反向导回官方 `I2Languages.csv`、FGUI 翻译 XML 与 Yarn StringTable。

---

## 四、AI 交接 JSON（可直接交由作者开发 Agent 执行移植）

```json
{
  "task_name": "port_aistalt_go_fixes_to_infantgod_upstream",
  "goal": "将 AistalT GO Mod (https://github.com/S1ntinel/AistalT-GO) 中经过实机与 11 语言全量验证的 P0 稳定性/性能修复与 P1 本地化补丁无损移植回《幼神 / Infant God》Unity 本体源码，移除对运行时 Harmony Hook 的依赖。",
  "background": "AistalT GO v1.0.4 通过 Harmony 补丁修复了 Demo 版本在启动空白等待、全屏切屏最小化、后台功耗、SODefines 置空资源引用（黑底立绘/商店专辑封面/解锁/服装特效叠加）、主菜单重载空引用、0 选项软锁、Salute 动作别名以及 11 语言 I2/Yarn/FGUI 全量本地化方面的系统性缺陷。",
  "environment": {
    "engine": "Unity 2022.3.46 (Mono/.NET Standard 2.1)",
    "ui_framework": "FairyGUI",
    "dialogue_system": "Yarn Spinner 3 + I2 Localization + Addressables",
    "audio_system": "FMOD Studio",
    "reference_repo": "https://github.com/S1ntinel/AistalT-GO",
    "reference_tag": "v1.0.4"
  },
  "symptoms": [
    "作者 Logo 动画播放完毕后存在约 3~4 秒空白等待（InitializeAudioSystem 3s FMOD 超时 + 0.5s 睡眠 + 未扣除已耗时的 5.3s 后置等待）",
    "Windows 全屏下 Alt+Tab 或多屏切屏导致游戏直接最小化，切后台仍满帧渲染占资源",
    "SODefines JSON 覆盖置空 Unity 资源引用，导致瑠夏等角色立绘黑底、商店专辑封面不显示、购买后音乐未解锁",
    "部分存档读档后新旧服装（Skin）特效描述叠加并存",
    "主菜单切语言或重载 UI 触发已销毁 GObject 空引用与事件重复触发",
    "条件对话分支 0 可选时界面软锁；Soldier 敬礼状态名不匹配",
    "法语 I2 词条约 563 处误粘韩文；11 语言流程存在未翻译中文、任务图层错位与长文案溢出"
  ],
  "likely_root_causes": [
    "BootstrapManager.InitializeGame 在串行等待完 FMOD 3s 超时与预加载后才开始 WaitForSeconds(5.3f)",
    "DisplaySettingsManager.ApplyFullscreen 使用 ExclusiveFullScreen 且无 OnApplicationFocus 冻结节流",
    "ModDefineRegistry 应用 JSON 覆盖时未忽略 null 的 Prefab/Sprite/Album 字段",
    "DecorationManager.Equip/LoadSaveData 未移除同类型互斥旧特效",
    "FGUIMainMenuController 重载前未反注册 SaveSystemUI 与 Settings 静态事件",
    "官方 I2 CSV 导出时法语列混入韩语文本且部分静态 FairyGUI 字符串未入表"
  ],
  "constraints": [
    "移植到本体源码时直接修改原生 C# 类与资源表，禁止引入 0Harmony 依赖",
    "保持现有存档格式与 Mod API 1.5 向后兼容，避免破坏玩家已有存档",
    "启动优化不得截断作者 Logo 动画（须确保 Logo 至少完整播放至设定时长后再切换 MainMenu）",
    "后台冻结在恢复焦点与场景退出时必须无损还原原始 Time.timeScale、vSyncCount 与 targetFrameRate"
  ],
  "diagnosis_steps": [
    "阅读本仓库 docs/BUGFIX_CATALOG_AND_UPSTREAM_PORTING.md 确认 P0/P1/P2 模块边界",
    "对照本体源码检查 ModDefineRegistry JSON 合并逻辑，确认 null 字段覆盖路径",
    "对照本体 BootstrapManager.InitializeGame / InitializeAudioSystem / PreloadEssentialAssets 验证启动耗时分布",
    "对照本体 DisplaySettingsManager.ApplyFullscreen 与 PlayerSettings.runInBackground 验证切屏行为"
  ],
  "fix_plan": [
    "1. 修改 ModDefineRegistry：反序列化覆盖 ScriptableObject 时跳过 null 资源字段；同步在 SongManager 与 DecorationManager 补齐专辑对账与同槽位特效互斥（参考 SaveLoadStabilityFix.cs）",
    "2. 修改 BootstrapManager：在 Start/Awake 并行启动 YarnProjectAddressablesCache.PreloadAsync 与 FGUIFontBootstrap.EnsureInitialized，收敛 InitializeAudioSystem FMOD 轮询超时，并在最终 WaitForSeconds 中扣除已耗时（参考 StartupPreloader.cs）",
    "3. 修改 DisplaySettingsManager：Windows 端全屏优先使用 FullScreenWindow 防止切屏最小化，并在 OnApplicationFocus(false/true) 中安全冻结与恢复 Time.timeScale / OnDemandRendering / runInBackground（参考 PrimaryDisplayAligner.cs）",
    "4. 修改 FGUIMainMenuController、LiveStreamOptionManager、CharacterAnimationManager 修复事件泄漏、0 选项软锁与 Salute 状态别名（参考 SaveLoadStabilityFix.cs）",
    "5. 反向导出并合并 I2CleanupOverrides.cs / FguiLocalizationOverrides.cs / YarnLineOverrides.Generated.cs 中的 11 语言修正到官方 CSV 与语言包"
  ],
  "verification": [
    "冷启动游戏录屏计时：Logo 播放完成后进入 MainMenu 空白等待 <= 0.3s，音频与主菜单 UI 正常",
    "全屏状态下多次 Alt+Tab 与多屏点击：窗口保持原地显示不最小化，任务管理器后台 GPU/CPU 明显回落，切回后动画与操作立即恢复",
    "回归测试：瑠夏立绘无黑底、读档服装描述不叠加、商店专辑封面正常且购买后音乐界面即时解锁、0 可用条件选项不卡死",
    "11 语言冒烟：切换全部 11 种语言检查主菜单、设置、读档、任务页与法语无韩文残留"
  ],
  "success_criteria": [
    "全部 P0 项合入本体且零新增编译警告与运行时异常",
    "Logo 结束后空白加载时间由 ~3.5s 降至 <= 0.3s",
    "全屏切屏不最小化且失焦冻结/恢复 100% 稳定",
    "11 语言文本与核心存档回归 0 失败"
  ],
  "rollback_plan": [
    "按模块拆分为独立 Commit（boot / display / asset-save / flow / localization），任一模块如在特定显卡或平台出现异常，可直接 git revert 对应单提交而不影响其余修复"
  ],
  "output_requirements": [
    "每个移植 PR 附修改文件清单、实机前后对比日志/耗时数据与回归验证结果"
  ]
}
```

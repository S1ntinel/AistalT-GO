# AistalT GO

> **《幼神 / Infant God》Demo 综合增强模组**
> 直播特供优化 · 人格名称自定义 · 剧情树与分支速览 · 11 语言全量适配与本地化翻译
>
> *Streamer-focused optimizations, custom persona naming, interactive story flowchart & save-safe LiveStream replay, and full 11-language localization for Infant God Demo.*

<p align="center">
  <img src="mods/L1nkO%20MoD/image.png" alt="AistalT GO Preview" width="260" />
</p>

## 核心特性 / Key Features

| 模块 | 说明 |
|---|---|
| **剧情树与分支速览 (`Flowchart`)** | 左下角「开始」菜单原生像素风格入口（快捷键 `F8`）；按主线核心人物与次要人物组织全部 **806 个可玩节点 / 7 条路线 / 46 个子分组**，零节点重叠与零折线穿卡；支持自由拖动小地图、防剧透按当前存档出场人物过滤、多存档槽快照隔离 |
| **独立可复用直播回放窗 (`MishioLive.exe`)** | 剧情树跳转默认打开独立浮窗式直播回放界面（左屏爱式塔初始服装立绘 + 右屏动态嘉宾立绘 + 底部对话栏与右侧分支面板）；**完全不计入存档历史、不修改当前存档变量**；再次从剧情树跳转时自动原地刷新该直播窗口；支持 `Space` / `Enter` / `→` 步进、`←` / `Backspace` 回退与全文 `Log` 切换 |
| **四人格名称自定义** | 在「设置」界面直接自定义四个初始人格（共情 / 技术 / 乐子 / 媚俗）名称，实时同步覆盖对话、选项、脑图、检定与全部静态 UI |
| **直播特供与系统稳定优化** | 启动自动对齐主显示器并保持原版全屏逻辑；修复部分立绘黑底、读档服装描述叠加、专辑封面/音乐解锁、多语言任务栏图层顺序、防 `Esc` 误触退出与热键防穿透 |
| **11 语言全量适配与本地化** | 完整覆盖 `zh-CN` / `zh-TW` / `en` / `ja` / `ko` / `ru` / `de` / `fr` / `es-US` / `pt-BR` / `bg`（含 Mod 管理器描述、剧情树 UI 64 词条、法语/韩语/西语等本土化修复与全量 270,000+ 字符串零异常验证） |

## 快捷键 / Hotkeys

| 按键 | 作用 |
|---|---|
| `F8` | 打开 / 关闭「剧情树」 |
| `Space` / `Enter` / `→` | 直播回放浮窗：步进下一句（或进入下一幕） |
| `←` / `Backspace` | 直播回放浮窗：回退上一句 |
| `Esc` | 优先关闭剧情树，其次关闭直播回放浮窗（不误触退出游戏） |

## 安装方式 / Installation

### 方式一：Steam 创意工坊 / 游戏内 Mod 管理器（推荐）
1. 在 **《幼神 Demo》Steam 创意工坊** 订阅 **AistalT GO**（或在游戏内 `设置 → Mod 管理器 → Workshop` 订阅）。
2. 在游戏内打开 **设置 → Mod 管理器**，勾选 **`AistalT GO`**，点击 **应用 (Apply)** 即可生效。

### 方式二：GitHub Release 手动安装
1. 前往 [Releases](../../releases) 下载最新的 `AistalT_GO_v*.zip`。
2. 解压到游戏目录：
   ```text
   <Steam库>\steamapps\common\幼神 Demo\Build\Aistalt_Data\StreamingAssets\Mods\L1nkO MoD\
   ```
3. 启动游戏 → **设置 → Mod 管理器** → 勾选 **`AistalT GO`** → 点击 **应用 (Apply)**。

## 从源码编译 / Build from Source

要求：Windows + .NET SDK / Roslyn `csc` + 已安装《幼神 Demo》（默认路径 `E:\steam\steamapps\common\幼神 Demo\Build`）。

```powershell
# 编译 C# 插件并单向同步至游戏 Mods 目录
powershell -ExecutionPolicy Bypass -File .\tools\build_and_sync.ps1

# 生成纯净发布包（ZIP + Steam Workshop 上传目录与 VDF）
powershell -ExecutionPolicy Bypass -File .\tools\package_release.ps1
```

## 目录结构

```text
├── mods/L1nkO MoD/          # Mod 清单、预览图、story_graph.json、本地化表
├── src/Plugin/              # 原生 C# / Harmony 插件源码（Aistalt Plugin API 1.5）
├── tools/                   # 编译同步、剧情图谱构建、发布打包与 Steam 创意工坊脚本
└── docs/                    # 设计笔记与动画/规范文档
```

## 许可与声明

本仓库仅包含 **AistalT GO** 原创插件代码、剧情图谱构建脚本与本地化补丁，不包含《幼神 / Infant God》本体受版权保护的剧本、贴图或音频资产。

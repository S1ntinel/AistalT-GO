# AistalT GO

简体中文 | [English](README.en.md)

> **《幼神 / Infant God》Demo 综合增强模组**
> 用剧情树查看分支，独立回放剧情且不改变存档进度，自定义四个人格名称。包含直播界面优化，支持 11 种语言。
>
> *Explore story branches with the flowchart, replay scenes without changing save progress, and rename all four personas. Includes streamer UI improvements and support for 11 languages.*

<p align="center">
  <img src="mods/L1nkO%20MoD/image.png" alt="AistalT GO Preview" width="260" />
</p>

## 核心特性 / Key Features

| 模块 | 说明 |
|---|---|
| **剧情树与分支速览 (`Flowchart`)** | 左下角「开始」菜单原生像素风格入口（快捷键 `F8`）；按主线核心人物与次要人物组织全部 **806 个可玩节点 / 7 条路线 / 46 个子分组**，零节点重叠与零折线穿卡；支持自由拖动小地图、防剧透按当前存档出场人物过滤、多存档槽快照隔离 |
| **独立可复用直播回放窗 (`MishioLive.exe`)** | 剧情树跳转默认打开独立浮窗式直播回放界面（左屏爱式塔初始服装立绘 + 右屏动态嘉宾立绘 + 底部对话栏与右侧分支面板）；**完全不计入存档历史、不修改当前存档变量**；再次从剧情树跳转时自动原地刷新该直播窗口；支持 `Space` / `Enter` / `→` 步进、`←` / `Backspace` 回退与全文 `Log` 切换 |
| **四人格名称自定义** | 在「设置」界面直接自定义四个初始人格（共情 / 技术 / 键政 / 媚俗）名称，实时同步覆盖对话、选项、脑图、检定与全部静态 UI |
| **直播特供与系统稳定优化** | 启动阶段与作者 Logo 动画并行预加载资源（消除 Logo 后 ~3s 空白等待）；启动自动对齐主屏、无边框全屏防切屏最小化、切后台自动冻结降耗；修复立绘黑底、读档服装描述叠加、专辑封面/音乐解锁、多语言任务栏图层顺序、防 `Esc` 误触退出与热键防穿透 |
| **11 语言全量适配与本地化** | 完整覆盖 `zh-CN` / `zh-TW` / `en` / `ja` / `ko` / `ru` / `de` / `fr` / `es-US` / `pt-BR` / `bg`（含 Mod 管理器描述、剧情树 UI 64 词条、法语/韩语/西语等本土化修复与全量 270,000+ 字符串零异常验证） |

## Bug 修复清单与上游移植方案 / Bugfix Catalog & Upstream Porting Guide

本项目针对《幼神 / Infant God》Demo 定位并修复的全部缺陷分类、原版对比，以及面向原作者与开发 Agent 的本体移植方案（含标准化 AI 交接 JSON），请见：

- [docs/BUGFIX_CATALOG_AND_UPSTREAM_PORTING.md](docs/BUGFIX_CATALOG_AND_UPSTREAM_PORTING.md)

## 实机使用指南 / In-game Guide

安装后，在游戏的「设置 → Mod 管理器」勾选 **AistalT GO** 并应用。以下步骤对应游戏内的简体中文和英语界面。

After installation, enable **AistalT GO** in **Settings → Mod Manager** and apply the change. The steps below use the Simplified Chinese and English UI labels.

| 功能 / Feature | 简体中文 | English |
|---|---|---|
| 剧情树 / Flowchart | 进入游戏后按 `F8`，或从左下角「开始」菜单打开「剧情树」。点击节点查看详情，拖动小地图定位。开启「防剧透」可隐藏未到达节点的内容。 | Press `F8` in-game or open **Flowchart** from the bottom-left Start menu. Select a node for details and drag on the minimap to navigate. Keep **Spoiler Mask** on to hide details for unreached nodes. |
| 直播回放 / Live replay | 在剧情树选中已到达的节点，点击「独立浏览剧情」。用 `Space` / `Enter` 步进，按 `←` / `Backspace` 回退，或切换「全文模式」。回放不会推进存档。 | Select a visited node and click **Browse Scene**. Use `Space` / `Enter` to advance, `←` / `Backspace` to go back, or switch to **Full Script**. Replay leaves save progress unchanged. |
| 人格改名 / Persona names | 打开「设置」，在「人格名称」一行修改对应头像旁的名称。点击「重置」可恢复当前语言的默认名称。 | Open **Settings** and edit the name next to the relevant portrait in **Persona Names**. Select **Reset** to restore the default names for the current language. |

## 简体中文实机截图

### 剧情树、分支与防剧透

按 `F8` 打开剧情树。右侧切换人物或线路，点击节点后可在左侧查看立绘、台词与分支选项。中间的连线展示路线走向。

![剧情树的节点详情、立绘与分支选项](docs/screenshots/zh-CN/flowchart-node-details.png)

![切换到连麦人物后查看分支路线](docs/screenshots/zh-CN/flowchart-branches.png)

开启「防剧透」后，尚未到达的节点以 `???` 隐藏详情。

![防剧透开启后，未到达节点的详情以问号隐藏](docs/screenshots/zh-CN/flowchart-spoiler-mask.png)

### 独立回放与全文模式

在剧情树选中节点，点击「独立浏览剧情」打开回放窗。用 `Space` / `Enter` 逐句前进，按 `←` / `Backspace` 回退。遇到只有选项的节点时，从右侧选择分支。回放不改变当前存档进度。

![独立回放窗口的角色立绘、快捷键和分支选项](docs/screenshots/zh-CN/live-replay-branches.png)

点击右上方「全文模式」浏览当前场景的台词，点击「逐句模式」切回对话界面。

![回放窗口的全文模式与右侧分支选项](docs/screenshots/zh-CN/live-replay-full-script.png)

### 自定义人格名称

打开「设置」，在「人格名称」一行修改四个头像旁的输入框。点击「重置」可恢复默认名称。

![设置中的四个人格名称输入框和重置按钮](docs/screenshots/zh-CN/persona-names-settings.png)

修改后的名称会同步显示在脑图等界面。

![脑图的标签显示自定义人格名称](docs/screenshots/zh-CN/persona-names-in-game.png)

## 快捷键 / Hotkeys

| 按键 | 作用 |
|---|---|
| `F8` | 打开 / 关闭「剧情树」 |
| `Space` / `Enter` / `→` | 直播回放浮窗：步进下一句（或进入下一幕） |
| `←` / `Backspace` | 直播回放浮窗：回退上一句 |
| `Esc` | 优先关闭剧情树，其次关闭直播回放浮窗（不误触退出游戏） |

## 安装方式

### 方式一：手动安装

1. 从 [GitHub Releases](https://github.com/S1ntinel/AistalT-GO/releases) 下载最新 `AistalT_GO_v*.zip`，或在仓库选择 **Code → Download ZIP**。
2. 将压缩包内的 `L1nkO MoD` 文件夹复制到游戏的 `Build/Aistalt_Data/StreamingAssets/Mods/`（仓库源码 ZIP 中的模组位于 `mods/L1nkO MoD`）。
3. 启动《幼神 Demo》，打开「设置 → Mod 管理器」，勾选 **AistalT GO** 并点击 **应用**。

### 方式二：使用 AI Agent 自动拉取与配置（推荐）

如果你使用 **Claude Code / Codex / Antigravity / Cursor** 等本地 Coding Agent，可直接复制以下指令发送给 Agent，自动完成定位游戏目录、拉取最新版本、部署与完整性校验：

```text
请从 GitHub 仓库 https://github.com/S1ntinel/AistalT-GO 拉取最新版 AistalT GO Mod 并配置到本机《幼神 Demo》游戏目录：
1. 先检查 Aistalt.exe 是否正在运行；若正在运行请提醒我关闭，不要强杀进程。
2. 自动定位本机 Steam 库中的《幼神 Demo》（AppID 5141740，查找 steamapps\appmanifest_5141740.acf 及对应的 steamapps\common\幼神 Demo\Build\Aistalt_Data\StreamingAssets\Mods\）。
3. 优先通过 GitHub Latest Release（或 git clone https://github.com/S1ntinel/AistalT-GO.git）获取最新 mods/L1nkO MoD 目录，同步到游戏 Mods\L1nkO MoD\（禁止修改 MyMod 与 SODefines）。
4. 校验目标目录必需文件完整存在：
   - mod.json（name 为 "AistalT GO"）
   - image.png
   - language.csv
   - Data/story_graph.json
   - Plugins/L1nkO.PersonaRenamer.dll
   - Plugins/lib/0Harmony.dll
5. 输出最终安装路径、版本号与校验结果。
```

**Agent / PowerShell 快速安装命令示例**（Windows，按实际 Steam 盘符替换 `$GameBuild`）：

```powershell
$GameBuild = "E:\steam\steamapps\common\幼神 Demo\Build"
$ModsDir   = Join-Path $GameBuild "Aistalt_Data\StreamingAssets\Mods"
$TmpDir    = Join-Path $env:TEMP "AistalT-GO-install"
if (Get-Process -Name "Aistalt" -ErrorAction SilentlyContinue) { throw "请先关闭游戏 Aistalt.exe 后再安装。" }
if (Test-Path $TmpDir) { Remove-Item -Recurse -Force $TmpDir }
git clone --depth 1 https://github.com/S1ntinel/AistalT-GO.git $TmpDir
robocopy (Join-Path $TmpDir "mods\L1nkO MoD") (Join-Path $ModsDir "L1nkO MoD") /MIR /NFL /NDL /NJH /NJS
Remove-Item -Recurse -Force $TmpDir
```

> 安装完成后，启动《幼神 Demo》→ **设置 → Mod 管理器** → 勾选 **`AistalT GO`** → 点击 **应用**。人格自定义名称配置文件会自动生成在 `%USERPROFILE%\AppData\LocalLow\Colsalley\Aistalt\PluginData\l1nko.infantgod.personarenamer\persona_names.json`。

## 许可与声明

本仓库中的 **AistalT GO** 原创模组代码、构建脚本与文档采用 [MIT License](LICENSE) 开源许可（包含的第三方库 `0Harmony.dll` 遵循其各自开源许可，见 `mods/L1nkO MoD/Plugins/lib/HarmonyX-LICENSE.txt`）。文档截图来自《幼神 / Infant God》Demo，游戏本体画面与资产版权归原权利人所有。

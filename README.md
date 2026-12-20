# AistalT GO

简体中文 | [English](README.en.md)

> **《幼神 / Infant God》Demo 综合增强模组**
> 直播特供优化 · 人格名称自定义 · 剧情树与分支速览 · 独立不存档直播回放 · 11 语言全量适配与本地化翻译

<p align="center">
  <img src="mods/L1nkO%20MoD/image.png" alt="AistalT GO Preview" width="260" />
</p>

## 核心特性

| 模块 | 说明 |
|---|---|
| **剧情树与分支速览 (`Flowchart`)** | 左下角「开始」菜单原生像素风格入口（快捷键 `F8`）；按主线核心人物与次要人物组织全部 **806 个可玩节点 / 7 条路线 / 46 个子分组**，零节点重叠与零折线穿卡；支持自由拖动小地图、按当前存档出场人物过滤防剧透、多存档槽快照隔离，爱式塔图标统一使用初始服装立绘 |
| **独立可复用直播回放窗 (`MishioLive.exe`)** | 剧情树跳转默认打开独立可拖动浮窗（左屏爱式塔 + 右屏动态嘉宾 + 底部对话与右侧分支栏）；**完全不计入存档历史、不修改当前存档变量**；再次跳转自动原地刷新原窗口；支持 `Space` / `Enter` / `→` 步进、`←` / `Backspace` 回退与全文 `Log` 切换；自动区分爱式塔真实对外发言（保持「爱式塔」与初始默认立绘）与四人格内部讨论（切换为对应自定义 ID、原生印象色与初始人格立绘） |
| **四人格名称自定义与描述优化** | 在「设置」界面直接自定义四个初始人格（共情 / 技术 / 键政 / 媚俗）名称，实时同步覆盖 **Day 1 系统初始化选卡界面**、脑图、对话、选项、检定、直播回放与全部静态 UI；同时为初始人格选择页提供直播友好的模块描述优化（11 语言同步适配） |
| **启动与直播特供系统优化** | 启动阶段与作者 Logo 动画并行预加载资源（消除 Logo 播完后 ~3 秒空白等待）；多屏自动对齐主显示器、无边框全屏防切屏最小化、切后台自动冻结画面并大幅降低 CPU/GPU 占用；修复立绘黑底、读档服装描述叠加、商店专辑封面与音乐解锁、0 选项对话软锁、多语言任务图层顺序、防 `Esc` 误触退出与热键防穿透 |
| **11 语言全量适配与本地化** | 完整覆盖 `zh-CN` / `zh-TW` / `en` / `ja` / `ko` / `ru` / `de` / `fr` / `es-US` / `pt-BR` / `bg`（含 Mod 管理器多语言描述、剧情树 UI 64 词条、法语韩文串列及多语言遗漏修复，全管线 270,000+ 字符串零异常验证） |

## Bug 修复清单与上游移植方案

本项目针对《幼神 / Infant God》Demo 定位并修复的全部缺陷分类、原版对比，以及面向原作者与开发 Agent 的本体移植方案（含标准化 AI 交接 JSON），请见：

- [docs/BUGFIX_CATALOG_AND_UPSTREAM_PORTING.md](docs/BUGFIX_CATALOG_AND_UPSTREAM_PORTING.md)

## 实机使用指南

安装后，在游戏的「设置 → Mod 管理器」勾选 **AistalT GO** 并点击 **应用**。

| 功能 | 操作方式 |
|---|---|
| **剧情树** | 进游戏后按 `F8`，或从左下角「开始」菜单点击「剧情树」。右侧切换人物/线路，点击节点查看详情，拖动小地图定位；开启「防剧透」按当前存档进度隐藏未到达节点。 |
| **直播回放** | 在剧情树选中节点并点击「独立浏览剧情」打开 `MishioLive.exe` 浮窗。按 `Space` / `Enter` / `→` 步进，`←` / `Backspace` 回退，或切换「全文模式」。回放不改变当前存档进度，再次从剧情树跳转会原地刷新该窗口。 |
| **人格改名** | 打开「设置」，在「人格名称」一行修改对应头像旁的输入框，点击「重置」恢复当前语言默认名称。 |

## 实机截图

### 剧情树、分支与防剧透

按 `F8` 打开剧情树。右侧切换人物或线路，点击节点后可在左侧查看立绘、台词与分支选项，中间连线展示分支走向。

![剧情树的节点详情、立绘与分支选项](docs/screenshots/zh-CN/flowchart-node-details.png)

![切换到连麦人物后查看分支路线](docs/screenshots/zh-CN/flowchart-branches.png)

开启「防剧透」后，尚未到达的节点以 `???` 隐藏详情。

![防剧透开启后，未到达节点的详情以问号隐藏](docs/screenshots/zh-CN/flowchart-spoiler-mask.png)

### 独立回放与全文模式

在剧情树选中节点，点击「独立浏览剧情」打开回放浮窗。按 `Space` / `Enter` 逐句前进，`←` / `Backspace` 回退；遇到分支节点时在右侧选择分支。回放不改变当前存档进度。

![独立回放窗口的角色立绘、快捷键和分支选项](docs/screenshots/zh-CN/live-replay-branches.png)

点击右上方「全文模式」浏览当前场景完整台词（真实对外发言与四人格内部讨论自动分色区分），点击「逐句模式」切回双屏对话界面。

![回放窗口的全文模式与右侧分支选项](docs/screenshots/zh-CN/live-replay-full-script.png)

### 自定义人格名称与初始模块描述优化

打开「设置」，在「人格名称」一行修改四个头像旁的输入框；点击「重置」可恢复默认名称。

![设置中的四个人格名称输入框和重置按钮](docs/screenshots/zh-CN/persona-names-settings.png)

在 Day 1「系统初始化」初始人格选择界面，自定义的四个模块 ID（如图示 `this` / `is` / `A` / `TeST`）会实时生效；同时模块标语已同步优化为更适合直播展示的温和表达（`倾听共鸣，柔和控场` / `理性分析，严谨核查` / `犀利吐槽，直击痛点` / `轻松娱乐，氛围拉满`）。

![系统初始化界面展示自定义人格 ID 与直播友好模块描述优化](docs/screenshots/zh-CN/persona-init-custom.jpg)

修改后的名称也会同步显示在脑图、台词与回放等界面。

![脑图的标签显示自定义人格名称](docs/screenshots/zh-CN/persona-names-in-game.png)

## 快捷键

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

如果你使用 **DSH / Claude Code / Codex / Antigravity** 等本地 Coding Agent，可直接复制以下指令发送给 Agent，自动完成定位游戏目录、拉取最新版本、部署与完整性校验：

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

**PowerShell 一键拉取与部署命令**（Windows，按实际 Steam 盘符替换 `$GameBuild`）：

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

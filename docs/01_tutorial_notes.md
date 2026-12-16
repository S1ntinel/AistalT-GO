# 作者官方双教程提炼笔记

> 资料来源：`D:\QQ log\Mod教程.mkv`（4分42秒）、`D:\QQ log\角色，spine，导入_1~1.mp4`（9分03秒）关键帧实测 + `StreamingAssets\Mods\` 官方示例文件核对。
> 说明：当前结论基于完整采样关键帧与官方示例交叉印证；语音逐字稿脚本（`transcribe_tutorials.py`）已就绪，待命令行执行权限放行后可补充口述细节。

---

## 一、《Mod教程.mkv》核心流程（Yarn 脚本 Mod）

1. **提取/建立工作区**
   - 切勿直接改 `StreamingAssets\Mods\MyMod\`。
   - 作者示范做法：将 `MyMod` 复制到独立工作目录（如 `MyYarnWorkSpace`），打开 `YSP.code-workspace`（通过 VS Code `File -> Open Workspace from File...`），这样即可拥有官方配色、标签高亮（`#Empathy`/`#Tech`/`#Troll`/`#Kitsch`/`#state:`/`#Check`）与 Yarn Spinner 节点图视图。
2. **增量覆盖原则（重要）**
   - 新建独立 Mod 文件夹（视频示例 `Mods\EroTest\Yarn\`）时，**只放自己修改或新增的 `.yarn` 文件**，不要把整个 `MyMod\Yarn\` 拷进新 Mod。
   - **Node Group 精准覆盖规则**：修改原版按条件分发的节点（如 `Welcome_Node`）时，必须保留与原版一致的 `title` 与 `subtitle`（例如 Day1 是 `Auto_2e576eef72`，Day8 是 `Auto_4895763dfa`），并设置更高的 `loadOrder`。
3. **游戏内启用与验证**
   - 进入「设置 → 游戏 → 加载Mod → MOD 按钮（Mod 管理器）」。
   - 新放入的 Mod 默认**未勾选**，勾选后点击「应用」并重进/读取存档验证。

---

## 二、《角色，spine，导入_1~1.mp4》核心流程（像素角色 + Spine 导入）

1. **立绘像素化**
   - 视频示范：先用 Photoshop 裁切构图（约 `90×160` 像素比例），再导入 **PixelOver** 开启 Indexation 调色板生成干净像素图。
2. **Aseprite 分层与命名标签（关键）**
   - 作者在 Aseprite 1.3.18.5 中使用带 Spine 标签的图层结构（供导出插件识别 Slot 与 Skin）：
     ```
     Eyes [slot:Eyes]
       └── Normal [skin:Eyes/Normal]
             ├── Close [slot:Eyes]
             └── Open [slot:Eyes]
     Mouth [slot:Mouth]
       └── Normal [skin:Mouth/Normal]
             ├── Lips_02 [slot:Mouth]
             ├── Lips_01 [slot:Mouth]
             └── Lips_00 [slot:Mouth]
     Body [slot:Body]
       └── Normal [skin:Body/Normal]
             └── Idle [slot:Body]
     ```
   - 通过 `File -> Export skeleton for API` 导出供 Spine 导入的数据包。
3. **Spine Pro 装配与导出**
   - 在 Spine Pro 导入数据后，在 `root` 下建立名为 **`Root`**（首字母大写，对应 `Anim_Idle` 的 `boneName: "Root"`）的骨骼，并将 `Body` / `Eyes` / `Mouth` 三个 Slot 挂在 `Root` 下。
   - 确认左侧皮肤树为 `Body/Normal`、`Eyes/Normal`、`Mouth/Normal`。
   - 导出运行时文件：视频实测同时支持两种格式：
     - **JSON 格式**：`<Name>.json` + `<Name>.atlas`（或 `.atlas.txt`）+ `<Name>.png`，配置中写 `"spineAssetPath": "Spine/TestCharacter.json"`
     - **二进制格式**（`DeepSeekDemo` 与本体默认）：`<Name>.skel.bytes` + `<Name>.atlas.txt` + `<Name>.png`
   - **版本强约束**：游戏运行时为 **Spine 4.2.43**（实测 `Aistalt.json`）；当前本机 `D:\SpinE` 为 **3.8.75**，导出格式不兼容，必须使用 Spine 4.2.x 导出。
4. **角色 JSON 与对话挂接**
   - 复制 `DeepSeekDemo\Defines\Character\DeepSeek.json` 改名为 `<新角色TechName>.json`（视频中为 `Nailong.json`）。
   - 修改 `techName`、`nameKey`、`descKey`、`spineAssetPath`、`portrait`、`emailPortrait`、`liveInfoList`、`mainAudioEvents`。
   - `initialCharacterStates` 填 `["Idle"]` 可直接复用本体通用呼吸、眨眼、复位动作（前提是骨骼名为 `Root` 且具备 `Eyes` / `Mouth` / `Body` 对应 Slot 与 Attachment）。
   - 在 `language.csv` 补齐对应 Key，在 `.yarn` 里用 `<<AddNPC <TechName>>>` 让角色出场。

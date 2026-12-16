# L1nkO MoD 开发工程（《幼神 / Infant God》）

独立于 Steam 游戏目录的开发与版本隔离工作区，避免 Steam 校验文件或游戏更新覆盖 Mod 源码与美术工程文件。

## 环境路径映射

| 用途 | 本机路径 | 说明 |
|---|---|---|
| Mod 开发工程（本目录） | `D:\L1nkO_Mod_Dev` | 唯一源码真源，建议 `git init` 管理版本 |
| 游戏本体 | `E:\steam\steamapps\common\幼神 Demo\Build` | **只读运行环境**，禁止改动 `MyMod` |
| 游戏内 Mod 安装位 | `...\Build\Aistalt_Data\StreamingAssets\Mods\L1nkO MoD` | 由 `tools\sync_to_game.ps1` 单向同步 |
| 辅助插件参考 | `D:\INnocent` | 资料终端（BepInEx）与因果图谱（原生插件 1.5） |
| Spine 编辑器 | `D:\SpinE` | 当前为 **3.8.75**；游戏运行时为 **4.2.43**（需升级 4.2.x 后再导出） |

## 目录约定

```
D:\L1nkO_Mod_Dev\
├── L1nkO_Mod.code-workspace   # 双击在 VS Code 打开（自带 Schema 与本体只读参考）
├── mods\L1nkO MoD\            # 可直接发布的 Mod 成品包目录
│   ├── mod.json               # Mod 清单（loadOrder: 100）
│   ├── language.csv           # 本地化新增与覆盖词条
│   ├── Yarn\                  # 剧本与节点覆盖（只放新增/覆盖的 .yarn）
│   ├── Defines\               # Character / CharacterState / PixelAnimation 等 JSON
│   ├── Spine\                 # 导出的运行时 Spine 文件（.json/.skel.bytes + .atlas.txt + .png）
│   ├── Art\                   # 头像、立绘、UI 图标
│   ├── UI\                    # FairyGUI 资源包（*_fui.bytes）
│   └── Plugins\               # 编译产出的原生 C# 插件 DLL
├── src\Plugin\                # C# 插件源码（设置页自定义四人格命名模块）
├── art_source\                # 美术源文件（aseprite / pixelover / spine_project）
├── docs\                      # 教程提炼、动作拆解、文案与排程设计
└── tools\sync_to_game.ps1     # 一键单向同步到游戏 Mods 目录
```

## 日常开发闭环

1. 在 VS Code 打开 `L1nkO_Mod.code-workspace` 编辑 `mods\L1nkO MoD\` 内文件
2. 运行 `powershell -File D:\L1nkO_Mod_Dev\tools\sync_to_game.ps1` 同步到游戏
3. 启动游戏 → 设置 → Mod 管理器 → 勾选 `L1nkO MoD` → 点击「应用」
4. 出现对话选项时按 `Shift + ~` 打开控制台，输入 `jump L1nkO_Day8_Test` 验证加载

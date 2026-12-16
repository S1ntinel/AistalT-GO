# 游戏角色动作文件、差分结构与爱式塔（Aistalt）实现原理

> 全部结论均实测自 `E:\steam\steamapps\common\幼神 Demo\Build\Aistalt_Data\StreamingAssets\Mods\SODefines\`。

---

## 一、动作与差分文件存放位置

| 层级 | 路径（位于 `SODefines\` 下） | 作用 |
|---|---|---|
| 1. Spine 骨架与贴图差分 | `Spine\Aistalt.skel.bytes` + `Aistalt.atlas.txt` + `Aistalt.png`（明文参考见 `DeepSeekDemo\Spine\SkinForReference\Aistalt.json`） | 底层像素切片、皮肤分组（Skin）、骨骼（Bone）与少量原版 Spine 时间轴动画 |
| 2. 动作轨道定义（19 个） | `Defines\PixelAnimation\*.json` | **游戏核心动作引擎**：驱动骨骼位移、物理风力、Slot 贴图切换、Spine 动画轨 |
| 3. 角色状态定义（130 个） | `Defines\CharacterState\*.json` | 将「切换哪些皮肤差分」+「启停哪些 PixelAnimation」打包成一个状态名 |
| 4. 换装皮肤定义 | `Defines\Decoration\Skin_*.json` | 通过 `bodyValue` 切换角色的 `Body/<皮肤>`（如 `Skin_Tech` → `Body/Tech`） |
| 5. 角色装配定义 | `Defines\Character\Aistalt.json` | 声明默认皮肤、初始状态 `["Idle", "BG_BG_CS_2", "TailLoop"]` 与允许的表情标签 |

---

## 二、爱式塔的 4 层调用链（从剧本到画面）

```
Yarn 剧本 (#state:Idol_1 或 <<ApplyNPCState Aistalt Idol_1>>)
   │
   ▼
CharacterState (Defines\CharacterState\Idol_1.json)
   ├── skins: Eyes=Idol_1, Mouth=Happy         ──► 切换 Spine 组合皮肤 Eyes/Idol_1 + Mouth/Happy
   └── enablePixelAnimations: ["Anim_Idol_1"]  ──► 启动 PixelAnimation 播放器
         │
         ▼
PixelAnimation (Defines\PixelAnimation\Anim_Idol_1.json)
   ├── boneTracks: 驱动骨骼 X/Y 逐帧位移（如 Anim_Idle 驱动 Root.Y 上下呼吸）
   ├── physicsTracks: 驱动 Spine 4.2 物理约束（如 Anim_Idle 驱动 Wind 让头发摆动）
   ├── slotTracks: 按帧切换 Slot 里的 Attachment（如 Body: Idle -> Idol_1、Hand: Hand_Idol_2）
   └── spineAnimationTracks: 播放 Spine 内置时间轴动画（如 Anim_TailLoop 播 TailLoop）
```

---

## 三、爱式塔（Aistalt）实测差分清单（来源：`Aistalt.atlas.txt`）

### 1. Body 服装皮肤（9 套）与身体姿势差分
- **9 套服装皮肤**：`Normal`、`Empathy`、`Tech`、`Troll`、`Kitsch`、`Neko`、`Politician`、`Soldier`、`Traditional`
- **所有 9 套共有的基础动作切片**：`Idle`、`Salute_1`、`Salute_2`
- **`Body/Normal` 独占的额外动作切片**：`Idol_1`、`Idol_2`、`Horray_1`、`Think`、`Hand_Idol_1`、`Hand_Idol_2`、`Hand_Think`、`Hat`
- **`Body/Neko` 专属配件**：`Hat`、`Tail`（配合 Spine 动画 `TailLoop` 摆动 `Tail_CtrBone_Root`）

### 2. Eyes 眼部表情皮肤（17 套）
- `Normal`、`Happy`、`Sad`、`Shy`、`Funny`、`Bored`、`Angry`、`Cold`、`Fear`、`Hate`、`Naughty`、`Idol_1`、`Horror`、`Suprised`、`Confused`、`Ahegao`、`Neko`
- 每套均含 3 个 Attachment：`Open`、`Close`、`Pupil`（由 `Anim_Blink` 定时在 `Open`/`Close` 和 `Pupil`/`None` 间切换实现随机眨眼）

### 3. Mouth 嘴部表情皮肤（14 套）
- `Normal`、`Happy`、`Sad`、`Shy`、`Funny`、`Angry`、`Cold`、`Confused`、`Fear`、`Naughty`、`Suprised`、`Ahegao` 等
- 每套含 `Lips_00`、`Lips_01`、`Lips_02` 三帧口型（说话时按 `lipsFrequencyUnits: 3` 自动同步切帧）

### 4. 装饰与情绪图标（7 个）
- `Deco_Angel`、`Deco_Question`、`Deco_Rainbow`、`Deco_Showoff`、`Deco_Suprise`、`Deco_Sweater`、`Deco_Thinking`

---

## 四、爱式塔的 8 个核心动作拆解

| 动作 JSON | `onEndBehave` | 驱动方式 | 实际效果 |
|---|---|---|---|
| `Anim_Idle.json` | `LoopAlways`（随机间隔 4–6s） | `boneTracks(Root.Y)` + `physicsTracks(Wind)` | 像素台阶式上下呼吸 + 头发风力回弹 |
| `Anim_Blink.json` | `LoopAlways`（随机间隔 5–6s） | `slotTracks(Eyes, Pupil)` | 帧 0→1→2 闭眼隐藏瞳孔再睁眼 |
| `Anim_SetBack.json` | `OneShot`（延迟 6–7s） | `slotTracks(Body=Idle, Hand=None)` | 特殊姿势播完后自动复位回待机 |
| `Anim_TailLoop.json` | `LoopAlways` | `spineAnimationTracks(TailLoop, track 0)` | 持续播放 Spine 内置 `TailLoop` 尾巴摇动 |
| `Anim_Idol_1.json` | `OneShot` | `slotTracks(Body=Idol_1)` | 切偶像姿势 1（`Idol_1.json` 同步切眼/嘴） |
| `Anim_Idol_2.json` | `OneShot` | `slotTracks(Body=Idol_2, Hand=Hand_Idol_2)` | 切偶像姿势 2 + 前景手部图层 |
| `Anim_Horray.json` | `OneShot` | `slotTracks(Body=Horray)` | 欢呼姿势 |
| `Anim_Salute_1.json` / `Salute_2.json` | `OneShot` | `slotTracks(Body=Salute_1/2)` | 敬礼姿势（9 套皮肤均有对应切片） |

---

## 五、如何为新角色或爱式塔「新增动作」

### 情况 A：利用现有 Spine（不改图，只加新动作组合）
1. 在 `mods\L1nkO MoD\Defines\PixelAnimation\` 新建 `<AnimName>.json`（可组合 `boneTracks` 位移、`physicsTracks` 风/重力、`slotTracks` 切已有切片，或 `spineAnimationTracks` 调 Spine 动画）。
2. 在 `mods\L1nkO MoD\Defines\CharacterState\` 新建 `<StateName>.json`，把 `enablePixelAnimations` 指向新动作，并设置 `skins`。
3. 在 `.yarn` 台词末尾加 `#state:<StateName>` 或调用 `<<ApplyNPCState <角色> <StateName>>>`。

### 情况 B：新增全新的像素姿势/Spine 动作（需要加图或加骨骼动画）
1. 在 Spine 4.2 工程里新增：
   - **逐帧/换图姿势**：在 `Body/<皮肤>` 下新增 Attachment（如 `Pose_Wave`），导出新三件套，再用 `PixelAnimation.slotTracks` 切到 `Pose_Wave`；
   - **骨骼流畅动画**：在 Spine 里做好新动画（如 `WaveLoop`），导出新三件套，再用 `PixelAnimation.spineAnimationTracks` 填 `"animationName": "WaveLoop"`。
2. 新角色直接填自己 Mod 的 `spineAssetPath`；若要给爱式塔加全新姿势，则需在 `Defines\Character\Aistalt.json`（整文件覆盖）中把 `spineAssetPath` 指向你扩展后的 Aistalt Spine 三件套。

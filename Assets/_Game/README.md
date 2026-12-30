# FeelSandbox — 缩微摸金（垂直切片）

基于已调好的 FPS 核心手感，长出来的第一个完整可玩循环：**小图搜索 → 背包决策 → 活着撤离**。
**不用改场景、不用拖引用**：在 `Assets/Scenes/SampleScene.unity` 里直接按 **Play**，整张图、玩家、枪、守卫、补给箱、撤离点、HUD 全部由代码在运行时生成（退出 Play 即销毁，不污染场景文件）。

## 一局的规则（4 分钟）

1. **搜**：地图上有 7 个补给箱，靠近后按住 `F` 搜索，获得物资（普通 / 稀有 / 史诗 / 传说 四档，价值递增）
2. **算**：背包只有 **8 格**，装满了再搜就会提示"背包已满"——你得决定见好就收还是继续冒险
3. **撤**：带着物资走到地图**左下角（-19, 18）**的青色发光撤离点，站住 **2.5 秒**（不能离开圈）即撤离成功，价值入账并刷新"历史最高带出"
4. **输**：被守卫打死（血量归零）或 4 分钟超时，**背着的东西全部丢失**

地图上有 **6 个守卫**：横向巡逻，进入视野（26m 内且无遮挡）后警觉，保持距离走位并发射**可见的能量弹**（16m/s，能靠走位/跳跃躲开）。守卫 3 枪击杀，死后掉落一件可自动拾取的物资。被打会瞬间警觉；死亡不重生。

结算画面按 `SPACE`（或 `R`）原地重新部署：箱子重新随机、守卫复位、计时重置、背包清空。没有经济、仓库、装备持久化——这一版只验证"贪婪 vs 风险"这个循环好不好玩。

## 操作

| 按键 | 动作 |
|---|---|
| `W A S D` | 移动 |
| 鼠标 | 视角 |
| `Shift`（配合前进） | 冲刺 |
| `Space` | 跳跃（土狼时间 / 落地缓冲 / 松键截断） |
| 鼠标左键（按住） | 全自动射击（620 RPM，30 发） |
| `R` | 装填 |
| `F`（按住） | 搜索补给箱 / 在撤离点内无需按键，站住即可 |
| `Esc` | 释放鼠标（注意：**计时不会暂停**）；点击画面重新锁定 |

## 场地速览

- 出生点 `(0, -8)`，面朝 +Z；中轴跑道三条到 10 / 17 / 24m 的刻度线
- **撤离点**：左下角 `(-19, 18)` 青色光环地台 + 高空光柱，全图可见
- **补给箱**：中轴近点、左侧、高台旁、远点两处、高台上、撤离点附近各一个（橙/青盖交替）
- **高台**：右侧 `(9.5, 8.5)`，走斜坡上去，台上有一个不移动的哨位守卫和一个补给箱
- 掩体箱、立柱、矮墙可挡子弹也可挡视线

## 代码结构（`Assets/_Game/Scripts/`）

```
Core/     输入封装 FpsInput、光标闸门 CursorGate、数学工具 MathX、
          材质库 MaterialLibrary、局内统计 SandboxStats、程序化音效 SandboxSfx、
          特效工厂 SandboxFx（弹道拖尾/命中火花/击杀爆散）
Player/   FirstPersonController（移动手感）、PlayerCameraRig（视角/后坐/FOV/晃动/落地下沉/受击震动）
Weapons/  WeaponController（射击/散布/后坐/装填/命中判定）、WeaponView（枪模视图手感）
Raid/     RaidDirector      一局规则中枢：计时、搜索/撤离判定、结算、重新部署
          EnemyGuard        巡逻守卫：视线 -> 警觉 -> 走位 -> 开火；受击/击杀/掉落
          EnemyProjectile   可见能量弹（可躲避）
          LootCrate         补给箱（外观 + 内容物 + 开盖动画）
          LootPickup        地面掉落物（靠近自动拾取）
          RaidInventory     8 格背包
          PlayerHealth      玩家血量与受击反馈
          LootTable         四档物资的名称/价值/配色
          ExtractionZone    撤离点判定与视觉
UI/       HudController   动态准星、命中标记、倒计时、携带价值/格位、血量/红屏、交互进度、拾取提示、结算面板
Bootstrap/PlaygroundBuilder（程序化搭场地/玩家/枪模/守卫/箱子/撤离点）
          PlaygroundBootstrap（AfterSceneLoad 入口）
```

## 调参入口

Play 后在 Hierarchy 里选中对象，Inspector 字段实时生效：

| 想调什么 | 去哪改 |
|---|---|
| 一局时长 / 撤离所需停留时间 | `~FeelSandbox` → `RaidDirector`：`raidDuration`、`extractTime` |
| 背包格数 | `Player` → `RaidInventory`：`capacity` |
| 玩家血量 | `Player` → `PlayerHealth`：`maxHealth` |
| 守卫血量 / 视野 / 开火间隔 / 弹速 / 伤害 / 走位距离 | `Guards/Guard_*` → `EnemyGuard` |
| 守卫位置、巡逻路线 | `PlaygroundBuilder.BuildGuards` 里的 `defs` 表 |
| 物资掉率 / 价值区间 / 名称 | `Raid/LootTable.cs` |
| 箱子位置、数量 | `PlaygroundBuilder.BuildCrates` 里的 `defs` 表 |
| 箱子按住搜索时间 | `LootCrate`（或 `LootCrates/LootCrate_*`）的 `searchTime`、`interactRange` |
| 撤离点位置 / 半径 | `PlaygroundBuilder.ExtractionPos`、`ExtractionZone.radius` |
| 移动 / 射击 / 镜头手感 | 同上一版：`FirstPersonController`、`WeaponController`、`PlayerCameraRig`、`WeaponView` |
| 配色 | `Core/MaterialLibrary.cs` |

## 设计要点

- **命中层级**：玩家在 Layer 2 (Ignore Raycast)，守卫在 Layer 6 (Guard)，世界在 Layer 0。
  玩家子弹射线掩码 `~(1<<2)` 打得到世界和守卫；守卫视线与能量弹只检测 Layer 0(+玩家 Layer 2)，所以守卫不会互相挡视线，能量弹也不会误伤自己人。
- **受击闪白/开火发光**：材质常驻 `_EMISSION` 关键字，运行时用 `MaterialPropertyBlock` 覆盖 `_EmissionColor`，不产生材质副本。
- **结算与重新部署**：不重建场景，`RaidDirector.Restart()` 原地复位所有单位与状态；历史最高带出存在 `PlayerPrefs["Raid.BestValue"]`。
- **Esc 释放鼠标时游戏不暂停**：计时和守卫照常运行，别挂着不管。

## 下一步

1. 先玩几局，感受"8 格够不够、4 分钟紧不紧、守卫压不压迫"，再按上表调数值
2. 可行的扩展：可丢弃/替换背包物品、撤离点倒计时门（开局 N 秒后才开）、更多守卫类型（近战冲锋 / 狙击）、多张随机撤离点、小地图
3. 更远的：局外仓库与装备带入（把"带出价值"变成真正的经济循环）

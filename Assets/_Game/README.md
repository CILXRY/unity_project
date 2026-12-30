# FeelSandbox — FPS 核心手感靶场

白盒阶段的第一版可玩框架：**不用改场景、不用拖引用**，在 `Assets/Scenes/SampleScene.unity` 里直接按 **Play**，靶场、玩家、枪、靶子、HUD 全部由代码自动生成。
风格：冷色深蓝灰几何场地 + 青/橙自发光点缀 + 高饱和彩色靶子（依赖 URP 后处理 Bloom）。

## 操作

| 按键 | 动作 |
|---|---|
| `W A S D` | 移动 |
| 鼠标 | 视角 |
| `Shift`（配合前进） | 冲刺（FOV 拉宽、枪身收拢） |
| `Space` | 跳跃（支持土狼时间、落地前输入缓冲、松键截断跳高） |
| 鼠标左键（按住） | 全自动射击（620 RPM，30 发弹匣，hitscan） |
| `R` | 装填 |
| `Esc` | 释放鼠标；点击画面重新锁定 |

靶子 100 血（3 枪击杀），死后爆散并在 2.6 秒后重生；含 3 个固定靶、2 个横向巡逻靶、1 个高台靶（可走右侧斜坡上去）。
左下角实时显示击杀 / 命中率 / 射击数。

## 代码结构（`Assets/_Game/Scripts/`）

```
Core/
  FpsInput.cs            新 Input System 轮询封装（静态读取，无执行顺序依赖）
  CursorGate.cs          光标锁定闸门（Esc 释放 / 点击锁定）
  MathX.cs               指数平滑、阻尼弹簧、颜色工具
  MaterialLibrary.cs     运行时 URP Lit 材质库（配色集中在这里改）
  SandboxStats.cs        本局数据（射击/命中/击杀/命中时间戳）
  SandboxSfx.cs          程序化音效（代码合成枪声/命中/击杀/落地/装填）
  SandboxFx.cs           特效工厂（弹道拖尾、命中火花、击杀爆散）
  FxLine.cs / FxSpark.cs 一次性特效段
Player/
  FirstPersonController.cs   CharacterController 移动手感
  PlayerCameraRig.cs         视角 + 后坐力回弹 + FOV + 步伐晃动 + 侧移倾斜 + 落地下沉
Weapons/
  WeaponController.cs   射击逻辑：射速/散布扩散/后坐力/装填/命中判定/反馈触发
  WeaponView.cs         枪械视图：拖拽滞后、步伐摇摆、后坐弹簧、冲刺收枪、装填下压
Targets/
  TargetDummy.cs        靶子：血量、闪白压缩、死亡重生、巡逻
UI/
  HudController.cs      OnGUI HUD：动态准星、命中标记、弹药、统计、提示
Bootstrap/
  PlaygroundBuilder.cs  程序化搭建场地/玩家/枪模/靶子
  PlaygroundBootstrap.cs  AfterSceneLoad 入口
```

## 调参入口

Play 后选中对象即可在 Inspector 里实时改（运行时构建的组件同样显示字段）：

| 想调什么 | 去哪改 |
|---|---|
| 移动速度 / 加速 / 跳跃高度 / 土狼时间 | `Player` 的 `FirstPersonController` |
| 鼠标灵敏度 / FOV / 晃动 / 落地下沉 / 后坐回弹 | `Main Camera` 的 `PlayerCameraRig` |
| 射速 / 伤害 / 散布 / 扩散 / 后坐力 / 弹匣 | `Player/Head/Main Camera/Weapon` 的 `WeaponController` |
| 枪的位置 / 摇摆 / 后坐弹簧强度 | 同上节点的 `WeaponView` |
| 靶子血量 / 重生时间 | `Targets/Dummy_*` 的 `TargetDummy` |
| 配色 | `Core/MaterialLibrary.cs` 的 `AccentHex` 与十六进制色值 |
| 场地布局 | `Bootstrap/PlaygroundBuilder.cs` 的 `BuildArena` / `BuildTargets` |

## 设计说明

- **场景零依赖**：`PlaygroundBootstrap` 在场景加载后检测没有 `SandboxStats` 就自动搭建；若场景里已有手动摆放的靶场则跳过。因为全部对象是运行时生成的，退出 Play 即销毁，不会污染场景文件。
- **复用场景已有资源**：直接接管 `SampleScene` 的 `Main Camera`（保留 URP 相机数据、场景自带的 Global Volume/Bloom/Tonemapping）与 `Directional Light`。
- **命中判定**：从相机中心按「基础散布 + 连射扩散 + 移动/腾空加成」形成锥形随机方向做 `Physics.Raycast`，玩家自身在 Layer 2 (Ignore Raycast) 上被排除。
- **受击反馈不用材质副本**：靶子闪白用 `MaterialPropertyBlock` 覆盖 `_EmissionColor`。

## 下一步建议

1. 玩一轮后把不满意的数值记下来，直接调上面表格里的字段（改完想保留就回写代码默认值）。
2. 手感确认后，再做：敌人反击与玩家血量、命中弱点倍率、脚步声与换弹动画细化、设置菜单（灵敏度/音量）、从靶场演进为波次生存关卡。

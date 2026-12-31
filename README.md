# 缺氧：任务列表 | Oxygen Not Included: Colony Task List

把殖民地的活儿摊开来看。 | See every colony chore at a glance.

[Steam 创意工坊](https://steamcommunity.com/sharedfiles/filedetails/?id=3863500315) · [下载最新版](../../releases) · [从源码构建](#从源码构建--building-from-source) · [常见问题](#常见问题faq--faq) · [English](#english)

> 适用：Windows Steam 版《缺氧》Oxygen Not Included（本体与《眼冒金星》均可，单机模式）。  
> **不写存档、不改玩法数值、不参与模拟**——删掉模组即完全恢复原样。

![缺氧：任务列表 | Oxygen Not Included: Colony Task List 封面](preview.png)

## 有趣的简介

“小人到底在干嘛？”——这大概是每个《缺氧》玩家都问过的问题。复制人看起来都很忙，基地却还是一团糟：谁在认真建造？谁被卡在墙里出不来？谁把“搬运泥土”排了一整天队？

**任务列表（Colony Task List）** 就是为回答这个问题而生的。它把当前星球的任务按**优先级从高到低**排好，告诉你每件事是**进行中**、**即将进行**，还是**根本做不了（以及为什么）**；同类型的活儿自动摞成一叠（`▶ 挖掘 ×5`），点一下展开；鼠标划过哪行，哪行就亮起暖橙色；点一下整行，镜头转移到任务地点。

它不改玩法、不写存档、不参与模拟，只是在你眼前安安静静地放一块“殖民地进度黑板”。毕竟，**看不见的优先级，才是最好的摸鱼保护色**。


## 界面截图 | Screenshot

<p align="center">  
  <img src="docs/screenshot-ui.png" width="440" alt="任务列表最新界面（实机截图）">  
</p>

<p align="center"><sub>实机界面：顶部汇总「进行中 · 待办 · 无法完成」；展开的「无法完成」分类里，红字直接注明每项的原因（界面自 v1.0.7 起未变）。</sub></p>


### 颜色含义 | Colors

| 元素               | 颜色                             |
| ---------------- | ------------------------------ |
| 优先级数字块           | 9–8 红 / 7–6 橙 / 5–4 黄 / 3–1 灰蓝 |
| 进行中              | 琥珀色                            |
| 即将进行 / 待办统计      | 灰蓝                             |
| 无法完成（原因文字、分类条竖条） | 珊瑚红                            |
| 休息中分类条竖条、小人圆点    | 琥珀色                            |
| 悬停行              | 暖橙半透明高亮                        |


## 特性一览 | Features

| 能力     | 说明                                                                                 |
| ------ | ---------------------------------------------------------------------------------- |
| 实时任务面板 | 每 1 秒刷新当前星球的复制人任务（面板折叠或游戏暂停时 2 秒，暂停/恢复瞬间立即刷新；隐藏后停止刷新）；半透明深色面板，贴近原生通知面板配色                              |
| 三种状态   | **进行中**（已有人认领执行）/ **即将进行**（已登记等待认领）/ **无法完成**（单独归类并标注原因）                           |
| 按优先级排序 | 1–9 级从高到低；同级别时优先级类别高者在前、进行中优先、再按名称                                                 |
| 同类折叠   | 同类型任务合并为 `▶ 挖掘 ×5`，整条可点；右侧显示 `进行中 1 · 待办 4`；底部「展开全部 / 折叠全部」                        |
| 无法完成分类 | 顶部单独一类 `▶ 无法完成 ×N`，不混入待办；展开后行内红字注明：**无法到达 / 条件不满足 / 无人可执行 / 无复制人**。「无法到达」直接读取游戏自身的复制人前置条件快照（`ChorePreconditions.CanMoveTo*`），模组不做额外寻路 |
| 休息名单   | 睡觉、空闲、如厕、进食等休息/个人事务不逐条列任务，只折叠成 `▶ 休息中 ×N`；展开后逐行显示小人姓名                              |
| 点哪跳哪   | 点击任务行任意位置（或休息小人姓名）→ 镜头跳到目标/小人；面板内任意点击都会在输入分发层被拦截，**不会穿透**选中背后的建筑与方块 |
| 悬停高亮   | 鼠标移到任意一行，整行暖橙高亮，当前位置一目了然                                                           |
| 白色滚动条  | 自绘 8px 白色细滚动条：可拖动滑块、点轨道翻页、滚轮滚动；鼠标在面板上时滚轮**只滚列表、不缩放镜头**                             |
| 干净的信息  | 过滤小动物 AI 状态机的内部 Chore（如 `AnimInterruptStates+Def`），清理 `<link=…>` 富文本，只保留复制人真正会做的任务 |
| 双语     | 自动跟随游戏语言：中文环境中文，其它语言英文（任务名/目标名本身由游戏本地化）                                            |
| 安全     | 只读取游戏程序集的 public 数据，不反序列化、不写存档、不改玩法数值                                              |
| 性能     | 1.0.8 起重构：不再调用 `GetNavigationCost` 自己寻路；刷新 1 秒/次；缓存 `ChoreProvider` 列表与语言判断；1.0.10 起去掉每行隐形按钮、每帧只读一次鼠标坐标、缓存面板组件与 `ChoreType`/前置条件判定，暂停时 2 秒刷新；大存档不再周期性掉帧 |


### 操作速查 | Controls

| 操作                       | 效果                                     |
| ------------------------ | -------------------------------------- |
| 鼠标移到某行                   | 整行暖橙高亮                                 |
| 点击任务行任意处                 | 镜头跳到该任务目标格                             |
| 点击休息小人姓名                 | 镜头跳到该小人当前位置                            |
| 点击分类条 / 箭头               | 折叠 / 展开该分类                             |
| 点击底部右侧「展开全部 / 折叠全部」      | 一次展开或折叠所有分类（含休息中、无法完成）                 |
| 滚轮                       | 列表上下滚动（面板内不会缩放游戏镜头）                    |
| 拖动白色滚动条 / 点击轨道           | 滚动列表                                   |
| 按住标题栏拖动                  | 移动面板位置                                 |
| 点击标题栏 `▼ / ▶`（40×32 点击区） | 收起 / 展开整个面板                            |
| `Ctrl + T`               | 显示 / 隐藏面板（状态记住；隐藏时左上角留有「任务列表」小按钮可重新打开） |

> 关于快捷键：缺氧原版 F1–F11 已被各类概览页占用（F6 就是管道概览），所以默认改用 `Ctrl + T`。


## 安装与快速开始 | Installation & Quick Start

### 方式一：Steam 创意工坊（推荐）

创意工坊直达：[缺氧：任务列表 | Oxygen Not Included: Colony Task List](https://steamcommunity.com/sharedfiles/filedetails/?id=3863500315) —— 点「订阅」，然后启动游戏 → 主菜单「模组」→ 勾选启用 → 读档（若提示需要重启则重启一次）。

### 方式二：手动安装

1. 到 [Releases](../../releases) 下载 `ColonyTaskList-vX.X.X.zip` 并解压；
2. 把整个 `ColonyTaskList` 文件夹放到  
   `文档\Klei\OxygenNotIncluded\mods\Local\`  
   确保该文件夹里**直接**能看到 `ColonyTaskList.dll`、`mod.yaml`、`mod_info.yaml`；  
3. 启动游戏 → 主菜单「模组」→ 勾选「缺氧：任务列表 | Oxygen Not Included: Colony Task List」（若提示重启则重启一次）→ 读档。

### 环境说明

- Windows，Steam 版《缺氧》（本体与《眼冒金星》均可；`supportedContent: ALL`）；
- 开发与验证基线：2025-12 Steam 构建（Unity 6000.3.17f1，`OxygenNotIncluded_Data\Managed` 下的 `Assembly-CSharp.dll` / `0Harmony.dll`）；
- `minimumSupportedBuild: 500000`。


## 常见问题 | FAQ

**Q：进游戏没看到面板？**

1. 确认「模组」页里已勾选本模组并重启过游戏；
2. 可能按到了 `Ctrl+T` 隐藏了——看屏幕左侧 `76px` 高度处的「任务列表」小按钮，点它即可重新打开；
3. 打开 `%USERPROFILE%\AppData\LocalLow\Klei\Oxygen Not Included\Player.log`，搜索 `[ColonyTaskList]`，正常应看到 `v1.0.12 loaded.` 与 `overlay attached`。

**Q：为什么有那么多“无法完成 / 无法到达”？**

- **无法到达**：当前星球所有存活复制人里没有一个能走到目标格（被墙封死、未挖通、在真空中等）。判定直接读取游戏自己的前置条件快照（`ChorePreconditions.CanMoveTo*` 的失败结果），**模组不做额外寻路**；
- **条件不满足**：`Chore.IsValid()` 为假（目标已失效 / 条件不满足）；
- **无人可执行**：所有复制人都被禁用 / 未允许这一类工作；
- **无复制人**：当前星球没有存活复制人。  
  说明：「无法到达」依赖游戏对本轮任务的评估快照，刚出现的任务可能要到下一轮评估才归入；「缺少材料」不单独分类。

**Q：只显示当前查看的星球吗？**  
是。《眼冒金星》切到别的小行星时，列表自动跟随当前激活星球。

**Q：会让我变卡吗？**  
正常情况下不会。1.0.8 起修复了旧版（≤1.0.7）大存档 8 FPS 的卡顿问题：旧版每 0.5 秒对最多 30 条任务 × 每个复制人调用 `GetNavigationCost` 寻路，且不可达任务会把所有小人挨个试一遍；1.0.8 停用自算寻路并把刷新降到 1 秒，1.0.9 改为只读游戏自己的前置条件快照（零额外寻路）；1.0.10 起又做了每帧开销优化（去掉每行隐形按钮、每帧只读一次鼠标坐标、缓存面板组件与 `ChoreType`/前置条件判定），暂停时 2 秒刷新、恢复瞬间立即刷新。隐藏面板（`Ctrl+T`）后完全停止刷新。

**Q：为什么之前看到 `AnimInterruptStates+Def`、`AttackStates+Def` 之类的怪任务？**  
那是小动物 AI 状态机注册的内部 Chore，不是殖民地的真实任务。v1.0.2 起已过滤（要求属于某个 `ChoreGroup`、名称/ID 不含 `+`），并清理了目标名里的 `<link=…>` 富文本。

**Q：会破坏存档 / 影响联机吗？**  
只读取游戏公开数据，**不写存档、不改玩法数值、不参与模拟**。为单机模式设计，未针对多人联机模组做兼容测试，不建议与联机模组混用。

**Q：可以改快捷键 / 面板宽度吗？**  
可以，改 `src/TaskListMod.cs` 顶部的 `ModConfig`（`ToggleKey`、`ToggleNeedsCtrl`、`PanelWidth`、`RefreshInterval`、`MaxRows`、`EnableReachabilityCheck`）后重新构建即可。休息任务 Id 名单在 `src/TaskCollector.cs` 的 `RestIds`。


## 从源码构建 | Building from source

环境：Windows、Steam 版《缺氧》、PowerShell 5.1+、.NET Framework 4.x（系统自带 `csc.exe`）。

```powershell
cd D:\SteamLibrary\Mod\ColonyTaskList
.\Build.ps1              # 或在 cmd 运行 Build.cmd
```

`Build.ps1` 会自动：通过 Steam 注册表 / `libraryfolders.vdf` 查找游戏目录 → 引用 `OxygenNotIncluded_Data\Managed` 下的 `Assembly-CSharp.dll`、`UnityEngine.*`、`0Harmony` 等 → 用系统 `csc.exe`（`/codepage:65001` 支持中文源码）编译为单个 DLL → 输出并**自动安装**到 `文档\Klei\OxygenNotIncluded\mods\Local\ColonyTaskList`。

```powershell
.\Build.ps1 -NoInstall                                   # 只构建不安装
.\Build.ps1 -GamePath "D:\SteamLibrary\steamapps\common\OxygenNotIncluded"   # 手动指定游戏目录
```

产物：`build\ColonyTaskList\`（`ColonyTaskList.dll` + `mod.yaml` + `mod_info.yaml` + `preview.png`）。

> 注意：`mod.yaml` 只能包含 `title / description / staticID` 三个字段（对应 `KMod.KModHeader`）；`supportedContent / minimumSupportedBuild / APIVersion / version` 必须写在 `mod_info.yaml` 里。`APIVersion: 2` 才会触发 `UserMod2.OnLoad`。

重新生成封面（可选，需要 Windows PowerShell 5.1 与 `docs\screenshot-ui.png`）：

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File tools\make-preview.ps1
```


## 仓库说明 | Repository notes

```
ColonyTaskList/
├─ src/
│  ├─ TaskListMod.cs        模组入口（KMod.UserMod2）、ModConfig、双语 L、Harmony 补丁（注入/缩放拦截/点击防穿透）
│  ├─ TaskCollector.cs      任务采集与分类（Chore/ChoreDriver/ChoreProvider/ChoreConsumer；读游戏前置条件快照判定无法完成）与排序
│  └─ TaskListOverlay.cs    IMGUI 面板（分组折叠、悬停高亮、自绘滚动条、跳转镜头）
├─ mod.yaml / mod_info.yaml 模组清单（staticID 永远保持 ColonyTaskList）
├─ preview.png              创意工坊 / README 封面（1600×900，由 tools/make-preview.ps1 生成）
├─ preview-512.png          512×512 正方形备用预览图（上传工具要求方图时使用）
├─ docs/
│  ├─ screenshot-ui.png     最新界面实机截图（封面与 README 配图都用它）
│  ├─ legacy/screenshot-ui-2026-12-26-1706.png  上一张界面截图（归档）
│  ├─ workshop-description.txt  可直接粘贴到 Steam 创意工坊「模组描述」
│  ├─ PUBLISH_GUIDE.md      上传创意工坊 + 发布 GitHub 的逐步教程
│  └─ preview-legacy-512.png 旧版 512×512 封面（仅存档）
├─ tools/
│  ├─ md_dump.py            零依赖 .NET 元数据解析器（核对游戏 API 用）
│  └─ make-preview.ps1      用最新截图合成 1600×900 封面的脚本
├─ Build.ps1 / Build.cmd    一键构建（输出 build\ColonyTaskList 并自动安装）
├─ CHANGELOG.md             完整更新日志
├─ LICENSE                  MIT
└─ release/ColonyTaskList-v1.0.12.zip  成品包（挂在 GitHub Release；v1.0.7 / v1.0.9 旧包保留）
```

### 实现原理（简版）

- **入口**：`TaskListMod : KMod.UserMod2`，`OnLoad` 中 `harmony.PatchAll(...)`；Harmony Postfix 挂在 `Game.Update`，游戏启动后把 `TaskListOverlay` 挂到 `Game` 物体上，返回主菜单随场景销毁。
- **进行中任务**：遍历 `Components.LiveMinionIdentities` → `ChoreDriver.GetCurrentChore()`。
- **即将进行任务**：`GlobalChoreProvider.Instance.choreWorldMap` + 场景中全部 `ChoreProvider` 的 `choreWorldMap`（`Dictionary<int, List<Chore>>`），过滤掉已认领、已完成、非真实类型。
- **优先级**：`Chore.masterPriority.priority_value / priority_class`；任务名取 `Chore.choreType.Name`，目标取 `Chore.gameObject` 的 `KSelectable.GetName()` 与 `Grid.PosToCell`。
- **搬运任务采集**（1.0.12）：除各 `ChoreProvider.choreWorldMap` 外，还遍历 `GlobalChoreProvider.Instance.fetchMap`（`List<FetchChore>`）；目标名称/格子取 `FetchChore.destination.gameObject`。
- **无法完成判定**：`Chore.IsValid()`（条件不满足）；`ChoreConsumer.IsPermittedOrEnabled(type, chore)`（无人可执行）；无存活复制人；**「无法到达」只读游戏自己的快照**——遍历每个 `ChoreConsumer` 的 `GetSuceededPreconditionContexts()` / `GetFailedPreconditionContexts()`，用 `failedPreconditionId` 取 `chore.GetPreconditions()[idx].condition.id`，命中 `ChorePreconditions.CanMoveTo*` 且没有任何复制人成功 → 判为无法到达。**不调用任何寻路 API**。
- **点击穿透防护**：鼠标位于面板内（或刚在面板内按下/松开 0.25 秒内）时，在 `KInputHandler.HandleKeyDown/HandleKeyUp` 输入分发层直接吞掉 `MouseLeft / ShiftMouseLeft / MouseRight`，同时在 `PlayerController.OnKeyDown`、`InterfaceTool.OnKeyDown`、`SelectTool.OnLeftClickDown`、`DragTool.OnLeftClickDown` 多层兜底；滚轮缩放同理拦截 `CameraController.OnKeyDown` 的 `ZoomIn/ZoomOut`。
- **界面**：Unity IMGUI，自绘半透明底 + 1px 边框；自绘滚动条与裁剪（`GUI.BeginClip`），行高/可视区裁剪绘制，`TaskRow`/`DispRow` 对象复用减少 GC。


### 已知限制 | Known limitations

- 只显示**当前激活星球**的任务；
- 「即将进行」来自游戏已登记的 Chore，尚未产生工单的计划不会出现；
- 「无法到达」来自游戏自身的复制人前置条件快照：刚出现、尚未被游戏评估的任务会先显示为普通待办，下一轮评估后才归入「无法完成」；「缺少材料」不单独分类；
- 若未来游戏更新改动了 Chore 相关 API，需要重新对照编译；
- 界面仅中 / 英双语（跟随游戏语言；任务名由游戏自身本地化）。


## 更新日志 | Changelog

完整记录见 [CHANGELOG.md](CHANGELOG.md)。

| 版本        | 主要内容                                      |
| --------- | ----------------------------------------- |
| **1.0.12** | 修复搬运/送料任务不显示：补采集 `GlobalChoreProvider.fetchMap` 的 `FetchChore`（为建造供应/运送/储存材料等），目标取目的地 Storage；拖一排砖块后每格任务可见 |
| 1.0.11    | 暂停时 2 秒刷新且暂停/恢复瞬间立即刷新；拖标题/滚动条/滚轮坐标统一为逻辑坐标（修复 1440p/4K 错位）；点击恢复「按下并在行内松开才触发」 |
| 1.0.10    | 性能微优化：去掉每行隐形按钮改手动命中、每帧只读一次鼠标坐标、缓存面板组件；`ChoreType` 与前置条件 ID 缓存跨刷新生效；暂停降频 |
| 1.0.9     | 恢复「无法完成」原因：改用游戏自身前置条件快照判定「无法到达」（不再自己寻路）；加强点击防穿透（`KInputHandler`/`InterfaceTool` 拦截 + 0.25 秒点击闩锁） |
| 1.0.8     | 性能修复：停用自算寻路；刷新 0.5→1 秒；缓存 `ChoreProvider` 与语言判断（修复大存档 8 FPS 卡顿） |
| 1.0.7     | 修复 `restList` 初始化类型导致的编译错误                |
| 1.0.6     | 点击穿透防护；休息小人可点击跳转；全行悬停暖橙高亮；配色向原生通知面板看齐     |
| 1.0.5     | 折叠键再放大加底块；去掉「定位」按钮，改为点击整行跳转               |
| 1.0.4     | 「无法完成」单独分类并注明原因；鼠标在面板上时滚轮只滚列表、不缩放镜头       |
| 1.0.3     | 自绘白色滚动条；休息名单可折叠；放大折叠键                     |
| 1.0.2     | 过滤小动物内部 Chore；休息只列姓名；同类型任务折叠              |
| 1.0.1     | 修正清单字段位置（APIVersion 2 生效）；快捷键 F6 → Ctrl+T |
| 1.0.0     | 首个公开版：悬浮任务面板、优先级排序、进行中 / 即将进行、F6 开关       |


## 参与与反馈 | Contributing

- 发现 Bug / 有建议：欢迎在 GitHub 提 Issue（请附上 `Player.log` 里 `[ColonyTaskList]` 相关行与复现步骤）；
- 欢迎 Fork 与 Pull Request。


## 许可证 | License

[MIT License](LICENSE) © 2026 Colony Task List contributors

本程序按“现状”提供，不附带任何明示或暗示的担保，包括但不限于适销性、特定用途适用性及非侵权性。此声明仅适用于本仓库的模组源码与文档，不包含游戏本体、第三方依赖或其他权利人的内容。

Permission is hereby granted, free of charge, to any person obtaining a copy of this software and associated documentation files (the "Software"), to deal in the Software without restriction, including without limitation the rights to use, copy, modify, merge, publish, distribute, sublicense, and/or sell copies of the Software, and to permit persons to whom the Software is furnished to do so, subject to the following conditions: The above copyright notice and this permission notice shall be included in all copies or substantial portions of the Software. THE SOFTWARE IS PROVIDED "AS IS", WITHOUT WARRANTY OF ANY KIND, EXPRESS OR IMPLIED, INCLUDING BUT NOT LIMITED TO THE WARRANTIES OF MERCHANTABILITY, FITNESS FOR A PARTICULAR PURPOSE AND NONINFRINGEMENT.

---


## English

**Colony Task List** (`缺氧：任务列表`) is a client-side UI mod for *Oxygen Not Included* (single-player). It adds a translucent floating panel that lists your colony's tasks sorted by priority (1–9), shows each task as **Active**, **Next**, or **Blocked** (with a clear reason: unreachable, invalid / conditions unmet, no permitted worker, no duplicant), folds identical task types into clickable groups (`▶ Dig ×5`), lists resting duplicants by name only, highlights the row under the cursor, and jumps the camera when you click a task row or a resting duplicant's name. Blocked reasons are read from the game's own precondition snapshots — the mod performs no pathfinding of its own.

- **Toggle**: `Ctrl+T` (a small button appears on the left when hidden); drag the title bar to move the panel; click `▼ / ▶` to collapse the whole panel.
- **Performance**: refreshes once per second (2 s when collapsed; stops when hidden); clicks and scroll-wheel inside the panel are swallowed at the input layer so they never select or zoom the world underneath.
- **No side effects**: reads public game data only — it does not write saves, change gameplay values, or participate in simulation. Single-player only; not tested with multiplayer mods.
- **Install**: subscribe on Steam Workshop, or unzip a release into `Documents\Klei\OxygenNotIncluded\mods\Local\ColonyTaskList` and enable it in the in-game Mods menu.
- **Build**: `./Build.ps1` (Windows, Steam ONI, .NET Framework 4.x). Regenerate the cover with `tools\make-preview.ps1`. See [docs/PUBLISH_GUIDE.md](docs/PUBLISH_GUIDE.md) for publishing notes.
- **License**: MIT.

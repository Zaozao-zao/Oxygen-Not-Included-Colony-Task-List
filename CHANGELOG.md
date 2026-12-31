# 更新日志 · Changelog

所有版本均为同一模组 `staticID: "ColonyTaskList"`；Steam 创意工坊条目与本地存档不受升级影响。

## v1.0.12 — 2026-12-31

- **修复搬运/送料任务不显示**：拖一排砖块后每格先产生的是「为建造供应」（`ChoreType.BuildFetch`）任务，但它是 `FetchChore`，存放在 `GlobalChoreProvider.fetchMap`（`Dictionary<int, List<FetchChore>>`）里，而旧版只遍历 `choreWorldMap`，所以待认领的搬运/送料任务全部看不见；只有材料送齐 + 无需挖掘后 `Constructable` 才生成「建造」`WorkChore`，这就是列表里只出现一个「建造 砖块」的原因。1.0.12 在 `CollectPending` 中追加遍历 `fetchMap`，过滤、去重、无法完成归类与 `choreWorldMap` 一致。
- **搬运任务的目标**：`FetchChore.chore.gameObject` 不是工地，改取其 `destination`（目标 `Storage`）所在的物体作为名称/格子来源，`为建造供应` 行会显示对应建筑（如「砖块」）与坐标，点击同样跳转。
- 现在列表中也会出现「运送」「储存材料」「为制造供应」「为操作供应」等搬运类分组的「即将进行」条目。
- 封面版本标记更新为 v1.0.12；本机编译通过。

## v1.0.11 — 2026-12-31

- **暂停刷新更合理**：v1.0.10 把暂停时的刷新间隔降到 5 秒，但暂停期间仍可取消/调整订单，恢复后也要等 5 秒才刷新。1.0.11 改为暂停时 **2 秒**一次，并在**暂停/恢复切换的瞬间立即刷新一次**（`lastPaused` 边沿检测）。
- **高分屏坐标修正**：`Draw` 里拖标题、滚动条点击/拖动、滚轮命中原本拿 `Event.mousePosition`（屏幕像素）与经 `scale` 换算的逻辑矩形比较，在 1440p/4K 等 `scale > 1` 屏幕上会错位。现在全部改用 `mouseLogical`（已按 `scale` 换算），高分屏也能正常拖标题与滚动条。
- **点击手感恢复**：v1.0.10 改手动命中后变成鼠标按下即跳转/折叠，按下后拖走也会误触。现在恢复为旧 `GUI.Button` 的手感：`MouseDown` 只记录按在内容行上（`pressInList` 并吞掉事件），`MouseUp` 时仍在内容行上才执行（`HitRowIndex` 命中函数），按下后拖走再松开不触发。
- 封面版本标记更新为 v1.0.11；本机编译通过并实测。

## v1.0.10 — 2026-12-31

- **性能微优化**（面向集成显卡/办公本，按每帧开销优先）：
  - 内容区每行一个的隐形 `GUI.Button` 改为手动命中检测（不再为每行控件分配 IMGUI ID、判定悬停/按下状态）；
  - `OnGUI` 每帧只读一次 `Input.mousePosition`，存为 `mouseLogical` 给 `Draw` 复用；点击状态改用 `Event.current` 判断；
  - `GameUpdatePatch` 缓存已挂载的 `TaskListOverlay` 引用，不再每帧 `GetComponent`；
  - 去掉 `GatherSnapshots` 开头每次清空 `precondIdCache` 的 `Clear()`（`Chore.id` 来自静态 `nextId`、单调递增不复用），前置条件 ID 缓存真正跨刷新生效；
  - `IsRest` / `IsReal` 增加 `ChoreType` 字典缓存（`ChoreType` 是永久单例，结果不变）；
  - 游戏暂停时刷新间隔 1 秒 → 5 秒（1.0.11 已调整为 2 秒 + 切换瞬间刷新）。

## v1.0.9 — 2026-12-29

- **恢复「无法完成」分类**：v1.0.8 为修卡顿把「无法到达」整类关掉后，大多数被封住的任务不再被归入「无法完成」，分类看起来像消失了。1.0.9 改为**只读游戏自己的前置条件快照**判定：遍历每个复制人的 `ChoreConsumer.GetSuceededPreconditionContexts()` / `GetFailedPreconditionContexts()`，用 `failedPreconditionId` 取 `chore.GetPreconditions()[idx].condition.id`，命中 `ChorePreconditions.CanMoveTo / CanMoveToCell / CanMoveToDynamicCell / CanMoveToDynamicCellUntilBegun` 且没有任何复制人成功 → 标为「无法到达」。`GetNavigationCost`、`reachCache` 等自算寻路代码全部删除（**零额外寻路**）。其余原因（条件不满足 / 无人可执行 / 无复制人）保持不变。
- **加强点击防穿透**：新增 Harmony 拦截 `KInputHandler.HandleKeyDown / HandleKeyUp`（输入分发层直接吞掉 `MouseLeft / ShiftMouseLeft / MouseRight`）与 `InterfaceTool.OnKeyDown`；`TaskListOverlay.OnGUI` 记录面板矩形内鼠标按下/按住/松开后的 0.25 秒点击闩锁（`RecentPanelClick`）；连同原有 `PlayerController.OnKeyDown`、`SelectTool / DragTool.OnLeftClickDown` 多层兜底。点任务行跳转镜头、点面板文字/空白都不会再选中下方地图的建筑或方块。
- 封面版本标记更新为 v1.0.9。
- 构建后实机验证：帧率正常、「无法完成」恢复、面板内点击不再穿透。

## v1.0.8 — 2026-12-29

- **修复大存档 8 FPS 卡顿**：v1.0.4 加入的「无法完成 → 无法到达」判定每 0.5 秒对最多 30 条任务 × 每个存活复制人调用 `ChoreConsumer.GetNavigationCost`（不可达任务会把所有复制人挨个试一遍失败寻路，结果 3 秒过期重算），大存档下主线程被拖死。1.0.8 停用自算寻路（`ModConfig.EnableReachabilityCheck = false`；1.0.9 改为读游戏快照后重新启用）。
- 刷新间隔 0.5s → 1.0s；面板折叠时 2.0s；`ChoreProvider` 列表缓存 3 秒（切星球立即重扫）；`L.Chinese` 语言判断缓存 2 秒（不再每帧多次调用 `Localization`）。

## v1.0.7 — 2026-12-26

- **修复**：`TaskListOverlay` 的 `restList` 字段初始化仍是 `new List<string>()`，导致编译错误 `CS0029`；已改为 `new List<RestEntry>()`。
- **文档**：新增 1600×900 创意工坊封面（由最新实机截图合成）、`CHANGELOG.md`、重写 README（双语标题 / 截图 / 仓库说明 / 免责声明）。
- **标题**：模组名改为中英双语含游戏名 `缺氧：任务列表 | Oxygen Not Included: Colony Task List`（清单 / 封面 / README / 工坊文案同步）；封面上方眉标加入「《缺氧》」。

## v1.0.6 — 2026-12-26

- **修复点击穿透**：鼠标位于面板矩形内时，Harmony 拦截 `PlayerController.OnKeyDown` 的 `MouseLeft / ShiftMouseLeft / MouseRight`，并跳过 `SelectTool.OnLeftClickDown` 与 `DragTool.OnLeftClickDown`；点任务行跳转镜头时不再误选背后的建筑与方块。
- **休息小人可点击跳转**：`RestEntry` 记录名字、所在格子与 `HasCell`；展开「休息中」后点击某行姓名即可把镜头移到该小人位置。
- **悬停高亮**：鼠标所在行整行铺暖橙半透明高亮（`ColHover`），任务行、分类头、休息小人、无法完成分类头统一支持。
- **配色**：面板底色不透明度 0.58→0.72，标题条 0.80→0.90，边框与分隔线同步微调，向原生通知面板看齐。

## v1.0.5 — 2026-12-26

- **折叠键再放大**：标题栏折叠键 40×32 点击区、18 号加粗箭头、垫浅色底块；分类条加高到 34px，15 号加粗箭头 + 26×24 底块；整条仍可点。
- **去掉「定位」按钮**：任务行末尾改为整行透明点击层，点任务名、目标或空白处都会跳转到目标格；目标与执行者文字重新分配宽度。
- 底部提示改为“点任务行跳转 · 点分类折叠/展开 · Ctrl+T 隐藏”。

## v1.0.4 — 2026-12-26

- **「无法完成」单独归类**：新增顶部 `▶ 无法完成 ×N` 分类（珊瑚红竖条），不计入「待办」数，汇总栏追加 `· 无法完成 N`；展开后行内右侧红字显示原因：
  - 无法到达：所有存活复制人 `GetNavigationCost(cell, out cost)` 均失败（按任务 id 缓存 3 秒，每次刷新最多新算 30 条）；
  - 条件不满足：`Chore.IsValid()` 为 false；
  - 无人可执行：所有复制人 `IsPermittedOrEnabled` 均为 false；
  - 无复制人：当前星球没有存活复制人。
- **滚轮隔离**：鼠标位于面板上时，Harmony 拦截 `CameraController.OnKeyDown` 的 `ZoomIn / ZoomOut`；面板内任意位置滚轮都只滚动列表。

## v1.0.3 — 2026-12-26

- **折叠键放大**：标题栏折叠键 30×28、14 号箭头；分类条 30px 高、整行可点；「定位」按钮放大到 48×22，行高 38→42。
- **自绘白色滚动条**：放弃 IMGUI 默认滚动条，改为 8px 轨道 + 白色滑块；支持拖动滑块、点击轨道翻页、鼠标滚轮；内容不满一屏时自动隐藏。
- **休息名单可折叠**：`▶ 休息中 ×N`，展开后逐行显示全部姓名（24px 行高、琥珀色圆点），并纳入「展开全部 / 折叠全部」。
- 面板收起后的重开按钮放大到 96×24。

## v1.0.2 — 2026-12-26

- **过滤内部 Chore**：丢弃不属于任何 `ChoreGroup`、名称或 ID 含 `+`、或含 `States` 的任务（如 `AnimInterruptStates+Def`、`AttackStates+Def` 等小动物 AI 状态机项）；清理目标名里的 `<link=…>`、`<b>` 等富文本标签。
- **休息只显示姓名**：睡觉、空闲、放松、如厕、进食、洗手、淋浴、派对、休息治病、乘凉、取暖、打盹等不再列任务，只在顶部显示休息名单。
- **同类型折叠**：按任务名合并为分类条（如 `▶ 挖掘 ×5`），右侧显示 `进行中 X · 待办 Y`；默认折叠，底部有「展开全部 / 折叠全部」。
- **半透明原生风格**：底色不透明度 0.94→0.58，头部 0.80，取消隔行条纹，改用 `▼ / ▶` 折叠条与淡分隔线。

## v1.0.1 — 2026-12-26

- **修复模组不加载**：`mod.yaml` 只保留 `title / description / staticID`，`supportedContent / minimumSupportedBuild / APIVersion / version` 移回 `mod_info.yaml`（此前 `APIVersion: 2` 被忽略，模组按旧版加载，`UserMod2.OnLoad` 从未执行）。
- **快捷键**：F6 → `Ctrl+T`（缺氧原版 F1–F11 为概览页，F6 是管道）；面板隐藏时屏幕左侧常驻「任务列表」小按钮可重新打开。
- 构建脚本自动安装到 `文档\Klei\OxygenNotIncluded\mods\Local\ColonyTaskList`。

## v1.0.0 — 2026-12-26

- 首个公开版：半透明悬浮任务面板，按优先级从高到低排序，显示「进行中 / 即将进行」、优先级数字色块、任务名、目标名称与坐标、执行复制人；支持拖动、折叠、滚轮、点击定位；`F6` 开关（后在 v1.0.1 改为 `Ctrl+T`）。

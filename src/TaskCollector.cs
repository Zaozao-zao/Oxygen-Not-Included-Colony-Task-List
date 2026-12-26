using System;
using System.Collections.Generic;
using UnityEngine;

namespace ColonyTaskList
{
    /// <summary>一行任务数据（对象会被复用，避免每次刷新都产生大量垃圾）。</summary>
    public sealed class TaskRow
    {
        public string TaskName;
        public string TargetName;
        public string WorkerName;
        public string PriorityText;
        public int Priority;
        public int PriorityClass;
        public bool InProgress;
        public bool HasCell;
        public int Cell;
        public int Order;
        public bool Blocked;
        public string Reason;
    }

    /// <summary>休息中的小人：名字 + 所在格子（可点击跳转）。</summary>
    public sealed class RestEntry
    {
        public string Name;
        public int Cell;
        public bool HasCell;
    }

    /// <summary>
    /// 采集当前殖民地真正由复制人执行的任务：
    ///  - 进行中：存活复制人的 ChoreDriver.GetCurrentChore()
    ///  - 即将进行：各 ChoreProvider.choreWorldMap 中已登记、尚未被认领的 Chore
    /// 过滤：
    ///  - 小动物/物件状态机注册的内部 Chore（如 AnimInterruptStates+Def、AttackStates+Def）：不属于 ChoreGroup，名称带 '+'，直接丢弃
    ///  - 休息/个人事务类 Chore（睡觉、空闲、如厕、进食、洗澡等）：不生成任务行，只把小人名字放进 restList
    ///  - KSelectable.GetName() 等返回的富文本 <link="...">..</link> 会被清成纯文本
    /// </summary>
    public static class TaskCollector
    {
        private static readonly HashSet<Chore> pendingSeen = new HashSet<Chore>();
        private static readonly HashSet<int> activeIds = new HashSet<int>();
        private static readonly List<ChoreProvider> providers = new List<ChoreProvider>();
        private static readonly List<ChoreConsumer> consumers = new List<ChoreConsumer>();
        private static readonly Dictionary<int, ReachInfo> reachCache = new Dictionary<int, ReachInfo>();

        // 休息/个人事务类 Chore 的 Id（对应 STRINGS.DUPLICANTS.CHORES.<Id>.NAME）
        private static readonly HashSet<string> RestIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "IDLE", "RELAX", "SLEEP", "FLOORSLEEP", "BREAK_PEE", "USETOILET", "EAT",
            "SHOWER", "WASHHANDS", "PARTY", "RESTDUETODISEASE", "STRESSHEAL",
            "COOLDOWN", "WARMUP", "NARCOLEPSY", "BIONICBEDTIMEMODE", "STRESSIDLE"
        };

        public static int Collect(int worldId, List<TaskRow> rows, List<RestEntry> restList)
        {
            int count = 0;
            pendingSeen.Clear();
            activeIds.Clear();
            restList.Clear();
            GatherConsumers(worldId);

            CollectActive(worldId, rows, restList, ref count);
            CollectPending(worldId, rows, ref count);

            for (int i = 0; i < count; i++) rows[i].Order = i;
            return count;
        }

        // 收集当前星球所有存活复制人的 ChoreConsumer，用于“能否执行 / 能否到达”的判断
        private static void GatherConsumers(int worldId)
        {
            consumers.Clear();
            var minions = Components.LiveMinionIdentities;
            if (minions == null) return;
            for (int i = 0; i < minions.Count; i++)
            {
                try
                {
                    MinionIdentity identity = minions[i];
                    if (identity == null) continue;
                    if (ClusterUtil.GetMyWorldId(identity.gameObject) != worldId) continue;
                    ChoreConsumer consumer = identity.GetComponent<ChoreConsumer>();
                    if (consumer != null) consumers.Add(consumer);
                }
                catch (Exception) { }
            }
        }

        private static void CollectActive(int worldId, List<TaskRow> rows, List<RestEntry> restList, ref int count)
        {
            var minions = Components.LiveMinionIdentities;
            if (minions == null) return;

            for (int i = 0; i < minions.Count; i++)
            {
                MinionIdentity identity = null;
                Chore chore = null;
                try
                {
                    identity = minions[i];
                    if (identity == null) continue;
                    if (ClusterUtil.GetMyWorldId(identity.gameObject) != worldId) continue;
                    ChoreDriver driver = identity.GetComponent<ChoreDriver>();
                    if (driver == null) continue;
                    chore = driver.GetCurrentChore();
                }
                catch (Exception)
                {
                    chore = null;
                }

                if (chore == null || chore.isNull) continue;

                bool complete;
                try { complete = chore.isComplete; }
                catch (Exception) { complete = true; }
                if (complete) continue;

                int choreId;
                try { choreId = chore.id; }
                catch (Exception) { choreId = -1; }
                if (choreId >= 0 && !activeIds.Add(choreId)) continue;

                string worker = null;
                try { worker = Plain(identity.GetProperName()); }
                catch (Exception) { worker = null; }

                ChoreType type = null;
                try { type = chore.choreType; }
                catch (Exception) { type = null; }

                // 休息类：只记录小人姓名与所在格子（展开后可点击跳转）
                if (IsRest(type))
                {
                    if (!string.IsNullOrEmpty(worker))
                    {
                        int restCell = -1;
                        try
                        {
                            restCell = Grid.PosToCell(identity.gameObject);
                            if (!Grid.IsValidCell(restCell)) restCell = -1;
                        }
                        catch (Exception) { restCell = -1; }

                        bool found = false;
                        for (int k = 0; k < restList.Count; k++)
                        {
                            if (restList[k].Name == worker)
                            {
                                restList[k].Cell = restCell;
                                restList[k].HasCell = restCell >= 0;
                                found = true;
                                break;
                            }
                        }
                        if (!found)
                        {
                            RestEntry entry = new RestEntry();
                            entry.Name = worker;
                            entry.Cell = restCell;
                            entry.HasCell = restCell >= 0;
                            restList.Add(entry);
                        }
                    }
                    continue;
                }

                Emit(rows, ref count, chore, worker, true);
            }
        }

        private static void CollectPending(int worldId, List<TaskRow> rows, ref int count)
        {
            int reachBudget = 30;
            string reasonInvalid = L.Pick("条件不满足", "Blocked");
            string reasonNoDupe = L.Pick("无复制人", "No duplicant");
            string reasonNoWorker = L.Pick("无人可执行", "No worker");
            string reasonUnreachable = L.Pick("无法到达", "Unreachable");

            providers.Clear();
            try
            {
                GlobalChoreProvider global = GlobalChoreProvider.Instance;
                if (global != null) providers.Add(global);
            }
            catch (Exception) { }

            try
            {
                var found = UnityEngine.Object.FindObjectsByType<ChoreProvider>(
                    FindObjectsInactive.Exclude, FindObjectsSortMode.None);
                if (found != null)
                {
                    for (int i = 0; i < found.Length; i++)
                    {
                        ChoreProvider p = found[i];
                        if (p != null && !providers.Contains(p)) providers.Add(p);
                    }
                }
            }
            catch (Exception) { }

            for (int pi = 0; pi < providers.Count; pi++)
            {
                ChoreProvider provider = providers[pi];
                if (provider == null) continue;

                Dictionary<int, List<Chore>> map = null;
                try { map = provider.choreWorldMap; }
                catch (Exception) { map = null; }
                if (map == null) continue;

                foreach (KeyValuePair<int, List<Chore>> kv in map)
                {
                    List<Chore> list = kv.Value;
                    if (list == null || list.Count == 0) continue;

                    for (int i = 0; i < list.Count; i++)
                    {
                        Chore chore = list[i];
                        if (chore == null || chore.isNull) continue;
                        if (!pendingSeen.Add(chore)) continue;

                        int choreId;
                        try { choreId = chore.id; }
                        catch (Exception) { choreId = -1; }
                        if (choreId >= 0 && activeIds.Contains(choreId)) continue;

                        ChoreType type = null;
                        try { type = chore.choreType; }
                        catch (Exception) { type = null; }

                        // 只保留复制人真正能做的任务：过滤状态机内部 Chore 与休息类
                        if (IsRest(type)) continue;
                        if (!IsReal(type)) continue;

                        try
                        {
                            if (chore.driver != null) continue;
                            if (chore.isComplete) continue;
                        }
                        catch (Exception) { continue; }

                        int targetWorld = -1;
                        GameObject go = null;
                        try
                        {
                            go = chore.gameObject;
                            if (go != null)
                            {
                                int cell = Grid.PosToCell(go);
                                if (Grid.IsValidCell(cell)) targetWorld = Grid.WorldIdx[cell];
                            }
                        }
                        catch (Exception) { targetWorld = -1; }
                        if (kv.Key != worldId && targetWorld != worldId) continue;

                        bool valid;
                        try { valid = chore.IsValid(); }
                        catch (Exception) { valid = false; }

                        Emit(rows, ref count, chore, null, false);
                        TaskRow row = rows[count - 1];

                        // 归类“无法完成”的原因
                        if (consumers.Count == 0)
                        {
                            row.Blocked = true;
                            row.Reason = reasonNoDupe;
                            continue;
                        }
                        if (!valid)
                        {
                            row.Blocked = true;
                            row.Reason = reasonInvalid;
                            continue;
                        }
                        if (!AnyPermitted(type, chore))
                        {
                            row.Blocked = true;
                            row.Reason = reasonNoWorker;
                            continue;
                        }
                        if (row.HasCell && !CanReachAny(choreId, row.Cell, ref reachBudget))
                        {
                            row.Blocked = true;
                            row.Reason = reasonUnreachable;
                        }
                    }
                }
            }
        }

        private static void Emit(List<TaskRow> rows, ref int count, Chore chore, string worker, bool inProgress)
        {
            TaskRow row;
            if (count < rows.Count) row = rows[count];
            else
            {
                row = new TaskRow();
                rows.Add(row);
            }
            count++;

            row.InProgress = inProgress;
            row.WorkerName = worker;
            row.TaskName = "?";
            row.TargetName = "";
            row.PriorityText = "-";
            row.HasCell = false;
            row.Cell = -1;
            row.Priority = 0;
            row.PriorityClass = 0;
            row.Blocked = false;
            row.Reason = null;

            try
            {
                var p = chore.masterPriority;
                row.Priority = p.priority_value;
                row.PriorityClass = (int)p.priority_class;
                row.PriorityText = row.Priority > 0 ? row.Priority.ToString() : "-";
            }
            catch (Exception) { }

            try
            {
                var type = chore.choreType;
                if (type != null)
                {
                    string n = Plain(type.Name);
                    if (string.IsNullOrEmpty(n)) n = type.Id;
                    if (!string.IsNullOrEmpty(n)) row.TaskName = n;
                }
            }
            catch (Exception) { }

            try
            {
                GameObject go = chore.gameObject;
                if (go != null)
                {
                    string target = null;
                    KSelectable selectable = go.GetComponent<KSelectable>();
                    if (selectable != null)
                    {
                        try { target = Plain(selectable.GetName()); }
                        catch (Exception) { target = null; }
                    }
                    if (string.IsNullOrEmpty(target)) target = CleanObjectName(go.name);

                    string text = target ?? "";
                    int cell = Grid.PosToCell(go);
                    if (Grid.IsValidCell(cell))
                    {
                        row.Cell = cell;
                        row.HasCell = true;
                        var xy = Grid.CellToXY(cell);
                        if (!string.IsNullOrEmpty(text)) text += " · ";
                        text += xy.x + "," + xy.y;
                    }
                    row.TargetName = text;
                }
            }
            catch (Exception) { }
        }

        private static string CleanObjectName(string raw)
        {
            if (string.IsNullOrEmpty(raw)) return "";
            string s = raw.Replace("(Clone)", "").Trim();
            return Plain(s);
        }

        // 去掉 <link="...">、</link>、<b> 等游戏富文本标签
        public static string Plain(string text)
        {
            if (string.IsNullOrEmpty(text)) return "";
            if (text.IndexOf('<') < 0) return text.Trim();
            var sb = new System.Text.StringBuilder(text.Length);
            bool inTag = false;
            for (int i = 0; i < text.Length; i++)
            {
                char c = text[i];
                if (c == '<') { inTag = true; continue; }
                if (c == '>') { inTag = false; continue; }
                if (!inTag) sb.Append(c);
            }
            return sb.ToString().Trim();
        }

        // 休息/个人事务类任务
        private static bool IsRest(ChoreType type)
        {
            if (type == null) return false;
            string id = type.Id ?? "";
            if (id.Length > 0 && RestIds.Contains(id)) return true;
            string name = type.Name ?? "";
            return name.IndexOf("休息", StringComparison.Ordinal) >= 0
                || name.IndexOf("空闲", StringComparison.Ordinal) >= 0
                || name.IndexOf("睡觉", StringComparison.Ordinal) >= 0;
        }

        // 复制人真实任务：名称/ID 不带 '+'（状态机内部 Chore 形如 AnimInterruptStates+Def），且属于某个 ChoreGroup
        private static bool IsReal(ChoreType type)
        {
            if (type == null) return false;
            string name = type.Name ?? "";
            string id = type.Id ?? "";
            if (name.Length == 0) return false;
            if (name.IndexOf('+') >= 0 || id.IndexOf('+') >= 0) return false;
            if (name.IndexOf("States", StringComparison.Ordinal) >= 0) return false;
            ChoreGroup[] groups = null;
            try { groups = type.groups; }
            catch (Exception) { groups = null; }
            return groups != null && groups.Length > 0;
        }

        // 是否至少有一个复制人“被允许/已启用”这类任务（权限、优先级开关、特性禁用等）
        private static bool AnyPermitted(ChoreType type, Chore chore)
        {
            for (int i = 0; i < consumers.Count; i++)
            {
                ChoreConsumer consumer = consumers[i];
                if (consumer == null) continue;
                try
                {
                    if (consumer.IsPermittedOrEnabled(type, chore)) return true;
                }
                catch (Exception) { return true; }
            }
            return false;
        }

        private sealed class ReachInfo
        {
            public bool Reachable;
            public float Expire;
        }

        // 是否至少有一个复制人能寻路到达该格子；结果按任务 id 缓存 3 秒，每次刷新最多新算 30 条
        private static bool CanReachAny(int choreId, int cell, ref int budget)
        {
            float now = Time.unscaledTime;
            ReachInfo info;
            bool cached = reachCache.TryGetValue(choreId, out info);
            if (cached && now < info.Expire) return info.Reachable;
            if (budget <= 0) return !cached || info.Reachable;
            budget--;

            bool ok = false;
            bool evaluated = false;
            for (int i = 0; i < consumers.Count; i++)
            {
                ChoreConsumer consumer = consumers[i];
                if (consumer == null) continue;
                try
                {
                    int cost;
                    if (consumer.GetNavigationCost(cell, out cost))
                    {
                        ok = true;
                        evaluated = true;
                        break;
                    }
                    evaluated = true;
                }
                catch (Exception) { }
            }
            if (!evaluated) ok = true;   // 接口异常时不误报为不可达

            if (!cached)
            {
                if (reachCache.Count > 4000) reachCache.Clear();
                info = new ReachInfo();
                reachCache[choreId] = info;
            }
            info.Reachable = ok;
            info.Expire = now + 3f;
            return ok;
        }

        public static void Sort(List<TaskRow> rows, int count)
        {
            if (count > 1) rows.Sort(0, count, RowComparer.Instance);
        }

        private sealed class RowComparer : IComparer<TaskRow>
        {
            public static readonly RowComparer Instance = new RowComparer();

            public int Compare(TaskRow a, TaskRow b)
            {
                int c = b.Priority.CompareTo(a.Priority);
                if (c != 0) return c;
                c = b.PriorityClass.CompareTo(a.PriorityClass);
                if (c != 0) return c;
                c = (b.InProgress ? 1 : 0).CompareTo(a.InProgress ? 1 : 0);
                if (c != 0) return c;
                c = string.Compare(a.TaskName ?? "", b.TaskName ?? "", StringComparison.Ordinal);
                if (c != 0) return c;
                c = string.Compare(a.TargetName ?? "", b.TargetName ?? "", StringComparison.Ordinal);
                if (c != 0) return c;
                return a.Order.CompareTo(b.Order);
            }
        }
    }
}

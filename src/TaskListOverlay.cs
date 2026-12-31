using System;
using System.Collections.Generic;
using UnityEngine;

namespace ColonyTaskList
{
    /// <summary>
    /// 悬浮任务面板（Unity IMGUI）。半透明深色原生风格：
    ///  - 标题栏 ▼ 折叠按钮放大（30x28 点击区）；分类条 30px 高、整行可点，箭头更大；
    ///  - 休息类任务折叠为“▶ 休息中 ×N”，展开后逐行列出全部姓名；
    ///  - 自绘白色滚动条（可拖动、点轨道翻页、滚轮），不依赖 IMGUI 默认深色滚动条；
    ///  - “定位”按钮放大到 48x22；Ctrl+T 显示/隐藏；拖标题移动。
    /// </summary>
    public sealed class TaskListOverlay : MonoBehaviour
    {
        private const float HeaderHeight = 36f;
        private const float GroupHeight = 34f;
        private const float RestNameHeight = 24f;
        private const float RowHeight = 42f;
        private const float FooterHeight = 22f;
        private const string PrefVisible = "ColonyTaskList.Visible";
        private const string RestKey = "\u0001rest";
        private const string BlockedKey = "\u0001blocked";

        private sealed class DispRow
        {
            public int Kind;        // 0 = 休息分类头，1 = 任务分类头，2 = 任务行，3 = 休息人名行
            public string Key;
            public string Left;
            public string Right;
            public bool Expanded;
            public int TaskIndex;
            public float Y;
            public float Height;
        }

        private static readonly List<TaskRow> rows = new List<TaskRow>();
        private static readonly List<RestEntry> restList = new List<RestEntry>();
        private static readonly List<DispRow> disp = new List<DispRow>();
        private static readonly HashSet<string> expandedGroups = new HashSet<string>();
        private static readonly Dictionary<string, List<int>> groups = new Dictionary<string, List<int>>();
        private static readonly List<int> blockedIndices = new List<int>();
        private static readonly List<string> groupKeys = new List<string>();
        private static readonly List<string> toggleKeys = new List<string>();

        private static bool prefsLoaded;
        private static bool visible = true;
        private static bool collapsed;
        private static bool dragging;
        private static bool scrollDrag;
        private static bool loggedError;
        private static float scrollGrab;
        private static Vector2 dragOffset;
        private static Vector2 panelPos = new Vector2(float.NaN, float.NaN);
        private static Vector2 scroll;
        private static float nextRefresh;
        private static float lastPanelClickTime = -999f;
        // 1.0.10：每帧只读一次鼠标坐标，OnGUI 算好后存这里，Draw 直接复用。
        private static Vector2 mouseLogical;
        private static int rowCount;
        private static int activeCount;
        private static int pendingCount;
        private static int dispCount;
        private static int blockedCount;
        private static float contentHeight;
        private static string summaryText = "";
        private static string footerText = "";
        private static string pendingToggle;
        // 1.0.11：暂停状态边沿检测 + 内容区“按下→松开”两阶段点击
        private static bool lastPaused;
        private static bool pressInList;

        // 配色：低透明度深色 + 琥珀强调
        private static readonly Color ColBg = new Color(0.085f, 0.105f, 0.135f, 0.72f);
        private static readonly Color ColHeader = new Color(0.160f, 0.200f, 0.260f, 0.90f);
        private static readonly Color ColHover = new Color(0.800f, 0.500f, 0.180f, 0.42f);
        private static readonly Color ColBorder = new Color(1f, 1f, 1f, 0.10f);
        private static readonly Color ColDivider = new Color(1f, 1f, 1f, 0.055f);
        private static readonly Color ColGroupBg = new Color(1f, 1f, 1f, 0.045f);
        private static readonly Color ColTitle = new Color(0.950f, 0.965f, 0.980f, 1f);
        private static readonly Color ColText = new Color(0.890f, 0.915f, 0.940f, 1f);
        private static readonly Color ColMuted = new Color(0.600f, 0.660f, 0.720f, 1f);
        private static readonly Color ColAmber = new Color(1.000f, 0.720f, 0.280f, 1f);
        private static readonly Color ColBadgeText = new Color(0.050f, 0.060f, 0.075f, 1f);
        private static readonly Color ColPriHigh = new Color(0.950f, 0.360f, 0.300f, 1f);
        private static readonly Color ColPriMid = new Color(0.980f, 0.640f, 0.260f, 1f);
        private static readonly Color ColPriLow = new Color(0.930f, 0.820f, 0.400f, 1f);
        private static readonly Color ColPriMin = new Color(0.520f, 0.600f, 0.690f, 1f);
        private static readonly Color ColBarTrack = new Color(1f, 1f, 1f, 0.16f);
        private static readonly Color ColBarThumb = new Color(1f, 1f, 1f, 0.88f);
        private static readonly Color ColWarn = new Color(1f, 0.48f, 0.36f, 1f);
        private static readonly Color ColFoldBg = new Color(1f, 1f, 1f, 0.10f);

        private Texture2D white;
        private static Rect panelRect;
        private static float overlayScale = 1f;
        private GUIStyle titleStyle;
        private GUIStyle countStyle;
        private GUIStyle nameStyle;
        private GUIStyle subStyle;
        private GUIStyle workerStyle;
        private GUIStyle statusActiveStyle;
        private GUIStyle statusNextStyle;
        private GUIStyle badgeStyle;
        private GUIStyle emptyStyle;
        private GUIStyle footerStyle;
        private GUIStyle smallButtonStyle;
        private GUIStyle locateStyle;
        private GUIStyle reopenStyle;
        private GUIStyle foldStyle;
        private GUIStyle triStyle;
        private GUIStyle groupStyle;
        private GUIStyle groupCountStyle;
        private GUIStyle restListStyle;
        private GUIStyle blockedStyle;
        private GUIStyle reasonStyle;

        /// <summary>1.0.9：刚在面板上按过鼠标键（0.25 秒内）；配合 PointerOverPanel 做点击防穿透的保险。</summary>
        public static bool RecentPanelClick
        {
            get { return Time.unscaledTime - lastPanelClickTime < 0.25f; }
        }

        /// <summary>鼠标当前是否停在任务面板（含标题栏/底栏）上；用于拦截相机滚轮缩放。</summary>
        public static bool PointerOverPanel
        {
            get
            {
                try
                {
                    if (!visible) return false;
                    if (Game.Instance == null || !Game.Instance.GameStarted()) return false;
                    if (overlayScale <= 0f || panelRect.width <= 0f) return false;
                    Vector3 m = Input.mousePosition;
                    float gx = m.x / overlayScale;
                    float gy = (Screen.height - m.y) / overlayScale;
                    return panelRect.Contains(new Vector2(gx, gy));
                }
                catch (Exception)
                {
                    return false;
                }
            }
        }

        private void Update()
        {
            if (!prefsLoaded)
            {
                prefsLoaded = true;
                visible = PlayerPrefs.GetInt(PrefVisible, 1) != 0;
            }

            if (TogglePressed())
            {
                ToggleVisible();
            }

            // 1.0.11：暂停/恢复的瞬间立即刷新一次（1.0.10 要等下一次 5 秒定时才能看到变化）。
            bool paused = IsGamePaused();
            if (paused != lastPaused)
            {
                lastPaused = paused;
                nextRefresh = 0f;
            }

            if (visible && Time.unscaledTime >= nextRefresh)
            {
                // 1.0.11：暂停时仍可取消/调整订单，列表需要跟着变，降频改为 2 秒（1.0.10 为 5 秒）。
                nextRefresh = Time.unscaledTime + (paused ? 2f : (collapsed ? 2f : ModConfig.RefreshInterval));
                try
                {
                    Refresh();
                }
                catch (Exception ex)
                {
                    if (!loggedError)
                    {
                        loggedError = true;
                        Debug.LogWarning("[ColonyTaskList] refresh failed: " + ex);
                    }
                }
            }
        }

        // 1.0.10：读取游戏自身的暂停状态；读不到就按「未暂停」处理，不影响原有刷新节奏。
        private static bool IsGamePaused()
        {
            try
            {
                SpeedControlScreen speed = SpeedControlScreen.Instance;
                return speed != null && speed.IsPaused;
            }
            catch (Exception)
            {
                return false;
            }
        }

        private static bool TogglePressed()
        {
            if (!Input.GetKeyDown(ModConfig.ToggleKey)) return false;
            if (ModConfig.ToggleNeedsCtrl && !(Input.GetKey(KeyCode.LeftControl) || Input.GetKey(KeyCode.RightControl))) return false;
            return true;
        }

        private static void ToggleVisible()
        {
            visible = !visible;
            pressInList = false;
            PlayerPrefs.SetInt(PrefVisible, visible ? 1 : 0);
            if (visible) nextRefresh = 0f;
        }

        private static void Refresh()
        {
            string fmt = L.Pick("进行中 {0} · 待办 {1}", "Active {0} · Next {1}");
            footerText = L.Pick("点任务行跳转 · 点分类折叠/展开 · Ctrl+T 隐藏", "Click task to jump · group to fold · Ctrl+T hide");

            if (Game.Instance == null || !Game.Instance.GameStarted() || ClusterManager.Instance == null)
            {
                rowCount = 0;
                activeCount = 0;
                blockedCount = 0;
                pendingCount = 0;
                summaryText = string.Format(fmt, 0, 0);
                restList.Clear();
                BuildDisplay();
                return;
            }

            int worldId = ClusterManager.Instance.activeWorldId;
            int total = TaskCollector.Collect(worldId, rows, restList);
            TaskCollector.Sort(rows, total);

            int active = 0;
            int blocked = 0;
            for (int i = 0; i < total; i++)
            {
                if (rows[i].InProgress) active++;
                else if (rows[i].Blocked) blocked++;
            }
            rowCount = total;
            activeCount = active;
            blockedCount = blocked;
            pendingCount = total - active - blocked;
            summaryText = string.Format(fmt, activeCount, pendingCount);
            if (blockedCount > 0)
            {
                summaryText = summaryText + L.Pick(" · 无法完成 " + blockedCount, " · Blocked " + blockedCount);
            }
            BuildDisplay();
        }

        private static DispRow Disp(int index)
        {
            if (index < disp.Count) return disp[index];
            DispRow d = new DispRow();
            disp.Add(d);
            return d;
        }

        private static void BuildDisplay()
        {
            dispCount = 0;
            contentHeight = 0f;
            groupKeys.Clear();
            toggleKeys.Clear();
            groups.Clear();
            float y = 0f;

            // 无法完成：单独一类，行内标注原因
            blockedIndices.Clear();
            for (int i = 0; i < rowCount; i++)
            {
                if (rows[i].Blocked) blockedIndices.Add(i);
            }
            if (blockedIndices.Count > 0)
            {
                bool blockedOpen = expandedGroups.Contains(BlockedKey);
                DispRow bd = Disp(dispCount);
                bd.Kind = 4;
                bd.Key = BlockedKey;
                bd.Left = L.Pick("无法完成", "Blocked") + " ×" + blockedIndices.Count;
                bd.Right = L.Pick("需处理", "Needs attention");
                bd.Expanded = blockedOpen;
                bd.TaskIndex = -1;
                bd.Y = y;
                bd.Height = GroupHeight;
                dispCount++;
                y += GroupHeight;
                toggleKeys.Add(BlockedKey);
                if (blockedOpen)
                {
                    int blimit = Mathf.Min(blockedIndices.Count, ModConfig.MaxRows);
                    for (int k = 0; k < blimit; k++)
                    {
                        DispRow c = Disp(dispCount);
                        c.Kind = 2;
                        c.Key = BlockedKey;
                        c.Left = null;
                        c.Right = null;
                        c.Expanded = true;
                        c.TaskIndex = blockedIndices[k];
                        c.Y = y;
                        c.Height = RowHeight;
                        dispCount++;
                        y += RowHeight;
                    }
                }
            }

            // 休息名单：折叠分类，展开后逐行显示姓名
            if (restList.Count > 0)
            {
                bool restOpen = expandedGroups.Contains(RestKey);
                DispRow d = Disp(dispCount);
                d.Kind = 0;
                d.Key = RestKey;
                d.Left = L.Pick("休息中", "Resting") + " ×" + restList.Count;
                d.Right = L.Pick(restList.Count + " 人", restList.Count + " resting");
                d.Expanded = restOpen;
                d.TaskIndex = -1;
                d.Y = y;
                d.Height = GroupHeight;
                dispCount++;
                y += GroupHeight;
                toggleKeys.Add(RestKey);

                if (restOpen)
                {
                    for (int k = 0; k < restList.Count; k++)
                    {
                        DispRow c = Disp(dispCount);
                        c.Kind = 3;
                        c.Key = RestKey;
                        c.Left = restList[k].Name;
                        c.Right = null;
                        c.Expanded = true;
                        c.TaskIndex = k;
                        c.Y = y;
                        c.Height = RestNameHeight;
                        dispCount++;
                        y += RestNameHeight;
                    }
                }
            }

            for (int i = 0; i < rowCount; i++)
            {
                TaskRow r = rows[i];
                if (r.Blocked) continue;
                string key = r.TaskName ?? "?";
                List<int> list;
                if (!groups.TryGetValue(key, out list))
                {
                    list = new List<int>();
                    groups.Add(key, list);
                    groupKeys.Add(key);
                }
                list.Add(i);
            }

            string actWord = L.Pick("进行中", "Active");
            string nextWord = L.Pick("待办", "Next");
            for (int g = 0; g < groupKeys.Count; g++)
            {
                string key = groupKeys[g];
                List<int> list = groups[key];
                int active = 0;
                for (int k = 0; k < list.Count; k++)
                {
                    if (rows[list[k]].InProgress) active++;
                }
                int pending = list.Count - active;
                bool expanded = expandedGroups.Contains(key);

                DispRow d = Disp(dispCount);
                d.Kind = 1;
                d.Key = key;
                d.Left = key + " ×" + list.Count;
                if (active > 0 && pending > 0) d.Right = actWord + " " + active + " · " + nextWord + " " + pending;
                else if (active > 0) d.Right = actWord + " " + active;
                else d.Right = nextWord + " " + pending;
                d.Expanded = expanded;
                d.TaskIndex = -1;
                d.Y = y;
                d.Height = GroupHeight;
                dispCount++;
                y += GroupHeight;
                toggleKeys.Add(key);

                if (expanded)
                {
                    int limit = Mathf.Min(list.Count, ModConfig.MaxRows);
                    for (int k = 0; k < limit; k++)
                    {
                        DispRow c = Disp(dispCount);
                        c.Kind = 2;
                        c.Key = key;
                        c.Left = null;
                        c.Right = null;
                        c.Expanded = true;
                        c.TaskIndex = list[k];
                        c.Y = y;
                        c.Height = RowHeight;
                        dispCount++;
                        y += RowHeight;
                    }
                }
            }
            contentHeight = y;
        }

        private static bool AllGroupsExpanded()
        {
            if (toggleKeys.Count == 0) return false;
            for (int i = 0; i < toggleKeys.Count; i++)
            {
                if (!expandedGroups.Contains(toggleKeys[i])) return false;
            }
            return true;
        }

        private static void ToggleAllGroups()
        {
            if (AllGroupsExpanded()) expandedGroups.Clear();
            else
            {
                for (int i = 0; i < toggleKeys.Count; i++) expandedGroups.Add(toggleKeys[i]);
            }
            BuildDisplay();
        }

        private void OnGUI()
        {
            if (Game.Instance == null || Game.IsQuitting()) return;
            if (!Game.Instance.GameStarted()) return;

            EnsureStyles();
            if (white == null)
            {
                white = new Texture2D(1, 1);
                white.SetPixel(0, 0, Color.white);
                white.Apply();
                white.hideFlags = HideFlags.HideAndDontSave;
            }

            float scale = Mathf.Max(1f, Mathf.Min(Screen.height / 1080f, 2.2f));
            float sw = Screen.width / scale;
            float sh = Screen.height / scale;
            overlayScale = scale;

            if (!visible)
            {
                Matrix4x4 hiddenMatrix = GUI.matrix;
                GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1f));
                try
                {
                    if (GUI.Button(new Rect(8f, 76f, 96f, 24f), L.Pick("任务列表", "Task List"), reopenStyle))
                    {
                        ToggleVisible();
                    }
                }
                finally
                {
                    GUI.matrix = hiddenMatrix;
                }
                return;
            }

            if (float.IsNaN(panelPos.x))
            {
                panelPos = new Vector2(14f, Mathf.Min(132f, sh * 0.2f));
            }
            ClampPanel(sw, sh);

            float maxList = Mathf.Max(120f, sh * 0.62f);
            float listHeight = collapsed ? 0f : (dispCount == 0 ? 34f : Mathf.Min(contentHeight + 2f, maxList));
            float totalHeight = HeaderHeight + listHeight + (collapsed ? 0f : FooterHeight);
            panelRect = new Rect(panelPos.x, panelPos.y, ModConfig.PanelWidth, totalHeight);

            // 1.0.10：鼠标坐标每帧只读一次（Input.mousePosition 是跨托管/非托管边界的 native call），
            // 存成静态字段给 Draw 复用；点击状态改用 Event.current 判断，不再连问 6 次 Input.GetMouseButton。
            // 坐标仍用 Input.mousePosition 换算：此处的 GUI.matrix 尚未缩放，用 Event.mousePosition
            // 会受游戏自身矩阵影响，语义不如 Input 稳定。
            Vector3 rawMouse = Input.mousePosition;
            mouseLogical = new Vector2(rawMouse.x / scale, (Screen.height - rawMouse.y) / scale);

            // 1.0.9：只要在面板矩形内按下/按住/松开鼠标，就记录一次“面板点击”，
            // 让 ClickGuard 即使遇到坐标/时序偏差也能吞掉这次世界点击。
            Event e0 = Event.current;
            if (e0 != null && panelRect.Contains(mouseLogical) &&
                (e0.type == EventType.MouseDown || e0.type == EventType.MouseUp || e0.type == EventType.MouseDrag) &&
                (e0.button == 0 || e0.button == 1))
            {
                lastPanelClickTime = Time.unscaledTime;
            }

            Matrix4x4 oldMatrix = GUI.matrix;
            GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1f));
            try
            {
                Draw(sw, sh, listHeight);
            }
            finally
            {
                GUI.matrix = oldMatrix;
            }
        }

        private void Draw(float sw, float sh, float listHeight)
        {
            Rect header = new Rect(panelRect.x, panelRect.y, panelRect.width, HeaderHeight);
            Rect foldRect = new Rect(panelRect.x + 2f, panelRect.y + 2f, 40f, 32f);

            // 1.0.11：事件坐标是屏幕像素，而面板矩形是经 scale 换算的逻辑坐标；统一改用 mouseLogical
            // （OnGUI 里由 Input.mousePosition / scale 算好），修复 1440p/4K 等 scale>1 时拖标题、
            // 滚动条与滚轮命中错位的问题。
            Event e = Event.current;
            if (e != null)
            {
                if (e.type == EventType.MouseDown && e.button == 0 && header.Contains(mouseLogical) && !foldRect.Contains(mouseLogical))
                {
                    dragging = true;
                    dragOffset = mouseLogical - panelPos;
                    e.Use();
                }
                else if (dragging && e.type == EventType.MouseDrag)
                {
                    panelPos = mouseLogical - dragOffset;
                    ClampPanel(sw, sh);
                    panelRect.x = panelPos.x;
                    panelRect.y = panelPos.y;
                    header.x = panelPos.x;
                    header.y = panelPos.y;
                    foldRect.x = panelPos.x + 2f;
                    foldRect.y = panelPos.y + 2f;
                    e.Use();
                }
                else if (dragging && e.type == EventType.MouseUp)
                {
                    dragging = false;
                    e.Use();
                }
            }

            // 半透明底 + 1px 细边框
            Fill(panelRect, ColBg);
            Fill(header, ColHeader);
            Fill(new Rect(panelRect.x, panelRect.y, panelRect.width, 1f), ColBorder);
            Fill(new Rect(panelRect.x, panelRect.y + panelRect.height - 1f, panelRect.width, 1f), ColBorder);
            Fill(new Rect(panelRect.x, panelRect.y, 1f, panelRect.height), ColBorder);
            Fill(new Rect(panelRect.x + panelRect.width - 1f, panelRect.y, 1f, panelRect.height), ColBorder);
            Fill(new Rect(panelRect.x, panelRect.y + HeaderHeight - 1f, panelRect.width, 1f), ColBorder);

            Fill(foldRect, ColFoldBg);
            GUI.Label(foldRect, collapsed ? "▶" : "▼", foldStyle);
            GUI.Label(new Rect(panelRect.x + 48f, panelRect.y + 8f, 88f, 20f), L.Pick("任务列表", "Task List"), titleStyle);
            GUI.Label(new Rect(panelRect.x + 118f, panelRect.y + 10f, panelRect.width - 126f, 18f), summaryText, countStyle);
            if (GUI.Button(foldRect, "", GUIStyle.none))
            {
                collapsed = !collapsed;
                if (!collapsed) nextRefresh = 0f;
            }

            if (collapsed) return;

            float listTop = panelRect.y + HeaderHeight + 2f;
            if (dispCount == 0)
            {
                GUI.Label(new Rect(panelRect.x + 8f, listTop, panelRect.width - 16f, 32f), L.Pick("暂无任务", "No tasks"), emptyStyle);
            }
            else
            {
                float viewW = ModConfig.PanelWidth - 14f;
                float contentW = viewW - 16f;
                Rect view = new Rect(panelRect.x + 6f, listTop, viewW, listHeight);
                float maxScroll = Mathf.Max(0f, contentHeight - listHeight);
                scroll.y = Mathf.Clamp(scroll.y, 0f, maxScroll);
                scroll.x = 0f;

                // 自绘白色滚动条：轨道 + 滑块
                Rect barRect = new Rect(view.x + view.width - 11f, view.y + 1f, 8f, view.height - 2f);
                bool needBar = maxScroll > 0f;
                float thumbH = 0f;
                float thumbY = 0f;
                if (needBar)
                {
                    thumbH = Mathf.Max(36f, barRect.height * listHeight / Mathf.Max(1f, contentHeight));
                    thumbY = barRect.y + (barRect.height - thumbH) * (scroll.y / maxScroll);
                }

                Event ev = Event.current;
                if (ev != null && ev.type == EventType.ScrollWheel && panelRect.Contains(mouseLogical))
                {
                    scroll.y = Mathf.Clamp(scroll.y + ev.delta.y * 30f, 0f, maxScroll);
                    ev.Use();
                }

                if (ev != null)
                {
                    if (needBar && ev.type == EventType.MouseDown && ev.button == 0)
                    {
                        Rect thumbHit = new Rect(barRect.x - 4f, thumbY, barRect.width + 8f, thumbH);
                        if (thumbHit.Contains(mouseLogical))
                        {
                            scrollDrag = true;
                            scrollGrab = mouseLogical.y - thumbY;
                            ev.Use();
                        }
                        else if (barRect.Contains(mouseLogical))
                        {
                            scroll.y = Mathf.Clamp(scroll.y + (mouseLogical.y < thumbY ? -listHeight : listHeight), 0f, maxScroll);
                            ev.Use();
                        }
                    }
                    else if (scrollDrag && ev.type == EventType.MouseDrag)
                    {
                        float travel = Mathf.Max(1f, barRect.height - thumbH);
                        float t = Mathf.Clamp01((mouseLogical.y - scrollGrab - barRect.y) / travel);
                        scroll.y = t * maxScroll;
                        ev.Use();
                    }
                    else if (scrollDrag && ev.type == EventType.MouseUp)
                    {
                        scrollDrag = false;
                        ev.Use();
                    }
                }

                if (needBar)
                {
                    thumbY = barRect.y + (barRect.height - thumbH) * (scroll.y / Mathf.Max(0.0001f, maxScroll));
                    Fill(barRect, ColBarTrack);
                    Fill(new Rect(barRect.x, thumbY, barRect.width, thumbH), scrollDrag ? Color.white : ColBarThumb);
                }

                // 鼠标位置（换算为逻辑坐标，用于行悬停高亮）
                // 1.0.10：复用 OnGUI 已算好的 mouseLogical，不再重复读 Input.mousePosition。
                Vector2 mousePos = mouseLogical;
                bool mouseInList = mousePos.x >= view.x && mousePos.x <= view.x + contentW && mousePos.y >= view.y && mousePos.y <= view.y + listHeight;

                // 1.0.10：内容区的点击改成手动命中检测，替代原来每行一个隐形 GUI.Button
                // （Button 每帧要为每个控件分配 ID、判定悬停与按下状态，16 行 × 60 帧 ≈ 每秒 960 次）。
                // 1.0.11：恢复“按下并在行内松开才触发”的手感（与旧 GUI.Button 一致）：
                //          MouseDown 只记录按在内容行上并吞掉事件，MouseUp 时仍在内容行上才执行；
                //          按下后拖走再松开不触发，避免误按即跳转/折叠。
                // 在进入裁剪区之前先定位命中行，出裁剪区后统一执行，避免裁剪坐标系换算出错。
                int hitIndex = -1;
                if (ev != null && ev.button == 0)
                {
                    if (ev.type == EventType.MouseDown)
                    {
                        pressInList = HitRowIndex(mousePos, view, listHeight) >= 0;
                        if (pressInList) ev.Use();
                    }
                    else if (ev.type == EventType.MouseUp)
                    {
                        bool wasPress = pressInList;
                        pressInList = false;
                        if (wasPress)
                        {
                            hitIndex = HitRowIndex(mousePos, view, listHeight);
                            if (hitIndex >= 0) ev.Use();
                        }
                    }
                }

                // 内容区（自绘裁剪 + 手动滚动）
                GUI.BeginClip(view);
                float top = scroll.y;
                float bottom = top + listHeight;
                for (int i = 0; i < dispCount; i++)
                {
                    DispRow d = disp[i];
                    if (d.Y + d.Height < top) continue;
                    if (d.Y > bottom) break;
                    float y = d.Y - top;
                    bool hover = mouseInList && mousePos.y >= view.y + y && mousePos.y < view.y + y + d.Height;
                    if (d.Kind == 0) DrawRestHeaderRow(d, contentW, y, hover);
                    else if (d.Kind == 4) DrawBlockedHeaderRow(d, contentW, y, hover);
                    else if (d.Kind == 1) DrawGroupRow(d, contentW, y, hover);
                    else if (d.Kind == 2 && d.TaskIndex >= 0 && d.TaskIndex < rowCount) DrawTaskRow(rows[d.TaskIndex], contentW, y, hover);
                    else if (d.Kind == 3) DrawRestNameRow(d, contentW, y, hover);
                }
                GUI.EndClip();

                // 1.0.10：执行命中的行点击（分类头 → 折叠/展开；任务行/休息人名行 → 跳转镜头）
                if (hitIndex >= 0)
                {
                    DispRow hd = disp[hitIndex];
                    if (hd.Kind == 0 || hd.Kind == 1 || hd.Kind == 4)
                    {
                        pendingToggle = hd.Key;
                    }
                    else if (hd.Kind == 2)
                    {
                        if (hd.TaskIndex >= 0 && hd.TaskIndex < rowCount) JumpTo(rows[hd.TaskIndex]);
                    }
                    else if (hd.Kind == 3)
                    {
                        if (hd.TaskIndex >= 0 && hd.TaskIndex < restList.Count)
                        {
                            RestEntry entry = restList[hd.TaskIndex];
                            if (entry != null && entry.HasCell) JumpCell(entry.Cell);
                        }
                    }
                    if (ev != null) ev.Use();
                }

                if (pendingToggle != null)
                {
                    string key = pendingToggle;
                    pendingToggle = null;
                    if (expandedGroups.Contains(key)) expandedGroups.Remove(key);
                    else expandedGroups.Add(key);
                    BuildDisplay();
                }
            }

            float footerY = panelRect.y + HeaderHeight + listHeight + 2f;
            GUI.Label(new Rect(panelRect.x + 10f, footerY + 1f, panelRect.width - 112f, 18f), footerText, footerStyle);
            if (toggleKeys.Count > 0)
            {
                bool allExpanded = AllGroupsExpanded();
                if (GUI.Button(new Rect(panelRect.x + panelRect.width - 98f, footerY, 90f, 20f), allExpanded ? L.Pick("折叠全部", "Fold all") : L.Pick("展开全部", "Expand all"), locateStyle))
                {
                    ToggleAllGroups();
                }
            }
        }

        // 1.0.11：鼠标逻辑坐标命中的内容行下标（不在列表内容区内返回 -1），供按下/松开两阶段点击判定复用。
        private static int HitRowIndex(Vector2 mousePos, Rect view, float listHeight)
        {
            if (mousePos.x < view.x || mousePos.x > view.x + view.width - 16f) return -1;
            if (mousePos.y < view.y || mousePos.y > view.y + listHeight) return -1;
            float contentY = mousePos.y - view.y + scroll.y;
            for (int i = 0; i < dispCount; i++)
            {
                DispRow d = disp[i];
                if (contentY >= d.Y && contentY < d.Y + d.Height) return i;
            }
            return -1;
        }

        private void DrawRestHeaderRow(DispRow d, float contentW, float y, bool hover)
        {
            Fill(new Rect(0f, y, contentW, d.Height), hover ? ColHover : ColGroupBg);
            Fill(new Rect(0f, y + 3f, 3f, d.Height - 6f), ColAmber);
            Fill(new Rect(4f, y + 5f, 26f, 24f), ColFoldBg);
            GUI.Label(new Rect(4f, y + 5f, 26f, 24f), d.Expanded ? "▼" : "▶", triStyle);
            GUI.Label(new Rect(36f, y + 7f, contentW - 164f, 20f), d.Left, groupStyle);
            GUI.Label(new Rect(contentW - 120f, y + 8f, 112f, 18f), d.Right, groupCountStyle);
            Fill(new Rect(0f, y + d.Height - 1f, contentW, 1f), ColDivider);
        }

        private void DrawRestNameRow(DispRow d, float contentW, float y, bool hover)
        {
            if (hover) Fill(new Rect(0f, y, contentW, d.Height), ColHover);
            Fill(new Rect(32f, y + 10f, 5f, 5f), ColAmber);
            GUI.Label(new Rect(44f, y + 2f, contentW - 52f, 18f), d.Left, restListStyle);
            Fill(new Rect(0f, y + d.Height - 1f, contentW, 1f), ColDivider);
        }

        private void DrawBlockedHeaderRow(DispRow d, float contentW, float y, bool hover)
        {
            Fill(new Rect(0f, y, contentW, d.Height), hover ? ColHover : ColGroupBg);
            Fill(new Rect(0f, y + 3f, 3f, d.Height - 6f), ColWarn);
            Fill(new Rect(6f, y + 5f, 26f, 24f), ColFoldBg);
            GUI.Label(new Rect(6f, y + 5f, 26f, 24f), d.Expanded ? "▼" : "▶", triStyle);
            GUI.Label(new Rect(38f, y + 7f, contentW - 174f, 20f), d.Left, blockedStyle);
            GUI.Label(new Rect(contentW - 122f, y + 8f, 114f, 18f), d.Right, groupCountStyle);
            Fill(new Rect(0f, y + d.Height - 1f, contentW, 1f), ColDivider);
        }

        private void DrawGroupRow(DispRow d, float contentW, float y, bool hover)
        {
            Fill(new Rect(0f, y, contentW, d.Height), hover ? ColHover : ColGroupBg);
            Fill(new Rect(4f, y + 5f, 26f, 24f), ColFoldBg);
            GUI.Label(new Rect(4f, y + 5f, 26f, 24f), d.Expanded ? "▼" : "▶", triStyle);
            GUI.Label(new Rect(36f, y + 7f, contentW - 166f, 20f), d.Left, groupStyle);
            GUI.Label(new Rect(contentW - 126f, y + 8f, 118f, 18f), d.Right, groupCountStyle);
            Fill(new Rect(0f, y + d.Height - 1f, contentW, 1f), ColDivider);
        }

        private void DrawTaskRow(TaskRow r, float contentW, float y, bool hover)
        {
            if (hover) Fill(new Rect(0f, y, contentW, RowHeight - 1f), ColHover);
            Fill(new Rect(6f, y + 10f, 28f, 22f), PriorityColor(r.Priority));
            GUI.Label(new Rect(6f, y + 10f, 28f, 22f), r.PriorityText, badgeStyle);
            GUI.Label(new Rect(40f, y + 2f, contentW - 140f, 20f), r.TaskName, nameStyle);
            if (r.Blocked)
                GUI.Label(new Rect(contentW - 136f, y + 3f, 130f, 18f), r.Reason ?? "", reasonStyle);
            else if (r.InProgress)
                GUI.Label(new Rect(contentW - 100f, y + 3f, 94f, 18f), L.Pick("进行中", "Active"), statusActiveStyle);
            else
                GUI.Label(new Rect(contentW - 100f, y + 3f, 94f, 18f), L.Pick("即将进行", "Next"), statusNextStyle);

            GUI.Label(new Rect(40f, y + 22f, contentW - 148f, 18f), r.TargetName, subStyle);
            if (!string.IsNullOrEmpty(r.WorkerName))
                GUI.Label(new Rect(contentW - 104f, y + 22f, 98f, 18f), r.WorkerName, workerStyle);
            Fill(new Rect(0f, y + RowHeight - 1f, contentW, 1f), ColDivider);
        }

        private static void JumpTo(TaskRow r)
        {
            if (r == null || !r.HasCell) return;
            JumpCell(r.Cell);
        }

        private static void JumpCell(int cell)
        {
            try
            {
                CameraController cam = CameraController.Instance;
                if (cam == null) return;
                if (!Grid.IsValidCell(cell)) return;
                Vector3 pos = Grid.CellToPosCCC(cell, Grid.SceneLayer.Move);
                cam.CameraGoTo(pos, 1.2f, false);
            }
            catch (Exception) { }
        }

        private static void ClampPanel(float sw, float sh)
        {
            float maxX = Mathf.Max(0f, sw - ModConfig.PanelWidth);
            float maxY = Mathf.Max(0f, sh - 84f);
            panelPos = new Vector2(Mathf.Clamp(panelPos.x, 0f, maxX), Mathf.Clamp(panelPos.y, 0f, maxY));
        }

        private void Fill(Rect r, Color c)
        {
            Color old = GUI.color;
            GUI.color = c;
            GUI.DrawTexture(r, white);
            GUI.color = old;
        }

        private static Color PriorityColor(int p)
        {
            if (p >= 8) return ColPriHigh;
            if (p >= 6) return ColPriMid;
            if (p >= 4) return ColPriLow;
            return ColPriMin;
        }

        private void EnsureStyles()
        {
            if (titleStyle != null) return;

            Font font = null;
            try
            {
                font = Font.CreateDynamicFontFromOSFont(
                    new string[] { "Microsoft YaHei", "微软雅黑", "PingFang SC", "Noto Sans CJK SC", "SimHei", "Source Han Sans SC", "Arial" }, 14);
            }
            catch (Exception)
            {
                font = null;
            }

            titleStyle = BaseLabel(font, 15, FontStyle.Bold, TextAnchor.MiddleLeft);
            titleStyle.normal.textColor = ColTitle;

            countStyle = BaseLabel(font, 12, FontStyle.Normal, TextAnchor.MiddleLeft);
            countStyle.normal.textColor = ColMuted;

            nameStyle = BaseLabel(font, 13, FontStyle.Normal, TextAnchor.MiddleLeft);
            nameStyle.normal.textColor = ColText;

            subStyle = BaseLabel(font, 11, FontStyle.Normal, TextAnchor.MiddleLeft);
            subStyle.normal.textColor = ColMuted;

            workerStyle = BaseLabel(font, 11, FontStyle.Normal, TextAnchor.MiddleRight);
            workerStyle.normal.textColor = ColAmber;

            statusActiveStyle = BaseLabel(font, 12, FontStyle.Bold, TextAnchor.MiddleRight);
            statusActiveStyle.normal.textColor = ColAmber;

            statusNextStyle = BaseLabel(font, 12, FontStyle.Normal, TextAnchor.MiddleRight);
            statusNextStyle.normal.textColor = ColMuted;

            badgeStyle = BaseLabel(font, 14, FontStyle.Bold, TextAnchor.MiddleCenter);
            badgeStyle.normal.textColor = ColBadgeText;

            emptyStyle = BaseLabel(font, 13, FontStyle.Normal, TextAnchor.MiddleCenter);
            emptyStyle.normal.textColor = ColMuted;

            footerStyle = BaseLabel(font, 11, FontStyle.Normal, TextAnchor.MiddleLeft);
            footerStyle.normal.textColor = ColMuted;

            foldStyle = BaseLabel(font, 18, FontStyle.Bold, TextAnchor.MiddleCenter);
            foldStyle.normal.textColor = ColTitle;

            triStyle = BaseLabel(font, 15, FontStyle.Bold, TextAnchor.MiddleCenter);
            triStyle.normal.textColor = ColText;

            groupStyle = BaseLabel(font, 13, FontStyle.Bold, TextAnchor.MiddleLeft);
            groupStyle.normal.textColor = ColTitle;

            groupCountStyle = BaseLabel(font, 11, FontStyle.Normal, TextAnchor.MiddleRight);
            groupCountStyle.normal.textColor = ColMuted;

            restListStyle = BaseLabel(font, 12, FontStyle.Normal, TextAnchor.MiddleLeft);
            restListStyle.normal.textColor = ColText;

            blockedStyle = BaseLabel(font, 13, FontStyle.Bold, TextAnchor.MiddleLeft);
            blockedStyle.normal.textColor = ColWarn;

            reasonStyle = BaseLabel(font, 12, FontStyle.Normal, TextAnchor.MiddleRight);
            reasonStyle.normal.textColor = ColWarn;

            smallButtonStyle = new GUIStyle(GUI.skin.button);
            smallButtonStyle.font = font;
            smallButtonStyle.fontSize = 13;
            smallButtonStyle.alignment = TextAnchor.MiddleCenter;
            smallButtonStyle.padding = new RectOffset(0, 0, 0, 0);
            smallButtonStyle.margin = new RectOffset(0, 0, 0, 0);

            locateStyle = new GUIStyle(smallButtonStyle);
            locateStyle.fontSize = 12;

            reopenStyle = new GUIStyle(smallButtonStyle);
            reopenStyle.fontSize = 12;
        }

        private static GUIStyle BaseLabel(Font font, int size, FontStyle style, TextAnchor anchor)
        {
            GUIStyle s = new GUIStyle(GUI.skin.label);
            if (font != null) s.font = font;
            s.fontSize = size;
            s.fontStyle = style;
            s.alignment = anchor;
            s.wordWrap = false;
            s.richText = false;
            s.clipping = TextClipping.Clip;
            s.padding = new RectOffset(0, 0, 0, 0);
            s.margin = new RectOffset(0, 0, 0, 0);
            return s;
        }
    }
}

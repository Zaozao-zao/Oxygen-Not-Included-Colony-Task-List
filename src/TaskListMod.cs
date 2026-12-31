using System;
using System.Reflection;
using HarmonyLib;
using KMod;
using UnityEngine;

namespace ColonyTaskList
{
    /// <summary>全局配置：改快捷键、面板宽度、刷新间隔都在这里。</summary>
    public static class ModConfig
    {
        public const string Version = "1.0.12";

        // 缺氧的 F1–F11 被原版概览页占用（F6 就是管道概览），所以用 Ctrl+T。
        public const KeyCode ToggleKey = KeyCode.T;
        public const bool ToggleNeedsCtrl = true;

        // 1.0.9：改用游戏自己算好的前置条件快照判断「无法到达」，不再额外寻路（零寻路开销）。
        // 如遇极端性能问题可改为 false（只是不显示「无法到达」这一种原因）。
        public const bool EnableReachabilityCheck = true;

        public const float RefreshInterval = 1.0f;   // 1.0.7 为 0.5f
        public const float PanelWidth = 372f;
        public const int MaxRows = 300;   // 单个分类展开后最多显示的任务数
    }

    /// <summary>双语文本：跟随游戏语言（中文环境用中文，其余用英文）。</summary>
    public static class L
    {
        // 1.0.8：语言判断缓存 2 秒，避免 IMGUI 每帧多次调用 Localization。
        private static bool cachedChinese;
        private static float nextLangCheck;

        public static bool Chinese
        {
            get
            {
                float now = Time.unscaledTime;
                if (now >= nextLangCheck)
                {
                    nextLangCheck = now + 2f;
                    try
                    {
                        string code = Localization.GetCurrentLanguageCode();
                        cachedChinese = !string.IsNullOrEmpty(code) && code.StartsWith("zh", StringComparison.OrdinalIgnoreCase);
                    }
                    catch (Exception)
                    {
                        cachedChinese = false;
                    }
                }
                return cachedChinese;
            }
        }

        public static string Pick(string cn, string en)
        {
            return Chinese ? cn : en;
        }
    }

    /// <summary>模组入口：KMod.UserMod2（mod_info.yaml 里 APIVersion: 2 时游戏才会调用 OnLoad）。</summary>
    public sealed class TaskListMod : UserMod2
    {
        public override void OnLoad(Harmony harmony)
        {
            try
            {
                harmony.PatchAll(typeof(TaskListMod).Assembly);
                Debug.Log("[ColonyTaskList] v" + ModConfig.Version + " loaded.");
            }
            catch (Exception ex)
            {
                Debug.LogError("[ColonyTaskList] OnLoad failed: " + ex);
            }
        }
    }

    /// <summary>借 Game.Update 把悬浮面板组件挂到 Game 物体上。</summary>
    [HarmonyPatch(typeof(Game), "Update")]
    public static class GameUpdatePatch
    {
        // 1.0.10：缓存已挂载的面板组件引用，避免每帧调用 GetComponent 遍历组件数组。
        // 用 Unity 重载的 == null 判断，被销毁的组件会正确判为 null，换存档后仍会自动重挂。
        private static TaskListOverlay attachedOverlay;

        private static void Postfix(Game __instance)
        {
            if (__instance == null) return;
            if (attachedOverlay != null) return;

            attachedOverlay = __instance.GetComponent<TaskListOverlay>();
            if (attachedOverlay == null)
            {
                attachedOverlay = __instance.gameObject.AddComponent<TaskListOverlay>();
                Debug.Log("[ColonyTaskList] overlay attached");
            }
        }
    }

    /// <summary>
    /// 鼠标停在任务面板上时，拦截游戏相机的滚轮缩放（Action.ZoomIn / ZoomOut），
    /// 这样滚轮只滚动任务列表，不会同时把游戏镜头放大缩小。
    /// </summary>
    [HarmonyPatch(typeof(CameraController), "OnKeyDown")]
    public static class CameraZoomBlockPatch
    {
        private static bool Prefix(KButtonEvent __0)
        {
            try
            {
                if (__0 == null) return true;
                if (!TaskListOverlay.PointerOverPanel) return true;
                if (__0.IsAction(global::Action.ZoomIn) || __0.IsAction(global::Action.ZoomOut)) return false;
            }
            catch (Exception) { }
            return true;
        }
    }

    /// <summary>面板上的鼠标点击守卫：返回 true 表示这个按键事件应被吞掉，不再传给游戏世界。</summary>
    internal static class ClickGuard
    {
        internal static bool Blocked(KButtonEvent e)
        {
            try
            {
                if (!(TaskListOverlay.PointerOverPanel || TaskListOverlay.RecentPanelClick) || e == null) return false;
                return e.IsAction(global::Action.MouseLeft)
                    || e.IsAction(global::Action.ShiftMouseLeft)
                    || e.IsAction(global::Action.MouseRight);
            }
            catch (Exception)
            {
                return false;
            }
        }

        internal static bool OverPanel
        {
            get
            {
                try { return TaskListOverlay.PointerOverPanel || TaskListOverlay.RecentPanelClick; }
                catch (Exception) { return false; }
            }
        }
    }

    /// <summary>鼠标在面板上时，PlayerController 不再处理左键/右键（防止点击任务行时同时选中后面的建筑/方块或下达工具指令）。</summary>
    [HarmonyPatch(typeof(PlayerController), "OnKeyDown")]
    public static class PlayerClickBlockPatch
    {
        private static bool Prefix(KButtonEvent __0)
        {
            return !ClickGuard.Blocked(__0);
        }
    }

    /// <summary>兜底：鼠标在面板上时禁止 SelectTool 的左键选中。</summary>
    [HarmonyPatch(typeof(SelectTool), "OnLeftClickDown")]
    public static class SelectClickBlockPatch
    {
        private static bool Prefix()
        {
            return !ClickGuard.OverPanel;
        }
    }

    /// <summary>兜底：鼠标在面板上时禁止拖拽类工具（挖掘/建造等）从左键开始操作世界。</summary>
    [HarmonyPatch(typeof(DragTool), "OnLeftClickDown")]
    public static class DragClickBlockPatch
    {
        private static bool Prefix()
        {
            return !ClickGuard.OverPanel;
        }
    }

    /// <summary>1.0.9 最强兜底：在输入分发层就吞掉面板上的鼠标左右键，任何工具都收不到这次点击。</summary>
    [HarmonyPatch(typeof(KInputHandler), "HandleKeyDown")]
    public static class InputHandlerDownBlockPatch
    {
        private static bool Prefix(KButtonEvent __0)
        {
            return !ClickGuard.Blocked(__0);
        }
    }

    [HarmonyPatch(typeof(KInputHandler), "HandleKeyUp")]
    public static class InputHandlerUpBlockPatch
    {
        private static bool Prefix(KButtonEvent __0)
        {
            return !ClickGuard.Blocked(__0);
        }
    }

    /// <summary>1.0.9 兜底：鼠标在面板上时禁止当前工具（SelectTool 等）的 OnKeyDown 处理。</summary>
    [HarmonyPatch(typeof(InterfaceTool), "OnKeyDown")]
    public static class InterfaceToolKeyBlockPatch
    {
        private static bool Prefix(KButtonEvent __0)
        {
            return !ClickGuard.Blocked(__0);
        }
    }
}

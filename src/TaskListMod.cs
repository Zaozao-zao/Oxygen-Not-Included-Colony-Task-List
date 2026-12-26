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
        public const string Version = "1.0.7";

        // 缺氧的 F1–F11 被原版概览页占用（F6 就是管道概览），所以用 Ctrl+T。
        public const KeyCode ToggleKey = KeyCode.T;
        public const bool ToggleNeedsCtrl = true;

        public const float RefreshInterval = 0.5f;
        public const float PanelWidth = 372f;
        public const int MaxRows = 300;   // 单个分类展开后最多显示的任务数
    }

    /// <summary>双语文本：跟随游戏语言（中文环境用中文，其余用英文）。</summary>
    public static class L
    {
        public static bool Chinese
        {
            get
            {
                try
                {
                    string code = Localization.GetCurrentLanguageCode();
                    return !string.IsNullOrEmpty(code) && code.StartsWith("zh", StringComparison.OrdinalIgnoreCase);
                }
                catch (Exception)
                {
                    return false;
                }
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
        private static void Postfix(Game __instance)
        {
            if (__instance == null) return;
            if (__instance.GetComponent<TaskListOverlay>() == null)
            {
                __instance.gameObject.AddComponent<TaskListOverlay>();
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
                if (!TaskListOverlay.PointerOverPanel || e == null) return false;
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
                try { return TaskListOverlay.PointerOverPanel; }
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
}

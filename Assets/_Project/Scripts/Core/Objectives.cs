using System;
using System.Collections.Generic;
using UnityEngine;

namespace Invasion.Core
{
    /// <summary>
    /// UI-BASE-01 (tab Mục tiêu): mục tiêu chính của khu hiện tại và các nhiệm vụ phụ đã phát hiện.
    /// Khu/cắt cảnh gọi SetMain/AddSide; HUD và màn hành trang chỉ đọc.
    /// </summary>
    public static class Objectives
    {
        private static readonly List<string> side = new List<string>();

        public static string Main { get; private set; }
        public static IReadOnlyList<string> Side => side;
        public static event Action Changed;

        public static void SetMain(string text)
        {
            if (Main == text) return;
            Main = text;
            Changed?.Invoke();
        }

        public static void AddSide(string text)
        {
            if (string.IsNullOrEmpty(text) || side.Contains(text)) return;
            side.Add(text);
            Changed?.Invoke();
        }

        public static void CompleteSide(string text)
        {
            if (side.Remove(text)) Changed?.Invoke();
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            Main = null;
            side.Clear();
            Changed = null;
        }
    }
}

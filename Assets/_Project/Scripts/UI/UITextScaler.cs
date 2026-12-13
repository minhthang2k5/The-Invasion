using System.Collections.Generic;
using Invasion.Core;
using TMPro;
using UnityEngine;

namespace Invasion.UI
{
    /// <summary>
    /// UI-SET-01 (GDD 11 trợ năng): gắn lên Canvas, nhân cỡ chữ mọi TMP_Text bên dưới theo Settings (Thường / Lớn).
    /// Nhớ cỡ gốc ở Awake nên đổi qua lại không bị cộng dồn. Chữ sinh từ mẫu (toast, dòng nhặt đồ) lấy cỡ của mẫu đã nhân.
    /// </summary>
    public class UITextScaler : MonoBehaviour
    {
        private readonly Dictionary<TMP_Text, float> baseSizes = new Dictionary<TMP_Text, float>();

        private void Awake()
        {
            foreach (var t in GetComponentsInChildren<TMP_Text>(true))
                baseSizes[t] = t.fontSize;
            Apply();
        }

        private void OnEnable() => Settings.Changed += Apply;
        private void OnDisable() => Settings.Changed -= Apply;

        private void Apply()
        {
            float scale = Settings.TextScale;
            foreach (var pair in baseSizes)
                if (pair.Key != null) pair.Key.fontSize = pair.Value * scale;
        }
    }
}

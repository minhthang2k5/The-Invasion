using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Invasion.UI
{
    // MEC-08 / UI-BASE-01: một ô bấm được trong danh sách của máy súng / máy giáp (súng, giáp, đá ở tab Nâng cấp;
    // vật phẩm đặc biệt ở tab Trang bị): icon, tên, dòng phụ, chữ trạng thái bên phải.
    public class GearListItem : MonoBehaviour
    {
        [SerializeField] private Button button;
        [SerializeField] private Image background;
        [SerializeField] private Image icon;
        [SerializeField] private Image glow;
        [SerializeField] private TMP_Text nameText;
        [SerializeField] private TMP_Text subText;
        [SerializeField] private TMP_Text stateText;
        [SerializeField] private Sprite normal;
        [SerializeField] private Sprite selected;

        public void Bind(Action onClick, Action onEnter, Action onExit)
        {
            button.onClick.RemoveAllListeners();
            if (onClick != null) button.onClick.AddListener(() => onClick());
            if (!TryGetComponent(out PointerHover hover)) hover = gameObject.AddComponent<PointerHover>();
            hover.Entered = onEnter;
            hover.Exited = onExit;
        }

        public void Show(Sprite sprite, Color accent, string title, string sub, string state, bool isSelected, bool dimmed)
        {
            icon.sprite = sprite;
            icon.enabled = sprite != null;
            icon.color = dimmed ? new Color(1f, 1f, 1f, 0.35f) : Color.white;
            accent.a = dimmed ? 0.12f : 0.5f;
            glow.color = accent;
            nameText.text = title;
            nameText.color = dimmed ? new Color(0.62f, 0.68f, 0.76f) : Color.white;
            subText.text = sub ?? "";
            stateText.text = state ?? "";
            background.sprite = isSelected ? selected : normal;
        }
    }
}

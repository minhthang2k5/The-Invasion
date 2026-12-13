using System.Collections.Generic;
using Invasion.Data;
using Invasion.Player;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Invasion.UI
{
    // UI-HUD-01: vũ khí đang dùng. Súng: số đạn + hàng viên đạn; dao: thanh hồi chiêu.
    // Đổi hình theo vũ khí vừa dùng (chém -> dao, bắn/nạp -> súng).
    public class WeaponHUD : MonoBehaviour
    {
        [SerializeField] private Image border;
        [SerializeField] private Image icon;
        [SerializeField] private TMP_Text number;
        [SerializeField] private TMP_Text total;
        [SerializeField] private TMP_Text caption;
        [SerializeField] private RectTransform bulletRow;
        [SerializeField] private Image bulletTemplate;
        [SerializeField] private GameObject knifeBar;
        [SerializeField] private RectTransform knifeFill;

        [Header("Màu")]
        [SerializeField] private Color normalColor = new Color(0.16f, 0.63f, 1f);
        [SerializeField] private Color lowColor = new Color(1f, 0.67f, 0.18f);
        [SerializeField] private Color reloadColor = new Color(0.35f, 0.88f, 1f);
        [SerializeField] private Color idleColor = new Color(0.52f, 0.57f, 0.69f);
        [SerializeField] private Color emptyColor = new Color(0.17f, 0.2f, 0.32f);

        private readonly List<Image> bullets = new List<Image>();
        private PlayerCombat combat;

        private void Start()
        {
            combat = FindAnyObjectByType<PlayerCombat>();
            if (combat == null) gameObject.SetActive(false);
        }

        private void LateUpdate()
        {
            WeaponConfig weapon = combat.LastWeapon;
            if (weapon == null) return;
            bool gun = weapon.kind == WeaponKind.Gun;
            bool limited = gun && weapon.magazineSize > 0;
            bool reloading = gun && combat.IsReloading;
            bool low = limited && !reloading && combat.Ammo <= weapon.lowAmmo;

            icon.sprite = weapon.sprite;
            icon.color = reloading ? new Color(1f, 1f, 1f, 0.4f) : Color.white;
            border.color = low ? lowColor : idleColor;

            if (!gun) number.text = "DAO";
            else if (reloading) number.text = "NẠP...";
            else number.text = limited ? combat.Ammo.ToString() : "∞";
            number.color = reloading ? reloadColor : low ? lowColor : Color.white;
            number.fontSize = reloading ? 34f : 52f;
            total.text = limited && !reloading ? "/" + weapon.magazineSize : "";
            total.color = idleColor;

            caption.text = reloading ? "Đang nạp đạn" : low ? "SẮP HẾT ĐẠN" : weapon.displayName.ToUpper();
            caption.color = reloading ? reloadColor : low ? lowColor : idleColor;

            ShowBullets(limited ? weapon.magazineSize : 0, reloading, low);

            knifeBar.SetActive(!gun);
            if (gun) return;
            knifeFill.anchorMax = new Vector2(combat.KnifeReady01, 1f);
            knifeFill.GetComponent<Image>().color = combat.KnifeReady01 >= 1f ? normalColor : idleColor;
        }

        private void ShowBullets(int count, bool reloading, bool low)
        {
            float step = count > 0 ? bulletRow.rect.width / count : 0f;
            while (bullets.Count < count) bullets.Add(Instantiate(bulletTemplate, bulletRow));

            int filled = reloading ? Mathf.FloorToInt(combat.Reload01 * count) : combat.Ammo;
            Color full = reloading ? reloadColor : low ? lowColor : normalColor;
            for (int i = 0; i < bullets.Count; i++)
            {
                bool used = i < count;
                bullets[i].gameObject.SetActive(used);
                if (!used) continue;
                RectTransform rect = bullets[i].rectTransform;
                rect.anchorMin = rect.anchorMax = new Vector2(0f, 0.5f);
                rect.pivot = new Vector2(0f, 0.5f);
                rect.anchoredPosition = new Vector2(i * step, 0f);
                rect.sizeDelta = new Vector2(Mathf.Min(8f, step * 0.72f), 22f);
                bullets[i].color = i < filled ? full : emptyColor;
            }
        }
    }
}

using System.Collections.Generic;
using Invasion.Data;
using Invasion.Player;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Invasion.UI
{
    // UI-HUD-01: vũ khí đang dùng. Súng: số đạn + hàng viên đạn; dao: thanh hồi chiêu.
    // Ô lục giác bên trái: kỹ năng đặc biệt của súng, đầy dần bằng dải cầu vồng, đầy thì bốc lửa.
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

        [Header("Kỹ năng đặc biệt")]
        [SerializeField] private GameObject skillSlot;
        [SerializeField] private Image skillFill;
        [SerializeField] private Image skillBorder;
        [SerializeField] private Image skillStar;
        [SerializeField] private Image skillFlame;
        [SerializeField] private TMP_Text skillSeconds;
        [SerializeField] private Sprite[] flameFrames;
        [SerializeField] private float flameFps = 18f;

        [Header("Màu")]
        [SerializeField] private Color normalColor = new Color(0.16f, 0.63f, 1f);
        [SerializeField] private Color lowColor = new Color(1f, 0.67f, 0.18f);
        [SerializeField] private Color reloadColor = new Color(0.35f, 0.88f, 1f);
        [SerializeField] private Color idleColor = new Color(0.52f, 0.57f, 0.69f);
        [SerializeField] private Color emptyColor = new Color(0.17f, 0.2f, 0.32f);

        private readonly List<Image> bullets = new List<Image>();
        private PlayerCombat combat;
        private Sprite defaultSkillIcon;
        private int shownSeconds = -1;

        private void Start()
        {
            defaultSkillIcon = skillStar.sprite; // súng chưa có biểu tượng riêng thì dùng ngôi sao
            combat = FindAnyObjectByType<PlayerCombat>();
            if (combat == null) gameObject.SetActive(false);
        }

        private void LateUpdate()
        {
            UpdateSkill();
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
            number.fontSize = reloading ? 30f : 50f;
            total.text = limited && !reloading ? "/" + weapon.magazineSize : "";
            total.color = idleColor;

            bool skillReady = !reloading && !low && combat.SkillReady;
            caption.text = reloading ? "Đang nạp đạn" : low ? "SẮP HẾT ĐẠN" : skillReady ? "KỸ NĂNG SẴN SÀNG" : weapon.displayName.ToUpper();
            caption.color = reloading ? reloadColor : low ? lowColor : skillReady ? Rainbow(0.35f) : idleColor;

            ShowBullets(limited ? weapon.magazineSize : 0, reloading, low);

            knifeBar.SetActive(!gun);
            if (gun) return;
            knifeFill.anchorMax = new Vector2(combat.KnifeReady01, 1f);
            knifeFill.GetComponent<Image>().color = combat.KnifeReady01 >= 1f ? normalColor : idleColor;
        }

        private static Color Rainbow(float saturation) =>
            Color.HSVToRGB(Mathf.Repeat(Time.unscaledTime * 0.5f, 1f), saturation, 1f);

        private void UpdateSkill()
        {
            skillSlot.SetActive(combat.HasSkill);
            if (!combat.HasSkill) return;

            bool ready = combat.SkillReady;
            skillFill.fillAmount = combat.Skill01;
            skillFill.color = ready ? Color.white : new Color(1f, 1f, 1f, 0.7f);
            skillBorder.color = ready ? Rainbow(0.35f) : idleColor;
            Sprite icon = combat.Gun.skillIcon;
            skillStar.sprite = icon != null ? icon : defaultSkillIcon;
            skillStar.enabled = ready;
            skillFlame.enabled = ready;
            // Time.time: pause thì lửa đứng yên.
            if (ready) skillFlame.sprite = flameFrames[(int)(Time.time * flameFps) % flameFrames.Length];

            int seconds = ready ? 0 : Mathf.CeilToInt(combat.SkillRemaining);
            if (seconds == shownSeconds) return;
            shownSeconds = seconds;
            skillSeconds.text = seconds > 0 ? seconds + "s" : "";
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
                rect.sizeDelta = new Vector2(Mathf.Min(8f, step * 0.72f), 20f);
                bullets[i].color = i < filled ? full : emptyColor;
            }
        }
    }
}

using Invasion.Player;
using UnityEngine;

namespace Invasion.Boss
{
    // BOSS-01: tiện ích dùng chung cho đòn đánh của Nữ vương (sprite sinh bằng code, kiểm tra trúng người chơi).
    public static class BossFx
    {
        private static Sprite white, ellipse, drop;

        /// <summary>Ô trắng 1x1 unit, dùng cho thanh máu.</summary>
        public static Sprite White
        {
            get
            {
                if (white != null) return white;
                var tex = new Texture2D(4, 4, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point };
                var px = new Color[16];
                for (int i = 0; i < px.Length; i++) px[i] = Color.white;
                tex.SetPixels(px);
                tex.Apply();
                white = Sprite.Create(tex, new Rect(0, 0, 4, 4), new Vector2(0.5f, 0.5f), 4f);
                return white;
            }
        }

        /// <summary>Elip mờ dần ra rìa, rộng 4 unit x cao 1 unit, dùng làm vòng cảnh báo trên sàn.</summary>
        public static Sprite Ellipse
        {
            get
            {
                if (ellipse != null) return ellipse;
                const int w = 128, h = 32;
                var tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
                var px = new Color[w * h];
                for (int y = 0; y < h; y++)
                    for (int x = 0; x < w; x++)
                    {
                        float dx = (x + 0.5f) / w * 2f - 1f, dy = (y + 0.5f) / h * 2f - 1f;
                        float d = Mathf.Sqrt(dx * dx + dy * dy);          // 0 tâm .. 1 rìa
                        float fill = Mathf.Clamp01((1f - d) * 2.2f) * 0.55f;
                        float ring = Mathf.Clamp01(1f - Mathf.Abs(d - 0.92f) / 0.08f);
                        px[y * w + x] = new Color(1f, 1f, 1f, Mathf.Clamp01(fill + ring));
                    }
                tex.SetPixels(px);
                tex.Apply();
                ellipse = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), w / 4f);
                return ellipse;
            }
        }

        /// <summary>Giọt nước tròn đường kính 1 unit, mép mềm, có đốm sáng.</summary>
        public static Sprite Drop
        {
            get
            {
                if (drop != null) return drop;
                const int s = 32;
                var tex = new Texture2D(s, s, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
                var px = new Color[s * s];
                for (int y = 0; y < s; y++)
                    for (int x = 0; x < s; x++)
                    {
                        var p = new Vector2((x + 0.5f) / s * 2f - 1f, (y + 0.5f) / s * 2f - 1f);
                        float d = p.magnitude;
                        float shine = Mathf.Clamp01(1f - (p - new Vector2(-0.3f, 0.35f)).magnitude / 0.4f);
                        float v = Mathf.Lerp(0.82f, 1f, shine);
                        px[y * s + x] = new Color(v, v, v, Mathf.Clamp01((1f - d) * 5f));
                    }
                tex.SetPixels(px);
                tex.Apply();
                drop = Sprite.Create(tex, new Rect(0, 0, s, s), new Vector2(0.5f, 0.5f), s);
                return drop;
            }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() { white = null; ellipse = null; drop = null; }

        /// <summary>Người chơi còn đánh được không (sống, ngoài trạm an toàn).</summary>
        public static bool CanHurt(PlayerHealth player) =>
            player != null && !player.IsDead &&
            !(player.TryGetComponent(out PlayerOxygen oxygen) && oxygen.InSafeZone);

        /// <summary>Gây sát thương cho người chơi nếu vùng chữ nhật chạm vào họ. Bất tử/dash do PlayerHealth tự xử lý.</summary>
        public static bool HitPlayerInBox(Vector2 center, Vector2 size, float damage, float angle = 0f)
        {
            foreach (Collider2D c in Physics2D.OverlapBoxAll(center, size, angle))
            {
                var player = c.GetComponentInParent<PlayerHealth>();
                if (player == null || !CanHurt(player)) continue;
                player.TakeDamage(damage);
                return true;
            }
            return false;
        }
    }
}

using Invasion.CameraSystem;
using Invasion.World;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Invasion.EditorTools
{
    /// <summary>
    /// LVL-B4-04: đại sảnh boss sau cửa Khu 4 (ngai vỏ sò, rose window, cột san hô dát vàng). Nằm ngang ở x 460..500, cùng độ cao sàn.
    /// Ảnh do Docs/ArtPreview/zone5/royal_art.py xuất. Boss Vua người cá làm sau; chạy lại an toàn (Build của Khu 4 gọi hàm này).
    /// </summary>
    public static partial class Zone4Builder
    {
        private const string BossDir = "Assets/_Project/Art/Levels/Zone4Boss";
        private const float BX0 = 460f, BLength = 40f;

        private static void BossHall(Zone3Info z3)
        {
            var zone = new GameObject("Khu4_Boss").transform;
            float cx = BX0 + BLength * 0.5f;
            Sprite halo = Import(Dir + "/halo", 64f, Center);
            Sprite bubble = Import(Zone1Dir + "/bubble", 64f, Center);
            Vector2 layerPivot = new Vector2(0.5f, 108f / 820f);

            // ---- tường lớn: bốn cạnh
            var walls = new GameObject("Walls");
            walls.transform.SetParent(zone, false);
            Box(walls, new Vector2(cx, FloorY - 1.5f), new Vector2(BLength + 16f, 3f));
            Box(walls, new Vector2(cx, CeilY + 1.5f), new Vector2(BLength + 16f, 3f));
            Box(walls, new Vector2(BX0 - 4f, FloorY + Height * 0.5f), new Vector2(2f, Height + 8f));
            Box(walls, new Vector2(BX0 + BLength + 1f, FloorY + Height * 0.5f), new Vector2(2f, Height + 8f));

            // ---- nền: tường lặp, phông kính màu cố định, cột lặp, ngai cố định, tiền cảnh
            var bg = Group(zone, "Background");
            TiledLayer(bg, "Wall", "boss_wall", 760f, 0.94f, -30, cx, 0f);
            var back = Sprite(bg, "Backdrop", Import(BossDir + "/boss_backdrop", LayerPpu, layerPivot, 4096), new Vector2(cx, FloorY), -29);
            TiledLayer(bg, "Pillars", "boss_pillars", 640f, 0.55f, -28, cx, 320f / LayerPpu);
            var throne = Sprite(bg, "Throne", Import(BossDir + "/boss_throne", LayerPpu, layerPivot, 4096), new Vector2(cx, FloorY), -20);
            TiledLayer(bg, "Foreground", "boss_foreground", 1500f, -0.55f, 30, cx, -750f / LayerPpu);

            // ---- sàn và trần
            Sprite floorTile = Import(BossDir + "/boss_floor", LayerPpu, new Vector2(0f, 1f), 2048);
            var floor = Sprite(bg, "Floor", floorTile, new Vector2(BX0 - 4f, FloorY), 3);
            floor.drawMode = SpriteDrawMode.Tiled;
            floor.size = new Vector2(BLength + 8f, 108f / LayerPpu);
            Sprite ceilTile = Import(BossDir + "/boss_floor", LayerPpu, new Vector2(0f, 0f), 2048);
            var ceil = Sprite(bg, "Ceiling", ceilTile, new Vector2(BX0 - 4f, CeilY), 3);
            ceil.drawMode = SpriteDrawMode.Tiled;
            ceil.flipY = true;
            ceil.size = new Vector2(BLength + 8f, 108f / LayerPpu);
            Sprite(bg, "Sigil", Import(BossDir + "/boss_runes", LayerPpu, new Vector2(0.5f, 1f)), new Vector2(cx, FloorY - 4f / LayerPpu), 4);
            Sprite(bg, "Carpet", Import(BossDir + "/boss_carpet", LayerPpu, new Vector2(0.5f, 1f)), new Vector2(cx, FloorY - 28f / LayerPpu), 5);

            // ---- ánh sáng nhấp nháy: lửa hai đèn đứng, ngọc trai tay vịn, rose window
            var lights = Group(bg, "Lights");
            (Vector2 at, float scale, float alpha, float amount, float speed, bool pulse)[] glows =
            {
                (new Vector2(cx - 380f / LayerPpu, FloorY + 2.62f), 1.3f, 0.7f, 0.35f, 1.1f, false),
                (new Vector2(cx + 380f / LayerPpu, FloorY + 2.62f), 1.3f, 0.7f, 0.35f, 1.1f, false),
                (new Vector2(cx - 134f / LayerPpu * 0.9f * 1.04f, FloorY + 2.72f), 0.9f, 0.5f, 0.3f, 0.7f, true),
                (new Vector2(cx + 134f / LayerPpu * 0.9f * 1.04f, FloorY + 2.72f), 0.9f, 0.5f, 0.3f, 0.7f, true),
                (new Vector2(cx, FloorY + 4.67f), 6.5f, 0.22f, 0.12f, 0.35f, true),
            };
            for (int i = 0; i < glows.Length; i++)
            {
                var g = Sprite(lights, "Glow", halo, glows[i].at, i < 4 ? 8 : -27);
                g.transform.localScale = Vector3.one * glows[i].scale;
                g.color = new Color(1f, 1f, 1f, 0f);
                Flicker(g, glows[i].alpha, glows[i].amount, glows[i].speed, glows[i].pulse, i * 1.3f);
            }

            LimitBackground(zone, BX0 - 20f, BX0 + BLength + 20f);

            // ---- lối vào từ cửa Khu 4 và lối ra, điểm hồi sinh, oxy
            Checkpoint entry = MakeCheckpoint(zone, "Checkpoint_Z4_Hall", "b1_z4_hall", new Vector2(BX0 + 7f, FloorY + 2f));
            var guardsObj = GameObject.Find("Khu4/Checkpoint_Z4_Guards");
            Checkpoint guards = guardsObj != null ? guardsObj.GetComponent<Checkpoint>() : null;
            var khu4 = GameObject.Find("Khu4").transform;
            Gate(khu4, "Transition_Khu4_Boss", new Vector2(X0 + 116f, FloorY + 3.1f), new Vector2(1.6f, 6.2f),
                new Vector2(BX0 + 4.5f, FloorY + 2.5f), entry, "ĐẠI SẢNH", "Ngai của Vua người cá", bubble);
            Gate(zone, "Transition_Boss_Khu4", new Vector2(BX0 + 3.2f, FloorY + 3.1f), new Vector2(1.6f, 6.2f),   // ngay trước cửa ra (BossDoorBuilder), khoá tới khi cửa mở
                new Vector2(X0 + 112.5f, FloorY + 2.5f), guards, "KHU 4", "Tiền sảnh lâu đài", bubble);
            foreach (float u in new[] { 9f, 31f })
                Spawn(zone, Prefabs + "/Interactables/OxygenPoint.prefab", "OxygenPoint_Hall", new Vector2(BX0 + u, FloorY + 0.8f));
            Hint(zone, new Vector2(BX0 + 12f, FloorY + 4f), new Vector2(3f, 8f), "Đại sảnh của Vua người cá. Chuẩn bị chiến đấu");

            // ---- khung camera (sau khung Khu 4)
            var follow = Object.FindAnyObjectByType<CameraFollow2D>();
            var serialized = new SerializedObject(follow);
            SerializedProperty rooms = serialized.FindProperty("rooms");
            int index = 3 + z3.rooms.Length;
            rooms.arraySize = index + 1;
            rooms.GetArrayElementAtIndex(index).rectValue = new Rect(BX0, FloorY - 0.1f, BLength, Height + 0.2f);
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void TiledLayer(Transform parent, string name, string file, float tilePx, float follow, int order, float anchorX, float homeShift)
        {
            var sprite = Import($"{BossDir}/{file}", LayerPpu, new Vector2(0.5f, 108f / 820f), 4096);
            var sr = Sprite(parent, name, sprite, new Vector2(anchorX + homeShift, FloorY), order);
            float tile = tilePx / LayerPpu;
            sr.drawMode = SpriteDrawMode.Tiled;
            sr.size = new Vector2(tile * Mathf.Max(3, Mathf.CeilToInt(60f / tile) | 1), 820f / LayerPpu);
            Parallax(sr.gameObject, new Vector2(follow, 0f), anchorX, tile);
        }
    }
}

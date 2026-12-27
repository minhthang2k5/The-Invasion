using System.IO;
using Invasion.Data;
using Invasion.Player;
using Invasion.UI;
using Invasion.World;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace Invasion.EditorTools
{
    /// <summary>
    /// UI-BASE-01 / MEC-08: dựng bên trong trạm (menu Invasion/B/7).
    /// - Import hình từ Docs/ArtPreview/gen_station.py (nội thất) và gen_station_chars.py (người chơi đi bộ, NPC, icon).
    /// - Tạo Data/StationConfig.asset và Data/EquipmentConfig.asset nếu chưa có (không ghi đè số đã chỉnh).
    /// - Gắn PlayerEquipment + PlayerWalkMode vào Player.prefab.
    /// - Dựng Prefabs/Environment/StationInterior.prefab: một phòng nhìn chéo từ trên (22 x 12 unit, camera đi theo),
    ///   đi WASD 8 hướng; cửa ra giữa tường sau, máy súng (trái) và máy giáp (phải) trên hai bệ, lối đi từ cửa ở giữa, rương đồ cạnh cửa, góc y tế / xưởng,
    ///   4 nhân viên (kỹ sư, thợ máy, 2 bác sĩ); 2 màn UI.
    /// - Gán prefab đó vào StationDoor của Station.prefab: không cần đặt gì vào scene, cửa trạm tự sinh phòng khi vào.
    /// Chạy lại bao nhiêu lần cũng được.
    /// </summary>
    public static class StationInteriorBuilder
    {
        private const string CharArt = "Assets/_Project/Art/Characters";
        private const string EnvArt = "Assets/_Project/Art/Environment/StationInterior";
        private const string IconArt = "Assets/_Project/Art/UI/Station";
        private const string InvArt = "Assets/_Project/Art/UI/Inventory";
        private const string ItemsData = "Assets/_Project/Data/Items";
        private const string StationConfigPath = "Assets/_Project/Data/StationConfig.asset";
        private const string EquipmentConfigPath = "Assets/_Project/Data/EquipmentConfig.asset";
        private const string PlayerPrefabPath = "Assets/_Project/Prefabs/Player.prefab";
        private const string StationPrefabPath = "Assets/_Project/Prefabs/Interactables/Station.prefab";
        private const string InteriorPrefabPath = "Assets/_Project/Prefabs/Environment/StationInterior.prefab";
        private const string FontPath = "Assets/_Project/Fonts/VietnameseUI SDF.asset";
        private const int EnvPpu = 128;       // tường/sàn/thang (1 tile = 1 unit)
        private const int PropPpu = 160;      // đồ đạc: nhỏ lại cho vừa tầm nhân vật (cao ~1.5 unit)
        private const int CharPpu = 180;

        // Phòng trạm nhìn chéo từ trên, rộng hơn một màn hình (camera size 4 -> 14.2 x 8 unit, camera đi theo người chơi).
        // Gốc (0,0) = góc dưới trái.
        private const float RoomWidth = 22f, RoomHeight = 12f;
        private const float WallLine = 8.5f;                     // chân tường sau = mép trên sàn đi được
        private const float FrontWall = 0.75f;                   // bờ tường trước (mép dưới sàn)
        private const float CharFootOffset = 144f / CharPpu;     // tâm khung nhân vật cao hơn đế giày
        private const float PlayerFootOffset = 0.81f;            // tâm Player cao hơn đáy va chạm chân (StationConfig)

        [MenuItem("Invasion/B/7. Dựng bên trong trạm + nâng cấp trang bị")]
        public static void BuildFromMenu()
        {
            Build();
            EditorUtility.DisplayDialog("Bên trong trạm",
                "Đã dựng:\n• Data/StationConfig.asset, Data/EquipmentConfig.asset\n• Player.prefab: PlayerEquipment + PlayerWalkMode\n" +
                "• Prefabs/Environment/StationInterior.prefab (gán sẵn vào cửa Station.prefab)\n\n" +
                "Test: Play một scene có trạm (Base1 hoặc _Sandbox_B), bơi tới cửa trạm, bấm E.", "OK");
        }

        public static void Build()
        {
            AssetDatabase.Refresh();
            var station = LoadOrCreate<StationConfig>(StationConfigPath, out bool newStation);
            if (newStation || station.doorSound == null) station.doorSound = Clip("chest_open");
            if (newStation || station.upgradeSound == null) station.upgradeSound = Clip("chest_loot");
            if (newStation || station.storeSound == null) station.storeSound = Clip("gun_basic_reload");
            // Phòng nhìn chéo từ trên: va chạm chỉ ở bàn chân. Chỉ sửa nếu còn số mặc định của bản đi ngang cũ.
            if (station.walkColliderSize == new Vector2(0.7f, 1.7f) || station.walkColliderSize == new Vector2(0.6f, 1.5f))
            {
                station.walkColliderSize = new Vector2(0.7f, 0.3f);
                station.walkColliderOffset = new Vector2(0f, -0.66f);
            }
            EditorUtility.SetDirty(station);

            var equipment = LoadOrCreate<EquipmentConfig>(EquipmentConfigPath, out bool newEquipment);
            if (newEquipment) FillEquipment(equipment);
            FillIcons(equipment);
            SpecialItemBuilder.Build(equipment);
            EditorUtility.SetDirty(equipment);
            AssetDatabase.SaveAssets();

            SetupPlayer(station, equipment);
            var interior = BuildInterior(station);
            LinkStationDoor(interior);
            AssetDatabase.SaveAssets();
            Debug.Log("[StationInteriorBuilder] Xong: StationInterior.prefab, PlayerEquipment, PlayerWalkMode.");
        }

        // ================================================================ dữ liệu

        private static T LoadOrCreate<T>(string path, out bool created) where T : ScriptableObject
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            created = asset == null;
            if (!created) return asset;
            asset = ScriptableObject.CreateInstance<T>();
            AssetDatabase.CreateAsset(asset, path);
            return asset;
        }

        private static AudioClip Clip(string name) => AssetDatabase.LoadAssetAtPath<AudioClip>($"Assets/_Project/Audio/SFX/{name}.wav");
        private static ItemConfig Item(string id) => AssetDatabase.LoadAssetAtPath<ItemConfig>($"{ItemsData}/{id}.asset");

        private static ItemCost[] Cost(params (string id, int count)[] parts)
        {
            var list = new ItemCost[parts.Length];
            for (int i = 0; i < parts.Length; i++) list[i] = new ItemCost { item = Item(parts[i].id), count = parts[i].count };
            return list;
        }

        private static EquipmentConfig.ArmorTier Tier(ItemCost[] cost, float oxygen, float hp, float dash = 1f, float speed = 1f) =>
            new EquipmentConfig.ArmorTier { cost = cost, bonusOxygen = oxygen, bonusHealth = hp, dashCooldownMultiplier = dash, speedMultiplier = speed };

        // Số khởi điểm, chỉnh trong asset sau khi chơi thử (GDD MEC-07: tỉ lệ rơi và chi phí cần chốt).
        private static void FillEquipment(EquipmentConfig c)
        {
            c.startingArmor = "armor_basic";
            c.armors = new[]
            {
                new EquipmentConfig.Armor
                {
                    id = "armor_basic", displayName = "Giáp cơ bản", accent = new Color(0.4f, 0.75f, 1f),
                    description = "Bộ giáp lặn tiêu chuẩn của đội cứu hộ. Cân bằng, gia cố bằng kim loại để thêm oxy và máu.",
                    tiers = new[]
                    {
                        Tier(Cost(), 0f, 0f),
                        Tier(Cost(("metal_silver", 6)), 10f, 15f),
                        Tier(Cost(("metal_silver", 6), ("metal_gold", 2)), 20f, 30f),
                        Tier(Cost(("metal_gold", 4), ("metal_diamond", 1)), 30f, 50f),
                    },
                },
                new EquipmentConfig.Armor
                {
                    id = "armor_oxygen", displayName = "Giáp thiên oxy", accent = new Color(0.3f, 0.85f, 1f),
                    description = "Thêm hai bình khí phụ: ở ngoài nước lâu hơn hẳn, đổi lại giáp mỏng hơn.",
                    tiers = new[]
                    {
                        Tier(Cost(("metal_silver", 8), ("metal_gold", 2)), 40f, 0f),
                        Tier(Cost(("metal_gold", 3), ("gem_blue", 2)), 60f, 10f),
                        Tier(Cost(("metal_gold", 4), ("metal_diamond", 1)), 80f, 20f),
                    },
                },
                new EquipmentConfig.Armor
                {
                    id = "armor_dash", displayName = "Giáp thiên dash", accent = new Color(0.4f, 1f, 0.55f),
                    description = "Động cơ đẩy ở lưng: dash hồi nhanh và bơi nhanh hơn, hợp lối chơi né đòn.",
                    tiers = new[]
                    {
                        Tier(Cost(("metal_silver", 8), ("metal_gold", 2)), 0f, 0f, 0.8f, 1.05f),
                        Tier(Cost(("metal_gold", 3), ("gem_green", 2)), 0f, 10f, 0.7f, 1.08f),
                        Tier(Cost(("metal_gold", 4), ("metal_diamond", 1)), 10f, 20f, 0.6f, 1.12f),
                    },
                },
            };

            c.gunDisplayName = "Súng tia";
            c.gunDescription = ""; // chi phí từng bậc đã hiện ở ô "Cần:", không cần mô tả
            c.gunTiers = new[]
            {
                new EquipmentConfig.GunTier { cost = Cost(), beams = 1, spreadAngle = 0f, damagePerBeam = 1f },
                new EquipmentConfig.GunTier { cost = Cost(("metal_silver", 6), ("metal_gold", 3)), beams = 2, spreadAngle = 8f, damagePerBeam = 0.75f },
                new EquipmentConfig.GunTier { cost = Cost(("metal_gold", 5), ("metal_diamond", 1), ("boss_shark_tooth", 1)), beams = 3, spreadAngle = 10f, damagePerBeam = 0.7f },
            };

            EquipmentConfig.Gem Gem(GemStat stat, string name, string item, float per, string format, string desc) => new EquipmentConfig.Gem
            {
                stat = stat, displayName = name, item = Item(item), perLevel = per, effectFormat = format, description = desc,
                costPerLevel = new[] { 1, 2, 3, 4, 5 }, extraCost = Cost(("metal_silver", 1)),
            };
            c.gems = new[]
            {
                Gem(GemStat.Oxygen, "Đá xanh dương – Oxy", "gem_blue", 8f, "+{0:0} oxy tối đa", "Gắn vào bình khí: tăng oxy tối đa."),
                Gem(GemStat.Dash, "Đá xanh lá – Bứt tốc", "gem_green", 0.05f, "−{0:P0} thời gian hồi dash", "Gắn vào động cơ: dash hồi nhanh hơn."),
                Gem(GemStat.Damage, "Đá đỏ – Sát thương", "gem_red", 0.1f, "+{0:P0} sát thương súng", "Gắn vào nòng súng: đạn thường gây đau hơn."),
                Gem(GemStat.FireRate, "Đá vàng – Tốc bắn", "gem_yellow", 0.08f, "+{0:P0} tốc độ bắn", "Gắn vào cơ cấu nạp: bắn nhanh hơn."),
            };
            c.minDashCooldownMultiplier = 0.35f;
            c.minFireCooldownMultiplier = 0.4f;
        }

        private static void FillIcons(EquipmentConfig c)
        {
            foreach (var a in c.armors)
                if (a != null && a.icon == null) a.icon = ImportSprite($"{IconArt}/{a.id}.png", EnvPpu);
            if (c.gunIcon == null) c.gunIcon = ImportSprite($"{IconArt}/gun_beams.png", EnvPpu);
        }

        // ================================================================ import ảnh

        internal static Sprite ImportSprite(string path, int ppu, bool tiled = false, int border = 0)
        {
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            if (importer == null)
            {
                Debug.LogError($"[StationInteriorBuilder] Không thấy {path} – chạy python Docs/ArtPreview/gen_station.py, gen_station_chars.py và gen_upgrade_machines.py trước.");
                return null;
            }
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spritePixelsPerUnit = ppu;
            importer.mipmapEnabled = false;
            importer.alphaIsTransparency = true;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.wrapMode = tiled ? TextureWrapMode.Repeat : TextureWrapMode.Clamp;
            importer.spriteBorder = new Vector4(border, border, border, border);
            var settings = new TextureImporterSettings();
            importer.ReadTextureSettings(settings);
            settings.spriteAlignment = (int)SpriteAlignment.Center;
            settings.spriteMeshType = tiled || border > 0 ? SpriteMeshType.FullRect : SpriteMeshType.Tight;
            importer.SetTextureSettings(settings);
            importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        private static Sprite Env(string name, bool tiled = false, int border = 0) =>
            ImportSprite($"{EnvArt}/{name}.png", tiled || border > 0 ? EnvPpu : PropPpu, tiled, border);
        private static Sprite EnvExact(string name) => ImportSprite($"{EnvArt}/{name}.png", EnvPpu);

        private static Sprite[] Frames(string folder, string prefix, int count)
        {
            var list = new Sprite[count];
            for (int i = 0; i < count; i++) list[i] = ImportSprite($"{CharArt}/{folder}/{prefix}_{i:00}.png", CharPpu);
            return list;
        }

        // ================================================================ Player

        private static void SetupPlayer(StationConfig station, EquipmentConfig equipment)
        {
            var walk = Frames("PlayerWalk", "player_walk", 8);
            var stand = Frames("PlayerWalk", "player_stand", 4);
            var walkDown = Frames("PlayerWalk", "player_walk_down", 8);
            var standDown = Frames("PlayerWalk", "player_stand_down", 4);
            var walkUp = Frames("PlayerWalk", "player_walk_up", 8);
            var standUp = Frames("PlayerWalk", "player_stand_up", 4);
            var root = PrefabUtility.LoadPrefabContents(PlayerPrefabPath);
            try
            {
                var equip = root.GetComponent<PlayerEquipment>() ?? root.AddComponent<PlayerEquipment>();
                var so = new SerializedObject(equip);
                so.FindProperty("config").objectReferenceValue = equipment;
                so.ApplyModifiedPropertiesWithoutUndo();

                var mode = root.GetComponent<PlayerWalkMode>() ?? root.AddComponent<PlayerWalkMode>();
                var movement = root.GetComponent<PlayerMovement>();
                var body = movement != null ? new SerializedObject(movement).FindProperty("spriteRenderer").objectReferenceValue as SpriteRenderer : null;
                if (body == null) body = root.GetComponentInChildren<SpriteRenderer>();
                var ws = new SerializedObject(mode);
                ws.FindProperty("config").objectReferenceValue = station;
                ws.FindProperty("body").objectReferenceValue = body;
                SetArray(ws.FindProperty("walkFrames"), walk);
                SetArray(ws.FindProperty("idleFrames"), stand);
                SetArray(ws.FindProperty("walkDownFrames"), walkDown);
                SetArray(ws.FindProperty("idleDownFrames"), standDown);
                SetArray(ws.FindProperty("walkUpFrames"), walkUp);
                SetArray(ws.FindProperty("idleUpFrames"), standUp);
                ws.ApplyModifiedPropertiesWithoutUndo();
                PrefabUtility.SaveAsPrefabAsset(root, PlayerPrefabPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        private static void SetArray(SerializedProperty prop, Object[] values)
        {
            prop.arraySize = values.Length;
            for (int i = 0; i < values.Length; i++) prop.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
        }

        // ================================================================ phòng trạm

        private static GameObject Place2D(Transform parent, string name, Sprite sprite, Vector2 position, int order, Vector2? tiledSize = null)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = position;
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.sortingOrder = order;
            if (tiledSize.HasValue)
            {
                sr.drawMode = SpriteDrawMode.Tiled;
                sr.tileMode = SpriteTileMode.Continuous;
                sr.size = tiledSize.Value;
            }
            return go;
        }

        // Đặt đồ đứng trên sàn: x = tâm, baseY = mép trước chân đồ vật. Thứ tự vẽ theo độ sâu; depth > 0 thì thêm va chạm
        // phủ phần sàn đồ vật chiếm (rộng 90% hình, từ baseY lùi vào depth): không đi xuyên được, chỉ đi vòng ra sau.
        private static GameObject Prop(Transform parent, string name, Sprite sprite, float x, float baseY, float depth = 0f, float scale = 1f)
        {
            float half = sprite != null ? sprite.bounds.extents.y * scale : 0.5f;
            var go = Place2D(parent, name, sprite, new Vector2(x, baseY + half - 0.04f), StationDepth.Order(baseY));
            go.transform.localScale = Vector3.one * scale;
            if (depth > 0f && sprite != null)
            {
                // Chân đồ vật nằm ở object con: InteractableBase.Reset biến Collider2D đầu tiên trên chính object thành trigger,
                // nếu để chung thì máy súng / máy giáp / rương bị đi xuyên.
                var foot = new GameObject("Footprint");
                foot.transform.SetParent(go.transform, false);
                Box(foot, new Vector2(sprite.bounds.size.x * 0.9f, depth / scale), new Vector2(0f, -sprite.bounds.extents.y + depth / scale / 2f), false);
            }
            return go;
        }

        // Vùng bấm E (trigger) quanh điểm centerY của phòng, thường ngay trước mặt đồ vật: chân người chơi phải bước vào.
        private static void Reach(GameObject go, Vector2 size, float centerY)
        {
            float scale = go.transform.localScale.y;
            Box(go, size / scale, new Vector2(0f, (centerY - go.transform.localPosition.y) / scale), true);
        }

        private static BoxCollider2D Box(GameObject go, Vector2 size, Vector2 offset, bool trigger)
        {
            var box = go.AddComponent<BoxCollider2D>();
            box.size = size;
            box.offset = offset;
            box.isTrigger = trigger;
            return box;
        }

        private static StationInterior BuildInterior(StationConfig station)
        {
            var font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontPath);
            var db = AssetDatabase.LoadAssetAtPath<ItemDatabase>($"{ItemsData}/ItemDatabase.asset");

            var root = new GameObject("StationInterior");
            try
            {
                return BuildInteriorContent(root, station, font, db);
            }
            finally
            {
                if (root != null) Object.DestroyImmediate(root); // lỗi giữa chừng cũng không để sót object trong scene
            }
        }

        private static StationInterior BuildInteriorContent(GameObject root, StationConfig station, TMP_FontAsset font, ItemDatabase db)
        {
            var interior = root.AddComponent<StationInterior>();
            var audio = root.AddComponent<AudioSource>();
            audio.playOnAwake = false;
            audio.spatialBlend = 0f;
            var t = root.transform;

            // --- vỏ phòng: sàn, tường sau (mặt đứng), tường hai bên và bờ tường trước (mặt trên)
            var shell = new GameObject("Shell").transform;
            shell.SetParent(t, false);
            Place2D(shell, "Floor", Env("floor_top", true), new Vector2(RoomWidth / 2f, WallLine / 2f), -70, new Vector2(RoomWidth, WallLine));
            float wallH = RoomHeight - WallLine;
            Place2D(shell, "BackWall", Env("wall_tile", true), new Vector2(RoomWidth / 2f, WallLine + wallH / 2f), -60, new Vector2(RoomWidth, wallH));
            Place2D(shell, "Baseboard", Env("baseboard_tile", true), new Vector2(RoomWidth / 2f, WallLine + 0.25f), -44, new Vector2(RoomWidth, 0.5f));
            Place2D(shell, "WallTop", Env("ceiling_tile", true), new Vector2(RoomWidth / 2f, RoomHeight - 0.4f), -45, new Vector2(RoomWidth, 0.8f));
            var side = Env("wall_side", true);
            Place2D(shell, "WallLeft", side, new Vector2(0.5f, RoomHeight / 2f), -40, new Vector2(1f, RoomHeight));
            var right = Place2D(shell, "WallRight", side, new Vector2(RoomWidth - 0.5f, RoomHeight / 2f), -40, new Vector2(1f, RoomHeight));
            right.GetComponent<SpriteRenderer>().flipX = true;
            Place2D(shell, "WallFront", Env("wall_bottom", true), new Vector2(RoomWidth / 2f, FrontWall / 2f), StationDepth.Overlay - 100,
                new Vector2(RoomWidth, FrontWall));
            void Solid(string n, Rect r)
            {
                var go = new GameObject(n);
                go.transform.SetParent(shell, false);
                go.transform.localPosition = r.center;
                Box(go, r.size, Vector2.zero, false);
            }
            Solid("Collider_Back", new Rect(0f, WallLine, RoomWidth, wallH));
            Solid("Collider_Left", new Rect(0f, 0f, 1f, RoomHeight));
            Solid("Collider_Right", new Rect(RoomWidth - 1f, 0f, 1f, RoomHeight));
            Solid("Collider_Front", new Rect(0f, 0f, RoomWidth, FrontWall));

            // --- đồ treo trên tường sau (đối xứng quanh cửa ra ở giữa, giống mặt tiền trạm bên ngoài)
            var decor = new GameObject("Decor").transform;
            decor.SetParent(t, false);
            foreach (float x in new[] { 5.6f, 16.4f })
            {
                var window = Place2D(decor, $"Panorama_{x}", Env("panorama_window"), new Vector2(x, WallLine + 1.85f), -35);
                window.transform.localScale = Vector3.one * 0.85f;
            }
            Place2D(decor, "MapPoster", Env("poster_map"), new Vector2(8.6f, WallLine + 2.15f), -34);
            Place2D(decor, "WallMonitor", Env("wall_monitor"), new Vector2(13.4f, WallLine + 2.15f), -34);
            foreach (float x in new[] { 2.3f, RoomWidth - 2.3f })          // bảng đèn tường ở hai góc
                Place2D(decor, $"WallLights_{x}", Env("wall_lights"), new Vector2(x, WallLine + 2.05f), -34);
            var glowSprite = Env("soft_glow");

            // Đồ kê sát tường sau: chân lùi ra trước tường WallDepth để chiếm sàn thật (không đứng chồng lên được).
            const float WallDepth = 0.6f;
            float wallBase = WallLine - WallDepth;
            Prop(decor, "Shelf", Env("shelf"), 2.2f, wallBase, WallDepth + 0.1f);
            Prop(decor, "Console", Env("console"), 4.6f, wallBase, WallDepth + 0.1f);
            Prop(decor, "ServerRack", Env("server_rack"), 6.9f, wallBase, WallDepth + 0.1f);
            Prop(decor, "TankRack", Env("tank_rack"), 17.2f, wallBase, WallDepth + 0.1f);
            Prop(decor, "Aquarium", Env("aquarium"), 19.6f, wallBase, WallDepth + 0.1f);
            var aquariumGlow = Place2D(decor, "AquariumGlow", glowSprite, new Vector2(19.6f, wallBase + 0.7f), -50);
            aquariumGlow.transform.localScale = Vector3.one * 1.3f;
            aquariumGlow.GetComponent<SpriteRenderer>().color = new Color(0.45f, 1f, 0.7f, 0.3f);

            // Đồ đạc xếp sát tường, giữa phòng để trống cho hai máy và lối đi từ cửa.
            // Tường trái: khu y tế (giường, bàn khám). Tường phải: xưởng (bàn điều khiển, thùng hàng).
            Prop(decor, "MedBeds", Env("bunk"), 2.1f, 5.2f, 0.9f);
            Prop(decor, "MedTable", Env("table"), 1.9f, 2.9f, 0.45f);
            Prop(decor, "Console_R", Env("console_desk"), 20.0f, 5.2f, 0.7f);
            Prop(decor, "Crates_R", Env("crates"), 20.2f, 2.9f, 0.75f);
            // Tường trước: cây ở hai góc, sofa và thùng hàng đối xứng nhau.
            Prop(decor, "Plant_BL", Env("plant"), 1.6f, 0.9f, 0.45f);
            Prop(decor, "Sofa", Env("sofa"), 4.2f, 0.9f, 0.6f);
            Prop(decor, "Crates_BR", Env("crates"), 17.8f, 0.9f, 0.75f);
            Prop(decor, "Plant_BR", Env("plant"), 20.4f, 0.9f, 0.45f);

            // --- vật tương tác
            var props = new GameObject("Interactables").transform;
            props.SetParent(t, false);

            // Cửa ra ở chính giữa tường sau.
            var hatch = Prop(props, "ExitHatch", Env("exit_hatch"), RoomWidth / 2f, WallLine - 0.02f, 0f, 1.15f);
            hatch.GetComponent<SpriteRenderer>().sortingOrder = -33; // cửa nằm trong tường sau
            Reach(hatch, new Vector2(2f, 1.2f), WallLine - 0.5f);   // InteractableBase cần Collider2D có trước
            var exit = hatch.AddComponent<StationExit>();
            Set(exit, "interior", interior);
            var entry = new GameObject("EntryPoint").transform;
            entry.SetParent(t, false);
            entry.localPosition = new Vector2(RoomWidth / 2f, WallLine - 1.0f + PlayerFootOffset);

            // Rương đồ ngay cạnh cửa, bên phải.
            var lockerClosed = Env("locker_closed");
            var locker = Prop(props, "StorageLocker", lockerClosed, 14.6f, wallBase, WallDepth + 0.1f);
            Reach(locker, new Vector2(2.2f, 1.2f), wallBase - 0.4f);
            var storageLocker = locker.AddComponent<StorageLocker>();

            // --- hai máy trên hai bệ, đối xứng quanh lối đi từ cửa: máy súng bên trái, máy giáp bên phải
            const float MachineBase = 3.3f;    // máy + bệ nằm giữa sàn (sàn từ FrontWall 0,75 tới WallLine 8,5)
            const float MachineScale = 0.9f;   // mỗi máy rộng ~3,6 unit (ảnh 640 px, PPU 160)
            const float MachineOffset = 2.8f;  // tâm máy cách giữa phòng; lối đi giữa hai máy rộng ~2 unit
            UpgradeBench Machine(string name, string sprite, UpgradeMachine kind, float x, Color glow)
            {
                var pad = Place2D(decor, $"{name}Pad", Env("holo_pad"), new Vector2(x, MachineBase + 0.4f), -65);
                pad.transform.localScale = new Vector3(MachineScale * 1.56f, MachineScale * 1.4f, 1f);
                var padGlow = Place2D(decor, $"{name}PadGlow", glowSprite, new Vector2(x, MachineBase + 0.36f), -64);
                padGlow.transform.localScale = new Vector3(MachineScale * 3.36f, MachineScale * 1.44f, 1f);
                padGlow.GetComponent<SpriteRenderer>().color = glow;

                var go = Prop(props, name, Env(sprite), x, MachineBase, 1.2f, MachineScale);
                Reach(go, new Vector2(4.4f, 2.4f), MachineBase + 0.4f);
                var holo = Place2D(go.transform, "Hologram", Env($"{sprite}_holo"), Vector2.zero, StationDepth.Order(MachineBase) + 1);
                var bench = go.AddComponent<UpgradeBench>();
                Set(bench, "screenGlow", holo.GetComponent<SpriteRenderer>());
                var benchSo = new SerializedObject(bench);
                benchSo.FindProperty("machine").enumValueIndex = (int)kind;
                benchSo.ApplyModifiedPropertiesWithoutUndo();
                return bench;
            }
            var gunBench = Machine("GunBench", "gun_bench", UpgradeMachine.Gun, RoomWidth / 2f - MachineOffset, new Color(1f, 0.66f, 0.3f, 0.35f));
            var armorBench = Machine("ArmorBench", "armor_bench", UpgradeMachine.Armor, RoomWidth / 2f + MachineOffset, new Color(0.4f, 0.85f, 1f, 0.35f));

            // --- NPC: mỗi người đi lang thang trong một góc trống của phòng
            var npcs = new GameObject("Npcs").transform;
            npcs.SetParent(t, false);
            var bubbleSprite = Env("speech_bubble", border: 24);
            var tailSprite = EnvExact("speech_tail");
            Npc(npcs, "Npc_Engineer", "engineer", "kỹ sư Tâm", new Vector2(17.2f, 3.4f), new Rect(-0.8f, -0.8f, 1.6f, 1.6f), 0.9f, font, bubbleSprite, tailSprite, new[]
            {
                "Bên trái là máy súng, bên phải là máy giáp. Mang kim loại về là làm được!",
                "Đá đỏ gắn vào súng thì bắn đau hơn hẳn.",
                "Ba tia một lúc? Phải có răng cá mập boss mới đủ cứng để làm nòng.",
                "Giáp thiên dash có động cơ đẩy, dash hồi nhanh lắm.",
            });
            Npc(npcs, "Npc_Mechanic", "mechanic", "thợ máy Vy", new Vector2(17.6f, 6.2f), new Rect(-1.2f, -0.5f, 2f, 1f), 0.9f, font, bubbleSprite, tailSprite, new[]
            {
                "Đồ nhiều quá thì cất vào rương cạnh cửa. Rương nối với kho của mọi trạm.",
                "Bình khí bên kia tôi vừa nạp đầy, ra ngoài cứ yên tâm.",
                "Cá mập tím lao rất nhanh, dash né đúng lúc là sống.",
            });
            Npc(npcs, "Npc_Doctor", "doctor", "bác sĩ Hùng", new Vector2(4.6f, 6.0f), new Rect(-1f, -0.5f, 2f, 1f), 0.8f, font, bubbleSprite, tailSprite, new[]
            {
                "Vào trạm là được hồi đầy máu và oxy. Ngồi nghỉ chút đi.",
                "Phải tìm được bác sĩ trưởng. Chỉ ông ấy biết công thức thuốc giải.",
                "Đừng để cạn oxy, phổi cậu chịu không nổi đâu.",
            });
            Npc(npcs, "Npc_Medic", "medic", "bác sĩ Lan", new Vector2(4.8f, 3.6f), new Rect(-1f, -0.6f, 2f, 1.2f), 0.8f, font, bubbleSprite, tailSprite, new[]
            {
                "Mẫu sứa trong bể phát sáng vì chất phóng xạ dưới đáy biển...",
                "Đá xanh dương giúp bình oxy giữ khí lâu hơn.",
                "Nhớ tìm nhật ký nghiên cứu ở các khu. Chúng chứa manh mối quan trọng.",
            });

            // --- màn UI
            var storageScreen = BuildStorageScreen(t, font, interior);
            var upgradeScreen = BuildUpgradeScreen(t, font, interior);
            Set(storageLocker, "interior", interior);
            Set(storageLocker, "screen", storageScreen);
            Set(storageLocker, "spriteRenderer", locker.GetComponent<SpriteRenderer>());
            Set(storageLocker, "closedSprite", lockerClosed);
            Set(storageLocker, "openSprite", Env("locker_open"));
            Set(gunBench, "screen", upgradeScreen);
            Set(armorBench, "screen", upgradeScreen);

            Set(interior, "config", station);
            Set(interior, "database", db);
            Set(interior, "font", font);
            Set(interior, "entryPoint", entry);
            Set(interior, "sfx", audio);
            var so = new SerializedObject(interior);
            so.FindProperty("cameraRoom").rectValue = new Rect(0f, 0f, RoomWidth, RoomHeight);
            so.ApplyModifiedPropertiesWithoutUndo();

            Directory.CreateDirectory(Path.GetDirectoryName(InteriorPrefabPath));
            var prefab = PrefabUtility.SaveAsPrefabAsset(root, InteriorPrefabPath);
            return prefab.GetComponent<StationInterior>();
        }

        private static void Npc(Transform parent, string name, string kind, string displayName, Vector2 feet, Rect wander, float speed,
            TMP_FontAsset font, Sprite bubbleSprite, Sprite tailSprite, string[] lines)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = new Vector2(feet.x, feet.y + CharFootOffset);
            var rb = go.AddComponent<Rigidbody2D>();
            rb.bodyType = RigidbodyType2D.Kinematic;
            Box(go, new Vector2(1.4f, 0.9f), new Vector2(0f, -CharFootOffset + 0.3f), true);   // vùng bấm E quanh chân
            Box(go, new Vector2(0.6f, 0.3f), new Vector2(0f, -CharFootOffset + 0.15f), false); // chân NPC: không đi xuyên người

            var bodyGo = new GameObject("Body");
            bodyGo.transform.SetParent(go.transform, false);
            var body = bodyGo.AddComponent<SpriteRenderer>();
            var walk = Frames("StationNpc", $"npc_{kind}_walk", 8);
            var idle = Frames("StationNpc", $"npc_{kind}_idle", 4);
            body.sprite = idle[0];
            body.sortingOrder = StationDepth.Order(feet.y);

            var bubble = new GameObject("Bubble");
            bubble.transform.SetParent(go.transform, false);
            bubble.transform.localPosition = new Vector2(0f, 1.45f);
            var back = bubble.AddComponent<SpriteRenderer>();
            back.sprite = bubbleSprite;
            back.drawMode = SpriteDrawMode.Sliced;
            back.size = new Vector2(3f, 0.9f);
            back.sortingOrder = StationDepth.Overlay;
            var tail = new GameObject("Tail").AddComponent<SpriteRenderer>();
            tail.transform.SetParent(bubble.transform, false);
            tail.sprite = tailSprite;
            tail.sortingOrder = StationDepth.Overlay + 1;
            tail.transform.localPosition = new Vector2(0f, -0.48f);
            var label = new GameObject("Text").AddComponent<TextMeshPro>();
            label.transform.SetParent(bubble.transform, false);
            if (font != null) label.font = font;
            label.fontSize = 2.6f;
            label.color = new Color(0.9f, 0.97f, 1f);
            label.alignment = TextAlignmentOptions.Center;
            label.textWrappingMode = TextWrappingModes.Normal;
            label.rectTransform.sizeDelta = new Vector2(3.7f, 0.8f);
            label.sortingOrder = StationDepth.Overlay + 10;
            label.text = "";
            bubble.SetActive(false);

            var npc = go.AddComponent<StationNpc>();
            var so = new SerializedObject(npc);
            so.FindProperty("displayName").stringValue = displayName;
            var arr = so.FindProperty("lines");
            arr.arraySize = lines.Length;
            for (int i = 0; i < lines.Length; i++) arr.GetArrayElementAtIndex(i).stringValue = lines[i];
            so.FindProperty("wanderArea").rectValue = wander;
            so.FindProperty("walkSpeed").floatValue = speed;
            so.FindProperty("body").objectReferenceValue = body;
            SetArray(so.FindProperty("walkFrames"), walk);
            SetArray(so.FindProperty("idleFrames"), idle);
            SetArray(so.FindProperty("walkDownFrames"), Frames("StationNpc", $"npc_{kind}_walk_down", 8));
            SetArray(so.FindProperty("idleDownFrames"), Frames("StationNpc", $"npc_{kind}_idle_down", 4));
            SetArray(so.FindProperty("walkUpFrames"), Frames("StationNpc", $"npc_{kind}_walk_up", 8));
            SetArray(so.FindProperty("idleUpFrames"), Frames("StationNpc", $"npc_{kind}_idle_up", 4));
            so.FindProperty("bubble").objectReferenceValue = bubble;
            so.FindProperty("bubbleBack").objectReferenceValue = back;
            so.FindProperty("bubbleText").objectReferenceValue = label;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void Set(Object target, string field, Object value)
        {
            var so = new SerializedObject(target);
            so.FindProperty(field).objectReferenceValue = value;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void LinkStationDoor(StationInterior interior)
        {
            var root = PrefabUtility.LoadPrefabContents(StationPrefabPath);
            try
            {
                var door = root.GetComponentInChildren<StationDoor>(true);
                if (door == null)
                {
                    Debug.LogWarning("[StationInteriorBuilder] Station.prefab không có StationDoor.");
                    return;
                }
                Set(door, "interiorPrefab", interior);
                PrefabUtility.SaveAsPrefabAsset(root, StationPrefabPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        // ================================================================ UI chung

        private static Sprite Ui(string name) => AssetDatabase.LoadAssetAtPath<Sprite>($"{InvArt}/{name}.png");

        private static readonly Color Accent = new Color(0.55f, 0.86f, 0.95f);
        private static readonly Color Muted = new Color(0.55f, 0.64f, 0.74f);
        private static readonly Color Gold = new Color(1f, 0.85f, 0.35f);

        private static RectTransform ScreenCanvas(Transform parent, string name, int order, out GameObject canvasGo, out RectTransform root)
        {
            canvasGo = new GameObject(name);
            canvasGo.transform.SetParent(parent, false);
            var canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = order;
            var scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 1f;
            canvasGo.AddComponent<GraphicRaycaster>();
            canvasGo.AddComponent<UITextScaler>();

            root = InventoryBuilder.Stretch(new GameObject("Root", typeof(RectTransform)), canvasGo.transform);
            var dim = InventoryBuilder.Stretch(new GameObject("Dim", typeof(RectTransform)), root).gameObject.AddComponent<Image>();
            dim.color = new Color(0.01f, 0.04f, 0.08f, 0.8f);
            var panel = new GameObject("Panel", typeof(RectTransform)).GetComponent<RectTransform>();
            panel.SetParent(root, false);
            panel.anchorMin = panel.anchorMax = panel.pivot = new Vector2(0.5f, 0.5f);
            InventoryBuilder.Sliced(panel.gameObject.AddComponent<Image>(), Ui("inv_panel"));
            return panel;
        }

        private static Button TextButton(Transform parent, string name, TMP_FontAsset font, string text, Vector2 topLeft, Vector2 size, float fontSize)
        {
            var rect = InventoryBuilder.Place(new GameObject(name, typeof(RectTransform)), parent, topLeft, size);
            var image = rect.gameObject.AddComponent<Image>();
            InventoryBuilder.Sliced(image, Ui("inv_slot_selected"));
            var button = rect.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            InventoryBuilder.Label(rect, "Label", font, text, Vector2.zero, size, fontSize, Color.white, TextAlignmentOptions.Center);
            return button;
        }

        private static RectTransform SlotGrid(Transform parent, string name, Vector2 topLeft)
        {
            var grid = InventoryBuilder.Place(new GameObject(name, typeof(RectTransform)), parent, topLeft, new Vector2(605f, 605f));
            var layout = grid.gameObject.AddComponent<GridLayoutGroup>();
            layout.cellSize = new Vector2(56f, 56f);
            layout.spacing = new Vector2(5f, 5f);
            layout.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            layout.constraintCount = 10;
            return grid;
        }

        // ================================================================ màn hòm đồ

        private static StorageScreen BuildStorageScreen(Transform parent, TMP_FontAsset font, StationInterior interior)
        {
            var panel = ScreenCanvas(parent, "StorageScreen", 52, out var canvasGo, out var root);
            panel.sizeDelta = new Vector2(1600f, 940f);
            var screen = canvasGo.AddComponent<StorageScreen>();

            InventoryBuilder.Label(panel, "Title", font, "HÒM ĐỒ TRẠM", new Vector2(48f, 30f), new Vector2(800f, 56f), 40f, Color.white);
            InventoryBuilder.Label(panel, "Subtitle", font, "Kho chung: đồ cất ở trạm nào cũng lấy lại được ở mọi trạm", new Vector2(50f, 84f),
                new Vector2(1000f, 30f), 22f, Muted);

            InventoryBuilder.Label(panel, "BagHeader", font, "TÚI ĐỒ", new Vector2(48f, 122f), new Vector2(300f, 38f), 28f, Accent);
            var bagCap = InventoryBuilder.Label(panel, "BagCapacity", font, "0/100 ô", new Vector2(353f, 128f), new Vector2(300f, 30f), 22f, Muted,
                TextAlignmentOptions.Right);
            var bagGrid = SlotGrid(panel, "BagGrid", new Vector2(48f, 166f));
            InventoryBuilder.Label(panel, "StoreHeader", font, "HÒM ĐỒ", new Vector2(947f, 122f), new Vector2(300f, 38f), 28f, Gold);
            var storeCap = InventoryBuilder.Label(panel, "StoreCapacity", font, "0/100 ô", new Vector2(1252f, 128f), new Vector2(300f, 30f), 22f, Muted,
                TextAlignmentOptions.Right);
            var storeGrid = SlotGrid(panel, "StoreGrid", new Vector2(947f, 166f));
            var template = InventoryBuilder.BuildSlotTemplate(bagGrid, font, Ui("inv_slot"), Ui("inv_glow"), Ui("inv_badge"));

            var store = TextButton(panel, "StoreMaterials", font, "Cất nguyên liệu  »", new Vector2(678f, 300f), new Vector2(244f, 70f), 24f);
            var take = TextButton(panel, "TakeAll", font, "«  Lấy hết", new Vector2(678f, 392f), new Vector2(244f, 70f), 24f);
            var close = TextButton(panel, "Close", font, "Đóng (Esc)", new Vector2(678f, 690f), new Vector2(244f, 60f), 22f);
            InventoryBuilder.Label(panel, "MiddleHint", font, "Kim loại và đá\nvào hòm", new Vector2(678f, 478f), new Vector2(244f, 70f), 18f, Muted,
                TextAlignmentOptions.Center).textWrappingMode = TextWrappingModes.Normal;

            var detail = InventoryBuilder.Place(new GameObject("Detail", typeof(RectTransform)), panel, new Vector2(48f, 790f), new Vector2(1504f, 84f));
            var detailBack = detail.gameObject.AddComponent<Image>();
            InventoryBuilder.Sliced(detailBack, Ui("inv_panel"));
            detailBack.color = new Color(0.75f, 0.85f, 1f, 0.6f);
            var icon = InventoryBuilder.Place(new GameObject("Icon", typeof(RectTransform)), detail, new Vector2(16f, 10f), new Vector2(64f, 64f))
                .gameObject.AddComponent<Image>();
            icon.preserveAspect = true;
            icon.raycastTarget = false;
            var name = InventoryBuilder.Label(detail, "Name", font, "", new Vector2(96f, 8f), new Vector2(1380f, 36f), 28f, Color.white);
            name.richText = true;
            var text = InventoryBuilder.Label(detail, "Text", font, "", new Vector2(96f, 46f), new Vector2(1380f, 30f), 21f, Muted);
            text.fontStyle = FontStyles.Normal;

            InventoryBuilder.Label(panel, "Hint", font, "Bấm: chuyển cả ô   ·   Shift + bấm: chuyển 1   ·   Chuột phải: chuyển một nửa   ·   Esc: đóng",
                new Vector2(48f, 888f), new Vector2(1504f, 30f), 20f, Muted, TextAlignmentOptions.Center);

            var so = new SerializedObject(screen);
            void S(string f, Object v) => so.FindProperty(f).objectReferenceValue = v;
            S("root", root.gameObject);
            S("bagGrid", bagGrid);
            S("storageGrid", storeGrid);
            S("slotTemplate", template);
            S("slotNormal", Ui("inv_slot"));
            S("slotSelected", Ui("inv_slot_selected"));
            S("bagCapacity", bagCap);
            S("storageCapacity", storeCap);
            S("storeMaterialsButton", store);
            S("takeAllButton", take);
            S("closeButton", close);
            S("detailIcon", icon);
            S("detailName", name);
            S("detailText", text);
            S("interior", interior);
            so.ApplyModifiedPropertiesWithoutUndo();
            root.gameObject.SetActive(false);
            return screen;
        }

        // ================================================================ màn máy súng / máy giáp

        private static UpgradeScreen BuildUpgradeScreen(Transform parent, TMP_FontAsset font, StationInterior interior)
        {
            var panel = ScreenCanvas(parent, "UpgradeScreen", 52, out var canvasGo, out var root);
            panel.sizeDelta = new Vector2(1880f, 960f); // 1480 cho các dòng + cột chỉ số nhân vật bên phải
            var screen = canvasGo.AddComponent<UpgradeScreen>();
            var slot = Ui("inv_slot");
            var slotSelected = Ui("inv_slot_selected");
            var panelSprite = Ui("inv_panel");

            var title = InventoryBuilder.Label(panel, "Title", font, "MÁY SÚNG", new Vector2(48f, 34f), new Vector2(520f, 56f), 40f, Color.white);
            var craftTab = InventoryBuilder.TabButton(panel, "TabCraft", font, "Chế tạo", new Vector2(548f, 34f), slotSelected);
            var upgradeTab = InventoryBuilder.TabButton(panel, "TabUpgrade", font, "Nâng cấp", new Vector2(770f, 34f), slot);
            var equipTab = InventoryBuilder.TabButton(panel, "TabEquip", font, "Trang bị", new Vector2(992f, 34f), slot);

            // Tab 1 – Chế tạo: danh sách dòng súng / giáp, nội dung do UpgradeScreen đổ vào.
            var craftPage = InventoryBuilder.Stretch(new GameObject("CraftPage", typeof(RectTransform)), panel);
            var rows = Column(craftPage, "Rows", new Vector2(48f, 124f), new Vector2(1384f, 700f), 10f);
            var rowTemplate = BuildRowView(rows, "RowTemplate", font, new RowLayout());

            // Tab 2 – Nâng cấp: danh sách món bên trái, khung chi tiết hình lớn bên phải.
            var upgradePage = InventoryBuilder.Stretch(new GameObject("UpgradePage", typeof(RectTransform)), panel);
            var upgradeList = Column(upgradePage, "List", new Vector2(48f, 124f), new Vector2(380f, 700f), 10f);
            var upgradeItem = BuildListItem(upgradeList, "ItemTemplate", font, new Vector2(380f, 100f), 0f);
            var detail = BuildRowView(upgradePage, "Detail", font, RowLayout.Detail());
            upgradePage.gameObject.SetActive(false);

            // Tab 3 – Trang bị: hình lớn + ô vật phẩm đặc biệt bên trái, danh sách vật phẩm bên phải.
            var equipPage = InventoryBuilder.Stretch(new GameObject("EquipPage", typeof(RectTransform)), panel);
            var gear = InventoryBuilder.Place(new GameObject("Gear", typeof(RectTransform)), equipPage, new Vector2(48f, 124f), new Vector2(690f, 700f));
            InventoryBuilder.Sliced(gear.gameObject.AddComponent<Image>(), slot);
            var gearGlow = Picture(gear, "Glow", Ui("inv_glow"), new Vector2(135f, 78f), new Vector2(420f, 420f));
            var gearIcon = Picture(gear, "Icon", null, new Vector2(150f, 88f), new Vector2(390f, 390f));
            var gearName = InventoryBuilder.Label(gear, "Name", font, "", new Vector2(20f, 16f), new Vector2(650f, 46f), 34f, Color.white, TextAlignmentOptions.Center);
            var gearInfo = InventoryBuilder.Label(gear, "Info", font, "", new Vector2(20f, 60f), new Vector2(650f, 30f), 21f, Accent, TextAlignmentOptions.Center);
            var previous = TextButton(gear, "Previous", font, "<", new Vector2(28f, 240f), new Vector2(70f, 90f), 40f);
            var next = TextButton(gear, "Next", font, ">", new Vector2(592f, 240f), new Vector2(70f, 90f), 40f);
            var wear = TextButton(gear, "Wear", font, "Mặc", new Vector2(235f, 474f), new Vector2(220f, 52f), 23f);
            var special = InventoryBuilder.Place(new GameObject("SpecialSlot", typeof(RectTransform)), gear, new Vector2(36f, 542f), new Vector2(132f, 132f));
            var specialBack = special.gameObject.AddComponent<Image>();
            InventoryBuilder.Sliced(specialBack, slotSelected);
            var specialButton = special.gameObject.AddComponent<Button>();
            specialButton.targetGraphic = specialBack;
            var specialIcon = Picture(special, "Icon", null, new Vector2(12f, 12f), new Vector2(108f, 108f));
            var specialName = InventoryBuilder.Label(gear, "SpecialName", font, "", new Vector2(188f, 548f), new Vector2(480f, 40f), 27f, Color.white);
            var specialEffect = InventoryBuilder.Label(gear, "SpecialEffect", font, "", new Vector2(188f, 590f), new Vector2(480f, 76f), 20f, Gold,
                TextAlignmentOptions.TopLeft);
            specialEffect.richText = true;
            specialEffect.textWrappingMode = TextWrappingModes.Normal;
            InventoryBuilder.Label(equipPage, "SpecialHeader", font, "VẬT PHẨM ĐẶC BIỆT", new Vector2(762f, 124f), new Vector2(660f, 40f), 26f, Accent);
            var specialList = Column(equipPage, "SpecialList", new Vector2(762f, 172f), new Vector2(670f, 652f), 10f);
            var specialItem = BuildListItem(specialList, "SpecialTemplate", font, new Vector2(670f, 124f), 130f);
            equipPage.gameObject.SetActive(false);

            // Cột phải: tổng chỉ số nhân vật (cùng bảng với tab Nhân vật ở Hành trang), rê chuột lên nút để xem trước.
            var statsPanel = InventoryBuilder.BuildCharacterStats(panel, font, panelSprite, new Vector2(1452f, 124f), new Vector2(392f, 700f), true,
                Accent, Muted);

            // Dải nguyên liệu.
            var materialLabel = InventoryBuilder.Label(panel, "MaterialsLabel", font, "NGUYÊN LIỆU (túi + hòm):", new Vector2(48f, 846f), new Vector2(330f, 40f), 21f, Muted);
            var mats = InventoryBuilder.Place(new GameObject("Materials", typeof(RectTransform)), panel, new Vector2(380f, 836f), new Vector2(1060f, 56f));
            var row = mats.gameObject.AddComponent<HorizontalLayoutGroup>();
            row.spacing = 12f;
            row.childControlWidth = false;
            row.childControlHeight = false;
            row.childForceExpandWidth = false;
            row.childForceExpandHeight = false;
            var mat = InventoryBuilder.Place(new GameObject("MaterialTemplate", typeof(RectTransform)), mats, Vector2.zero, new Vector2(104f, 56f));
            var matBack = mat.gameObject.AddComponent<Image>();
            InventoryBuilder.Sliced(matBack, slot);
            matBack.raycastTarget = false;
            var matIcon = InventoryBuilder.Place(new GameObject("Icon", typeof(RectTransform)), mat, new Vector2(6f, 6f), new Vector2(44f, 44f))
                .gameObject.AddComponent<Image>();
            matIcon.preserveAspect = true;
            matIcon.raycastTarget = false;
            InventoryBuilder.Label(mat, "Count", font, "0", new Vector2(52f, 8f), new Vector2(48f, 40f), 24f, Color.white, TextAlignmentOptions.Center);

            var close = TextButton(panel, "Close", font, "Đóng (Esc)", new Vector2(1664f, 900f), new Vector2(180f, 46f), 21f);

            var so = new SerializedObject(screen);
            void S(string f, Object v) => so.FindProperty(f).objectReferenceValue = v;
            S("root", root.gameObject);
            S("interior", interior);
            S("title", title);
            S("craftTab", craftTab);
            S("upgradeTab", upgradeTab);
            S("equipTab", equipTab);
            S("tabNormal", slot);
            S("tabSelected", slotSelected);
            S("closeButton", close);
            S("craftPage", craftPage.gameObject);
            S("rowContainer", rows);
            S("rowTemplate", rowTemplate);
            S("upgradePage", upgradePage.gameObject);
            S("upgradeList", upgradeList);
            S("upgradeItemTemplate", upgradeItem);
            S("detail", detail);
            S("equipPage", equipPage.gameObject);
            S("gearIcon", gearIcon);
            S("gearGlow", gearGlow);
            S("gearName", gearName);
            S("gearInfo", gearInfo);
            S("previousButton", previous);
            S("nextButton", next);
            S("wearButton", wear);
            S("wearLabel", wear.GetComponentInChildren<TMP_Text>());
            S("slotButton", specialButton);
            S("slotIcon", specialIcon);
            S("slotName", specialName);
            S("slotEffect", specialEffect);
            S("specialList", specialList);
            S("specialItemTemplate", specialItem);
            S("materialLabel", materialLabel);
            S("statsPanel", statsPanel);
            S("materialContainer", mats);
            S("materialTemplate", mat.gameObject);
            so.ApplyModifiedPropertiesWithoutUndo();
            root.gameObject.SetActive(false);
            return screen;
        }

        /// <summary>Vị trí các phần của UpgradeRowView. Mặc định = dòng ngang ở tab Chế tạo; Detail() = khung hình lớn ở tab Nâng cấp.</summary>
        private class RowLayout
        {
            public Vector2 position = Vector2.zero, size = new Vector2(1384f, 142f);
            public Rect icon = new Rect(8f, 5f, 132f, 132f);
            public Rect name = new Rect(160f, 12f, 330f, 40f), badge = new Rect(490f, 18f, 190f, 30f);
            public Rect level = new Rect(160f, 54f, 130f, 30f), levelBar = new Rect(292f, 63f, 240f, 12f);
            public Rect stats = new Rect(160f, 84f, 540f, 54f), description = new Rect(706f, 10f, 440f, 76f);
            public Rect primary = new Rect(1170f, 14f, 196f, 60f);
            public Vector2 cost = new Vector2(706f, 92f);
            public float nameSize = 28f, descriptionSize = 18f, costScale = 1f, primarySize = 24f;
            public float statRowHeight = 26f, statRowGap = 2f, statFontSize = 17f;
            public int statColumns = 2;

            public static RowLayout Detail() => new RowLayout
            {
                position = new Vector2(448f, 124f), size = new Vector2(984f, 700f),
                icon = new Rect(24f, 60f, 400f, 400f),
                name = new Rect(456f, 28f, 500f, 50f), badge = new Rect(456f, 82f, 300f, 30f),
                level = new Rect(456f, 122f, 130f, 32f), levelBar = new Rect(596f, 132f, 350f, 14f),
                description = new Rect(456f, 172f, 500f, 80f), stats = new Rect(456f, 268f, 500f, 180f),
                cost = new Vector2(40f, 496f), primary = new Rect(312f, 594f, 360f, 78f),
                nameSize = 36f, descriptionSize = 20f, costScale = 1.5f, primarySize = 30f,
                statRowHeight = 36f, statRowGap = 8f, statFontSize = 21f, statColumns = 1,
            };
        }

        private static RectTransform Column(Transform parent, string name, Vector2 topLeft, Vector2 size, float spacing)
        {
            var rect = InventoryBuilder.Place(new GameObject(name, typeof(RectTransform)), parent, topLeft, size);
            var column = rect.gameObject.AddComponent<VerticalLayoutGroup>();
            column.spacing = spacing;
            column.childControlWidth = true;
            column.childControlHeight = false;
            column.childForceExpandWidth = true;
            column.childForceExpandHeight = false;
            return rect;
        }

        private static Image Picture(Transform parent, string name, Sprite sprite, Vector2 topLeft, Vector2 size)
        {
            var image = InventoryBuilder.Place(new GameObject(name, typeof(RectTransform)), parent, topLeft, size).gameObject.AddComponent<Image>();
            image.sprite = sprite;
            image.preserveAspect = true;
            image.raycastTarget = false;
            return image;
        }

        /// <summary>Ô bấm được trong danh sách (GearListItem). stateWidth = bề rộng chữ trạng thái bên phải, 0 = không dùng.</summary>
        private static GearListItem BuildListItem(Transform parent, string name, TMP_FontAsset font, Vector2 size, float stateWidth)
        {
            var rect = InventoryBuilder.Place(new GameObject(name, typeof(RectTransform)), parent, Vector2.zero, size);
            var back = rect.gameObject.AddComponent<Image>();
            InventoryBuilder.Sliced(back, Ui("inv_slot"));
            var button = rect.gameObject.AddComponent<Button>();
            button.targetGraphic = back;
            float pic = size.y - 12f;
            var glow = Picture(rect, "Glow", Ui("inv_glow"), new Vector2(6f, 6f), new Vector2(pic, pic));
            var icon = Picture(rect, "Icon", null, new Vector2(10f, 10f), new Vector2(pic - 8f, pic - 8f));
            float left = size.y + 8f, width = size.x - left - stateWidth - 16f;
            var title = InventoryBuilder.Label(rect, "Name", font, "", new Vector2(left, 12f), new Vector2(width, 36f), 24f, Color.white);
            title.enableAutoSizing = true;
            title.fontSizeMin = 15f;
            title.fontSizeMax = 24f;
            var sub = InventoryBuilder.Label(rect, "Sub", font, "", new Vector2(left, 50f), new Vector2(width, size.y - 58f), 18f, Accent, TextAlignmentOptions.TopLeft);
            sub.richText = true;
            var state = InventoryBuilder.Label(rect, "State", font, "", new Vector2(size.x - stateWidth - 14f, 0f), new Vector2(Mathf.Max(1f, stateWidth), size.y), 19f,
                Color.white, TextAlignmentOptions.Right);
            state.richText = true;
            var item = rect.gameObject.AddComponent<GearListItem>();
            Set(item, "button", button);
            Set(item, "background", back);
            Set(item, "icon", icon);
            Set(item, "glow", glow);
            Set(item, "nameText", title);
            Set(item, "subText", sub);
            Set(item, "stateText", state);
            Set(item, "normal", Ui("inv_slot"));
            Set(item, "selected", Ui("inv_slot_selected"));
            return item;
        }

        private static UpgradeRowView BuildRowView(Transform parent, string objectName, TMP_FontAsset font, RowLayout at)
        {
            var row = InventoryBuilder.Place(new GameObject(objectName, typeof(RectTransform)), parent, at.position, at.size);
            InventoryBuilder.Sliced(row.gameObject.AddComponent<Image>(), Ui("inv_slot"));

            var glow = InventoryBuilder.Place(new GameObject("Glow", typeof(RectTransform)), row, at.icon.position - new Vector2(4f, 4f), at.icon.size + new Vector2(8f, 8f))
                .gameObject.AddComponent<Image>();
            glow.sprite = Ui("inv_glow");
            glow.raycastTarget = false;
            var icon = InventoryBuilder.Place(new GameObject("Icon", typeof(RectTransform)), row, at.icon.position, at.icon.size)
                .gameObject.AddComponent<Image>();
            icon.preserveAspect = true;
            icon.raycastTarget = false;

            var name = InventoryBuilder.Label(row, "Name", font, "", at.name.position, at.name.size, at.nameSize, Color.white);
            var badge = InventoryBuilder.Label(row, "Badge", font, "", at.badge.position, at.badge.size, 18f, Color.white);
            badge.richText = true;
            var level = InventoryBuilder.Label(row, "Level", font, "", at.level.position, at.level.size, 21f, Accent);
            var levelFill = InventoryBuilder.Bar(row, "LevelBar", at.levelBar.position, at.levelBar.size, Gold);
            // Hiệu ứng "hiện tại" và "» kế tiếp" nằm 2 dòng, co chữ và cắt "…" để không bao giờ tràn sang ô chi phí.
            var effect = InventoryBuilder.Label(row, "Effect", font, "", at.stats.position, new Vector2(at.stats.width, 54f), 21f, Gold,
                TextAlignmentOptions.Left);
            effect.enableAutoSizing = true;
            effect.fontSizeMin = 13f;
            effect.fontSizeMax = 20f;
            effect.textWrappingMode = TextWrappingModes.Normal;
            effect.overflowMode = TextOverflowModes.Ellipsis;
            // Thanh chỉ số (thay dòng chữ hiệu ứng): lưới 2 x 2, mỗi ô = tên · thanh (vàng = đang có, xanh = tăng ở bậc kế) · giá trị.
            var statBars = new StatBarView[4];
            for (int i = 0; i < statBars.Length; i++)
            {
                // vị trí/bề rộng ô do UpgradeRowView xếp lúc chạy (1 cột khi ít chỉ số, 2 cột khi nhiều)
                var cell = InventoryBuilder.Place(new GameObject($"Stat{i}", typeof(RectTransform)), row,
                    new Vector2(160f + (i % 2)*280f, 84f + (i / 2)*27f), new Vector2(266f, 26f));
                var statLabel = InventoryBuilder.Label(cell, "Label", font, "", Vector2.zero, new Vector2(84f, 26f), 17f, new Color(0.86f, 0.9f, 0.95f));
                statLabel.enableAutoSizing = true;
                statLabel.fontSizeMin = 11f;
                statLabel.fontSizeMax = 17f;
                var statFill = InventoryBuilder.Bar(cell, "Bar", new Vector2(86f, 8f), new Vector2(92f, 11f), Gold);
                statFill.parent.GetComponent<Image>().color = new Color(0.22f, 0.29f, 0.4f, 0.95f);
                var statGain = new GameObject("Gain", typeof(RectTransform)).GetComponent<RectTransform>();
                statGain.SetParent(statFill.parent, false);
                statGain.anchorMin = Vector2.zero;
                statGain.anchorMax = new Vector2(0f, 1f);
                statGain.offsetMin = statGain.offsetMax = Vector2.zero;
                var gainImage = statGain.gameObject.AddComponent<Image>();
                gainImage.color = new Color(0.49f, 0.95f, 0.6f);
                gainImage.raycastTarget = false;
                var statValue = InventoryBuilder.Label(cell, "Value", font, "", new Vector2(182f, 0f), new Vector2(86f, 26f), 16f, Gold);
                statValue.richText = true;
                statValue.enableAutoSizing = true;
                statValue.fontSizeMin = 10f;
                statValue.fontSizeMax = 16f;
                statValue.textWrappingMode = TextWrappingModes.NoWrap;
                statBars[i] = cell.gameObject.AddComponent<StatBarView>();
                var statSo = new SerializedObject(statBars[i]);
                statSo.FindProperty("label").objectReferenceValue = statLabel;
                statSo.FindProperty("fill").objectReferenceValue = statFill;
                statSo.FindProperty("gain").objectReferenceValue = statGain;
                statSo.FindProperty("value").objectReferenceValue = statValue;
                statSo.ApplyModifiedPropertiesWithoutUndo();
            }
            var desc = InventoryBuilder.Label(row, "Description", font, "", at.description.position, at.description.size, at.descriptionSize,
                new Color(0.86f, 0.9f, 0.95f), TextAlignmentOptions.TopLeft);
            desc.fontStyle = FontStyles.Normal;
            desc.textWrappingMode = TextWrappingModes.Normal;
            var costLabel = InventoryBuilder.Label(row, "CostLabel", font, "Cần:", at.cost + new Vector2(0f, 4f*at.costScale), new Vector2(60f*at.costScale, 34f*at.costScale), 19f*at.costScale, Muted);

            var icons = new Image[3];
            var texts = new TMP_Text[3];
            for (int i = 0; i < 3; i++)
            {
                var chip = InventoryBuilder.Place(new GameObject($"Cost{i}", typeof(RectTransform)), row, at.cost + new Vector2(60f + i*128f, 0f)*at.costScale, new Vector2(120f, 40f)*at.costScale);
                var chipBack = chip.gameObject.AddComponent<Image>();
                chipBack.color = new Color(0.05f, 0.09f, 0.15f, 0.8f);
                chipBack.raycastTarget = false;
                icons[i] = InventoryBuilder.Place(new GameObject("Icon", typeof(RectTransform)), chip, new Vector2(4f, 2f)*at.costScale, new Vector2(36f, 36f)*at.costScale)
                    .gameObject.AddComponent<Image>();
                icons[i].preserveAspect = true;
                icons[i].raycastTarget = false;
                texts[i] = InventoryBuilder.Label(chip, "Text", font, "0/0", new Vector2(42f, 3f)*at.costScale, new Vector2(76f, 34f)*at.costScale, 21f*at.costScale, Color.white,
                    TextAlignmentOptions.Center);
            }

            Button MakeButton(string n, Vector2 at, Vector2 size, float fontSize, out Image image, out TMP_Text label)
            {
                var rect = InventoryBuilder.Place(new GameObject(n, typeof(RectTransform)), row, at, size);
                image = rect.gameObject.AddComponent<Image>();
                InventoryBuilder.Sliced(image, Ui("inv_slot_selected"));
                var b = rect.gameObject.AddComponent<Button>();
                b.targetGraphic = image;
                label = InventoryBuilder.Label(rect, "Label", font, "", Vector2.zero, size, fontSize, Color.white, TextAlignmentOptions.Center);
                return b;
            }
            var primary = MakeButton("Primary", at.primary.position, at.primary.size, at.primarySize, out var primaryImage, out var primaryLabel);
            var secondary = MakeButton("Secondary", new Vector2(1170f, 82f), new Vector2(196f, 46f), 20f, out var secondaryImage, out var secondaryLabel);

            var view = row.gameObject.AddComponent<UpgradeRowView>();
            var so = new SerializedObject(view);
            void S(string f, Object v) => so.FindProperty(f).objectReferenceValue = v;
            so.FindProperty("statOrigin").vector2Value = at.stats.position;
            so.FindProperty("statAreaWidth").floatValue = at.stats.width;
            so.FindProperty("statRowHeight").floatValue = at.statRowHeight;
            so.FindProperty("statRowGap").floatValue = at.statRowGap;
            so.FindProperty("statFontSize").floatValue = at.statFontSize;
            so.FindProperty("statMaxColumns").intValue = at.statColumns;
            S("icon", icon);
            S("iconGlow", glow);
            S("nameText", name);
            S("badgeText", badge);
            S("levelText", level);
            S("levelFill", levelFill);
            S("effectText", effect);
            SetArray(so.FindProperty("statBars"), statBars);
            S("descriptionText", desc);
            S("costLabel", costLabel);
            SetArray(so.FindProperty("costIcons"), icons);
            SetArray(so.FindProperty("costTexts"), texts);
            S("primaryButton", primary);
            S("primaryImage", primaryImage);
            S("primaryLabel", primaryLabel);
            S("secondaryButton", secondary);
            S("secondaryImage", secondaryImage);
            S("secondaryLabel", secondaryLabel);
            so.ApplyModifiedPropertiesWithoutUndo();
            return view;
        }
    }
}

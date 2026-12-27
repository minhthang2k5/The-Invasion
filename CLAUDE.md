# The Invasion – quy ước dự án (dành cho AI & thành viên)

Game phiêu lưu hành động 2D dưới biển, chơi đơn, PC. Đặc tả: `Docs/GDD.docx` (GDD v0.1), kế hoạch: `Docs/KeHoachTrienKhai_Unity2D.md`.
Phạm vi: **đầy đủ theo GDD** – Căn cứ 1 (Trạm A → Khu 1 → 2 → 3 → Boss cá mập → Trạm B), Căn cứ 2, Căn cứ 3 (hang ổ Nữ vương) → cứu bác sĩ. Đủ giáp/súng/nâng cấp, túi đồ 100 món, cắt cảnh, lồng tiếng, đổi phím, tay cầm, tương phản cao. **Chỉ có tiếng Việt** (không làm đa ngôn ngữ). 2 người, 3 tuần.

## Công nghệ
- Unity **6000.6.12f1**, URP 2D (Renderer2D, 2D Lights). Mọi thành viên dùng đúng phiên bản này.
- **Input System** (Active Input Handling = Input System). Input người chơi đọc qua `PlayerInputReader` (tạo InputAction trong code), không dùng `UnityEngine.Input` cũ.
- Cinemachine 3 (namespace `Unity.Cinemachine`), Tilemap + 2D Tilemap Extras, uGUI + TextMeshPro (font có dấu tiếng Việt).
- Unity 6 API: `Rigidbody2D.linearVelocity`, `linearDamping` (không dùng `velocity`/`drag`), `FindAnyObjectByType` (không dùng `FindObjectOfType`).

## Cấu trúc
```
Assets/_Project/
  Scripts/Core      GameEvents (event tĩnh), GameManager (pause), SaveSystem + GameProgress, DebugMenu
  Scripts/Data      ScriptableObject config: PlayerConfig, OxygenConfig, ...
  Scripts/Player    PlayerInputReader, PlayerMovement (MEC-01), PlayerOxygen (MEC-03), PlayerHealth (MEC-06), PlayerInteractor (MEC-02)
  Scripts/World     InteractableBase, SafeZone, StationShield + StationDoor (trạm 3B), OxygenPoint (ENT-OXY-01), Checkpoint, Spikes, CurrentZone
  Scripts/Enemies   (EnemyBase, FishChaser, JellyRanged, CrabGuard, SharkDasher)
  Scripts/Boss      (SharkBoss)
  Scripts/UI        DebugHUD (tạm), HUD uGUI sau
  Editor/           SandboxBuilder, StationBuilder... (menu Invasion/...)
  Data/             các file .asset config
  Scenes/           MainMenu, Base1 (4 khu chung 1 scene), _Sandbox_A
```

## Quy ước code
- Namespace `Invasion.<Thư mục>` (vd `Invasion.Player`). Một class MonoBehaviour / file, tên file = tên class.
- **Không hard-code số cân bằng**: tốc độ, oxy, máu, sát thương, thời gian hồi… nằm trong ScriptableObject ở `Scripts/Data`, asset ở `Assets/_Project/Data`.
- Ghi mã GDD trong comment đầu class: `// MEC-03`, `// ENT-OXY-01`, `// LVL-B1-01`.
- Sự kiện rời rạc (chết, hồi sinh, toast, vào/ra vùng an toàn, pause) đi qua `Invasion.Core.GameEvents`. Giá trị liên tục (máu, oxy, dash) thì UI đọc trực tiếp property của component Player.
- Vật thể tương tác bằng phím E: kế thừa `InteractableBase` (tự đăng ký với `PlayerInteractor` khi người chơi vào trigger), override `Prompt` và `Interact`.
- Thứ cần lưu (công tắc, cửa, rương, boss, checkpoint) có `id` string duy nhất và dùng `GameProgress.SetFlag/HasFlag`.
- Timer gameplay dùng `Time.deltaTime` để pause (`timeScale = 0`) đóng băng oxy, AI, hồi điểm oxy.
- Thao tác thất bại (dash chưa hồi, điểm oxy đang hồi, oxy đã đầy) **không tiêu tài nguyên** và báo `GameEvents.RaiseToast(...)` bằng tiếng Việt.
- Code chỉ dành cho debug bọc trong `#if UNITY_EDITOR || DEVELOPMENT_BUILD`.
- Sửa Player/quái qua **prefab**, không sửa instance trong scene của người khác.

## Khi AI viết script mới
Luôn kèm: (1) file C# hoàn chỉnh, (2) các bước setup trong Editor (component, collider/trigger, layer/tag, kéo thả field), (3) cách test nhanh trong `_Sandbox_A`.

## Giá trị đã chốt (chỉnh trong asset, không trong code)
Oxy cạn sau ~40 s · vào vùng an toàn là oxy đầy ngay · điểm oxy +1/3, reset 15 s · hết oxy −10% máu tối đa/giây · dash theo hướng di chuyển (đứng yên → hướng chuột), cooldown 1 s, bất tử trong dash · súng cơ bản băng 30 viên, tự nạp 1,5 s, đạn dự trữ vô hạn, trúng điện của sứa tê liệt 1 s (sau đó 1,5 s không bị lại), cua cam chỉ đi trên đáy, chỉ dao gây sát thương (100 máu), đạn mọi loại súng chỉ đẩy lùi (chỉnh `blockPush` trong `EnemyConfig`), kỹ năng súng nạp 10 s: tụ lực 0,6 s rồi bắn cá mập xuyên quái, 60 sát thương, tầm 12 (chỉnh trong `WeaponConfig`) · chết → hồi ở checkpoint gần nhất, đầy máu/oxy, boss/công tắc/cửa giữ trạng thái.

## Điều khiển
WASD bơi · chuột ngắm · chuột trái bắn · chuột phải dao · R nạp đạn · Q kỹ năng súng · Space dash · E tương tác · Tab hành trang · M bản đồ khu · Esc tạm dừng · F1 debug menu (chỉ Editor/Development build).

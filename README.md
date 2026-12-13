# The Invasion

Game phiêu lưu hành động 2D dưới biển, đồ án Nhóm 10 – M10 The GOAT. Unity **6000.6.12f1** (URP 2D).

- Thiết kế: [Docs/GDD.docx](Docs/GDD.docx)
- Kế hoạch 3 tuần: [Docs/KeHoachTrienKhai_Unity2D.md](Docs/KeHoachTrienKhai_Unity2D.md)
- Quy ước code (đưa file này cho AI đọc trước khi nhờ viết code): [CLAUDE.md](CLAUDE.md)

## Cài đặt lần đầu

1. Cài Unity Hub + Unity **6000.6.12f1** (đúng phiên bản), Git, Git LFS.
2. Clone repo, rồi chạy `git lfs install` và `git lfs pull`.
3. Unity Hub → Add → chọn thư mục `TheInvasion`.
4. Cấu hình merge scene/prefab (một lần trên mỗi máy):
   ```
   git config merge.unityyamlmerge.name "Unity SmartMerge"
   git config merge.unityyamlmerge.driver "'C:/Program Files/Unity/Hub/Editor/6000.6.12f1/Editor/Data/Tools/UnityYAMLMerge.exe' merge -p %O %B %A %A"
   ```

## Chạy thử

Mở `Assets/_Project/Scenes/_Sandbox_A.unity` → Play.

| Phím | Chức năng |
|---|---|
| WASD / mũi tên | Bơi |
| Space | Dash (theo hướng bơi; đứng yên thì theo hướng chuột) |
| E | Tương tác (điểm oxy) |
| Esc | Tạm dừng |
| F1 | Debug menu: đầy oxy, oxy vô hạn, bất tử, tự sát, xóa bản lưu |

Sandbox là greybox Khu 1: Trạm A → khe hẹp có dòng chảy ngược (dash để vượt) → điểm oxy → gai → điểm oxy → trạm lối ra.

Menu **Invasion → Dựng lại scene _Sandbox_A** dựng lại sandbox. **Invasion → Dựng lại tất cả** tạo lại config/prefab/scene còn thiếu; scene `Base1` và `MainMenu` đã có thì không bị ghi đè.

## Đã có

| Mã GDD | Script |
|---|---|
| MEC-01 bơi, dash, gai, dòng chảy | `PlayerMovement`, `Spikes`, `CurrentZone` |
| MEC-02 tương tác | `PlayerInteractor`, `InteractableBase` |
| MEC-03 oxy, trạm, điểm oxy +1/3 | `PlayerOxygen`, `SafeZone`, `OxygenPoint` |
| MEC-06 máu, checkpoint, hồi sinh, lưu | `PlayerHealth`, `Checkpoint`, `SaveSystem`, `GameProgress` |
| Pause, debug | `GameManager`, `DebugMenu` |
| HUD tạm | `DebugHUD` (OnGUI, sẽ thay bằng uGUI) |

Số liệu cân bằng nằm trong `Assets/_Project/Data/PlayerConfig.asset` và `OxygenConfig.asset`.

## Việc tiếp theo (theo kế hoạch)

- **A (tuần 1):** súng + dao, cá đỏ, sứa tím, cua cam, cá mập tím; dựng Khu 1–2 trong `Base1` (Tilemap, Cinemachine + Confiner)
- **B (tuần 1):** HUD uGUI, `Chest` + Inventory, rớt vật phẩm từ quái và rương, XP + kỹ năng, menu + cài đặt

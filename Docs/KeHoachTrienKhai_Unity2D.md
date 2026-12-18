# Kế hoạch triển khai The Invasion – Unity 2D (2 người · 3 tuần · có dùng AI)

> Dựa trên GDD v0.1 (Nhom10-Proposal). Phạm vi: **đầy đủ theo GDD**, gồm Căn cứ 1 hoàn chỉnh, các căn cứ sau, Nữ vương và giải cứu bác sĩ.
> **Chỉ bỏ:** bản địa hóa ngoài tiếng Việt (game chỉ có tiếng Việt). Không làm vòng playtest chính thức M3; vẫn chơi thử nội bộ cuối mỗi tuần.
> Mốc: **Tuần 1 – lõi + Khu 1–2 · Tuần 2 – Căn cứ 1 hoàn chỉnh + toàn bộ hệ thống · Tuần 3 – chiến dịch, Nữ vương, hoàn thiện, nộp (M4).**
> AI dùng để: viết code C#, sinh sprite/tile/nền, SFX/nhạc, lồng tiếng (TTS tiếng Việt), debug. Người làm: ráp trong Unity Editor, test, chỉnh số.

⚠ **Lịch rất dày.** Mỗi người phải xong khoảng 1 hệ thống/ngày. Muốn kịp thì cần: AI viết code + art song song, không làm lại cái đã chạy được, và chơi thử chung **cuối mỗi tuần** để bắt lỗi sớm. Mục 7 là thứ tự ưu tiên dự phòng nếu bị trễ.

---

## 1. Phạm vi

| Hạng mục | Nội dung đầy đủ | GDD |
|---|---|---|
| Di chuyển | Bơi có quán tính, dash, gai, dòng chảy | MEC-01 |
| Oxy | Oxy giảm ngoài trạm, trạm hồi đầy, điểm oxy +1/3 có reset, hết oxy mất máu | MEC-03 |
| Chiến đấu | Súng theo chuột (đạn **1/2/3 tia** theo nâng cấp), dao cận chiến | MEC-05, MEC-08 |
| Quái | Cá đỏ, sứa tím, cua cam, cá mập tím tinh nhuệ + **biến thể đột biến** cho căn cứ sau | MEC-05, 7.3 |
| Boss | **Cá mập**: lao ngang có báo hiệu + quét đuôi, 2 phase · **Nữ vương**: boss cuối, 3 phase | 4.6 |
| Túi đồ | **Đầy đủ 100 món**, gộp chồng, túi đầy thì vật phẩm nằm lại tại chỗ, UI Tab | MEC-02 |
| Kinh tế | XP từ quái, rương, vật phẩm rơi; kim loại bạc/vàng/kim cương; đá xanh dương/xanh lá/đỏ/vàng; vật phẩm boss | MEC-07 |
| Nâng cấp | **3 giáp** (cơ bản, thiên oxy, thiên dash), 4 đá (oxy, bứt tốc, sát thương, tốc bắn), súng 1/2/3 tia, XP → tốc bơi/stamina/chịu oxy. Nâng cấp ở trạm | MEC-08 |
| Máu & lưu | Checkpoint, hồi sinh, lưu/tải đầy đủ (túi đồ, nâng cấp, giáp, khu đã mở), **chơi lại khu đã mở** | MEC-06, 5.7 |
| Màn chơi | **Căn cứ 1** (4 khu) · **Căn cứ 2** (2 khu + mini-boss) · **Căn cứ 3 – hang ổ Nữ vương** (1 khu + arena) → cứu bác sĩ → kết thúc | 5.1, 7.5 |
| Truyện | Bộ đàm, **cắt cảnh** mở đầu / sau boss cá mập / sau Nữ vương / cứu bác sĩ, nhật ký nghiên cứu, **lồng tiếng** (AI TTS) + phụ đề | 7.7, 10.4 |
| UI | HUD đầy đủ, Menu chính, Pause, Hành trang/Mục tiêu, Nâng cấp ở trạm, Màn kết quả, Danh đề | 9.1–9.9 |
| Cài đặt & trợ năng | Âm lượng tổng/nhạc/SFX/lời thoại, cỡ chữ thường/lớn, tắt rung, **tương phản cao**, **đổi phím**, **tay cầm** | 9.3, 9.7 |
| Âm thanh | **7 trạng thái nhạc**: Menu, Vùng an toàn, Khám phá, Giao chiến, Oxy nguy cấp (lớp phủ), Boss, Hoàn thành; SFX đầy đủ theo 10.3 | 10.2, 10.3 |
| Ngôn ngữ | Chỉ tiếng Việt | ~~9.8 đa ngôn ngữ~~ (bỏ) |

**Số căn cứ:** GDD để "Cần chốt". Kế hoạch đề xuất **3 căn cứ**. Căn cứ 2 và 3 dùng lại hệ thống và quái của Căn cứ 1, thêm biến thể và layout mới, nên vừa với 3 tuần.

**Giá trị đã chốt** (chỉnh trong ScriptableObject): oxy cạn sau ~40 s; điểm oxy reset 15 s; hết oxy −10% máu/giây; dash theo hướng di chuyển (đứng yên thì theo hướng chuột), cooldown 1 s; chết → hồi ở checkpoint gần nhất, đầy máu/oxy, quái thường hồi lại, boss/công tắc/cửa/rương giữ trạng thái, không mất đồ; quái hồi lại không cho XP lần 2 (chống farm).

---

## 2. Công nghệ

- **Unity 6000.6.12f1**, URP 2D (2D Lights cho trạm, điểm oxy, hang sâu).
- **Input System** (có sẵn API rebinding cho đổi phím và hỗ trợ tay cầm), **Cinemachine** (Follow + Confiner 2D + Impulse), **Timeline** (cắt cảnh), **2D Tilemap Extras**, **uGUI + TextMeshPro** (font có dấu tiếng Việt).
- Dữ liệu: ScriptableObject (config, quái, vật phẩm, giáp, súng, bảng rơi đồ). Lưu: JSON + file `.bak`.
- AudioMixer: Master / Music / SFX / Voice, snapshot cho trạng thái nhạc.
- Git + GitHub + Git LFS. Đã cấu hình sẵn trong project `TheInvasion/` (xem README).

```
Assets/_Project/Scenes/  MainMenu, Base1 (4 khu), Base2 (2 khu + mini-boss), Base3_QueenLair, Ending, _Sandbox_A
```

---

## 3. Cách dùng AI cho hiệu quả

1. **Cho AI đọc `CLAUDE.md`** trong project trước mỗi phiên. File này ghi quy ước code, cấu trúc thư mục và giá trị đã chốt.
2. **Prompt theo đặc tả GDD**: dán đúng đoạn MEC cùng tiêu chí QA, mỗi lần chỉ nhờ viết một script, test ngay trong Editor rồi mới làm cái tiếp theo.
3. **Luôn bắt AI viết kèm cách setup trong Inspector.** Ráp trong Unity tốn thời gian hơn viết code.
4. **Dữ liệu thay vì code:** quái biến thể, giáp, đá, súng 2/3 tia đều là asset ScriptableObject khác nhau. Nhờ AI sinh sẵn bộ asset với số liệu ban đầu.
5. **Art:** sinh sprite theo mô tả màu GDD (cá đỏ, sứa tím, cua cam, cá mập tím, Nữ vương xanh xám tóc bạc, vệt đột biến xanh lục), cùng một câu prompt style. Animation chủ yếu bằng script (lắc, co giãn, nháy khi trúng đòn), chỉ vẽ frame cho Player và boss.
6. **Lồng tiếng:** dùng TTS tiếng Việt cho thoại bộ đàm/cắt cảnh. Phụ đề vẫn bật mặc định.
7. **Sổ asset:** mỗi asset ghi công cụ AI hoặc nguồn CC0 và ngày tạo (GDD 13.4).

---

## 4. Phân vai

| **Người A – Gameplay & Systems** | **Người B – Level, UI & Content** |
|---|---|
| Player, súng/dao, toàn bộ quái + biến thể, 2 boss, **Khu 1–2 (tuần 1)**, nâng cấp giáp/súng, save/load, đổi phím + tay cầm, chơi lại khu | Tilemap từ Khu 3 trở đi, vật thể tương tác, **XP + kỹ năng, rớt vật phẩm từ quái và rương (tuần 1)**, HUD/menu/hành trang/nâng cấp UI, cài đặt + trợ năng, âm thanh/nhạc, cắt cảnh + thoại + lồng tiếng, art/VFX, build & hồ sơ nộp |

Mỗi ngày merge vào `main` ít nhất một lần khi game vẫn chạy được. Tuần 1 **người A giữ scene `Base1`** (dựng Khu 1–2), người B chỉ sửa prefab, script và UI. Từ tuần 2 người B giữ các scene, người A chỉ sửa prefab.

---

## 5. Lịch 3 tuần

### Tuần 1 – Lõi gameplay + Căn cứ 1 Khu 1–2

| Ngày | Người A | Người B |
|---|---|---|
| 1 | ✅ Khung project, bơi/dash, oxy, máu/hồi sinh, checkpoint, lưu cơ bản, sandbox | Chốt style art, sinh tileset hang đá/trạm + nền bằng AI, sổ asset |
| 2 | `PlayerCombat`: súng (1 tia) + dao, pool đạn, hitbox | **HUD uGUI** thay DebugHUD, font tiếng Việt, cảnh báo oxy/máu thấp |
| 3 | `EnemyBase` (máu, báo hiệu đòn, chết, phát sự kiện `EnemyKilled`) + **cá đỏ** | `Chest` + **Inventory 100 món** có gộp chồng, túi đầy, UI Tab hành trang/mục tiêu |
| 4 | **Sứa tím** (giữ khoảng cách, bắn) + **cua cam** (giáp cao, canh công tắc) | **Rớt vật phẩm từ quái và rương**: bảng rơi đồ (`LootTable`) riêng cho từng loại quái/rương, vật phẩm rơi trong nước nhặt được, túi đầy thì nằm lại tại chỗ |
| 5 | **Cá mập tím tinh nhuệ** (báo hiệu → lao → nghỉ) + dựng **Khu 1** trong `Base1` bằng Tilemap, Cinemachine + Confiner | **XP + kỹ năng** (tốc bơi, stamina, chịu oxy), chống farm |
| 6 | Dựng **Khu 2**, đặt quái và rương cho Khu 1–2 | Main Menu, Pause, **Cài đặt** (âm lượng 4 kênh, cỡ chữ, tắt rung) |
| 7 | **Chơi thử chung Khu 1–2**, sửa lỗi | (cùng) |

### Tuần 2 – Căn cứ 1 hoàn chỉnh + toàn bộ hệ thống

| Ngày | Người A | Người B |
|---|---|---|
| 8 | **Boss cá mập** phase 1: lao ngang có vệt báo hướng | Dựng **Khu 3**: dòng chảy, gai, công tắc/cửa, nhánh trên (sứa) / dưới (cá mập) |
| 9 | Boss cá mập phase 2: **quét đuôi**, thanh máu boss, rơi vật phẩm đặc biệt | Dựng **Khu 4**: arena, 2 điểm oxy, trạm B mở sau boss |
| 10 | **Khu 3** (đổi việc với B) | **Bên trong trạm** (UI-BASE-01): đi bộ, NPC, hòm đồ chung, máy nâng cấp; **hệ nâng cấp đầy đủ**: 3 giáp, kim loại bạc/vàng/kim cương, 4 loại đá, súng 1/2/3 tia; màn kết quả chiếm căn cứ (UI-RESULT-01) |
| 11 | **Súng 2/3 tia**, nâng sát thương/tốc bắn | **Âm thanh**: 7 trạng thái nhạc + chuyển mờ, SFX đầy đủ, AudioMixer |
| 12 | **Save/Load đầy đủ**: túi đồ, giáp, nâng cấp, khu đã mở, xử lý file hỏng | **Bộ đàm + cắt cảnh** mở đầu và sau boss cá mập (Timeline), phụ đề, nhật ký |
| 13 | **Đổi phím** (rebinding, cảnh báo trùng phím) + **tay cầm** | **Lồng tiếng** TTS, chế độ **tương phản cao** |
| 14 | **Chơi thử chung A → B toàn Căn cứ 1**, danh sách lỗi | (cùng) |

✅ Cuối tuần 2: Căn cứ 1 hoàn chỉnh với mọi hệ thống. Tuần 3 chủ yếu là thêm nội dung trên nền đã có.

### Tuần 3 – Chiến dịch, Nữ vương, hoàn thiện, nộp (M4)

| Ngày | Người A | Người B |
|---|---|---|
| 15 | **Quái đột biến** cho căn cứ 2–3 (asset data mới + 1–2 hành vi mới) + mini-boss Căn cứ 2 | Dựng **Căn cứ 2** (2 khu: tàn tích sâu, hang phát sáng) |
| 16 | **Nữ vương** phase 1–2 (triệu hồi quái, bắn tầm xa) | Dựng **Căn cứ 3 – hang ổ Nữ vương** + arena |
| 17 | Nữ vương phase 3 (lao/càn quét), **chơi lại khu đã mở** (chọn khu ở trạm) | **Art pass**: animation Player/boss, VFX, 2D Lights mọi khu |
| 18 | Cứu bác sĩ, kết thúc chiến dịch, chuyển căn cứ | Cắt cảnh sau Nữ vương + **cứu bác sĩ + ending**, danh đề |
| 19 | **Ngừng thêm tính năng**. Cân bằng (oxy, quái, 2 boss, giá nâng cấp), sửa lỗi chặn tiến trình | Nhờ 2–3 bạn chơi thử nhanh; kiểm tra 1280×720 / 1920×1080, tay cầm |
| 20 | Build Windows, test cài mới, chạy offline, tắt đột ngột rồi Tiếp tục; tắt debug menu | Hướng dẫn điều khiển, sổ asset, video demo, cập nhật GDD bản cuối |
| 21 | **Dự phòng + nộp** | (cùng) |

✅ Bản nộp: chơi trọn chiến dịch từ Trạm A tới cứu bác sĩ, không có lỗi chặn tiến trình, có đủ hướng dẫn, danh đề và sổ asset.

---

## 6. Ánh xạ tính năng GDD

| Mã | Tính năng | Ai | Ngày |
|---|---|---|---|
| F-01 | Bơi, va chạm, dash | A | 1 ✅ |
| F-02 | Oxy, trạm, điểm hồi 1/3 + reset | A + B | 1 ✅ |
| F-03 | Súng, dao, 4 quái, boss cá mập | A | 2–9 |
| F-04 | Máu, checkpoint, hồi sinh, lưu/tải | A | 1 ✅, 12 |
| F-05 | Rương, túi đồ, rớt vật phẩm, XP (B); nâng cấp (A + B) | A + B | 3–5, 10 |
| F-06 | Khu 1–2 (A); Khu 3–4, công tắc/cửa, trạm B (B) | A + B | 5–6, 8–9 |
| F-07 | HUD, menu, phụ đề, trợ năng | B | 2, 3, 6, 10, 13 |
| F-08 | Giáp/súng đầy đủ, đạn 2/3 tia, chơi lại khu | A | 10–11, 17 |
| F-09 | Căn cứ 2–3, Nữ vương, cứu bác sĩ | A + B | 15–18 |
| — | Đổi phím, tay cầm, tương phản cao, lồng tiếng, cắt cảnh | A + B | 12–13, 18 |
| ~~F-10~~ | Multiplayer, online, mobile | – | Ngoài phạm vi GDD (P2) |
| ~~9.8~~ | Bản địa hóa ngoài tiếng Việt | – | **Bỏ** |

---

## 7. Thứ tự ưu tiên dự phòng (chỉ dùng nếu bị trễ)

Phạm vi vẫn là đầy đủ. Danh sách này chỉ quyết định **cái nào làm trước** khi thiếu thời gian, để lúc nộp game vẫn chơi được trọn vẹn:

1. Căn cứ 1 từ A đến B (lõi chấm điểm), lưu/tải.
2. Hệ nâng cấp, túi đồ, 2 phase boss cá mập.
3. Nữ vương + cứu bác sĩ + ending (để chiến dịch có kết thúc).
4. Căn cứ 2.
5. Cắt cảnh, lồng tiếng, đổi phím, tay cầm, tương phản cao, chơi lại khu.

**Mốc kiểm tra:** cuối ngày 14 mà Căn cứ 1 chưa chạy trọn A → B thì tuần 3 dồn hết cho mục 1–3 trước.

---

## 8. Rủi ro kỹ thuật

| Rủi ro | Phòng tránh |
|---|---|
| Conflict scene/prefab | Force Text, mỗi căn cứ một scene, mỗi lúc chỉ một người giữ scene (tuần 1: A, từ tuần 2: B), sửa qua prefab, UnityYAMLMerge |
| Lưu game hỏng khi thêm nhiều dữ liệu (túi đồ, giáp, khu) | Tăng `SaveData.version`, giữ `.bak`, test tải lại sau mỗi lần thêm trường |
| Font tiếng Việt lỗi | TMP Font Asset dạng Dynamic, test chuỗi có dấu ngay khi làm HUD |
| 2 boss quá khó hoặc thiếu báo hiệu | Mọi đòn có telegraph hình + âm thanh, số liệu nằm trong SO để chỉnh nhanh |
| Asset AI không rõ quyền dùng | Sổ asset từ ngày 1, ghi công cụ + điều kiện sử dụng |
| Hiệu năng khu nhiều quái/VFX | Object pooling cho đạn/VFX, xem Profiler ngày 19 |

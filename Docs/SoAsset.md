# Sổ asset (GDD 13.4)

| Asset | File | Công cụ / nguồn | Ngày tạo |
|---|---|---|---|
| Giáp cơ bản (chiến đấu tương lai, tông trắng) – đứng nước 6, bơi 8, dash 6, bắn 4, dao 6, trúng đòn 4, chết 8, tương tác 6 frame (kèm súng, dao); 576×480 px, PPU 180, nét trơn cel shading | `Assets/_Project/Art/Characters/PlayerBasicSuit/` | Vẽ bằng script `Docs/ArtPreview/gen_suit.py` (Python + Pillow + numpy), do AI Claude viết; thiết kế gốc; tông màu tham khảo một ảnh render robot do nhóm cung cấp, không dùng lại pixel nào của ảnh | 2026-12-11 (bản pixel cũ: `Docs/ArtBackup_pixel.zip`) |
| Súng xung cơ bản, dao cơ bản, chớp đầu nòng (lớp vũ khí tách riêng, PPU 180) | `Assets/_Project/Art/Weapons/` | Cùng script `gen_suit.py`, do AI Claude viết | 2026-12-11 |
| Đạn, hiệu ứng trúng, bia tập | `Assets/_Project/Art/Combat/` | Script `Docs/ArtPreview/gen_combat.py`, do AI Claude viết | 2026-12-11 |
| HUD vòng quanh mũ (máu, oxy, dash) | `Assets/_Project/Art/UI/` | Script `Docs/ArtPreview/gen_hud.py`, do AI Claude viết | 2026-12-13 |
| Cá đỏ: bơi 8, phát hiện 4, báo hiệu 6, lao cắn 6, trúng đòn 4, chết 8 frame (320×288, PPU 140, pixel art) | `Assets/_Project/Art/Enemies/FishRed/` | Hình gốc là concept trong `Docs/GDD.docx` của nhóm (công cụ tạo: cần bổ sung); animation uốn hình bằng `Docs/ArtPreview/fish_anim.py`, do AI Claude viết | 2026-12-13 |
| Sứa tím: đứng 16, tụ điện 8, phóng 6, trúng đòn 4, chết 8 frame (pixel art, PPU 95); điện tụ 16, tia 6, nổ 6 frame | `Assets/_Project/Art/Enemies/JellyPurple/` | Hình gốc là concept trong `Docs/GDD.docx` của nhóm (công cụ tạo: cần bổ sung); hiệu ứng bằng `Docs/ArtPreview/jelly_frames.py`, do AI Claude viết | 2026-12-13 |
| Cua cam: đứng 8, bò 12, kẹp 46, thu giáp 2 + đỡ 4 + buông 3, trúng đòn 4, chết 10 frame (pixel art, PPU 70); khiên loé 6 frame | `Assets/_Project/Art/Enemies/CrabOrange/` | Hình gốc là concept trong `Docs/GDD.docx` của nhóm (công cụ tạo: cần bổ sung); chuyển động bằng `Docs/ArtPreview/crab/frames.py`, do AI Claude viết | 2026-12-13 |
| Tê liệt: thân đổi màu 3 frame, lớp điện 10 frame | `Art/Characters/PlayerBasicSuit/player_basic_stun_*`, `Art/VFX/Stun/` | Script `Docs/ArtPreview/stun_frames.py`, do AI Claude viết | 2026-12-13 |
| Điểm oxy (trai ngậm bóng khí): sẵn sàng 8, nạp 6, hé dần 48, bật mở 6 frame, vòng báo 4 frame, PPU 150 | `Assets/_Project/Art/Environment/OxygenClam/` | Script `Docs/ArtPreview/oxy_anim.py`, do AI Claude viết | 2026-12-13 |
| Kỹ năng súng: cá mập cầu vồng 12 frame, PPU 190 | `Assets/_Project/Art/Weapons/SharkSkill/` | Script `Docs/ArtPreview/shark_frames.py` (dùng `shark.py`, `fish2.py`), do AI Claude viết | 2026-12-13 |
| Súng cá mập trắng (hình của súng cơ bản) | `Assets/_Project/Art/Weapons/weapon_gun_shark.png` | Script `Docs/ArtPreview/gun_export.py` (dùng `greatwhite.py`, `fish2.py`), do AI Claude viết | 2026-12-13 |
| Biểu tượng kỹ năng, mỗi súng một ảnh (hàm cá mập) | `Assets/_Project/Art/UI/SkillIcons/` | Script `Docs/ArtPreview/skill_icons.py`, do AI Claude viết | 2026-12-13 |
| Kỹ năng súng: tụ lực 12 frame, chớp bung 4 frame, tiếng tụ lực và gầm | `Assets/_Project/Art/Weapons/SkillCharge/`, `Audio/SFX/gun_basic_skill.wav` | Script `Docs/ArtPreview/charge_frames.py` và `Docs/gen_sfx.py`, do AI Claude viết | 2026-12-13 |
| Tileset Căn cứ 1: đá hang, kim loại trạm, xác tàu (mỗi loại 47 ô blob + 3 biến thể), gai biển 4 hướng, ống dẫn đổ nát 10 ô; 128 px/ô, PPU 128 | `Assets/_Project/Art/Environment/Tiles/` | Script `Docs/ArtPreview/gen_tiles.py` (Python + Pillow + numpy + scipy), do AI Claude viết; thiết kế gốc, không dùng ảnh ngoài | 2026-12-13 |
| Trang trí: san hô nhánh, quạt biển, rong (2), đá nhỏ, tinh thể đột biến, sò, sao biển, hải quỳ, tảo bẹ cao, thạch nhũ, rêu rủ | `Assets/_Project/Art/Environment/Decor/` | Cùng script `gen_tiles.py`, do AI Claude viết | 2026-12-13 |
| Nền parallax 3 lớp (nước sâu + luồng sáng, vách đá xa, bóng đá gần + rong), lặp ngang liền mạch, PPU 64 | `Assets/_Project/Art/Environment/Backgrounds/` | Cùng script `gen_tiles.py`, do AI Claude viết | 2026-12-13 |
| Icon vật phẩm: kim loại bạc/vàng, kim cương nén, đá đột biến 4 màu, răng cá mập đột biến, nhật ký nghiên cứu; 128×128 | `Assets/_Project/Art/Items/` | Script `Docs/ArtPreview/gen_items.py` (Python + Pillow), do AI Claude viết | 2026-12-14 |
| Rương nghiên cứu đóng/mở (192×160, PPU 128, pivot đáy) | `Assets/_Project/Art/Interactables/` | Cùng script `gen_items.py`, do AI Claude viết | 2026-12-14 |
| Khung màn hành trang: panel, ô thường, ô đang chọn, quầng sáng sau icon, nhãn số lượng (9-slice) | `Assets/_Project/Art/UI/Inventory/` | Cùng script `gen_items.py`, do AI Claude viết | 2026-12-14 |
| Khung thông báo & gợi ý tương tác: nền, viền, phím E, nền biểu tượng tròn (9-slice) | `Assets/_Project/Art/UI/Notice/` | Cùng script `gen_items.py`, do AI Claude viết | 2026-12-14 |
| Trang trí menu chính: bong bóng, tia sáng mặt nước, viền tối, dải tối, đường kẻ | `Assets/_Project/Art/UI/Menu/` | Script `Docs/ArtPreview/gen_menu.py` (Python + numpy/scipy), do AI Claude viết | 2026-12-14 |
| Rương Khu 1 (đắm tàu) và Khu 2 (đền thờ), đóng / mở | `Assets/_Project/Art/Interactables/Chests/` | Script `Docs/ArtPreview/chest/gen_chests.py` (Python + numpy + Pillow), do AI Claude viết | 2026-12-14 |
| Hiệu ứng hết oxy: viền, góc, mũi tên, bình khí, chữ (vẽ bằng font Segoe UI Black của Windows) | `Assets/_Project/Art/UI/OxygenWarning/` | Script `Docs/ArtPreview/oxy_warning/gen_oxy_warning.py` (Python + numpy + Pillow), do AI Claude viết | 2026-12-14 |
| Menu chính "biển sâu": nền, tia nắng, vân nước, cá mập, đàn cá, tên game, hoa văn, chữ các mục (chữ vẽ bằng font Constantia của Windows) | `Assets/_Project/Art/UI/MenuOcean/` | Script `Docs/ArtPreview/menu_ocean/gen_menu_ocean.py` (Python + numpy + Pillow), do AI Claude viết | 2026-12-14 |
| Font LiberationSans (TextMeshPro) | `Assets/TextMesh Pro/Fonts/` | Gói TMP Essential Resources của Unity, giấy phép SIL OFL | 2026-12-13 |
| Tiếng súng cơ bản (B), tiếng dash (2), tiếng dao (1), tiếng trúng đòn (5), tiếng nạp đạn (2), tiếng đạn trúng (1), tiếng điện của sứa (1), tiếng cá đỏ cắn (1) | `Assets/_Project/Audio/SFX/` | Tổng hợp bằng script `Docs/gen_sfx.py` (Python + numpy), do AI Claude viết; không dùng mẫu âm ngoài | 2026-12-13 |
| Khu 1: đá hang (10 mảnh, 80 px/unit), nước, tàu và cột lớp sau, rong, dây leo, san hô, bọt, tia nắng, cá, rương | `Assets/_Project/Art/Levels/Zone1/` | Dựng bằng `Docs/ArtPreview/zone1/export.py`, do AI Claude viết | 2026-12-14 |
| Khu 2: đá hang, nước, 3 tượng bỏ hoang (nặn 3D), tảng đá nứt và mảnh vỡ, thạch anh phát sáng/rơi, bóng tối | `Assets/_Project/Art/Levels/Zone2/` | Dựng bằng `Docs/ArtPreview/zone2/export.py` (tượng: `statues.py`), do AI Claude viết | 2026-12-14 |
| Nhạc nền menu và màn chơi (chủ đề "Tín hiệu cứu hộ" + tiếng cá voi, lặp 63 giây) | `Assets/_Project/Audio/Music/Resources/theme_cuu_ho.wav` | Nhạc tổng hợp bằng script (Python + numpy), do AI Claude viết; tiếng cá voi từ file tải ngoài `dragon-studio-haunting-whale-song-515260.mp3` (tên theo kiểu Pixabay – cần bổ sung link trang tải và giấy phép) | 2026-12-14 |

## Thêm súng / dao mới (không vẽ lại giáp)
1. Vẽ 1 ảnh PNG vũ khí nằm ngang, quay sang phải, cùng tỉ lệ (PPU 180), chép vào `Assets/_Project/Art/Weapons/`.
2. Trong Unity: Texture Type = Sprite, Pivot = Custom, đặt đúng chỗ tay cầm.
3. Project → chuột phải → Create → Invasion → Weapon Config; chọn Kind, Sprite, và Muzzle Offset (súng).
4. Kéo asset vào ô Gun hoặc Knife của `PlayerWeaponVisual` trên Player.prefab (trong code: `Equip(config)`).

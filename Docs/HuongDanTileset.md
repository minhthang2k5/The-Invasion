# Hướng dẫn vẽ màn bằng tileset (ART-ENV-B1)

Ảnh xem thử: `Docs/ArtPreview/tiles_preview.png`. 1 ô = 128 px = 1 unit. Hành lang có trạm cần cao ít nhất 9 ô.

## Lần đầu (một lần trên mỗi máy, sau khi pull)
1. Menu **Invasion → B → 1. Dựng tileset (Rule Tile, palette, nền)**. Lệnh này import ảnh, rồi tạo:
   - `Data/Tiles/Rock_Rule`, `Station_Rule`, `Wreck_Rule`: Rule Tile tự chọn mép, góc và biến thể.
   - `Data/Tiles/Hazard|Pipe|Decor/*.asset`: các tile thường.
   - `Art/Environment/Tiles/Palette_Base1.prefab`: Tile Palette.
   - `Prefabs/Environment/Background_Base1.prefab`: nền parallax 3 lớp.
2. *(Tùy chọn)* Chạy **Invasion → B → 2. Dựng scene _Sandbox_B** rồi Play để bơi thử: va chạm, gai, nền.

Nếu ảnh thay đổi (chạy lại `python Docs/ArtPreview/gen_tiles.py`), chạy lại bước 1. Các asset tile được cập nhật tại chỗ, giữ nguyên GUID, nên phần đã vẽ trong scene không mất.

## Vẽ trong scene (vd `Base1`)
**Window → 2D → Tile Palette**, chọn **Palette_Base1**, chọn đúng tilemap đích trong ô *Active Tilemap* rồi vẽ:

| Tilemap | Thứ tự vẽ | Vẽ gì | Va chạm |
|---|---|---|---|
| `Ground` | 0 | Rule Tile đá/trạm/xác tàu (hàng đầu palette); ống nếu muốn ống chắn đường | `TilemapCollider2D` (Composite Operation = Merge) + `Rigidbody2D` Static + `CompositeCollider2D` với **Geometry Type = Polygons** (Base1 đang để Outlines: nên đổi, vì kiểu viền mỏng dễ bị dash lọt qua) |
| `Hazard` (thêm mới) | 1 | Gai 4 hướng (hàng 2 palette) | Giống `Ground`, **cộng thêm component `Spikes`** |
| `BackWall` (thêm mới, tùy chọn) | -20 | Rule Tile đá vẽ thành mảng sau lòng hang; đặt **Color** của Tilemap = (0.13, 0.19, 0.28, 0.6) để nhìn rõ là nền phía sau (không có va chạm) | Không có |
| `Background` | -10 | Ống dẫn đổ nát | Không có |
| `Decor` (thêm mới) | -5 | San hô, rong, tảo bẹ, sò, sao biển, hải quỳ, đá nhỏ, tinh thể, thạch nhũ/rêu treo (`hang_*`) | Không có |
| `DecorFront` (thêm mới, tùy chọn) | 15 | Vài cây rong/tảo bẹ che trước nhân vật, Color = (0.22, 0.32, 0.38, 0.9) | Không có |
| `Foreground` | 20 | Thứ khác cần che trước nhân vật (dùng ít) | Không có |

- Rule Tile chỉ nối với ô **cùng loại**: đá cạnh xác tàu sẽ có viền giữa hai vật liệu, đây là chủ ý.
- Trang trí mọc từ sàn: đặt vào ô trống **ngay trên** mặt đất, chân tự lún vào mép đất vài px. Trang trí `hang_*` (thạch nhũ, rêu rủ): đặt vào ô trống **ngay dưới** trần.
- `Decor` phải nằm **sau** `Ground` (thứ tự -5) để phần chân lún được đất che. Tinh thể và hải quỳ nên kèm một Light 2D dạng Point nhỏ cùng màu.
- Gai: nên đặt trên `Hazard`. Nếu vẽ lên `Ground` thì gai chỉ có hình, không gây sát thương.

## Nền parallax
Kéo `Prefabs/Environment/Background_Base1` vào scene, đặt ở **giữa khu vực màn chơi** (z = 0) để trong Scene view nền phủ đều hai đầu. Lúc chạy, nền tự dời theo camera và lặp ngang nên không bao giờ hở. Có thể chỉnh **Factor** của từng lớp (`ParallaxLayer`):
- 0 nghĩa là lớp đứng yên như vật thể trong màn, 1 nghĩa là lớp đi theo camera.
- Mặc định: xa 0.95/1, giữa 0.75/0.85, gần 0.5/0.7.

Nền dùng vật liệu Unlit nên đèn 2D không làm nền sáng lên.

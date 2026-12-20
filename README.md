# Mini Legends

Mini Legends là game MOBA 2D chơi offline. Người chơi chọn một trong ba tướng BladeAssasin, FootSoldier hoặc GoblinScout, phối hợp với AI trong trận ARAM 3v3 để phá công trình và Nexus đối phương. Project có màn hướng dẫn, cửa hàng trang bị, bản đồ nhỏ, bảng điểm và menu cài đặt.

## Chạy project

1. Mở thư mục project bằng **Unity 6000.6.2f1**.
2. Mở `Assets/Scenes/ModeMenu_Frozen.unity` và nhấn **Play**. Đây cũng là scene đầu tiên trong danh sách build.
3. Trong bản build, lần chạy đầu đi thẳng vào `TutorialScene` với BladeAssasin. Các lần sau mở menu; chọn **Hướng dẫn** trên menu sẽ qua màn chọn tướng trước khi vào Tutorial.

## Điều khiển mặc định

- **WASD**: di chuyển mặc định; chuột trái: tấn công.
- Có thể chuyển sang di chuyển bằng chuột phải trong Settings → Phím tắt. Chỉ một cách di chuyển được bật tại một thời điểm.
- **Q**, **E**: kỹ năng; **B**: biến về; **P**: cửa hàng.
- Có thể đổi các phím này trong menu cài đặt.

## Dữ liệu và thư mục chính

Lịch sử đấu được lưu tại `GameData/aram_match_history.json` cạnh file `.exe` (hoặc ở thư mục gốc project khi chạy trong Editor). Cài đặt phím sử dụng Unity `PlayerPrefs`.

- `Assets/Scenes`: menu, chọn tướng, tải trận, ARAM và Tutorial.
- `Assets/Scripts`: điều khiển nhân vật, chiến đấu, công trình, AI và giao diện trận.
- `Assets/MiniLegendsFrozenMenu`: giao diện menu và lịch sử đấu.
- `Assets/Data`, `Assets/Prefabs`: dữ liệu và prefab dùng trong game.

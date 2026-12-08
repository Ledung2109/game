Animation di chuyển của xe tăng boss nhìn ngang, hướng sang trái.

6 khung hình, phát lặp ở 10 FPS. Đây là chuyển động chạy tại chỗ: bánh xích và hệ thống treo chuyển động; vị trí xe trên màn chơi do game điều khiển.

Tệp trong bộ:

- `tank_move_sheet.png`: sprite sheet PNG có alpha trong suốt, 3 cột × 2 hàng; mỗi ô 512 × 352 px.
- `frames/tank_move_00.png` đến `tank_move_05.png`: 6 khung rời có cùng kích thước và điểm đặt.
- `tank_move_preview.gif`: ảnh động xem thử trên nền tối.
- `tank_move_preview.apng`: ảnh động giữ alpha trong suốt, dành cho trình xem hỗ trợ APNG.
- `tank_move.json`: kích thước, thứ tự khung và thời gian hiển thị.
- `prompt.txt`: prompt tạo ảnh bằng công cụ ImageGen tích hợp.

Đưa vào Unity:

1. Kéo `tank_move_sheet.png` vào thư mục Assets.
2. Chọn Texture Type = Sprite (2D and UI), Sprite Mode = Multiple, Filter Mode = Point (no filter), Compression = None. Giữ kích thước texture tối đa ít nhất 2048 để sheet không bị thu nhỏ.
3. Mở Sprite Editor → Slice → Grid By Cell Size. Nhập X = 512, Y = 352, Offset = 0, Padding = 0. Dùng cùng một Pivot cho tất cả các khung, rồi Apply.
4. Dùng thứ tự trái sang phải ở hàng trên, sau đó trái sang phải ở hàng dưới để tạo clip TankMove. Đặt tốc độ 10 FPS và bật Loop Time.
5. Chỉnh Pixels Per Unit hoặc kích thước GameObject cho phù hợp nhân vật trong game. Bộ ảnh không tự di chuyển GameObject.

Tham khảo giao diện cắt sprite: [Unity Sprite Editor](https://docs.unity.com/en-us/engine/6000.0/manual/unity2d/sprite/sprite-editor-window-reference/reference). Thiết lập texture: [Unity Sprite import settings](https://docs.unity3d.com/cn/2023.1/Manual/texture-type-sprite.html).

Các khung hình được vẽ bằng ImageGen từ mẫu xe tăng góc ngang đã chọn, sau đó cắt và căn cùng đường tiếp đất để đóng gói. Bộ ảnh chưa được chạy thử trong project Unity của bạn.

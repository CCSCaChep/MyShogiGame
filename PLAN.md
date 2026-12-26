# KẾ HOẠCH HOÀN THIỆN GAME GỐC SHOGI PIXEL (Trước khi làm Story Mode)

- [x] **Mốc 1 — Đẩy mã nguồn sạch lên GitHub** (Đã hoàn tất trên `MyShogiGame`)
- [ ] **Mốc 2 — Sửa bố cục `PreGamePanel` & `Settings` & `Records`**
  - Dùng Editor Script để căn chuẩn tọa độ `Choose side`, 3 nút `Sente/Gote/Random`, `Bot Difficulty`, `DifficultyDropdown` (không đè chữ, font `Tiny5` cỡ 6–7).
  - Thêm `BrightnessOverlay` (thanh kéo độ sáng) và tách thanh âm lượng `BGM / SFX` trong Settings.
  - Đổi nhãn nút `Start 2v2` trên Menu thành `LOCAL 2P`, đảm bảo bấm vào vào thẳng trận mới.
  - Thêm nút `Reset` bên trong Records, tạo hàm để xoá các chỉ số bên trong Records
- [ ] **Mốc 3 — Đổi nhạc Menu & Hoàn thiện `Records / Achievements`**
  - Cập nhật `MusicManager.cs`: đổi `menuMusicClip` thành mảng `AudioClip[] menuTracks` để mỗi lần từ trong game thoát ra Menu sẽ tự chuyển sang bản nhạc khác.
  - Sửa logic trừ ngược chỉ số `Captures / Promotions` khi người chơi bấm `Undo`.
  - Bổ sung thanh tiến độ & điều kiện mở khóa `hasReadTutorial` (khi đọc xong trang cuối của `TutorialPagerUI`).
- [ ] **Mốc 4 — Hoàn thiện khung `TutorialPagerUI` (9 trang)**
  - Điền nội dung 8 quân cờ + 1 trang luật đặc biệt (Nifu, Dead-End, Uchifuzume, Promotion, Sennichite).
- [ ] **Mốc 5 — Chốt bản nộp & Tạo nhánh mới**
  - Test lại 10 kịch bản (T1–T10), commit sạch lên nhánh `main` của GitHub.
  - Tạo nhánh `git checkout -b feature/story-mode` để bắt đầu làm game ẩn phong cách *Undertale*.
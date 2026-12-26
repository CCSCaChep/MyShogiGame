# KẾ HOẠCH HOÀN THIỆN & BẢO VỆ ĐỒ ÁN SHOGI PIXEL

> Quy tắc: Mỗi mốc chỉ làm 1–3 file. Chạy Unity kiểm thử không lỗi đỏ rồi mới `git commit` và chuyển mốc tiếp theo.

- [ ] **Mốc 1 — Đẩy mã nguồn sạch lên GitHub**
  - Kiểm tra `.gitignore` (loại bỏ `Library/`, `UserSettings/`, `*.csproj`, `*.slnx`) và push sạch lên repo `MyShogiGame`[cite: 1].
  - *Tiêu chí xong:* Mở GitHub thấy đủ `Assets/`, `Packages/`, `ProjectSettings/`, không có file rác[cite: 1].

- [ ] **Mốc 2 — Sửa các điểm nhỏ trên Giao diện & Menu**
  - Đổi nhãn nút `Start 2v2` trên Menu thành `LOCAL 2P` (hoặc tên chuẩn 2 người cùng máy)[cite: 1].
  - Đồng bộ lại màu sắc/font pixel và đảm bảo các hộp thoại `Settings`, `Achievement`, `Extra` mở/đóng gọn gàng.
  - *Tiêu chí xong:* Không còn chữ gây hiểu nhầm khi giảng viên nhìn ảnh chụp Menu `cap1.png`[cite: 1].

- [ ] **Mốc 3 — Hoàn thiện khung Tutorial (`TutorialPagerUI`)**
  - Dựng nội dung 9 trang (8 quân cờ + 1 trang luật đặc biệt: Nifu, Dead-End, Uchifuzume, Promotion, Sennichite) cho `ExtraPanel`[cite: 1].
  - *Tiêu chí xong:* Bấm Prev/Next chuyển trang mượt, hiện đúng ảnh mặt thường/mặt phong cấp và mô tả.

- [ ] **Mốc 4 — Tối ưu nhỏ (tùy chọn nếu còn thời gian)**
  - Bổ sung thanh kéo độ sáng (`BrightnessOverlay`) trong Settings.
  - Sửa logic trừ ngược chỉ số thành tích (`Achievement`) khi người chơi bấm `Undo`.
  - *Tiêu chí xong:* Test Undo và chỉnh độ sáng chạy ổn định, không phát sinh lỗi Console.

- [ ] **Mốc 5 — Kiểm thử 10 kịch bản (T1–T10) & Đồng bộ Báo cáo/Slide**
  - Chạy lại bảng kiểm thử T1–T10 (Nifu, Uchifuzume, Phong cấp, Undo ăn quân phong cấp, Sennichite, Save/Continue, 2P xoay bàn, Byoyomi, Đổi nhạc nền, Xác nhận 2 bước 3 giây)[cite: 1].
  - Cập nhật lại số liệu và nội dung trong `main.tex` (báo cáo/slide) cho khớp tuyệt đối với code nộp.
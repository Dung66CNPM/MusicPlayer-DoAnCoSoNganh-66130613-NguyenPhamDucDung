# MusicPlayer_66130613

Ứng dụng nghe nhạc ngoại tuyến trên Windows viết bằng **C# (.NET 10, Windows Forms)** theo phương pháp lập trình hướng đối tượng và kiến trúc 3 tầng, sử dụng **NAudio** để phát âm thanh.

- **Sinh viên thực hiện:** Nguyễn Phạm Đức Dũng — MSSV: `66130613` — Lớp: `66.CNPM`
- **Giảng viên hướng dẫn:** TS. Nguyễn Đình Hưng
- **Đơn vị:** Khoa Công nghệ Thông tin, Trường Đại học Nha Trang

## Yêu cầu hệ thống
- Hệ điều hành: Windows 10/11 (64-bit)
- Đã cài **.NET 10 Desktop Runtime** (hoặc Visual Studio hỗ trợ `net10.0-windows` nếu chạy từ mã nguồn)
- Thiết bị âm thanh đầu ra

## Chạy và sử dụng lần đầu
1. Tải mã nguồn hoặc bản build về máy và giải nén.
2. Mở solution/dự án trong Visual Studio, khôi phục gói NuGet (`NAudio`), sau đó chạy ứng dụng.
3. Ở lần khởi chạy đầu tiên, thư viện ở trạng thái trống (không có sẵn ca sĩ hay bài hát).
4. **Thêm ca sĩ:** Vào **+ Thêm ca sĩ**, nhập tên ca sĩ và chọn ảnh đại diện (bắt buộc), sau đó lưu.
5. **Thêm bài hát:** Thêm tệp âm thanh (`.mp3`, `.wav`, `.flac`) và ảnh nền đĩa vào hồ sơ ca sĩ.
6. **Phát nhạc & tùy chỉnh:** Mở trình phát nhạc để phát/tạm dừng, tua, chỉnh âm lượng; bấm nút bánh răng ở góc dưới bên phải để chỉnh **Tốc độ phát**, **Tự động chuyển bài**, **Lặp lại** và **Chọn ảnh đĩa**.

## Phím tắt & lưu ý dữ liệu
- `Space`: Phát / Tạm dừng.
- Phím mũi tên trái/phải: Tua nhanh / lùi; phím mũi tên lên/xuống: Điều chỉnh âm lượng.
- Dữ liệu lưu cục bộ quanh thư mục ứng dụng (`music/`, `artists/`, `backgrounds/`, `library.json`). Nếu `library.json` bị hỏng cấu trúc, hệ thống sao lưu ra tệp `.corrupt-...` để bạn kiểm tra/khôi phục.

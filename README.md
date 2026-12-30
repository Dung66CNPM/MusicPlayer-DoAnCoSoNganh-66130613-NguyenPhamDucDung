# MusicPlayer_66130613

Ứng dụng nghe nhạc ngoại tuyến trên Windows viết bằng **C# (.NET 10, Windows Forms)** theo phương pháp lập trình hướng đối tượng và kiến trúc 3 tầng, sử dụng **NAudio** để phát âm thanh.

- **Sinh viên thực hiện:** Nguyễn Phạm Đức Dũng — MSSV: 66130613 — Lớp: 66.CNPM
- **Giảng viên hướng dẫn:** TS. Nguyễn Đình Hưng
- **Đơn vị:** Khoa Công nghệ Thông tin, Trường Đại học Nha Trang

## Yêu cầu hệ thống
- Hệ điều hành: Windows 10/11 (64-bit)
- Đã cài **.NET 10 Desktop Runtime** (hoặc Visual Studio hỗ trợ .Net10.0-windows nếu chạy từ mã nguồn)
- Thiết bị âm thanh đầu ra

## Hướng dẫn chạy và sử dụng ứng dụng
1. Tải mã nguồn hoặc bản build về máy, chuột phải vào thư mục đuôi .ZIP -> properties -> tích vào ô Unblock -> Ok -> giải nén.
2. Mở solution/dự án trong Visual Studio, khôi phục gói NuGet (NAudio), Build Solution (F7), sau đó nhấn F5 để chạy ứng dụng.
3. Ở lần khởi chạy đầu tiên, 3 thư mục sẽ được sinh ra ở trạng thái trống (không có sẵn ca sĩ, ảnh đĩa hay bài hát).
4. Tải ảnh ca sĩ vào folder artists, ảnh đĩa nhạc vào folder backgrounds và các bài hát yêu thích ở 3 định dạng .mp3, .wav, .flac vào folder music (Lưu ý: phải đặt tên bài hát như sau: "Tên bài hát" - "Tên ca sĩ").
5. **Thêm ca sĩ:** Vào trang chủ (Ca sĩ) chọn **+ Thêm ca sĩ**, nhập tên ca sĩ và chọn ảnh đại diện (đây là bước bắt buộc trước khi thêm bài hát) sau đó lưu.
**Lưu ý:** Phải thêm ca sĩ trước khi thêm bài hát, nếu không thêm ca sĩ trước sẽ không thêm được bài hát (Nếu ca sĩ vô danh thì đặt tên ca sĩ là "Ca sĩ vô danh").
6. **Thêm bài hát:** Bấm vào ca sĩ mà bạn muốn thêm bài hát, chọn tệp âm thanh (.mp3, .wav, .flac) trong folder music và ảnh nền đĩa trong folder backgrounds vào hồ sơ ca sĩ.
7. **Phát nhạc & tùy chỉnh:** Mở trình phát nhạc để phát/tạm dừng, tua, chỉnh âm lượng; bấm nút bánh răng ở góc dưới bên phải để chỉnh **Tốc độ phát**, **Tự động chuyển bài**, **Lặp lại** và **Chọn ảnh đĩa**.

## Phím tắt & lưu ý dữ liệu
- Phím Space: Phát / Tạm dừng.
- Phím mũi tên trái/phải: Tua nhanh / lùi; phím mũi tên lên/xuống: Điều chỉnh âm lượng.
- Dữ liệu lưu cục bộ quanh thư mục ứng dụng (music/, artists/, backgrounds/, library.json). Nếu library.json bị hỏng cấu trúc, hệ thống sao lưu ra tệp .corrupt-... để bạn kiểm tra/khôi phục.

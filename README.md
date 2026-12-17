# MusicPlayer_66130613

Ứng dụng nghe nhạc ngoại tuyến (Offline Music Player) xây dựng bằng **C#**, **Windows Forms (.NET 10)** và thư viện âm thanh **NAudio**, tổ chức theo định hướng kiến trúc **3 tầng** (*Presentation*, *Business Logic*, *Data Access*).

## Tính năng chính
- Phát, tạm dừng, chuyển bài trước/sau, tua/điều chỉnh tiến độ phát và âm lượng thông qua **NAudio**.
- Điều chỉnh tốc độ phát và phím tắt thao tác nhanh.
- Quản lý hồ sơ ca sĩ, bài hát, ảnh đại diện ca sĩ, ảnh nền đĩa xoay trực quan và danh sách yêu thích.
- Tìm kiếm nhanh bài hát/ca sĩ trong thư viện.
- Lưu trữ dữ liệu cục bộ bằng tệp `library.json` kết hợp các thư mục dữ liệu (`music/`, `artists/`, `backgrounds/`) và cơ chế tự quét/khớp đường dẫn.

## Công nghệ sử dụng
- **Ngôn ngữ & Framework:** C#, Windows Forms (.NET 10)
- **Thư viện âm thanh:** NAudio
- **Lưu trữ dữ liệu:** JSON (`System.Text.Json`) & hệ thống tệp cục bộ

## Cấu trúc thư mục
- `MusicPlayer/` — Mã nguồn chính của dự án C# WinForms (`Form1.cs`, `TrangChu.cs`, `ThemCaSiForm.cs`, `AudioPlayerService.cs`, `ArtistLibraryService.cs`, `Song.cs`, `Playlist.cs`, `AppPaths.cs`...).
- `library.json` — Tệp lưu trữ dữ liệu ca sĩ, bài hát và trạng thái yêu thích.
- `music/` — Thư mục chứa các tệp âm thanh.
- `artists/` — Thư mục chứa ảnh đại diện ca sĩ.
- `backgrounds/` — Thư mục chứa ảnh nền đĩa cho bài hát.

## Hướng dẫn chạy dự án
1. Mở giải pháp (`MusicPlayer.slnx` hoặc `MusicPlayer_66130613.csproj` trong thư mục `MusicPlayer/`) bằng **Visual Studio**.
2. Khôi phục gói NuGet (đảm bảo đã cài **NAudio**) và chọn cấu hình **.NET 10 Windows**.
3. Nhấn **Start / Run (`F5`)** để chạy ứng dụng.

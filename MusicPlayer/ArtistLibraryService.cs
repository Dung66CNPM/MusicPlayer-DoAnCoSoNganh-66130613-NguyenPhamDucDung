using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.Json;

namespace Musicplayer_66130613
{
    // Thông tin một bài hát thuộc về một ca sĩ/album trong library.json
    public class ArtistSongItem
    {
        public string Title { get; set; } = "";
        public string MusicFilePath { get; set; } = "";
        public string DiscImagePath { get; set; } = "";
        public bool IsFavorite { get; set; }
    }

    // Thông tin hồ sơ ca sĩ (kèm ảnh đại diện và danh sách bài hát/album của ca sĩ đó)
    public class ArtistProfile
    {
        public string Id { get; set; } = "";
        public string Name { get; set; } = "";
        public string AvatarPath { get; set; } = "";
        public List<ArtistSongItem> Songs { get; set; } = new List<ArtistSongItem>();
    }

    // Cấu trúc gốc lưu xuống tệp library.json
    public class ArtistLibraryData
    {
        public List<ArtistProfile> Artists { get; set; } = new List<ArtistProfile>();
    }

    // Dịch vụ quản lý thư mục lưu trữ (music, artists, backgrounds), file library.json và tự quét khớp ảnh
    public class ArtistLibraryService
    {
        private static readonly string[] ImageExtensions = { ".jpg", ".jpeg", ".png", ".bmp", ".webp" };

        public string BaseDirectory { get; }
        public string MusicFolder { get; }
        public string ArtistsFolder { get; }
        public string BackgroundsFolder { get; }
        public string LibraryFilePath { get; }

        // Trỏ BaseDirectory ra ngang tầng với thư mục MusicPlayer (MusicPlayerApplycaiton)

        public ArtistLibraryService(string? baseDirectory = null)
        {
            BaseDirectory = ResolveStorageBaseDirectory(baseDirectory);
            MusicFolder = Path.Combine(BaseDirectory, "music");
            ArtistsFolder = Path.Combine(BaseDirectory, "artists");
            BackgroundsFolder = Path.Combine(BaseDirectory, "backgrounds");
            LibraryFilePath = Path.Combine(BaseDirectory, "library.json");
            EnsureFoldersExist();
        }

        // Xác định thư mục gốc lưu trữ ngang hàng với thư mục MusicPlayer từ thư mục chạy file .exe
        public static string GetDefaultBaseDirectory()
        {
            // Khi chạy trong Visual Studio, tìm thư mục dữ liệu đã có ở các thư mục cha.
            // Khi publish, dùng thư mục cạnh file thực thi để ứng dụng có thể mang đi cùng dữ liệu.
            DirectoryInfo? current = new DirectoryInfo(AppContext.BaseDirectory);
            DirectoryInfo? firstDataDirectory = null;
            for (int i = 0; i < 7 && current != null; i++, current = current.Parent)
            {
                if (File.Exists(Path.Combine(current.FullName, "library.json")))
                    return current.FullName;

                bool hasDataFolders = Directory.Exists(Path.Combine(current.FullName, "music")) ||
                                      Directory.Exists(Path.Combine(current.FullName, "artists"));
                if (hasDataFolders && firstDataDirectory == null)
                    firstDataDirectory = current;
            }

            return firstDataDirectory?.FullName ?? Path.GetFullPath(AppContext.BaseDirectory);
        }

        private static string ResolveStorageBaseDirectory(string? baseDirectory)
        {
            return string.IsNullOrWhiteSpace(baseDirectory)
                ? GetDefaultBaseDirectory()
                : Path.GetFullPath(baseDirectory);
        }

        // Tạo đầy đủ các thư mục cần thiết nếu chưa tồn tại
        public void EnsureFoldersExist()
        {
            Directory.CreateDirectory(MusicFolder);
            Directory.CreateDirectory(ArtistsFolder);
            Directory.CreateDirectory(BackgroundsFolder);
        }

        // Chuẩn hóa tên thành khóa slug (hỗ trợ cả tiếng Việt có dấu như Đ/đ) để khớp ảnh chính xác
        public static string ToSlug(string? input)
        {
            if (string.IsNullOrWhiteSpace(input))
            {
                return "";
            }

            string cleaned = input.Trim().Replace('Đ', 'D').Replace('đ', 'd');
            string normalized = cleaned.Normalize(NormalizationForm.FormD);
            var sb = new StringBuilder(normalized.Length);
            bool prevDash = false;

            foreach (char ch in normalized)
            {
                UnicodeCategory cat = CharUnicodeInfo.GetUnicodeCategory(ch);
                if (cat == UnicodeCategory.NonSpacingMark)
                {
                    continue;
                }

                if (char.IsLetterOrDigit(ch))
                {
                    sb.Append(char.ToLowerInvariant(ch));
                    prevDash = false;
                }
                else if (!prevDash && sb.Length > 0)
                {
                    sb.Append('-');
                    prevDash = true;
                }
            }

            return sb.ToString().Trim('-');
        }

        // Lưu ảnh ca sĩ vào thư mục artists/<slug><ext> và xóa file ảnh cũ khác đuôi của chính ca sĩ đó
        public string SaveArtistAvatar(string artistName, string sourceImagePath)
        {
            EnsureFoldersExist();

            if (!File.Exists(sourceImagePath))
            {
                throw new FileNotFoundException("Không tìm thấy tệp hình ảnh ca sĩ.", sourceImagePath);
            }

            string slug = ToSlug(artistName);
            if (string.IsNullOrEmpty(slug))
            {
                slug = "artist-" + Guid.NewGuid().ToString("N")[..8];
            }

            string ext = Path.GetExtension(sourceImagePath).ToLowerInvariant();
            if (!ImageExtensions.Contains(ext))
            {
                ext = ".jpg";
            }

            string destPath = Path.Combine(ArtistsFolder, slug + ext);

            // Xóa các tệp ảnh cũ cùng slug nhưng khác định dạng đuôi
            foreach (string otherExt in ImageExtensions)
            {
                string candidate = Path.Combine(ArtistsFolder, slug + otherExt);
                if (!string.Equals(candidate, destPath, StringComparison.OrdinalIgnoreCase) && File.Exists(candidate))
                {
                    TryDeleteFile(candidate);
                }
            }

            // Nếu nguồn ảnh đã nằm sẵn tại destPath thì không cần tự copy đè lên chính nó
            if (!string.Equals(Path.GetFullPath(sourceImagePath), Path.GetFullPath(destPath), StringComparison.OrdinalIgnoreCase))
            {
                File.Copy(sourceImagePath, destPath, overwrite: true);
            }

            return ToRelativeOrFull(destPath);
        }

        // Lưu ảnh nền đĩa cho bài hát vào thư mục backgrounds/<artistSlug>__<songSlug><ext>
        public string SaveDiscBackground(string artistName, string songTitle, string sourceImagePath)
        {
            EnsureFoldersExist();

            if (!File.Exists(sourceImagePath))
            {
                throw new FileNotFoundException("Không tìm thấy tệp hình nền đĩa.", sourceImagePath);
            }

            string artistSlug = ToSlug(artistName);
            if (string.IsNullOrEmpty(artistSlug)) artistSlug = "artist";

            string songSlug = ToSlug(songTitle);
            if (string.IsNullOrEmpty(songSlug)) songSlug = "song";

            string basePrefix = $"{artistSlug}__{songSlug}";
            string ext = Path.GetExtension(sourceImagePath).ToLowerInvariant();
            if (!ImageExtensions.Contains(ext))
            {
                ext = ".jpg";
            }

            string destPath = Path.Combine(BackgroundsFolder, basePrefix + ext);

            foreach (string otherExt in ImageExtensions)
            {
                string candidate = Path.Combine(BackgroundsFolder, basePrefix + otherExt);
                if (!string.Equals(candidate, destPath, StringComparison.OrdinalIgnoreCase) && File.Exists(candidate))
                {
                    TryDeleteFile(candidate);
                }
            }

            if (!string.Equals(Path.GetFullPath(sourceImagePath), Path.GetFullPath(destPath), StringComparison.OrdinalIgnoreCase))
            {
                File.Copy(sourceImagePath, destPath, overwrite: true);
            }

            return ToRelativeOrFull(destPath);
        }

        // Đồng bộ tên file ảnh ca sĩ và ảnh đĩa của các bài hát sau khi sửa tên ca sĩ
        public void SyncArtistAfterEdit(ArtistProfile artist, string oldArtistName, string oldAvatarPath)
        {
            EnsureFoldersExist();

            string oldSlug = ToSlug(oldArtistName);
            string newSlug = ToSlug(artist.Name);

            // Nếu tên ca sĩ thay đổi làm đổi slug, dọn ảnh avatar mang tên slug cũ
            if (!string.Equals(oldSlug, newSlug, StringComparison.OrdinalIgnoreCase))
            {
                if (!string.IsNullOrWhiteSpace(oldSlug))
                {
                    foreach (string ext in ImageExtensions)
                    {
                        string oldSlugAvatar = Path.Combine(ArtistsFolder, oldSlug + ext);
                        if (File.Exists(oldSlugAvatar))
                        {
                            TryDeleteFile(oldSlugAvatar);
                        }
                    }
                }

                if (!string.IsNullOrWhiteSpace(oldAvatarPath))
                {
                    string resolvedOldAvatar = ResolvePath(oldAvatarPath);
                    string resolvedNewAvatar = ResolvePath(artist.AvatarPath);
                    if (File.Exists(resolvedOldAvatar) &&
                        !string.Equals(Path.GetFullPath(resolvedOldAvatar), Path.GetFullPath(resolvedNewAvatar), StringComparison.OrdinalIgnoreCase) &&
                        IsUnderDirectory(resolvedOldAvatar, ArtistsFolder))
                    {
                        TryDeleteFile(resolvedOldAvatar);
                    }
                }
            }

            // Cập nhật lại tên/đường dẫn ảnh nền đĩa cho từng bài hát thuộc ca sĩ nếu đổi tên ca sĩ
            if (!string.Equals(oldSlug, newSlug, StringComparison.OrdinalIgnoreCase) && artist.Songs != null)
            {
                foreach (var song in artist.Songs)
                {
                    string? currentDisc = FindMatchingDiscImage(oldArtistName, song);
                    if (!string.IsNullOrWhiteSpace(currentDisc) && File.Exists(currentDisc))
                    {
                        string songTitle = !string.IsNullOrWhiteSpace(song.Title)
                            ? song.Title
                            : Path.GetFileNameWithoutExtension(song.MusicFilePath);
                        string songSlug = ToSlug(songTitle);
                        if (string.IsNullOrEmpty(songSlug)) songSlug = "song";

                        string ext = Path.GetExtension(currentDisc).ToLowerInvariant();
                        string newDiscDest = Path.Combine(BackgroundsFolder, $"{newSlug}__{songSlug}{ext}");

                        if (!string.Equals(Path.GetFullPath(currentDisc), Path.GetFullPath(newDiscDest), StringComparison.OrdinalIgnoreCase))
                        {
                            File.Copy(currentDisc, newDiscDest, overwrite: true);
                            if (IsUnderDirectory(currentDisc, BackgroundsFolder))
                            {
                                TryDeleteFile(currentDisc);
                            }
                        }

                        song.DiscImagePath = ToRelativeOrFull(newDiscDest);
                    }
                }
            }
        }

        // Xóa ca sĩ và toàn bộ dữ liệu/ảnh liên quan (ảnh ca sĩ trong artists/ và ảnh đĩa trong backgrounds/)
        // Lưu ý: giữ nguyên file âm thanh gốc trong thư mục music/
        public void DeleteArtistAndAssets(ArtistLibraryData data, ArtistProfile targetArtist)
        {
            EnsureFoldersExist();

            string targetSlug = ToSlug(!string.IsNullOrWhiteSpace(targetArtist.Name) ? targetArtist.Name : targetArtist.Id);

            // 1. Xóa file ảnh đại diện của ca sĩ
            if (!string.IsNullOrWhiteSpace(targetArtist.AvatarPath))
            {
                string resolvedAvatar = ResolvePath(targetArtist.AvatarPath);
                if (File.Exists(resolvedAvatar) && IsUnderDirectory(resolvedAvatar, ArtistsFolder))
                {
                    TryDeleteFile(resolvedAvatar);
                }
            }

            if (!string.IsNullOrEmpty(targetSlug))
            {
                foreach (string ext in ImageExtensions)
                {
                    string candidate = Path.Combine(ArtistsFolder, targetSlug + ext);
                    if (File.Exists(candidate))
                    {
                        TryDeleteFile(candidate);
                    }
                }
            }

            // 2. Xóa toàn bộ ảnh nền đĩa thuộc các bài hát của ca sĩ này
            if (targetArtist.Songs != null)
            {
                foreach (var song in targetArtist.Songs)
                {
                    string? discPath = FindMatchingDiscImage(targetArtist.Name, song);
                    if (!string.IsNullOrWhiteSpace(discPath) && File.Exists(discPath) && IsUnderDirectory(discPath, BackgroundsFolder))
                    {
                        TryDeleteFile(discPath);
                    }
                }
            }

            if (!string.IsNullOrEmpty(targetSlug) && Directory.Exists(BackgroundsFolder))
            {
                string prefix = targetSlug + "__";
                foreach (string file in Directory.GetFiles(BackgroundsFolder))
                {
                    string fileNameNoExt = Path.GetFileNameWithoutExtension(file);
                    if (fileNameNoExt.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
                    {
                        TryDeleteFile(file);
                    }
                }
            }

            // 3. Xóa ca sĩ khỏi danh sách trong dữ liệu thư viện
            data.Artists.RemoveAll(a =>
                ReferenceEquals(a, targetArtist) ||
                (!string.IsNullOrWhiteSpace(targetArtist.Id) && string.Equals(a.Id, targetArtist.Id, StringComparison.OrdinalIgnoreCase)) ||
                string.Equals(a.Name, targetArtist.Name, StringComparison.OrdinalIgnoreCase));
        }

        // Tìm ảnh ca sĩ đúng theo slug của ca sĩ trong thư mục artists/ (không quét nhầm ảnh ca sĩ khác)
        public string? FindMatchingArtistAvatar(ArtistProfile artist)
        {
            EnsureFoldersExist();

            if (!string.IsNullOrWhiteSpace(artist.AvatarPath))
            {
                string resolved = ResolvePath(artist.AvatarPath);
                if (File.Exists(resolved))
                {
                    return resolved;
                }
            }

            string targetSlug = ToSlug(!string.IsNullOrWhiteSpace(artist.Name) ? artist.Name : artist.Id);
            if (string.IsNullOrEmpty(targetSlug))
            {
                return null;
            }

            foreach (string file in Directory.GetFiles(ArtistsFolder))
            {
                string ext = Path.GetExtension(file).ToLowerInvariant();
                if (!ImageExtensions.Contains(ext))
                {
                    continue;
                }

                string fileSlug = ToSlug(Path.GetFileNameWithoutExtension(file));
                if (string.Equals(fileSlug, targetSlug, StringComparison.OrdinalIgnoreCase))
                {
                    return file;
                }
            }

            return null;
        }

        // Tìm ảnh nền đĩa đúng theo cặp (artistSlug, songSlug) trong thư mục backgrounds/
        public string? FindMatchingDiscImage(string artistName, ArtistSongItem song)
        {
            EnsureFoldersExist();

            if (!string.IsNullOrWhiteSpace(song.DiscImagePath))
            {
                string resolved = ResolvePath(song.DiscImagePath);
                if (File.Exists(resolved))
                {
                    return resolved;
                }
            }

            string artistSlug = ToSlug(artistName);
            string songSlug = ToSlug(
                !string.IsNullOrWhiteSpace(song.Title)
                    ? song.Title
                    : Path.GetFileNameWithoutExtension(song.MusicFilePath)
            );

            if (string.IsNullOrEmpty(songSlug))
            {
                return null;
            }

            string exactPrefix = string.IsNullOrEmpty(artistSlug)
                ? songSlug
                : $"{artistSlug}__{songSlug}";

            foreach (string file in Directory.GetFiles(BackgroundsFolder))
            {
                string ext = Path.GetExtension(file).ToLowerInvariant();
                if (!ImageExtensions.Contains(ext))
                {
                    continue;
                }

                string fileNameNoExt = Path.GetFileNameWithoutExtension(file);
                if (string.Equals(fileNameNoExt, exactPrefix, StringComparison.OrdinalIgnoreCase) ||
                    string.Equals(ToSlug(fileNameNoExt), exactPrefix, StringComparison.OrdinalIgnoreCase))
                {
                    return file;
                }
            }

            return null;
        }

        // Nạp dữ liệu từ library.json và tự quét lại đường dẫn ảnh để đảm bảo khớp đúng từng ca sĩ & bài hát
        public ArtistLibraryData LoadAndScan()
        {
            EnsureFoldersExist();
            ArtistLibraryData data = new ArtistLibraryData();

            if (File.Exists(LibraryFilePath))
            {
                try
                {
                    string json = File.ReadAllText(LibraryFilePath, Encoding.UTF8);
                    var loaded = JsonSerializer.Deserialize<ArtistLibraryData>(json);
                    if (loaded?.Artists == null)
                        throw new InvalidDataException("Tệp library.json không có cấu trúc thư viện hợp lệ.");
                    data = loaded;
                }
                catch (Exception ex) when (ex is JsonException || ex is InvalidDataException || ex is IOException)
                {
                    // Không âm thầm thay thư viện lỗi bằng thư viện rỗng: giữ bản gốc để người dùng khôi phục.
                    string backupPath = LibraryFilePath + ".corrupt-" + DateTime.Now.ToString("yyyyMMdd-HHmmss");
                    try { File.Move(LibraryFilePath, backupPath, overwrite: false); }
                    catch (Exception backupEx)
                    {
                        throw new InvalidDataException(
                            "Không thể đọc library.json và cũng không thể tạo bản sao lưu. Dữ liệu gốc được giữ nguyên.",
                            new AggregateException(ex, backupEx));
                    }

                    throw new InvalidDataException(
                        "library.json bị lỗi định dạng. Một bản sao lưu đã được tạo tại: " + Path.GetFileName(backupPath) +
                        ". Hãy khôi phục hoặc kiểm tra bản sao lưu trước khi tiếp tục chỉnh sửa thư viện.", ex);
                }
            }

            bool changed = false;

            foreach (var artist in data.Artists)
            {
                string slug = ToSlug(artist.Name);
                if (string.IsNullOrEmpty(artist.Id) && !string.IsNullOrEmpty(slug))
                {
                    artist.Id = slug;
                    changed = true;
                }

                string? matchedAvatar = FindMatchingArtistAvatar(artist);
                string normalizedAvatar = matchedAvatar != null ? ToRelativeOrFull(matchedAvatar) : "";
                if (!string.Equals(artist.AvatarPath, normalizedAvatar, StringComparison.OrdinalIgnoreCase))
                {
                    artist.AvatarPath = normalizedAvatar;
                    changed = true;
                }

                if (artist.Songs == null)
                {
                    artist.Songs = new List<ArtistSongItem>();
                    changed = true;
                }

                foreach (var song in artist.Songs)
                {
                    if (!string.IsNullOrWhiteSpace(song.MusicFilePath))
                    {
                        string resolvedMusic = ResolvePath(song.MusicFilePath);
                        if (File.Exists(resolvedMusic))
                        {
                            string relMusic = ToRelativeOrFull(resolvedMusic);
                            if (!string.Equals(song.MusicFilePath, relMusic, StringComparison.OrdinalIgnoreCase))
                            {
                                song.MusicFilePath = relMusic;
                                changed = true;
                            }
                        }
                    }

                    string? matchedDisc = FindMatchingDiscImage(artist.Name, song);
                    string normalizedDisc = matchedDisc != null ? ToRelativeOrFull(matchedDisc) : "";
                    if (!string.Equals(song.DiscImagePath, normalizedDisc, StringComparison.OrdinalIgnoreCase))
                    {
                        song.DiscImagePath = normalizedDisc;
                        changed = true;
                    }
                }
            }

            if (changed)
            {
                Save(data);
            }

            return data;
        }

        // Ghi toàn bộ dữ liệu thư viện xuống tệp library.json
        public void Save(ArtistLibraryData data)
        {
            if (data == null) throw new ArgumentNullException(nameof(data));
            EnsureFoldersExist();

            var options = new JsonSerializerOptions { WriteIndented = true };
            string json = JsonSerializer.Serialize(data, options);
            string tempPath = LibraryFilePath + ".tmp";
            string backupPath = LibraryFilePath + ".bak-" + DateTime.Now.ToString("yyyyMMdd-HHmmssfff");

            try
            {
                File.WriteAllText(tempPath, json, new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));

                // Kiểm tra lại nội dung trước khi thay thế tệp đang dùng.
                var verification = JsonSerializer.Deserialize<ArtistLibraryData>(File.ReadAllText(tempPath, Encoding.UTF8));
                if (verification?.Artists == null)
                    throw new InvalidDataException("Dữ liệu thư viện sau khi tuần tự hóa không hợp lệ.");

                if (File.Exists(LibraryFilePath))
                    File.Replace(tempPath, LibraryFilePath, backupPath, ignoreMetadataErrors: true);
                else
                    File.Move(tempPath, LibraryFilePath);
            }
            finally
            {
                if (File.Exists(tempPath))
                {
                    try { File.Delete(tempPath); } catch { }
                }
            }
        }

        // Chuyển đường dẫn tương đối thành đường dẫn tuyệt đối theo thư mục lưu trữ
        public string ResolvePath(string path)
        {
            if (string.IsNullOrWhiteSpace(path))
            {
                return "";
            }

            return Path.IsPathRooted(path)
                ? path
                : Path.Combine(BaseDirectory, path);
        }

        // Rút gọn đường dẫn nằm trong thư mục lưu trữ về dạng tương đối để dễ di chuyển thư mục
        private string ToRelativeOrFull(string fullPath)
        {
            string fullBase = Path.GetFullPath(BaseDirectory)
                .TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar)
                + Path.DirectorySeparatorChar;
            string fullTarget = Path.GetFullPath(fullPath);

            if (fullTarget.StartsWith(fullBase, StringComparison.OrdinalIgnoreCase))
            {
                return fullTarget.Substring(fullBase.Length);
            }

            return fullTarget;
        }

        // Kiểm tra đường dẫn có nằm bên trong một thư mục chỉ định hay không (tránh xóa nhầm file ngoài)
        private static bool IsUnderDirectory(string candidatePath, string folderPath)
        {
            string fullFolder = Path.GetFullPath(folderPath)
                .TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar)
                + Path.DirectorySeparatorChar;
            string fullCandidate = Path.GetFullPath(candidatePath);
            return fullCandidate.StartsWith(fullFolder, StringComparison.OrdinalIgnoreCase);
        }

        // Xóa tệp an toàn, bỏ qua lỗi nếu tệp đang bị khóa tạm thời
        private static void TryDeleteFile(string filePath)
        {
            try
            {
                if (File.Exists(filePath))
                {
                    File.Delete(filePath);
                }
            }
            catch
            {
            }
        }
    }
}
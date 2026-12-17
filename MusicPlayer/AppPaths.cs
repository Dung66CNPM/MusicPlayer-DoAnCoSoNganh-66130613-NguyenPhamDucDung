using System;
using System.IO;
using Musicplayer_66130613;

namespace MusicPlayer_66130613
{
    public static class AppPaths
    {
        public static string BaseDir => ArtistLibraryService.GetDefaultBaseDirectory();

        public static string MusicDir => Path.Combine(BaseDir, "music");
        public static string ArtistsDir => Path.Combine(BaseDir, "artists");
        public static string BackgroundsDir => Path.Combine(BaseDir, "backgrounds");
        public static string LibraryFile => Path.Combine(BaseDir, "library.json");

        public static void EnsureDirectories()
        {
            Directory.CreateDirectory(MusicDir);
            Directory.CreateDirectory(ArtistsDir);
            Directory.CreateDirectory(BackgroundsDir);
        }

        public static bool IsUnderDirectory(string filePath, string rootDir)
        {
            if (string.IsNullOrWhiteSpace(filePath) || string.IsNullOrWhiteSpace(rootDir))
                return false;

            string fullFile = Path.GetFullPath(filePath);
            string fullRoot = Path.GetFullPath(rootDir)
                .TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar)
                + Path.DirectorySeparatorChar;

            return fullFile.StartsWith(fullRoot, StringComparison.OrdinalIgnoreCase);
        }
    }
}
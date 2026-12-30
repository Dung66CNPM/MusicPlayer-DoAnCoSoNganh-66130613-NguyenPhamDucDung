using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Musicplayer_66130613
{
    public class Song
    {
        public string Title { get; set; }
        public string Artist { get; set; }
        public string Album { get; set; }
        public string FilePath { get; set; }
        public string BackgroundImagePath { get; set; }

        public Song(string title, string artist, string filePath, string backgroundImagePath = "")
        {
            if (string.IsNullOrWhiteSpace(title))
            {
                Title = "Không rõ tên";
            }
            else
            {
                Title = title.Trim();
            }

            if (string.IsNullOrWhiteSpace(artist))
            {
                Artist = "Nghệ sĩ ẩn danh";
            }
            else
            {
                Artist = artist.Trim();
            }

            FilePath = filePath;
            Album = "";

            if (!string.IsNullOrWhiteSpace(backgroundImagePath) && File.Exists(backgroundImagePath))
            {
                BackgroundImagePath = backgroundImagePath;
            }
            else
            {
                BackgroundImagePath = FindMatchingBackground(filePath);
            }
        }

        private string FindMatchingBackground(string musicFilePath)
        {
            if (string.IsNullOrWhiteSpace(musicFilePath))
            {
                return "";
            }

            string baseName = Path.GetFileNameWithoutExtension(musicFilePath);
            if (string.IsNullOrWhiteSpace(baseName))
            {
                return "";
            }

            string baseFolder = AppDomain.CurrentDomain.BaseDirectory;
            string bgFolder = Path.Combine(baseFolder, "backgrounds");

            if (!Directory.Exists(bgFolder))
            {
                return "";
            }

            string[] extensions = { ".jpg", ".jpeg", ".png", ".bmp", ".webp" };
            for (int i = 0; i < extensions.Length; i++)
            {
                string candidate = Path.Combine(bgFolder, baseName + extensions[i]);
                if (File.Exists(candidate))
                {
                    return candidate;
                }
            }

            return "";
        }

        public bool HasBackgroundImage()
        {
            return !string.IsNullOrWhiteSpace(BackgroundImagePath) && File.Exists(BackgroundImagePath);
        }

        public string GetFileExtension()
        {
            if (FilePath == null)
            {
                return "";
            }

            string extension = Path.GetExtension(FilePath);
            if (extension == null)
            {
                return "";
            }

            return extension.ToLower();
        }

        public string GetDisplayInfo()
        {
            return Title + " - " + Artist;
        }

        public override string ToString()
        {
            return GetDisplayInfo();
        }
    }
}
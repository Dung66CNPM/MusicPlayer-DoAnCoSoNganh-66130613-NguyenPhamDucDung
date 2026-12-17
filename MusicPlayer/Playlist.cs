using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Musicplayer_66130613
{
    public class Playlist
    {
        public List<Song> Songs { get; set; }
        public int CurrentIndex { get; set; }

        public Playlist()
        {
            Songs = new List<Song>();
            CurrentIndex = 0;
        }

        public void AddSong(Song song)
        {
            if (song == null)
            {
                return;
            }

            Songs.Add(song);

            if (CurrentIndex < 0)
            {
                CurrentIndex = 0;
            }
        }

        public void RemoveSongAt(int index)
        {
            if (index < 0 || index >= Songs.Count)
            {
                return;
            }

            Songs.RemoveAt(index);

            if (Songs.Count == 0)
            {
                CurrentIndex = 0;
            }
            else if (CurrentIndex >= Songs.Count)
            {
                CurrentIndex = Songs.Count - 1;
            }
        }

        public Song? GetCurrentSong()
        {
            if (Songs.Count == 0)
            {
                return null;
            }

            if (CurrentIndex < 0 || CurrentIndex >= Songs.Count)
            {
                CurrentIndex = 0;
            }

            return Songs[CurrentIndex];
        }

        public Song? NextSong()
        {
            if (Songs.Count == 0)
            {
                return null;
            }

            CurrentIndex = CurrentIndex + 1;
            if (CurrentIndex >= Songs.Count)
            {
                CurrentIndex = 0;
            }

            return GetCurrentSong();
        }

        public Song? PrevSong()
        {
            if (Songs.Count == 0)
            {
                return null;
            }

            CurrentIndex = CurrentIndex - 1;
            if (CurrentIndex < 0)
            {
                CurrentIndex = Songs.Count - 1;
            }

            return GetCurrentSong();
        }

        public bool IsEmpty()
        {
            if (Songs.Count == 0)
            {
                return true;
            }
            else
            {
                return false;
            }
        }

        public int LoadFromFolder(string folderPath)
        {
            int count = 0;

            if (string.IsNullOrWhiteSpace(folderPath))
            {
                return count;
            }

            if (!Directory.Exists(folderPath))
            {
                return count;
            }

            string[] files = Directory.GetFiles(folderPath);
            Array.Sort(files, StringComparer.OrdinalIgnoreCase);

            for (int i = 0; i < files.Length; i++)
            {
                string filePath = files[i];
                string extension = Path.GetExtension(filePath).ToLower();

                if (extension == ".mp3" || extension == ".wav")
                {
                    string fileNameWithoutExt = Path.GetFileNameWithoutExtension(filePath);
                    string title = fileNameWithoutExt;
                    string artist = "Nghệ sĩ ẩn danh";

                    int separatorIndex = fileNameWithoutExt.IndexOf(" - ", StringComparison.Ordinal);
                    if (separatorIndex >= 0)
                    {
                        title = fileNameWithoutExt.Substring(0, separatorIndex).Trim();
                        string parsedArtist = fileNameWithoutExt.Substring(separatorIndex + 3).Trim();
                        if (!string.IsNullOrWhiteSpace(parsedArtist))
                        {
                            artist = parsedArtist;
                        }
                    }

                    Song newSong = new Song(title, artist, filePath);
                    AddSong(newSong);
                    count = count + 1;
                }
            }

            if (Songs.Count > 0 && (CurrentIndex < 0 || CurrentIndex >= Songs.Count))
            {
                CurrentIndex = 0;
            }

            return count;
        }
    }
}

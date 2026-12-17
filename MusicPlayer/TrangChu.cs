using Musicplayer_66130613;
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Linq;
using System.Windows.Forms;

namespace MusicPlayer_66130613
{
    // Form Trang chủ: quản lý ca sĩ (thêm/sửa/xóa qua menu "..."), mở album ca sĩ để thêm bài hát & ảnh đĩa, tìm kiếm, yêu thích và mở Form1
    public partial class TrangChu : Form
    {
        // Danh sách nhạc và trình phát dùng chung để giữ trạng thái khi chuyển qua lại giữa Trang chủ và Form1
        private readonly Playlist sharedPlaylist;
        private readonly AudioPlayerService sharedPlayerService;
        private Form1? playerForm;

        // Dịch vụ quản lý Ca sĩ, Bài hát, lưu library.json và tự quét khớp ảnh ca sĩ / ảnh đĩa
        private readonly ArtistLibraryService artistLibraryService;
        private ArtistLibraryData libraryData = new ArtistLibraryData();

        // Menu thả xuống dùng chung cho nút "..." trên từng thẻ ca sĩ (tránh tạo/hủy liên tục gây lỗi handle)
        private ContextMenuStrip? artistOptionsMenu;
        private ArtistProfile? contextMenuArtist;

        // Tập đường dẫn các bài được đánh dấu yêu thích
        private readonly HashSet<string> favoritePaths = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        // Trạng thái điều hướng hiện tại: "Home" (danh sách ca sĩ), "Favorites" (yêu thích), "Playlist" (tất cả bài)
        private string currentTab = "Home";
        private ArtistProfile? selectedArtist = null;

        // Các vùng bố cục và điều khiển chính trên Trang chủ
        private Panel pnlSidebar = null!;
        private Panel pnlTopBar = null!;
        private FlowLayoutPanel flpContent = null!;
        private TextBox txtSearch = null!;
        private Label lblSectionTitle = null!;
        private Button btnBackToArtists = null!;
        private Button btnAddArtistSong = null!;
        private Button btnOpenPlayer = null!;

        public TrangChu()
        {
            InitializeComponent();

            sharedPlaylist = new Playlist();
            sharedPlayerService = new AudioPlayerService();
            artistLibraryService = new ArtistLibraryService();

            SetupWindow();
            BuildLayout();
            LoadLibraryAndSyncPlaylist();
            RenderCurrentView();
        }

        // Cấu hình thông tin cơ bản của cửa sổ Trang chủ và đăng ký dọn dẹp khi đóng
        private void SetupWindow()
        {
            this.Text = "Trang chủ khám phá âm nhạc - 66130613";
            this.Size = new Size(1120, 680);
            this.MinimumSize = new Size(900, 560);
            this.StartPosition = FormStartPosition.CenterScreen;
            this.BackColor = Color.FromArgb(18, 18, 18);
            this.ForeColor = Color.White;
            this.Font = new Font("Segoe UI", 9.5F, FontStyle.Regular);
            this.DoubleBuffered = true;

            this.FormClosing += TrangChu_FormClosing;
        }

        // Dừng phát nhạc, giải phóng menu ngữ cảnh và giải phóng form trình phát khi đóng cửa sổ Trang chủ
        private void TrangChu_FormClosing(object? sender, FormClosingEventArgs e)
        {
            sharedPlayerService.Stop();

            if (artistOptionsMenu != null && !artistOptionsMenu.IsDisposed)
            {
                artistOptionsMenu.Dispose();
                artistOptionsMenu = null;
            }

            if (playerForm != null && !playerForm.IsDisposed)
            {
                playerForm.Dispose();
                playerForm = null;
            }
        }

        // Dựng bố cục gồm: thanh menu trái, thanh tìm kiếm/mở player, tiêu đề mục và vùng lưới nội dung
        private void BuildLayout()
        {
            // 1. Thanh menu điều hướng bên trái
            pnlSidebar = new Panel
            {
                Dock = DockStyle.Left,
                Width = 220,
                BackColor = Color.FromArgb(24, 24, 28),
                Padding = new Padding(14, 20, 14, 20)
            };

            Label lblBrand = new Label
            {
                Text = "♪ MUSIC STUDIO",
                Dock = DockStyle.Top,
                Height = 42,
                Font = new Font("Segoe UI", 12F, FontStyle.Bold),
                ForeColor = Color.FromArgb(30, 215, 96)
            };

            Button btnMenuHome = CreateSidebarButton("Trang chủ (Ca sĩ)", () =>
            {
                currentTab = "Home";
                selectedArtist = null;
                RenderCurrentView();
            });

            Button btnMenuFav = CreateSidebarButton("Nhạc yêu thích", () =>
            {
                currentTab = "Favorites";
                selectedArtist = null;
                RenderCurrentView();
            });

            Button btnMenuPlaylist = CreateSidebarButton("Tất cả bài hát", () =>
            {
                currentTab = "Playlist";
                selectedArtist = null;
                RenderCurrentView();
            });

            Button btnAddArtist = CreateSidebarButton("+ Thêm ca sĩ", OnAddArtistClicked);

            Button btnRescan = CreateSidebarButton("↻ Quét lại ảnh & dữ liệu", () =>
            {
                LoadLibraryAndSyncPlaylist();
                RenderCurrentView();
            });

            // Với DockStyle.Top, control Add sau sẽ nằm trên cùng nên thêm theo thứ tự ngược từ dưới lên
            pnlSidebar.Controls.Add(btnRescan);
            pnlSidebar.Controls.Add(btnAddArtist);
            pnlSidebar.Controls.Add(btnMenuPlaylist);
            pnlSidebar.Controls.Add(btnMenuFav);
            pnlSidebar.Controls.Add(btnMenuHome);
            pnlSidebar.Controls.Add(lblBrand);

            // 2. Thanh trên cùng: ô tìm kiếm và nút chuyển nhanh sang trình phát nhạc
            pnlTopBar = new Panel
            {
                Dock = DockStyle.Top,
                Height = 68,
                BackColor = Color.FromArgb(22, 22, 26),
                Padding = new Padding(20, 16, 20, 14)
            };

            txtSearch = new TextBox
            {
                Width = 340,
                Location = new Point(20, 20),
                BackColor = Color.FromArgb(36, 36, 42),
                ForeColor = Color.White,
                BorderStyle = BorderStyle.FixedSingle,
                Font = new Font("Segoe UI", 10.5F),
                PlaceholderText = "Tìm tên bài hát hoặc ca sĩ..."
            };
            txtSearch.TextChanged += (s, e) => RenderCurrentView();

            btnOpenPlayer = new Button
            {
                Text = "Mở trình phát nhạc ▶",
                Size = new Size(185, 34),
                Anchor = AnchorStyles.Top | AnchorStyles.Right,
                Location = new Point(pnlTopBar.Width - 205, 17),
                BackColor = Color.FromArgb(30, 215, 96),
                ForeColor = Color.Black,
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI", 9.5F, FontStyle.Bold),
                Cursor = Cursors.Hand
            };
            btnOpenPlayer.FlatAppearance.BorderSize = 0;
            btnOpenPlayer.Click += (s, e) => OpenPlayerForm(null);

            pnlTopBar.Controls.Add(txtSearch);
            pnlTopBar.Controls.Add(btnOpenPlayer);

            // 3. Thanh tiêu đề phụ, nút quay lại và nút "+ Thêm bài hát" (khi mở album của ca sĩ)
            Panel pnlHeader = new Panel
            {
                Dock = DockStyle.Top,
                Height = 48,
                BackColor = Color.FromArgb(18, 18, 18),
                Padding = new Padding(20, 10, 20, 6)
            };

            btnBackToArtists = new Button
            {
                Text = "← Quay lại danh sách ca sĩ",
                Size = new Size(200, 30),
                Location = new Point(20, 9),
                BackColor = Color.FromArgb(40, 40, 48),
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                Visible = false,
                Cursor = Cursors.Hand
            };
            btnBackToArtists.FlatAppearance.BorderColor = Color.FromArgb(80, 80, 95);
            btnBackToArtists.Click += (s, e) =>
            {
                selectedArtist = null;
                RenderCurrentView();
            };

            lblSectionTitle = new Label
            {
                Text = "Danh sách Ca sĩ",
                AutoSize = true,
                Location = new Point(20, 12),
                Font = new Font("Segoe UI", 12F, FontStyle.Bold),
                ForeColor = Color.White
            };

            btnAddArtistSong = new Button
            {
                Text = "+ Thêm bài hát",
                Size = new Size(145, 30),
                Anchor = AnchorStyles.Top | AnchorStyles.Right,
                Location = new Point(pnlHeader.Width - 165, 9),
                BackColor = Color.FromArgb(30, 215, 96),
                ForeColor = Color.Black,
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI", 9F, FontStyle.Bold),
                Visible = false,
                Cursor = Cursors.Hand
            };
            btnAddArtistSong.FlatAppearance.BorderSize = 0;
            btnAddArtistSong.Click += BtnAddSongToSelectedArtist_Click;

            pnlHeader.Controls.Add(btnBackToArtists);
            pnlHeader.Controls.Add(lblSectionTitle);
            pnlHeader.Controls.Add(btnAddArtistSong);

            // 4. Vùng hiển thị chính có thanh cuộn tự động
            flpContent = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                AutoScroll = true,
                BackColor = Color.FromArgb(18, 18, 18),
                Padding = new Padding(18, 10, 18, 20)
            };

            this.Controls.Add(flpContent);
            this.Controls.Add(pnlHeader);
            this.Controls.Add(pnlTopBar);
            this.Controls.Add(pnlSidebar);
        }

        // Tạo nút menu bên trái với giao diện tối đồng nhất
        private Button CreateSidebarButton(string text, Action onClick)
        {
            Button btn = new Button
            {
                Text = text,
                Dock = DockStyle.Top,
                Height = 42,
                FlatStyle = FlatStyle.Flat,
                TextAlign = ContentAlignment.MiddleLeft,
                Padding = new Padding(10, 0, 0, 0),
                ForeColor = Color.FromArgb(230, 230, 235),
                BackColor = Color.FromArgb(24, 24, 28),
                Cursor = Cursors.Hand,
                Margin = new Padding(0, 4, 0, 4)
            };
            btn.FlatAppearance.BorderSize = 0;
            btn.FlatAppearance.MouseOverBackColor = Color.FromArgb(38, 38, 46);
            btn.Click += (s, e) => onClick();
            return btn;
        }

        // Mở form thêm ca sĩ mới (bắt buộc nhập tên ca sĩ và chọn ảnh ca sĩ), lưu vào library.json và làm mới giao diện
        private void OnAddArtistClicked()
        {
            try
            {
                using var dialog = new ThemCaSiForm(
                    artistLibraryService,
                    libraryData.Artists.Select(a => a.Name)
                );

                if (dialog.ShowDialog(this) == DialogResult.OK && dialog.CreatedArtist != null)
                {
                    libraryData.Artists.Add(dialog.CreatedArtist);
                    artistLibraryService.Save(libraryData);
                    LoadLibraryAndSyncPlaylist();
                    currentTab = "Home";
                    selectedArtist = null;
                    RenderCurrentView();
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "Đã xảy ra lỗi khi thêm ca sĩ:\n" + ex.Message,
                    "Lỗi",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error
                );
            }
        }

        // Mở form sửa ca sĩ (đổi tên hoặc đổi ảnh đại diện), đồng bộ ảnh/bài hát và lưu xuống library.json
        private void OnEditArtistClicked(ArtistProfile artist)
        {
            try
            {
                string oldName = artist.Name;
                string oldAvatar = artist.AvatarPath;

                using var dialog = new ThemCaSiForm(
                    artistLibraryService,
                    libraryData.Artists.Select(a => a.Name),
                    editingArtist: artist
                );

                if (dialog.ShowDialog(this) == DialogResult.OK && dialog.CreatedArtist != null)
                {
                    artistLibraryService.SyncArtistAfterEdit(dialog.CreatedArtist, oldName, oldAvatar);
                    artistLibraryService.Save(libraryData);

                    // Cập nhật tên ca sĩ mới lên các bài hát đang nằm trong sharedPlaylist nếu có
                    foreach (Song s in sharedPlaylist.Songs)
                    {
                        if (string.Equals(s.Artist, oldName, StringComparison.OrdinalIgnoreCase))
                        {
                            s.Artist = dialog.CreatedArtist.Name;
                        }
                    }

                    if (selectedArtist != null &&
                        (ReferenceEquals(selectedArtist, artist) || string.Equals(selectedArtist.Name, oldName, StringComparison.OrdinalIgnoreCase)))
                    {
                        selectedArtist = dialog.CreatedArtist;
                    }

                    LoadLibraryAndSyncPlaylist();
                    RenderCurrentView();
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "Đã xảy ra lỗi khi sửa album ca sĩ:\n" + ex.Message,
                    "Lỗi sửa album",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error
                );
            }
        }

        // Hỏi xác nhận trước khi xóa ca sĩ và toàn bộ bài hát thuộc ca sĩ đó; xóa dữ liệu & ảnh liên quan nếu đồng ý
        private void OnDeleteArtistClicked(ArtistProfile artist)
        {
            try
            {
                DialogResult confirm = MessageBox.Show(
                    "Bạn có chắc muốn xóa ca sĩ và tất cả bài hát của ca sĩ này không ?",
                    "Xác nhận xóa ca sĩ",
                    MessageBoxButtons.YesNo,
                    MessageBoxIcon.Warning,
                    MessageBoxDefaultButton.Button2
                );

                if (confirm != DialogResult.Yes)
                {
                    return;
                }

                // Nếu bài hát đang phát thuộc ca sĩ sắp xóa thì dừng trình phát an toàn trước khi đồng bộ lại danh sách
                Song? playingSong = sharedPlayerService.GetStatus() != "Stopped"
                    ? sharedPlaylist.GetCurrentSong()
                    : null;
                if (playingSong != null && string.Equals(playingSong.Artist, artist.Name, StringComparison.OrdinalIgnoreCase))
                {
                    sharedPlayerService.Stop();
                }

                artistLibraryService.DeleteArtistAndAssets(libraryData, artist);
                artistLibraryService.Save(libraryData);

                if (selectedArtist != null &&
                    (ReferenceEquals(selectedArtist, artist) || string.Equals(selectedArtist.Name, artist.Name, StringComparison.OrdinalIgnoreCase)))
                {
                    selectedArtist = null;
                }

                LoadLibraryAndSyncPlaylist();
                RenderCurrentView();
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "Đã xảy ra lỗi khi xóa album ca sĩ:\n" + ex.Message,
                    "Lỗi xóa album",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error
                );
            }
        }

        // Tự quét thư viện & ảnh khi mở app, đồng bộ danh sách bài hát đã thêm của ca sĩ sang sharedPlaylist
        private void LoadLibraryAndSyncPlaylist()
        {
            try
            {
                string? previousCurrentFile = sharedPlaylist.GetCurrentSong()?.FilePath;

                libraryData = artistLibraryService.LoadAndScan();
                favoritePaths.Clear();

                List<Song> syncedSongs = new List<Song>();
                foreach (var artist in libraryData.Artists)
                {
                    string? matchedAvatar = artistLibraryService.FindMatchingArtistAvatar(artist);
                    artist.AvatarPath = matchedAvatar ?? "";

                    if (artist.Songs == null)
                    {
                        artist.Songs = new List<ArtistSongItem>();
                    }

                    foreach (var item in artist.Songs)
                    {
                        string resolvedMusic = artistLibraryService.ResolvePath(item.MusicFilePath);
                        if (!File.Exists(resolvedMusic))
                        {
                            continue;
                        }

                        string title = string.IsNullOrWhiteSpace(item.Title)
                            ? Path.GetFileNameWithoutExtension(resolvedMusic)
                            : item.Title;

                        string? matchedDisc = artistLibraryService.FindMatchingDiscImage(artist.Name, item);
                        item.DiscImagePath = matchedDisc ?? "";

                        Song song = new Song(title, artist.Name, resolvedMusic)
                        {
                            BackgroundImagePath = matchedDisc ?? ""
                        };
                        syncedSongs.Add(song);

                        if (item.IsFavorite)
                        {
                            favoritePaths.Add(resolvedMusic);
                        }
                    }
                }

                sharedPlaylist.Songs.Clear();
                sharedPlaylist.Songs.AddRange(syncedSongs);

                if (sharedPlaylist.Songs.Count == 0)
                {
                    sharedPlaylist.CurrentIndex = 0;
                }
                else if (!string.IsNullOrWhiteSpace(previousCurrentFile))
                {
                    int foundIdx = sharedPlaylist.Songs.FindIndex(s =>
                        string.Equals(s.FilePath, previousCurrentFile, StringComparison.OrdinalIgnoreCase));
                    sharedPlaylist.CurrentIndex = foundIdx >= 0 ? foundIdx : 0;
                }
                else
                {
                    sharedPlaylist.CurrentIndex = Math.Clamp(sharedPlaylist.CurrentIndex, 0, sharedPlaylist.Songs.Count - 1);
                }

                if (selectedArtist != null)
                {
                    selectedArtist = libraryData.Artists.FirstOrDefault(a =>
                        string.Equals(a.Id, selectedArtist.Id, StringComparison.OrdinalIgnoreCase) ||
                        string.Equals(a.Name, selectedArtist.Name, StringComparison.OrdinalIgnoreCase));
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "Không thể nạp dữ liệu thư viện nhạc:\n" + ex.Message,
                    "Lỗi dữ liệu",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Warning
                );
            }
        }

        // Giải phóng sạch các control và hình ảnh cũ trước khi render lại vùng nội dung
        private void ClearContentControls()
        {
            for (int i = flpContent.Controls.Count - 1; i >= 0; i--)
            {
                Control ctrl = flpContent.Controls[i];
                flpContent.Controls.RemoveAt(i);
                DisposeControlImages(ctrl);
                ctrl.Dispose();
            }
        }

        private void DisposeControlImages(Control parent)
        {
            foreach (Control child in parent.Controls)
            {
                if (child.HasChildren)
                {
                    DisposeControlImages(child);
                }

                if (child is PictureBox pic && pic.Image != null)
                {
                    Image oldImg = pic.Image;
                    pic.Image = null;
                    oldImg.Dispose();
                }
            }
        }

        // Hiển thị danh sách Ca sĩ (mặc định khi mở app) hoặc Album/Bài hát của ca sĩ đang chọn
        private void RenderCurrentView()
        {
            flpContent.SuspendLayout();
            ClearContentControls();

            string keyword = txtSearch.Text.Trim();

            if (selectedArtist != null)
            {
                btnBackToArtists.Visible = true;
                btnAddArtistSong.Visible = true;
                lblSectionTitle.Location = new Point(232, 12);
                lblSectionTitle.Text = "Album của ca sĩ: " + selectedArtist.Name;

                var artistSongs = sharedPlaylist.Songs
                    .Where(s => string.Equals(s.Artist, selectedArtist.Name, StringComparison.OrdinalIgnoreCase));

                if (!string.IsNullOrEmpty(keyword))
                {
                    artistSongs = artistSongs.Where(s =>
                        s.Title.Contains(keyword, StringComparison.OrdinalIgnoreCase) ||
                        s.Artist.Contains(keyword, StringComparison.OrdinalIgnoreCase));
                }

                var list = artistSongs.ToList();
                if (list.Count == 0)
                {
                    flpContent.Controls.Add(CreateEmptyMessageCard(
                        $"Ca sĩ \"{selectedArtist.Name}\" chưa có bài hát nào.\nBấm nút \"+ Thêm bài hát\" ở góc trên bên phải để chọn bài từ thư mục music và chọn ảnh nền đĩa."
                    ));
                }
                else
                {
                    foreach (Song song in list)
                    {
                        flpContent.Controls.Add(CreateSongRowCard(song));
                    }
                }
            }
            else if (currentTab == "Home" && string.IsNullOrEmpty(keyword))
            {
                btnBackToArtists.Visible = false;
                btnAddArtistSong.Visible = false;
                lblSectionTitle.Location = new Point(20, 12);
                lblSectionTitle.Text = "Danh sách Ca sĩ";

                if (libraryData.Artists.Count == 0)
                {
                    flpContent.Controls.Add(CreateEmptyMessageCard(
                        "Chưa có ca sĩ nào trên Trang chủ.\nHãy bấm \"+ Thêm ca sĩ\" ở menu bên trái để thêm tên ca sĩ và ảnh ca sĩ trước."
                    ));
                }
                else
                {
                    foreach (var artist in libraryData.Artists)
                    {
                        string? avatarPath = artistLibraryService.FindMatchingArtistAvatar(artist);
                        int songCount = artist.Songs?.Count ?? 0;
                        flpContent.Controls.Add(CreateArtistCard(artist, songCount, avatarPath));
                    }
                }
            }
            else
            {
                btnBackToArtists.Visible = false;
                btnAddArtistSong.Visible = false;
                lblSectionTitle.Location = new Point(20, 12);
                lblSectionTitle.Text = currentTab == "Favorites"
                    ? "Danh sách nhạc yêu thích"
                    : (!string.IsNullOrEmpty(keyword) ? "Kết quả tìm kiếm" : "Tất cả bài hát của các ca sĩ");

                IEnumerable<Song> query = sharedPlaylist.Songs;

                if (currentTab == "Favorites")
                {
                    query = query.Where(s => favoritePaths.Contains(s.FilePath));
                }

                if (!string.IsNullOrEmpty(keyword))
                {
                    query = query.Where(s =>
                        s.Title.Contains(keyword, StringComparison.OrdinalIgnoreCase) ||
                        s.Artist.Contains(keyword, StringComparison.OrdinalIgnoreCase));
                }

                var list = query.ToList();
                if (list.Count == 0)
                {
                    flpContent.Controls.Add(CreateEmptyMessageCard(
                        "Chưa có bài hát nào để hiển thị.\nHãy chọn một ca sĩ ở Trang chủ và bấm \"+ Thêm bài hát\"."
                    ));
                }
                else
                {
                    foreach (Song song in list)
                    {
                        flpContent.Controls.Add(CreateSongRowCard(song));
                    }
                }
            }

            flpContent.ResumeLayout();
        }

        private Panel CreateEmptyMessageCard(string message)
        {
            Panel box = new Panel
            {
                Size = new Size(Math.Max(520, flpContent.ClientSize.Width - 60), 110),
                Margin = new Padding(10),
                BackColor = Color.FromArgb(26, 26, 32)
            };

            Label lbl = new Label
            {
                Text = message,
                Dock = DockStyle.Fill,
                TextAlign = ContentAlignment.MiddleCenter,
                Font = new Font("Segoe UI", 10F, FontStyle.Italic),
                ForeColor = Color.FromArgb(185, 190, 200)
            };

            box.Controls.Add(lbl);
            return box;
        }

        // Nạp ảnh an toàn bằng bản sao Bitmap để không giữ khóa tệp ảnh trên đĩa
        private Image? LoadSafeImage(string? imagePath)
        {
            if (string.IsNullOrWhiteSpace(imagePath) || !File.Exists(imagePath))
            {
                return null;
            }

            try
            {
                using (Image temp = Image.FromFile(imagePath))
                {
                    return new Bitmap(temp);
                }
            }
            catch
            {
                return null;
            }
        }

        // Lấy hoặc khởi tạo menu ngữ cảnh dùng chung cho nút "..." (gồm Sửa album và Xóa album)
        private ContextMenuStrip GetOrCreateArtistOptionsMenu()
        {
            if (artistOptionsMenu != null && !artistOptionsMenu.IsDisposed)
            {
                return artistOptionsMenu;
            }

            artistOptionsMenu = new ContextMenuStrip
            {
                ShowImageMargin = false,
                BackColor = Color.FromArgb(34, 34, 42),
                ForeColor = Color.White,
                Font = new Font("Segoe UI", 9.5F, FontStyle.Regular)
            };
            artistOptionsMenu.Renderer = new ToolStripProfessionalRenderer(new DarkMenuColorTable());

            ToolStripMenuItem itemEdit = new ToolStripMenuItem("✎ Sửa album");
            itemEdit.Click += (s, e) =>
            {
                if (contextMenuArtist != null)
                {
                    OnEditArtistClicked(contextMenuArtist);
                }
            };

            ToolStripMenuItem itemDelete = new ToolStripMenuItem("🗑 Xóa album");
            itemDelete.ForeColor = Color.FromArgb(245, 105, 105);
            itemDelete.Click += (s, e) =>
            {
                if (contextMenuArtist != null)
                {
                    OnDeleteArtistClicked(contextMenuArtist);
                }
            };

            artistOptionsMenu.Items.Add(itemEdit);
            artistOptionsMenu.Items.Add(new ToolStripSeparator());
            artistOptionsMenu.Items.Add(itemDelete);
            return artistOptionsMenu;
        }

        // Bảng màu tối cho menu thả xuống "..." trên thẻ ca sĩ
        private sealed class DarkMenuColorTable : ProfessionalColorTable
        {
            public override Color MenuItemSelected => Color.FromArgb(52, 52, 64);
            public override Color MenuItemSelectedGradientBegin => Color.FromArgb(52, 52, 64);
            public override Color MenuItemSelectedGradientEnd => Color.FromArgb(52, 52, 64);
            public override Color MenuItemBorder => Color.FromArgb(85, 85, 105);
            public override Color MenuBorder => Color.FromArgb(75, 75, 92);
            public override Color SeparatorDark => Color.FromArgb(65, 65, 78);
            public override Color SeparatorLight => Color.FromArgb(65, 65, 78);
        }

        // Tạo đường viền bo góc tròn phục vụ vẽ ô vuông mờ khi hover nút "..."
        private static GraphicsPath CreateRoundedRectPath(RectangleF rect, float radius)
        {
            GraphicsPath path = new GraphicsPath();
            float r = Math.Min(radius, Math.Min(rect.Width, rect.Height) / 2f);
            float d = r * 2f;

            path.AddArc(rect.X, rect.Y, d, d, 180, 90);
            path.AddArc(rect.Right - d, rect.Y, d, d, 270, 90);
            path.AddArc(rect.Right - d, rect.Bottom - d, d, d, 0, 90);
            path.AddArc(rect.X, rect.Bottom - d, d, d, 90, 90);
            path.CloseFigure();
            return path;
        }

        // Thẻ hiển thị từng Ca sĩ; bấm vào thẻ sẽ mở album, còn bấm nút "..." ở góc dưới phải sẽ mở menu Sửa/Xóa album
        private Panel CreateArtistCard(ArtistProfile artist, int songCount, string? avatarPath)
        {
            Panel card = new Panel
            {
                Size = new Size(190, 235),
                Margin = new Padding(10),
                BackColor = Color.FromArgb(28, 28, 34),
                Cursor = Cursors.Hand
            };

            PictureBox pic = new PictureBox
            {
                Size = new Size(162, 162),
                Location = new Point(14, 14),
                SizeMode = PictureBoxSizeMode.Zoom,
                BackColor = Color.FromArgb(42, 42, 50),
                Image = LoadSafeImage(avatarPath)
            };

            Label lblName = new Label
            {
                Text = artist.Name,
                Location = new Point(12, 184),
                Size = new Size(166, 22),
                Font = new Font("Segoe UI", 10F, FontStyle.Bold),
                ForeColor = Color.White
            };

            Label lblSub = new Label
            {
                Text = songCount + " bài hát",
                Location = new Point(12, 207),
                Size = new Size(132, 18),
                Font = new Font("Segoe UI", 8.5F),
                ForeColor = Color.FromArgb(170, 175, 185)
            };

            // Nút "..." ở góc dưới bên phải: bình thường chỉ hiện dấu "...", khi hover mới hiện ô vuông bo góc mờ
            bool isHovered = false;
            Button btnMore = new Button
            {
                Text = "...",
                Size = new Size(30, 24),
                Location = new Point(148, 204),
                FlatStyle = FlatStyle.Flat,
                BackColor = card.BackColor,
                ForeColor = Color.FromArgb(200, 204, 214),
                Font = new Font("Segoe UI", 9F, FontStyle.Bold),
                Cursor = Cursors.Hand,
                TabStop = false
            };
            btnMore.FlatAppearance.BorderSize = 0;
            btnMore.FlatAppearance.MouseOverBackColor = card.BackColor;
            btnMore.FlatAppearance.MouseDownBackColor = card.BackColor;

            btnMore.MouseEnter += (s, e) =>
            {
                isHovered = true;
                btnMore.Invalidate();
            };
            btnMore.MouseLeave += (s, e) =>
            {
                isHovered = false;
                btnMore.Invalidate();
            };

            btnMore.Paint += (s, e) =>
            {
                Graphics g = e.Graphics;
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;
                g.Clear(card.BackColor);

                if (isHovered)
                {
                    RectangleF boxRect = new RectangleF(1f, 1f, btnMore.Width - 2f, btnMore.Height - 2f);
                    using GraphicsPath rounded = CreateRoundedRectPath(boxRect, 6f);
                    using Brush fillBrush = new SolidBrush(Color.FromArgb(85, 130, 136, 150));
                    using Pen borderPen = new Pen(Color.FromArgb(115, 255, 255, 255), 1f);
                    g.FillPath(fillBrush, rounded);
                    g.DrawPath(borderPen, rounded);
                }

                TextRenderer.DrawText(
                    g,
                    "...",
                    new Font("Segoe UI", 9F, FontStyle.Bold),
                    new Rectangle(0, 0, btnMore.Width, btnMore.Height),
                    isHovered ? Color.White : Color.FromArgb(200, 204, 214),
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter
                );
            };

            btnMore.Click += (s, e) =>
            {
                contextMenuArtist = artist;
                ContextMenuStrip menu = GetOrCreateArtistOptionsMenu();
                menu.Show(btnMore, new Point(btnMore.Width - menu.PreferredSize.Width, btnMore.Height));
            };

            EventHandler openArtistAlbum = (s, e) =>
            {
                selectedArtist = artist;
                RenderCurrentView();
            };

            card.Click += openArtistAlbum;
            pic.Click += openArtistAlbum;
            lblName.Click += openArtistAlbum;
            lblSub.Click += openArtistAlbum;

            card.Controls.Add(pic);
            card.Controls.Add(lblName);
            card.Controls.Add(lblSub);
            card.Controls.Add(btnMore);
            btnMore.BringToFront();
            return card;
        }

        // Thẻ từng bài hát kèm nút đánh dấu Yêu thích và nút Xóa khỏi album của ca sĩ
        private Panel CreateSongRowCard(Song song)
        {
            Panel row = new Panel
            {
                Size = new Size(Math.Max(520, flpContent.ClientSize.Width - 60), 64),
                Margin = new Padding(6, 5, 6, 5),
                BackColor = Color.FromArgb(28, 28, 34),
                Cursor = Cursors.Hand
            };

            PictureBox picDisc = new PictureBox
            {
                Size = new Size(44, 44),
                Location = new Point(12, 10),
                SizeMode = PictureBoxSizeMode.Zoom,
                BackColor = Color.FromArgb(42, 42, 50),
                Image = LoadSafeImage(song.BackgroundImagePath)
            };

            Label lblTitle = new Label
            {
                Text = song.Title,
                Location = new Point(66, 10),
                Size = new Size(340, 22),
                Font = new Font("Segoe UI", 10.5F, FontStyle.Bold),
                ForeColor = Color.White
            };

            Label lblArtist = new Label
            {
                Text = song.Artist,
                Location = new Point(66, 34),
                Size = new Size(340, 18),
                Font = new Font("Segoe UI", 9F),
                ForeColor = Color.FromArgb(180, 185, 195)
            };

            bool isFav = favoritePaths.Contains(song.FilePath);
            Button btnFav = new Button
            {
                Text = isFav ? "♥" : "♡",
                Size = new Size(38, 32),
                Anchor = AnchorStyles.Top | AnchorStyles.Right,
                Location = new Point(row.Width - 96, 16),
                FlatStyle = FlatStyle.Flat,
                ForeColor = isFav ? Color.FromArgb(30, 215, 96) : Color.White,
                BackColor = Color.FromArgb(38, 38, 46),
                Cursor = Cursors.Hand
            };
            btnFav.FlatAppearance.BorderSize = 0;
            btnFav.Click += (s, e) =>
            {
                bool nowFav = !favoritePaths.Contains(song.FilePath);
                if (nowFav)
                {
                    favoritePaths.Add(song.FilePath);
                }
                else
                {
                    favoritePaths.Remove(song.FilePath);
                }

                UpdateSongFavoriteInLibrary(song.FilePath, nowFav);
                RenderCurrentView();
            };

            Button btnDel = new Button
            {
                Text = "✕",
                Size = new Size(38, 32),
                Anchor = AnchorStyles.Top | AnchorStyles.Right,
                Location = new Point(row.Width - 50, 16),
                FlatStyle = FlatStyle.Flat,
                ForeColor = Color.FromArgb(240, 90, 90),
                BackColor = Color.FromArgb(38, 38, 46),
                Cursor = Cursors.Hand
            };
            btnDel.FlatAppearance.BorderSize = 0;
            btnDel.Click += (s, e) => DeleteSongSafely(song);

            EventHandler playThis = (s, e) => OpenPlayerForm(song);
            row.Click += playThis;
            picDisc.Click += playThis;
            lblTitle.Click += playThis;
            lblArtist.Click += playThis;

            row.Controls.Add(picDisc);
            row.Controls.Add(lblTitle);
            row.Controls.Add(lblArtist);
            row.Controls.Add(btnFav);
            row.Controls.Add(btnDel);
            return row;
        }

        private void UpdateSongFavoriteInLibrary(string filePath, bool isFav)
        {
            foreach (var artist in libraryData.Artists)
            {
                foreach (var item in artist.Songs)
                {
                    string resolved = artistLibraryService.ResolvePath(item.MusicFilePath);
                    if (string.Equals(resolved, filePath, StringComparison.OrdinalIgnoreCase))
                    {
                        item.IsFavorite = isFav;
                    }
                }
            }
            artistLibraryService.Save(libraryData);
        }

        // Xóa bài hát an toàn khỏi album ca sĩ, library.json và sharedPlaylist
        private void DeleteSongSafely(Song song)
        {
            DialogResult confirm = MessageBox.Show(
                $"Bạn có chắc muốn xóa bài hát \"{song.Title}\" khỏi thư viện không?\nTệp nhạc gốc sẽ không bị xóa.",
                "Xác nhận xóa bài hát", MessageBoxButtons.YesNo, MessageBoxIcon.Question);
            if (confirm != DialogResult.Yes) return;

            foreach (var artist in libraryData.Artists)
            {
                artist.Songs.RemoveAll(item =>
                    string.Equals(
                        artistLibraryService.ResolvePath(item.MusicFilePath),
                        song.FilePath,
                        StringComparison.OrdinalIgnoreCase));
            }
            artistLibraryService.Save(libraryData);

            int idx = sharedPlaylist.Songs.IndexOf(song);
            if (idx >= 0)
            {
                if (idx == sharedPlaylist.CurrentIndex)
                {
                    sharedPlayerService.Stop();
                }

                sharedPlaylist.RemoveSongAt(idx);

                if (sharedPlaylist.Songs.Count == 0)
                {
                    sharedPlaylist.CurrentIndex = 0;
                }
                else if (idx < sharedPlaylist.CurrentIndex)
                {
                    sharedPlaylist.CurrentIndex = Math.Max(0, sharedPlaylist.CurrentIndex - 1);
                }
                else if (sharedPlaylist.CurrentIndex >= sharedPlaylist.Songs.Count)
                {
                    sharedPlaylist.CurrentIndex = sharedPlaylist.Songs.Count - 1;
                }
            }

            favoritePaths.Remove(song.FilePath);
            RenderCurrentView();
        }

        // Thêm ca sĩ, thêm bài hát, thêm ảnh nền
        private void BtnAddSongToSelectedArtist_Click(object? sender, EventArgs e)
        {
            if (selectedArtist == null)
            {
                MessageBox.Show(
                    "Hãy chọn một ca sĩ trước khi thêm bài hát.",
                    "Thông báo",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Information
                );
                return;
            }

            artistLibraryService.EnsureFoldersExist();

            string selectedMusicPath = "";
            using (OpenFileDialog musicDialog = new OpenFileDialog())
            {
                musicDialog.Title = $"Chọn bài hát trong thư mục music cho ca sĩ {selectedArtist.Name}";
                musicDialog.InitialDirectory = artistLibraryService.MusicFolder;
                musicDialog.Filter = "Tập âm thanh (*.mp3;*.wav)|*.mp3;*.wav";
                musicDialog.Multiselect = false;

                if (musicDialog.ShowDialog(this) != DialogResult.OK)
                {
                    return;
                }

                selectedMusicPath = musicDialog.FileName;
            }

            string selectedDiscImagePath = "";
            using (OpenFileDialog imgDialog = new OpenFileDialog())
            {
                imgDialog.Title = "Chọn hình nền đĩa cho bài hát";
                imgDialog.Filter = "Hình ảnh (*.jpg;*.jpeg;*.png;*.bmp;*.webp)|*.jpg;*.jpeg;*.png;*.bmp;*.webp";
                imgDialog.Multiselect = false;

                if (imgDialog.ShowDialog(this) != DialogResult.OK)
                {
                    return;
                }

                selectedDiscImagePath = imgDialog.FileName;
            }

            string extension = Path.GetExtension(selectedMusicPath).ToLowerInvariant();
            if (extension != ".mp3" && extension != ".wav")
            {
                MessageBox.Show("Chỉ hỗ trợ tệp MP3 và WAV.", "Định dạng không hỗ trợ",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            // Sao chép nhạc từ vị trí bất kỳ vào thư viện để đường dẫn vẫn hợp lệ khi di chuyển dự án.
            string musicRoot = Path.GetFullPath(artistLibraryService.MusicFolder) + Path.DirectorySeparatorChar;
            string selectedFullPath = Path.GetFullPath(selectedMusicPath);
            if (!selectedFullPath.StartsWith(musicRoot, StringComparison.OrdinalIgnoreCase))
            {
                string destination = Path.Combine(artistLibraryService.MusicFolder, Path.GetFileName(selectedFullPath));
                if (File.Exists(destination) && !string.Equals(selectedFullPath, destination, StringComparison.OrdinalIgnoreCase))
                {
                    string name = Path.GetFileNameWithoutExtension(destination);
                    string ext = Path.GetExtension(destination);
                    destination = Path.Combine(artistLibraryService.MusicFolder, name + "_" + Guid.NewGuid().ToString("N")[..8] + ext);
                }

                if (!string.Equals(selectedFullPath, Path.GetFullPath(destination), StringComparison.OrdinalIgnoreCase))
                    File.Copy(selectedFullPath, destination, overwrite: false);
                selectedMusicPath = destination;
            }


            string rawName = Path.GetFileNameWithoutExtension(selectedMusicPath);
            string title = rawName;
            int sepIndex = rawName.IndexOf(" - ", StringComparison.Ordinal);
            if (sepIndex > 0)
            {
                title = rawName.Substring(0, sepIndex).Trim();
            }

            try
            {
                string savedDiscPath = artistLibraryService.SaveDiscBackground(selectedArtist.Name, title, selectedDiscImagePath);
                string storedMusicPath = Path.GetRelativePath(artistLibraryService.BaseDirectory, selectedMusicPath);

                var existingSong = selectedArtist.Songs.FirstOrDefault(s =>
                    string.Equals(
                        artistLibraryService.ResolvePath(s.MusicFilePath),
                        selectedMusicPath,
                        StringComparison.OrdinalIgnoreCase));

                if (existingSong != null)
                {
                    existingSong.Title = title;
                    existingSong.MusicFilePath = storedMusicPath;
                    existingSong.DiscImagePath = savedDiscPath;
                }
                else
                {
                    selectedArtist.Songs.Add(new ArtistSongItem
                    {
                        Title = title,
                        MusicFilePath = storedMusicPath,
                        DiscImagePath = savedDiscPath,
                        IsFavorite = false
                    });
                }

                artistLibraryService.Save(libraryData);
                LoadLibraryAndSyncPlaylist();
                RenderCurrentView();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Không thể thêm bài hát vào thư viện:\n" + ex.Message,
                    "Lỗi thêm bài hát", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        // Lưu ảnh đĩa vào thư viện dùng chung và cập nhật library.json cho bài hát đang phát.
        public bool TrySaveDiscImageForSong(Song song, string sourceImagePath)
        {
            if (song == null || string.IsNullOrWhiteSpace(sourceImagePath) || !File.Exists(sourceImagePath))
                return false;

            string fullMusicPath = Path.GetFullPath(song.FilePath);
            foreach (var artist in libraryData.Artists)
            {
                var item = artist.Songs.FirstOrDefault(x =>
                {
                    string storedPath = artistLibraryService.ResolvePath(x.MusicFilePath);
                    return !string.IsNullOrWhiteSpace(storedPath) &&
                           string.Equals(Path.GetFullPath(storedPath), fullMusicPath, StringComparison.OrdinalIgnoreCase);
                });

                if (item == null) continue;

                string savedPath = artistLibraryService.SaveDiscBackground(artist.Name, item.Title, sourceImagePath);
                item.DiscImagePath = savedPath;
                artistLibraryService.Save(libraryData);
                song.BackgroundImagePath = artistLibraryService.ResolvePath(savedPath);
                return true;
            }

            return false;
        }

        // Chuyển sang Form1 (Trình phát nhạc); nếu có chọn bài cụ thể thì phát ngay bài đó
        private void OpenPlayerForm(Song? songToPlay)
        {
            if (playerForm == null || playerForm.IsDisposed)
            {
                playerForm = new Form1(this, sharedPlaylist, sharedPlayerService);
            }

            this.Hide();
            playerForm.Show();
            playerForm.BringToFront();

            if (songToPlay != null)
            {
                int idx = sharedPlaylist.Songs.IndexOf(songToPlay);
                if (idx >= 0)
                {
                    playerForm.PlaySongFromHome(idx);
                }
            }
        }

        private void TrangChu_Load(object sender, EventArgs e)
        {

        }
    }
}
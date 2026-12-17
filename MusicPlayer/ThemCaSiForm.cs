using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Windows.Forms;

namespace Musicplayer_66130613
{
    // Form nhập/sửa thông tin ca sĩ (tên ca sĩ và ảnh đại diện), hỗ trợ cả chế độ Thêm mới và Sửa
    public class ThemCaSiForm : Form
    {
        private readonly ArtistLibraryService libraryService;
        private readonly IEnumerable<string> existingArtistNames;

        // Lưu ca sĩ đang sửa (null nếu đang ở chế độ Thêm ca sĩ mới)
        private readonly ArtistProfile? editingArtist;
        private readonly bool isEditMode;

        private readonly Label lblHeader;
        private readonly TextBox txtArtistName;
        private readonly PictureBox picPreview;
        private readonly Label lblImageStatus;
        private readonly Button btnChooseImage;
        private readonly Button btnSave;
        private readonly Button btnCancel;

        // Đường dẫn ảnh nguồn được chọn hoặc ảnh hiện tại của ca sĩ khi sửa
        private string selectedImagePath = "";
        private Image? previewImage;

        // Kết quả ca sĩ sau khi lưu thành công (dùng cho cả thêm mới và sửa)
        public ArtistProfile? CreatedArtist { get; private set; }

        // Hàm khởi tạo dùng cho chế độ Thêm mới hoặc Sửa ca sĩ
        // editingArtist: truyền vào nếu đang sửa ca sĩ hiện có; để null nếu thêm mới
        public ThemCaSiForm(
            ArtistLibraryService libraryService,
            IEnumerable<string>? existingArtistNames = null,
            ArtistProfile? editingArtist = null)
        {
            this.libraryService = libraryService;
            this.editingArtist = editingArtist;
            this.isEditMode = editingArtist != null;

            // Loại trừ tên của chính ca sĩ đang sửa để không báo nhầm là trùng tên
            string editingSlug = isEditMode ? ArtistLibraryService.ToSlug(editingArtist!.Name) : "";
            this.existingArtistNames = (existingArtistNames ?? Enumerable.Empty<string>())
                .Where(n => !isEditMode || !string.Equals(
                    ArtistLibraryService.ToSlug(n), editingSlug, StringComparison.OrdinalIgnoreCase))
                .ToList();

            Text = isEditMode ? "Sửa thông tin ca sĩ" : "Thêm ca sĩ mới";
            Size = new Size(440, 390);
            MinimumSize = new Size(400, 360);
            StartPosition = FormStartPosition.CenterParent;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            BackColor = Color.FromArgb(18, 18, 18);
            ForeColor = Color.FromArgb(240, 240, 240);
            Font = new Font("Segoe UI", 9.5F, FontStyle.Regular);

            lblHeader = new Label
            {
                Text = isEditMode ? "SỬA CA SĨ VÀ ẢNH ĐẠI DIỆN" : "THÊM CA SĨ VÀ ẢNH ĐẠI DIỆN",
                Font = new Font("Segoe UI", 12F, FontStyle.Bold),
                ForeColor = Color.FromArgb(30, 215, 96),
                Location = new Point(24, 18),
                AutoSize = true
            };

            Label lblName = new Label
            {
                Text = "Tên ca sĩ (*):",
                Font = new Font("Segoe UI", 9.5F, FontStyle.Bold),
                ForeColor = Color.FromArgb(225, 225, 230),
                Location = new Point(24, 56),
                AutoSize = true
            };

            txtArtistName = new TextBox
            {
                Location = new Point(24, 80),
                Size = new Size(376, 28),
                BackColor = Color.FromArgb(32, 32, 38),
                ForeColor = Color.White,
                BorderStyle = BorderStyle.FixedSingle,
                Font = new Font("Segoe UI", 10F)
            };

            Label lblAvatar = new Label
            {
                Text = "Hình ảnh ca sĩ (*):",
                Font = new Font("Segoe UI", 9.5F, FontStyle.Bold),
                ForeColor = Color.FromArgb(225, 225, 230),
                Location = new Point(24, 120),
                AutoSize = true
            };

            picPreview = new PictureBox
            {
                Location = new Point(24, 146),
                Size = new Size(120, 120),
                BackColor = Color.FromArgb(30, 30, 36),
                BorderStyle = BorderStyle.FixedSingle,
                SizeMode = PictureBoxSizeMode.Zoom
            };

            btnChooseImage = new Button
            {
                Text = isEditMode ? "Đổi ảnh ca sĩ..." : "Chọn ảnh ca sĩ...",
                Location = new Point(160, 148),
                Size = new Size(140, 34),
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.FromArgb(44, 44, 54),
                ForeColor = Color.White,
                Font = new Font("Segoe UI", 9F, FontStyle.Bold),
                Cursor = Cursors.Hand
            };
            btnChooseImage.FlatAppearance.BorderColor = Color.FromArgb(95, 95, 115);
            btnChooseImage.Click += BtnChooseImage_Click;

            lblImageStatus = new Label
            {
                Text = "Chưa chọn ảnh (bắt buộc)",
                Location = new Point(160, 190),
                Size = new Size(240, 68),
                ForeColor = Color.FromArgb(175, 180, 190),
                Font = new Font("Segoe UI", 8.5F, FontStyle.Italic)
            };

            btnCancel = new Button
            {
                Text = "Hủy",
                Location = new Point(214, 296),
                Size = new Size(88, 36),
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.FromArgb(42, 42, 48),
                ForeColor = Color.FromArgb(225, 225, 230),
                Font = new Font("Segoe UI", 9.5F, FontStyle.Bold),
                Cursor = Cursors.Hand,
                DialogResult = DialogResult.Cancel
            };
            btnCancel.FlatAppearance.BorderColor = Color.FromArgb(80, 80, 92);

            btnSave = new Button
            {
                Text = isEditMode ? "Cập nhật" : "Lưu ca sĩ",
                Location = new Point(312, 296),
                Size = new Size(88, 36),
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.FromArgb(30, 215, 96),
                ForeColor = Color.Black,
                Font = new Font("Segoe UI", 9.5F, FontStyle.Bold),
                Cursor = Cursors.Hand
            };
            btnSave.FlatAppearance.BorderColor = Color.FromArgb(30, 215, 96);
            btnSave.Click += BtnSave_Click;

            AcceptButton = btnSave;
            CancelButton = btnCancel;

            Controls.AddRange(new Control[]
            {
                lblHeader, lblName, txtArtistName,
                lblAvatar, picPreview, btnChooseImage, lblImageStatus,
                btnCancel, btnSave
            });

            // Nếu đang ở chế độ Sửa, nạp sẵn tên và ảnh hiện tại của ca sĩ
            if (isEditMode && editingArtist != null)
            {
                LoadExistingArtistData(editingArtist);
            }

            // Giải phóng ảnh xem trước khi đóng form để tránh rò rỉ bộ nhớ
            FormClosed += (s, e) =>
            {
                previewImage?.Dispose();
                previewImage = null;
            };
        }

        // Nạp tên và ảnh hiện có của ca sĩ khi mở form ở chế độ Sửa
        private void LoadExistingArtistData(ArtistProfile artist)
        {
            txtArtistName.Text = artist.Name;

            string? currentAvatar = libraryService.FindMatchingArtistAvatar(artist);
            if (!string.IsNullOrWhiteSpace(currentAvatar) && File.Exists(currentAvatar))
            {
                try
                {
                    using (var temp = Image.FromFile(currentAvatar))
                    {
                        previewImage = new Bitmap(temp);
                    }

                    picPreview.Image = previewImage;
                    selectedImagePath = currentAvatar;
                    lblImageStatus.ForeColor = Color.FromArgb(160, 235, 185);
                    lblImageStatus.Text = "Ảnh hiện tại: " + Path.GetFileName(currentAvatar);
                }
                catch
                {
                    selectedImagePath = "";
                    lblImageStatus.Text = "Không đọc được ảnh hiện tại, hãy chọn ảnh mới.";
                }
            }
        }

        // Mở hộp thoại chọn ảnh từ máy và hiển thị xem trước
        private void BtnChooseImage_Click(object? sender, EventArgs e)
        {
            using var dialog = new OpenFileDialog
            {
                Title = "Chọn hình ảnh ca sĩ",
                Filter = "Hình ảnh (*.jpg;*.jpeg;*.png;*.bmp;*.webp)|*.jpg;*.jpeg;*.png;*.bmp;*.webp",
                Multiselect = false
            };

            if (dialog.ShowDialog(this) != DialogResult.OK)
            {
                return;
            }

            try
            {
                // Sao chép sang Bitmap mới để không giữ khóa file gốc trên ổ đĩa
                Image? loaded = null;
                using (var temp = Image.FromFile(dialog.FileName))
                {
                    loaded = new Bitmap(temp);
                }

                previewImage?.Dispose();
                previewImage = loaded;
                picPreview.Image = previewImage;

                selectedImagePath = dialog.FileName;
                lblImageStatus.ForeColor = Color.FromArgb(160, 235, 185);
                lblImageStatus.Text = "Đã chọn: " + Path.GetFileName(dialog.FileName);
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "Không thể mở tệp ảnh này:\n" + ex.Message,
                    "Lỗi chọn ảnh",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Warning
                );
            }
        }

        private void InitializeComponent()
        {
            SuspendLayout();
            // 
            // ThemCaSiForm
            // 
            ClientSize = new Size(282, 253);
            Name = "ThemCaSiForm";
            Load += ThemCaSiForm_Load;
            ResumeLayout(false);
        }

        // Kiểm tra dữ liệu hợp lệ, lưu ảnh vào thư mục artists/ và tạo/cập nhật ArtistProfile
        private void BtnSave_Click(object? sender, EventArgs e)
        {
            string name = txtArtistName.Text.Trim();
            if (string.IsNullOrWhiteSpace(name))
            {
                MessageBox.Show(
                    "Vui lòng nhập tên ca sĩ.",
                    "Thiếu thông tin",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Warning
                );
                txtArtistName.Focus();
                return;
            }

            if (string.IsNullOrWhiteSpace(selectedImagePath) || !File.Exists(selectedImagePath))
            {
                MessageBox.Show(
                    "Bắt buộc phải chọn hình ảnh cho ca sĩ trước khi lưu.",
                    "Thiếu ảnh ca sĩ",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Warning
                );
                btnChooseImage.Focus();
                return;
            }

            string newSlug = ArtistLibraryService.ToSlug(name);
            bool duplicated = existingArtistNames.Any(existing =>
                string.Equals(existing.Trim(), name, StringComparison.OrdinalIgnoreCase) ||
                (!string.IsNullOrEmpty(newSlug) &&
                 string.Equals(ArtistLibraryService.ToSlug(existing), newSlug, StringComparison.OrdinalIgnoreCase)));

            if (duplicated)
            {
                MessageBox.Show(
                    $"Ca sĩ \"{name}\" đã tồn tại trong danh sách.",
                    "Trùng ca sĩ",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Information
                );
                txtArtistName.Focus();
                return;
            }

            try
            {
                // Lưu/cập nhật ảnh đại diện trong thư mục artists/ theo tên ca sĩ
                string savedAvatarPath = libraryService.SaveArtistAvatar(name, selectedImagePath);

                if (isEditMode && editingArtist != null)
                {
                    // Giữ lại danh sách bài hát cũ khi sửa tên hoặc đổi ảnh ca sĩ
                    editingArtist.Id = string.IsNullOrEmpty(newSlug) ? editingArtist.Id : newSlug;
                    editingArtist.Name = name;
                    editingArtist.AvatarPath = savedAvatarPath;
                    CreatedArtist = editingArtist;
                }
                else
                {
                    CreatedArtist = new ArtistProfile
                    {
                        Id = string.IsNullOrEmpty(newSlug) ? Guid.NewGuid().ToString("N")[..8] : newSlug,
                        Name = name,
                        AvatarPath = savedAvatarPath,
                        Songs = new List<ArtistSongItem>()
                    };
                }

                DialogResult = DialogResult.OK;
                Close();
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "Không thể lưu thông tin ca sĩ:\n" + ex.Message,
                    "Lỗi lưu dữ liệu",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error
                );
            }
        }

        private void ThemCaSiForm_Load(object sender, EventArgs e)
        {

        }
    }
}
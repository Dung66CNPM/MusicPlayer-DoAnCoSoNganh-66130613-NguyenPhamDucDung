using MusicPlayer_66130613;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Windows.Forms;

namespace Musicplayer_66130613
{
    public partial class Form1 : Form
    {
        // Quản lý danh sách bài hát và chỉ số bài hiện tại
        private readonly Playlist playlist;

        // Dịch vụ xử lý phát nhạc (Play, Pause, Stop, tua, âm lượng, tốc độ)
        private readonly AudioPlayerService playerService;

        // Tham chiếu tới Form TrangChu để quay lại khi bấm nút về trang chủ hoặc đóng cửa sổ trình phát
        private readonly TrangChu? homeForm;

        // Cờ đánh dấu đang mở Form1 dưới quyền điều khiển của TrangChu (dùng chung Playlist & AudioPlayerService)
        private readonly bool isLinkedToHome;

        // Nút quay lại TrangChu tạo động bằng code (không cần sửa Form Designer)
        private Button? btnBackHome;

        // Đường dẫn thư mục "music" chứa các file nhạc ngoại tuyến
        private readonly string musicFolderPath;

        // Cờ đánh dấu đang thực hiện thao tác tua nhạc (bằng chuột hoặc phím tắt)
        private bool isSeeking;

        // Cờ đánh dấu người dùng đang giữ chuột kéo thanh tiến trình thời gian
        private bool isDraggingProgress;

        // Cờ đánh dấu người dùng đang giữ chuột kéo thanh chỉnh âm lượng
        private bool isDraggingVolume;

        // Nội dung chữ hiển thị trên thanh chạy chữ tiêu đề bài hát
        private string marqueeText = "";

        // Tọa độ X hiện tại của chữ trên thanh marquee (để dịch chuyển dần sang trái)
        private float marqueeX = 5f;

        // Xác định chữ có dài hơn khung marquee hay không để bật/tắt hiệu ứng chạy chữ
        private bool isMarqueeNeeded;

        // Font chữ dùng chung cho thanh chạy chữ (tạo một lần để tối ưu hiệu năng và Dispose khi đóng Form)
        private readonly Font marqueeFont = new Font("Segoe UI", 12F, FontStyle.Bold);

        // Timer cập nhật đồng hồ thời gian và thanh tiến trình phát nhạc
        private System.Windows.Forms.Timer? playerTimer;

        // Mảng chứa các nút chọn tốc độ phát nhạc (0.75x, 1x, 1.25x, 1.5x)
        private Button[] speedButtons = Array.Empty<Button>();

        // Danh sách các mức tốc độ phát hỗ trợ
        private readonly float[] speedValues = { 0.75f, 1.0f, 1.25f, 1.5f };

        // Màu nền tối mặc định của giao diện ứng dụng
        private readonly Color defaultDarkBg = Color.FromArgb(18, 18, 18);

        // Đĩa nhạc tròn xoay (360 độ / 10 giây)
        // Panel tự vẽ hình đĩa nhạc tròn và ảnh bìa xoay theo góc
        private Panel? pnlVinylDisc;

        // Timer cập nhật góc xoay đĩa nhạc theo chu kỳ
        private System.Windows.Forms.Timer? vinylTimer;

        // Đồng hồ bấm giờ đo thời gian thực để đĩa xoay đều, không phụ thuộc độ trễ của Timer
        private readonly Stopwatch vinylStopwatch = new Stopwatch();

        // Lưu mốc thời gian (ms) của lần cập nhật góc xoay trước đó
        private long lastVinylElapsedMs;

        // Góc xoay hiện tại của đĩa nhạc (tính theo độ, từ 0 đến 360)
        private float vinylAngle;

        // Ảnh bìa đang áp dụng cho đĩa nhạc và thẻ thông tin bài hát hiện tại
        private Image? currentDiscImage;

        // Thẻ thông tin bài hát gọn gàng (Tên bài, Ca sĩ, Ảnh bìa nhỏ)
        // Panel tự vẽ thẻ tóm tắt bài hát đang chọn/phát
        private Panel? pnlSongCard;

        // Tự động ẩn/hiện có hiệu ứng trượt khi chuột ra/vào cửa sổ
        // Timer kiểm tra vị trí con trỏ chuột xem có đang nằm trong cửa sổ ứng dụng hay không
        private System.Windows.Forms.Timer? hoverVisibilityTimer;

        // Timer chạy hiệu ứng trượt mượt (ease-out) khi ẩn hoặc hiện các điều khiển
        private System.Windows.Forms.Timer? slideAnimTimer;

        // Trạng thái mong muốn của nhóm điều khiển tự động ẩn/hiện (true = hiện, false = ẩn)
        private bool controlsVisible = true;

        // Tiến độ hiệu ứng trượt (0.0f = ẩn hoàn toàn, 1.0f = hiện đầy đủ ở vị trí gốc)
        private float slideProgress = 1.0f;

        // Danh sách các control sẽ tự động ẩn/hiện khi chuột rời/vào cửa sổ
        private readonly List<Control> autoHideControls = new List<Control>();

        // Lưu vị trí đích (khi hiện đầy đủ) của từng control để tính toán tọa độ trượt
        private readonly Dictionary<Control, Point> targetControlPositions = new Dictionary<Control, Point>();

        // Lưu trạng thái hover (rê chuột) và pressed (nhấn giữ) cho từng nút tự vẽ
        private readonly Dictionary<Button, (bool hovered, bool pressed)> buttonStates = new Dictionary<Button, (bool hovered, bool pressed)>();

        // Hàm khởi tạo Form1 độc lập: dựng control designer, khởi tạo dịch vụ nhạc và đăng ký sự kiện
        public Form1()
        {
            InitializeComponent();

            playlist = new Playlist();
            playerService = new AudioPlayerService();
            musicFolderPath = AppPaths.MusicDir;
            isLinkedToHome = false;

            SetupEvents();
        }

        // Hàm khởi tạo Form1 liên kết với TrangChu: dùng chung Playlist và AudioPlayerService để giữ trạng thái phát nhạc
        public Form1(TrangChu home, Playlist sharedPlaylist, AudioPlayerService sharedPlayerService)
        {
            InitializeComponent();

            homeForm = home;
            playlist = sharedPlaylist;
            playerService = sharedPlayerService;
            musicFolderPath = AppPaths.MusicDir;
            isLinkedToHome = true;

            SetupEvents();
        }

        // Được TrangChu gọi để đồng bộ thông tin bài hát trên UI và phát ngay bài hát tại vị trí index
        public void PlaySongFromHome(int index)
        {
            RefreshPlaylistUI();
            PlaySongAtIndex(index);
        }

        // Chuyển về TrangChu mà vẫn giữ nguyên trạng thái phát nhạc hiện tại
        private void ReturnToHome()
        {
            if (homeForm != null && !homeForm.IsDisposed)
            {
                this.Hide();
                homeForm.Show();
                homeForm.BringToFront();
            }
        }

        // Khởi tạo nút "← Trang chủ" khi Form1 được mở từ TrangChu
        private void CreateBackHomeButton()
        {
            if (this.Controls["btnBackHome"] is Control existing)
            {
                this.Controls.Remove(existing);
                existing.Dispose();
                btnBackHome = null;
            }

            if (!isLinkedToHome)
            {
                return;
            }

            btnBackHome = new Button
            {
                Name = "btnBackHome",
                Text = "← Trang chủ",
                Size = new Size(105, 30),
                ForeColor = Color.White,
                Font = new Font("Segoe UI", 9F, FontStyle.Bold)
            };
            ConfigureTransparentButton(btnBackHome, Color.FromArgb(30, 215, 96));
            btnBackHome.Click += (s, e) => ReturnToHome();

            this.Controls.Add(btnBackHome);
            btnBackHome.BringToFront();
        }

        // Đăng ký toàn bộ sự kiện Form, nút bấm, thanh trượt, phím tắt và component tự vẽ
        private void SetupEvents()
        {
            this.KeyPreview = true;
            this.KeyDown += Form1_KeyDown;
            this.Load += Form1_Load;
            this.FormClosing += Form1_FormClosing;
            this.SizeChanged += Form1_SizeChanged;

            btnPlayPause.Click += BtnPlayPause_Click;
            btnPrev.Click += BtnPrev_Click;
            btnNext.Click += BtnNext_Click;
            trkVolume.Scroll += TrkVolume_Scroll;

            SetupProgressSeek();
            SetupTransparentTrackBar(trkProgress, Color.FromArgb(30, 215, 96), showTicks: true, isVolume: false);
            SetupTransparentTrackBar(trkVolume, Color.FromArgb(14, 165, 233), showTicks: true, isVolume: true);

            tmrMarquee.Interval = 30;
            tmrMarquee.Tick += TmrMarquee_Tick;

            playerTimer = new System.Windows.Forms.Timer { Interval = 300 };
            playerTimer.Tick += TmrPlayer_Tick;
            playerTimer.Start();

            playerService.PlaybackFinished += PlayerService_PlaybackFinished;
            playerService.PlaybackError += PlayerService_PlaybackError;

            ConfigureTransparentControl(pnlMarquee);
            pnlMarquee.Paint += PnlMarquee_Paint;

            ConfigureCircularPlayPauseButton(btnPlayPause);

            SetupSongCard();
            SetupVinylDisc();
            SetupHoverVisibilityWatcher();
        }

        // Khởi tạo panel thẻ thông tin bài hát (tên bài, ca sĩ, ảnh bìa bo góc)
        private void SetupSongCard()
        {
            if (this.Controls["pnlSongCard"] is Control existing)
            {
                this.Controls.Remove(existing);
                existing.Dispose();
            }

            pnlSongCard = new Panel
            {
                Name = "pnlSongCard",
                Size = new Size(340, 66),
                Anchor = AnchorStyles.None
            };
            ConfigureTransparentControl(pnlSongCard);
            pnlSongCard.Paint += PnlSongCard_Paint;

            this.Controls.Add(pnlSongCard);
            pnlSongCard.BringToFront();
        }

        // Vẽ giao diện thẻ bài hát bán trong suốt kèm ảnh bìa nhỏ, tên bài và tên nghệ sĩ
        private void PnlSongCard_Paint(object? sender, PaintEventArgs e)
        {
            if (pnlSongCard == null)
            {
                return;
            }

            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;
            g.InterpolationMode = InterpolationMode.HighQualityBicubic;

            int w = pnlSongCard.Width;
            int h = pnlSongCard.Height;
            RectangleF cardRect = new RectangleF(1f, 1f, Math.Max(10f, w - 2f), Math.Max(10f, h - 2f));

            using (GraphicsPath cardPath = CreateRoundedRectanglePath(cardRect.X, cardRect.Y, cardRect.Width, cardRect.Height, 12f))
            using (Brush bgBrush = new SolidBrush(Color.FromArgb(185, 28, 28, 34)))
            using (Pen borderPen = new Pen(Color.FromArgb(95, 255, 255, 255), 1.2f))
            {
                g.FillPath(bgBrush, cardPath);
                g.DrawPath(borderPen, cardPath);
            }

            int coverSize = Math.Min(48, h - 14);
            float coverX = 9f;
            float coverY = (h - coverSize) / 2f;
            RectangleF coverRect = new RectangleF(coverX, coverY, coverSize, coverSize);

            using (GraphicsPath coverClip = CreateRoundedRectanglePath(coverRect.X, coverRect.Y, coverRect.Width, coverRect.Height, 8f))
            {
                GraphicsState st = g.Save();
                g.SetClip(coverClip);

                using (Brush placeholderBrush = new SolidBrush(Color.FromArgb(45, 45, 54)))
                {
                    g.FillRectangle(placeholderBrush, coverRect);
                }

                if (currentDiscImage != null)
                {
                    g.DrawImage(currentDiscImage, coverRect);
                }
                else
                {
                    using (Font noteFont = new Font("Segoe UI", 14F, FontStyle.Bold))
                    {
                        TextRenderer.DrawText(
                            g,
                            "♪",
                            noteFont,
                            Rectangle.Round(coverRect),
                            Color.FromArgb(30, 215, 96),
                            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter
                        );
                    }
                }

                g.Restore(st);
            }

            using (Pen coverBorder = new Pen(Color.FromArgb(140, 30, 215, 96), 1.2f))
            using (GraphicsPath coverPath = CreateRoundedRectanglePath(coverRect.X, coverRect.Y, coverRect.Width, coverRect.Height, 8f))
            {
                g.DrawPath(coverBorder, coverPath);
            }

            Song? song = playlist.GetCurrentSong();
            string titleText = song != null ? song.Title : "Chưa chọn bài hát";
            string artistText = song != null ? song.Artist : "—";

            int textLeft = (int)(coverRect.Right + 12);
            int textWidth = Math.Max(40, w - textLeft - 12);

            using (Font titleFont = new Font("Segoe UI", 10.5F, FontStyle.Bold))
            using (Font artistFont = new Font("Segoe UI", 9F, FontStyle.Regular))
            {
                TextRenderer.DrawText(
                    g,
                    titleText,
                    titleFont,
                    new Rectangle(textLeft, 10, textWidth, 22),
                    Color.White,
                    TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis
                );

                TextRenderer.DrawText(
                    g,
                    artistText,
                    artistFont,
                    new Rectangle(textLeft, 33, textWidth, 20),
                    Color.FromArgb(185, 190, 200),
                    TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis
                );
            }
        }

        // Xử lý phím tắt toàn form: Space (phát/tạm dừng), ←/→ (tua ±10s), ↑/↓ (âm lượng ±5%)
        private void Form1_KeyDown(object? sender, KeyEventArgs e)
        {
            if (e.Alt || e.Control || e.Shift)
            {
                return;
            }

            switch (e.KeyCode)
            {
                case Keys.Space:
                    e.Handled = true;
                    e.SuppressKeyPress = true;
                    BtnPlayPause_Click(this, EventArgs.Empty);
                    break;
                case Keys.Left:
                    e.Handled = true;
                    e.SuppressKeyPress = true;
                    SeekBySeconds(-10.0);
                    break;
                case Keys.Right:
                    e.Handled = true;
                    e.SuppressKeyPress = true;
                    SeekBySeconds(10.0);
                    break;
                case Keys.Up:
                    e.Handled = true;
                    e.SuppressKeyPress = true;
                    AdjustVolumeByStep(5);
                    break;
                case Keys.Down:
                    e.Handled = true;
                    e.SuppressKeyPress = true;
                    AdjustVolumeByStep(-5);
                    break;
            }
        }

        // Tua tiến hoặc lùi một khoảng giây nhất định (kẹp trong [0 .. tổng thời lượng])
        private void SeekBySeconds(double deltaSeconds)
        {
            TimeSpan total = playerService.GetTotalTime();
            if (total.TotalSeconds <= 0)
            {
                return;
            }

            TimeSpan current = playerService.GetCurrentTime();
            double targetSeconds = Math.Clamp(current.TotalSeconds + deltaSeconds, 0.0, total.TotalSeconds);
            double ratio = Math.Clamp(targetSeconds / total.TotalSeconds, 0.0, 1.0);

            playerService.SeekToRatio(ratio);

            if (!isDraggingProgress && !isSeeking)
            {
                trkProgress.Value = Math.Clamp((int)Math.Round(ratio * 100.0), trkProgress.Minimum, trkProgress.Maximum);
            }

            UpdateTimeDisplay();
            trkProgress.Invalidate();
        }

        // Tăng hoặc giảm âm lượng theo bước nhảy (mặc định ±5%)
        private void AdjustVolumeByStep(int delta)
        {
            int newVol = Math.Clamp(trkVolume.Value + delta, trkVolume.Minimum, trkVolume.Maximum);
            if (newVol == trkVolume.Value)
            {
                return;
            }

            trkVolume.Value = newVol;
            playerService.SetVolume(newVol / 100.0f);
            lblVolume.Text = "Âm lượng: " + newVol + "%";
            trkVolume.Invalidate();
        }

        // Tính toán lại vị trí và kích thước các thành phần giao diện theo kích thước cửa sổ
        private void LayoutResponsiveControls()
        {
            int w = this.ClientSize.Width;
            int h = this.ClientSize.Height;
            if (w <= 200 || h <= 200)
            {
                return;
            }

            int marginX = Math.Clamp((int)(w * 0.025), 20, 64);

            // Đặt nút "← Trang chủ" ở góc trên bên trái khi đang liên kết với TrangChu
            if (btnBackHome != null)
            {
                btnBackHome.Anchor = AnchorStyles.None;
                SetTargetPosition(btnBackHome, new Point(marginX, 16));
            }

            // 1. Tiêu đề chạy chữ và trạng thái ở trên cùng
            int marqueeWidth = Math.Clamp((int)(w * 0.44), 280, 780);
            pnlMarquee.Size = new Size(marqueeWidth, 34);
            pnlMarquee.Location = new Point((w - marqueeWidth) / 2, 16);
            lblStatus.Location = new Point((w - lblStatus.Width) / 2, pnlMarquee.Bottom + 4);

            // 2. Hàng dưới cùng: Tốc độ & Chọn ảnh đĩa (giữ đủ khoảng trống cho thanh âm lượng phía trên)
            Control? pnlSpeed = this.Controls["pnlSpeed"];
            Control? btnPickBg = this.Controls["btnPickBg"];
            int footerHeight = pnlSpeed != null ? pnlSpeed.Height : 36;
            int bottomFooterY = Math.Max(280, h - footerHeight - 12);

            if (pnlSpeed != null)
            {
                pnlSpeed.Anchor = AnchorStyles.None;
                SetTargetPosition(pnlSpeed, new Point(marginX, bottomFooterY));
            }

            if (btnPickBg != null)
            {
                btnPickBg.Anchor = AnchorStyles.None;
                int speedRight = pnlSpeed != null ? marginX + pnlSpeed.Width + 12 : marginX;
                SetTargetPosition(btnPickBg, new Point(speedRight, bottomFooterY + 2));
            }

            // 3. Hàng điều khiển phát chính & thanh âm lượng phía trên hàng chân trang
            int playSize = Math.Clamp((int)(Math.Min(w, h) * 0.064), 54, 72);
            int progressHeight = 28;
            int volSliderHeight = 34;
            int volSliderY = Math.Max(200, bottomFooterY - volSliderHeight - 16);
            int lblVolY = volSliderY - 24;
            int progressY = Math.Max(145, lblVolY - 66);
            int lblTimeY = progressY - 24;

            btnPlayPause.Size = new Size(playSize, playSize);
            ApplyCircularRegion(btnPlayPause);
            int playY = lblTimeY + ((progressY + progressHeight - lblTimeY) - playSize) / 2;
            SetTargetPosition(btnPlayPause, new Point(marginX, playY));

            int seekLeft = btnPlayPause.Right + 18;
            int seekWidth = Math.Max(220, w - seekLeft - marginX);

            SetTargetPosition(lblTime, new Point(seekLeft + 6, lblTimeY));
            trkProgress.Size = new Size(seekWidth, progressHeight);
            SetTargetPosition(trkProgress, new Point(seekLeft, progressY));

            // 4. Phần âm lượng
            int volWidth = Math.Clamp((int)(w * 0.18), 160, 280);
            SetTargetPosition(lblVolume, new Point(seekLeft + 6, lblVolY));
            trkVolume.Size = new Size(volWidth, volSliderHeight);
            SetTargetPosition(trkVolume, new Point(seekLeft, volSliderY));

            // 5. Tự động chuyển bài & Lặp lại
            int seekRight = seekLeft + seekWidth;
            SetTargetPosition(chkAutoNext, new Point(Math.Max(seekLeft, seekRight - chkAutoNext.Width), lblVolY));
            SetTargetPosition(chkRepeatOne, new Point(Math.Max(seekLeft, seekRight - chkRepeatOne.Width), lblVolY + 26));

            // 6. Khu vực giữa: Đĩa nhạc, nút lùi/tới & thẻ bài hát (đã bỏ danh sách bài hát sang Trang chủ)
            int centerTop = lblStatus.Bottom + 20;
            int centerBottom = Math.Min(playY, lblTimeY) - 20;
            int centerHeight = Math.Max(150, centerBottom - centerTop);

            int discSize = Math.Clamp((int)(Math.Min(w * 0.28, centerHeight * 0.88)), 220, 420);
            if (pnlVinylDisc != null)
            {
                pnlVinylDisc.Size = new Size(discSize, discSize);
                int discX = (w - discSize) / 2;
                int discY = centerTop + Math.Max(0, (centerHeight - discSize) / 2);
                pnlVinylDisc.Location = new Point(discX, discY);
                pnlVinylDisc.Invalidate();
            }

            if (pnlSongCard != null)
            {
                int cardWidth = Math.Clamp((int)(w * 0.24), 240, 380);
                pnlSongCard.Size = new Size(cardWidth, 66);

                // Neo thẳng ngay dưới nút "← Trang chủ" (hoặc cách mép trên khoảng 56px nếu mở độc lập)
                int topAnchorY = btnBackHome != null ? btnBackHome.Bottom + 12 : 56;
                int cardY = Math.Max(topAnchorY, lblStatus.Bottom + 8);

                pnlSongCard.Location = new Point(marginX, cardY);
                pnlSongCard.Invalidate();
            }

            int navW = 48;
            int navH = 56;
            btnPrev.Size = new Size(navW, navH);
            btnNext.Size = new Size(navW, navH);

            int navY = pnlVinylDisc != null
                ? pnlVinylDisc.Top + (pnlVinylDisc.Height - navH) / 2
                : centerTop + centerHeight / 2 - navH / 2;

            int navGap = Math.Clamp((int)(w * 0.08), 56, 150);
            int prevX = pnlVinylDisc != null
                ? Math.Max(marginX, pnlVinylDisc.Left - navGap - navW)
                : marginX;
            int nextX = pnlVinylDisc != null
                ? Math.Min(w - marginX - navW, pnlVinylDisc.Right + navGap)
                : w - marginX - navW;

            SetTargetPosition(btnPrev, new Point(prevX, navY));
            SetTargetPosition(btnNext, new Point(nextX, navY));

            ApplySlideOffsetsToControls();
            SetMarqueeText(marqueeText);
        }

        // Lưu vị trí đích của control để dùng khi tính hiệu ứng trượt
        private void SetTargetPosition(Control? ctrl, Point target)
        {
            if (ctrl != null)
            {
                targetControlPositions[ctrl] = target;
            }
        }

        // Tính độ lệch trượt theo hướng từng nhóm control dựa vào tiến độ slideProgress [0..1]
        private Point GetSlideOffset(Control ctrl, float progress)
        {
            float factor = 1.0f - Math.Clamp(progress, 0.0f, 1.0f);
            int w = this.ClientSize.Width;
            int h = this.ClientSize.Height;

            if (ctrl == btnPrev)
            {
                return new Point(-(int)((ctrl.Width + 60) * factor), 0);
            }
            if (ctrl == btnNext)
            {
                return new Point((int)((w - ctrl.Left + 60) * factor), 0);
            }
            if (ctrl == chkAutoNext || ctrl == chkRepeatOne)
            {
                return new Point((int)(120 * factor), (int)(45 * factor));
            }

            int travelY = Math.Max(48, h - ctrl.Top + 40);
            return new Point(0, (int)(travelY * factor));
        }

        // Áp dụng tọa độ trượt hiện tại và ẩn hẳn control khi slideProgress gần 0
        private void ApplySlideOffsetsToControls()
        {
            bool anyShown = slideProgress > 0.01f;
            foreach (Control ctrl in autoHideControls)
            {
                if (ctrl.IsDisposed)
                {
                    continue;
                }

                if (targetControlPositions.TryGetValue(ctrl, out Point basePos))
                {
                    Point offset = GetSlideOffset(ctrl, slideProgress);
                    ctrl.Location = new Point(basePos.X + offset.X, basePos.Y + offset.Y);
                }

                if (ctrl.Visible != anyShown)
                {
                    ctrl.Visible = anyShown;
                }
            }
        }

        // Cấu hình nút Play/Pause tròn tự vẽ icon play/pause bo góc
        private void ConfigureCircularPlayPauseButton(Button btn)
        {
            ConfigureTransparentControl(btn);
            btn.Cursor = Cursors.Hand;
            btn.Text = "";
            buttonStates[btn] = (false, false);

            int diameter = Math.Max(54, Math.Min(btn.Width, btn.Height));
            btn.Size = new Size(diameter, diameter);
            ApplyCircularRegion(btn);

            btn.SizeChanged += (s, e) => ApplyCircularRegion(btn);
            btn.MouseEnter += (s, e) => { buttonStates[btn] = (true, buttonStates[btn].pressed); btn.Invalidate(); };
            btn.MouseLeave += (s, e) => { buttonStates[btn] = (false, false); btn.Invalidate(); };
            btn.MouseDown += (s, e) =>
            {
                if (e.Button == MouseButtons.Left)
                {
                    buttonStates[btn] = (true, true);
                    btn.Invalidate();
                }
            };
            btn.MouseUp += (s, e) =>
            {
                buttonStates[btn] = (btn.ClientRectangle.Contains(e.Location), false);
                btn.Invalidate();
            };
            btn.Paint += CircularPlayPauseButton_Paint;
        }

        // Cắt vùng hiển thị hình tròn cho nút Play/Pause
        private void ApplyCircularRegion(Button btn)
        {
            int size = Math.Min(btn.Width, btn.Height);
            if (size <= 2)
            {
                return;
            }

            using (GraphicsPath path = new GraphicsPath())
            {
                path.AddEllipse(0, 0, size, size);
                Region? oldRegion = btn.Region;
                btn.Region = new Region(path);
                oldRegion?.Dispose();
            }
        }

        // Vẽ nền tròn bán trong suốt và biểu tượng Play hoặc Pause cho nút chính
        private void CircularPlayPauseButton_Paint(object? sender, PaintEventArgs e)
        {
            if (sender is not Button btn)
            {
                return;
            }

            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;

            buttonStates.TryGetValue(btn, out var st);
            bool hovered = st.hovered;
            bool pressed = st.pressed;

            float size = Math.Min(btn.Width, btn.Height);
            RectangleF circleRect = new RectangleF(1.5f, 1.5f, Math.Max(4f, size - 3f), Math.Max(4f, size - 3f));

            using (Brush bgBrush = new SolidBrush(Color.FromArgb(pressed ? 215 : (hovered ? 190 : 165), 24, 24, 28)))
            {
                g.FillEllipse(bgBrush, circleRect);
            }

            if (hovered || pressed)
            {
                using (Brush hoverTint = new SolidBrush(Color.FromArgb(pressed ? 45 : 28, 255, 255, 255)))
                {
                    g.FillEllipse(hoverTint, circleRect);
                }
            }

            Color borderColor = hovered || pressed
                ? Color.FromArgb(165, 255, 255, 255)
                : Color.FromArgb(75, 255, 255, 255);
            using (Pen borderPen = new Pen(borderColor, 1.5f))
            {
                g.DrawEllipse(borderPen, circleRect);
            }

            float cx = btn.Width / 2f;
            float cy = btn.Height / 2f;
            float iconScale = size / 56f;
            bool isPlaying = playerService.GetStatus() == "Playing";

            using (Brush iconBrush = new SolidBrush(Color.White))
            {
                if (isPlaying)
                {
                    float barW = Math.Max(4f, 6.2f * iconScale);
                    float barH = Math.Max(14f, 20.5f * iconScale);
                    float gap = Math.Max(4f, 6.5f * iconScale);
                    float radius = barW / 2f;
                    float leftX = cx - gap / 2f - barW;
                    float rightX = cx + gap / 2f;
                    float topY = cy - barH / 2f;

                    using (GraphicsPath leftBar = CreateRoundedRectanglePath(leftX, topY, barW, barH, radius))
                    using (GraphicsPath rightBar = CreateRoundedRectanglePath(rightX, topY, barW, barH, radius))
                    {
                        g.FillPath(iconBrush, leftBar);
                        g.FillPath(iconBrush, rightBar);
                    }
                }
                else
                {
                    float triH = Math.Max(15f, 22f * iconScale);
                    float triW = Math.Max(13f, 18.5f * iconScale);
                    float offsetX = 1.6f * iconScale;
                    float xLeft = cx - triW / 2f + offsetX;
                    float xRight = cx + triW / 2f + offsetX;
                    float yTop = cy - triH / 2f;
                    float yBottom = cy + triH / 2f;

                    PointF[] pts =
                    {
                        new PointF(xLeft, yTop),
                        new PointF(xRight, cy),
                        new PointF(xLeft, yBottom)
                    };

                    using (GraphicsPath triPath = new GraphicsPath())
                    {
                        triPath.AddPolygon(pts);
                        using (Pen roundPen = new Pen(Color.White, Math.Max(2.2f, 3.2f * iconScale)))
                        {
                            roundPen.LineJoin = LineJoin.Round;
                            roundPen.StartCap = LineCap.Round;
                            roundPen.EndCap = LineCap.Round;
                            g.FillPath(iconBrush, triPath);
                            g.DrawPath(roundPen, triPath);
                        }
                    }
                }
            }
        }

        // Tạo đường viền kín bo 4 góc tròn dùng chung cho nhiều control tự vẽ
        private GraphicsPath CreateRoundedRectanglePath(float x, float y, float width, float height, float radius)
        {
            GraphicsPath path = new GraphicsPath();
            float r = Math.Min(radius, Math.Min(width, height) / 2f);
            float diameter = r * 2f;

            path.AddArc(x, y, diameter, diameter, 180, 90);
            path.AddArc(x + width - diameter, y, diameter, diameter, 270, 90);
            path.AddArc(x + width - diameter, y + height - diameter, diameter, diameter, 0, 90);
            path.AddArc(x, y + height - diameter, diameter, diameter, 90, 90);
            path.CloseFigure();
            return path;
        }

        // Khởi tạo bộ theo dõi vị trí chuột và bộ chạy animation trượt ẩn/hiện
        private void SetupHoverVisibilityWatcher()
        {
            hoverVisibilityTimer = new System.Windows.Forms.Timer { Interval = 80 };
            hoverVisibilityTimer.Tick += HoverVisibilityTimer_Tick;
            hoverVisibilityTimer.Start();

            slideAnimTimer = new System.Windows.Forms.Timer { Interval = 16 };
            slideAnimTimer.Tick += SlideAnimTimer_Tick;
            slideAnimTimer.Start();
        }

        // Nội suy tiến độ trượt mỗi khung hình (~60fps) để điều khiển trượt vào/ra mượt mà
        private void SlideAnimTimer_Tick(object? sender, EventArgs e)
        {
            if (this.IsDisposed || !this.IsHandleCreated)
            {
                return;
            }

            float target = controlsVisible ? 1.0f : 0.0f;
            if (Math.Abs(slideProgress - target) < 0.005f)
            {
                slideProgress = target;
                ApplySlideOffsetsToControls();
                return;
            }

            float step = 0.14f;
            slideProgress = slideProgress < target
                ? Math.Min(target, slideProgress + step)
                : Math.Max(target, slideProgress - step);

            ApplySlideOffsetsToControls();
        }

        // Gom danh sách control phụ trợ cần ẩn/hiện khi chuột rời/vào cửa sổ
        private void RebuildAutoHideControlsList()
        {
            autoHideControls.Clear();

            Control?[] items =
            {
                btnBackHome,
                btnPrev, btnNext, chkAutoNext, chkRepeatOne,
                trkProgress, lblTime, btnPlayPause, trkVolume, lblVolume,
                this.Controls["pnlSpeed"], this.Controls["btnPickBg"]
            };

            foreach (Control? ctrl in items)
            {
                if (ctrl != null && !autoHideControls.Contains(ctrl))
                {
                    autoHideControls.Add(ctrl);
                }
            }
        }

        // Kiểm tra con trỏ chuột có nằm trong cửa sổ (hoặc đang kéo thanh trượt) để quyết định ẩn/hiện
        private void HoverVisibilityTimer_Tick(object? sender, EventArgs e)
        {
            if (this.IsDisposed || !this.IsHandleCreated)
            {
                return;
            }

            bool isPointerInsideApp = this.WindowState != FormWindowState.Minimized &&
                this.RectangleToScreen(this.ClientRectangle).Contains(Cursor.Position);

            bool activeOrNull = Form.ActiveForm == this || Form.ActiveForm == null;
            bool shouldShow = isPointerInsideApp || isDraggingProgress || isDraggingVolume || !activeOrNull;

            if (shouldShow != controlsVisible)
            {
                controlsVisible = shouldShow;
                if (controlsVisible)
                {
                    foreach (Control ctrl in autoHideControls)
                    {
                        if (!ctrl.IsDisposed && !ctrl.Visible)
                        {
                            ctrl.Visible = true;
                        }
                    }
                }
            }
        }

        private void Form1_SizeChanged(object? sender, EventArgs e)
        {
            LayoutResponsiveControls();
        }

        // Khởi tạo đĩa nhạc tròn ở giữa màn hình và timer xoay
        private void SetupVinylDisc()
        {
            if (this.Controls["pnlVinylDisc"] is Control existing)
            {
                this.Controls.Remove(existing);
                existing.Dispose();
            }

            pnlVinylDisc = new Panel
            {
                Name = "pnlVinylDisc",
                Size = new Size(340, 340),
                Anchor = AnchorStyles.None
            };
            ConfigureTransparentControl(pnlVinylDisc);
            pnlVinylDisc.Paint += PnlVinylDisc_Paint;

            this.Controls.Add(pnlVinylDisc);
            pnlVinylDisc.BringToFront();

            vinylTimer = new System.Windows.Forms.Timer { Interval = 30 };
            vinylTimer.Tick += VinylTimer_Tick;
        }

        // Cập nhật góc xoay đĩa nhạc (36 độ/giây => 1 vòng 360 độ trong 10 giây) khi đang phát
        private void VinylTimer_Tick(object? sender, EventArgs e)
        {
            if (playerService.GetStatus() != "Playing")
            {
                vinylStopwatch.Stop();
                return;
            }

            if (!vinylStopwatch.IsRunning)
            {
                lastVinylElapsedMs = vinylStopwatch.ElapsedMilliseconds;
                vinylStopwatch.Start();
                return;
            }

            long nowMs = vinylStopwatch.ElapsedMilliseconds;
            double deltaSeconds = Math.Max(0.0, (nowMs - lastVinylElapsedMs) / 1000.0);
            lastVinylElapsedMs = nowMs;

            vinylAngle = (vinylAngle + (float)(deltaSeconds * 36.0)) % 360f;
            pnlVinylDisc?.Invalidate();
        }

        // Bật/tắt hoặc reset góc xoay đĩa nhạc theo trạng thái phát hiện tại
        private void UpdateVinylSpinState(bool resetAngle = false)
        {
            if (resetAngle)
            {
                vinylAngle = 0f;
                vinylStopwatch.Reset();
                lastVinylElapsedMs = 0;
            }

            if (playerService.GetStatus() == "Playing")
            {
                if (!vinylStopwatch.IsRunning)
                {
                    lastVinylElapsedMs = vinylStopwatch.ElapsedMilliseconds;
                    vinylStopwatch.Start();
                }
                vinylTimer?.Start();
            }
            else
            {
                vinylStopwatch.Stop();
                vinylTimer?.Stop();
            }

            pnlVinylDisc?.Invalidate();
        }

        // Vẽ đĩa nhạc tròn cắt theo hình tròn, xoay ảnh đại diện bài hát và vẽ tâm đĩa
        private void PnlVinylDisc_Paint(object? sender, PaintEventArgs e)
        {
            if (pnlVinylDisc == null)
            {
                return;
            }

            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.InterpolationMode = InterpolationMode.HighQualityBicubic;

            int w = pnlVinylDisc.Width;
            int h = pnlVinylDisc.Height;
            int diameter = Math.Min(w, h) - 6;
            float cx = w / 2f;
            float cy = h / 2f;
            RectangleF discRect = new RectangleF(cx - diameter / 2f, cy - diameter / 2f, diameter, diameter);

            using (GraphicsPath clipPath = new GraphicsPath())
            {
                clipPath.AddEllipse(discRect);
                GraphicsState state = g.Save();
                g.SetClip(clipPath);

                using (Brush discBg = new SolidBrush(Color.FromArgb(28, 28, 34)))
                {
                    g.FillEllipse(discBg, discRect);
                }

                if (currentDiscImage != null)
                {
                    g.TranslateTransform(cx, cy);
                    g.RotateTransform(vinylAngle);

                    float drawSize = diameter * 1.42f;
                    g.DrawImage(currentDiscImage, -drawSize / 2f, -drawSize / 2f, drawSize, drawSize);
                    g.ResetTransform();
                }

                g.Restore(state);
            }

            using (Pen outerPen = new Pen(Color.FromArgb(30, 215, 96), 2.5f))
            {
                g.DrawEllipse(outerPen, discRect);
            }

            float holeRadius = 8f;
            using (Brush holeBrush = new SolidBrush(defaultDarkBg))
            using (Pen holePen = new Pen(Color.FromArgb(220, 220, 220), 1.5f))
            {
                g.FillEllipse(holeBrush, cx - holeRadius, cy - holeRadius, holeRadius * 2f, holeRadius * 2f);
                g.DrawEllipse(holePen, cx - holeRadius, cy - holeRadius, holeRadius * 2f, holeRadius * 2f);
            }
        }

        // Cấu hình nút bán trong suốt có viền màu nhấn và hiệu ứng hover/press
        private void ConfigureTransparentButton(Button btn, Color accentBorderColor)
        {
            ConfigureTransparentControl(btn);
            btn.Tag = accentBorderColor;
            btn.Cursor = Cursors.Hand;
            buttonStates[btn] = (false, false);

            btn.MouseEnter += (s, e) => { buttonStates[btn] = (true, buttonStates[btn].pressed); btn.Invalidate(); };
            btn.MouseLeave += (s, e) => { buttonStates[btn] = (false, false); btn.Invalidate(); };
            btn.MouseDown += (s, e) =>
            {
                if (e.Button == MouseButtons.Left)
                {
                    buttonStates[btn] = (true, true);
                    btn.Invalidate();
                }
            };
            btn.MouseUp += (s, e) =>
            {
                buttonStates[btn] = (btn.ClientRectangle.Contains(e.Location), false);
                btn.Invalidate();
            };
            btn.Paint += TransparentButton_Paint;
        }

        // Vẽ nền bán trong suốt, viền sáng và chữ căn giữa cho nút chức năng
        private void TransparentButton_Paint(object? sender, PaintEventArgs e)
        {
            if (sender is not Button btn)
            {
                return;
            }

            Graphics g = e.Graphics;
            g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
            g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;

            buttonStates.TryGetValue(btn, out var st);
            bool hovered = st.hovered;
            bool pressed = st.pressed;
            Color accent = btn.Tag is Color c ? c : Color.FromArgb(180, 180, 190);

            using (Brush darkBase = new SolidBrush(Color.FromArgb(150, 20, 20, 24)))
            {
                g.FillRectangle(darkBase, 0, 0, btn.Width, btn.Height);
            }

            using (Brush grayOverlay = new SolidBrush(Color.FromArgb(pressed ? 115 : (hovered ? 78 : 18), 145, 150, 160)))
            {
                g.FillRectangle(grayOverlay, 0, 0, btn.Width, btn.Height);
            }

            Color borderColor = hovered || pressed ? Color.FromArgb(225, accent) : Color.FromArgb(120, accent);
            using (Pen borderPen = new Pen(borderColor, hovered || pressed ? 1.5f : 1f))
            {
                g.DrawRectangle(borderPen, 0.5f, 0.5f, Math.Max(1f, btn.Width - 1f), Math.Max(1f, btn.Height - 1f));
            }

            Font btnFont = btn.Font ?? new Font("Segoe UI", 9.5F, FontStyle.Bold);
            TextRenderer.DrawText(
                g,
                btn.Text,
                btnFont,
                new Rectangle(0, 0, btn.Width, btn.Height),
                Color.White,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis
            );
        }

        // Tùy biến TrackBar thành thanh trượt trong suốt có vạch chia và nút kéo tròn
        private void SetupTransparentTrackBar(TrackBar bar, Color activeColor, bool showTicks, bool isVolume)
        {
            ConfigureTransparentControl(bar);
            bar.Cursor = Cursors.Hand;

            bar.MouseDown += (s, e) =>
            {
                if (e.Button == MouseButtons.Left)
                {
                    if (isVolume) isDraggingVolume = true;
                    ApplyTrackBarValueFromMouseX(bar, e.X, isVolume);
                }
            };
            bar.MouseMove += (s, e) =>
            {
                if (e.Button == MouseButtons.Left && (!isVolume || isDraggingVolume))
                {
                    ApplyTrackBarValueFromMouseX(bar, e.X, isVolume);
                }
            };
            bar.MouseUp += (s, e) =>
            {
                if (e.Button == MouseButtons.Left)
                {
                    if (isVolume) isDraggingVolume = false;
                    ApplyTrackBarValueFromMouseX(bar, e.X, isVolume);
                }
            };

            bar.ValueChanged += (s, e) => bar.Invalidate();
            bar.SizeChanged += (s, e) => bar.Invalidate();

            bar.Paint += (s, e) =>
            {
                Graphics g = e.Graphics;
                g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;

                int padding = 10;
                int trackLeft = padding;
                int trackWidth = Math.Max(1, bar.Width - padding * 2);
                int trackY = bar.Height / 2 - 2;
                int trackHeight = 5;

                using (Brush railBg = new SolidBrush(Color.FromArgb(95, 255, 255, 255)))
                {
                    g.FillRectangle(railBg, trackLeft, trackY, trackWidth, trackHeight);
                }

                double range = Math.Max(1, bar.Maximum - bar.Minimum);
                double ratio = Math.Clamp((double)(bar.Value - bar.Minimum) / range, 0.0, 1.0);
                int fillWidth = (int)Math.Round(trackWidth * ratio);

                using (Brush railFg = new SolidBrush(activeColor))
                {
                    g.FillRectangle(railFg, trackLeft, trackY, fillWidth, trackHeight);
                }

                if (showTicks && bar.TickFrequency > 0)
                {
                    int tickCount = Math.Min(45, Math.Max(4, (int)Math.Round(range / bar.TickFrequency)));
                    using (Pen tickPen = new Pen(Color.FromArgb(110, 255, 255, 255), 1f))
                    {
                        int tickTop = trackY + trackHeight + 5;
                        for (int i = 0; i <= tickCount; i++)
                        {
                            int tx = trackLeft + (int)Math.Round((double)i / tickCount * trackWidth);
                            g.DrawLine(tickPen, tx, tickTop, tx, tickTop + 3);
                        }
                    }
                }

                int knobRadius = 7;
                int knobCenterX = trackLeft + fillWidth;
                int knobCenterY = trackY + trackHeight / 2;

                using (Brush knobBrush = new SolidBrush(Color.White))
                using (Pen knobBorder = new Pen(activeColor, 2f))
                {
                    g.FillEllipse(knobBrush, knobCenterX - knobRadius, knobCenterY - knobRadius, knobRadius * 2, knobRadius * 2);
                    g.DrawEllipse(knobBorder, knobCenterX - knobRadius, knobCenterY - knobRadius, knobRadius * 2, knobRadius * 2);
                }
            };
        }

        // Quy đổi tọa độ X chuột trên TrackBar thành giá trị và cập nhật âm lượng nếu là thanh volume
        private void ApplyTrackBarValueFromMouseX(TrackBar bar, int mouseX, bool isVolume)
        {
            int padding = 10;
            int usableWidth = Math.Max(1, bar.Width - padding * 2);
            double ratio = Math.Clamp((double)(mouseX - padding) / usableWidth, 0.0, 1.0);

            int newValue = Math.Clamp(
                (int)Math.Round(ratio * (bar.Maximum - bar.Minimum)) + bar.Minimum,
                bar.Minimum,
                bar.Maximum
            );

            if (bar.Value != newValue)
            {
                bar.Value = newValue;
            }

            if (isVolume)
            {
                playerService.SetVolume(newValue / 100.0f);
                lblVolume.Text = "Âm lượng: " + newValue + "%";
            }

            bar.Invalidate();
        }

        // Đăng ký chuột nhấp/kéo trên thanh tiến trình để tua trực tiếp tới vị trí bất kỳ
        private void SetupProgressSeek()
        {
            trkProgress.MouseDown += (s, e) =>
            {
                if (e.Button == MouseButtons.Left)
                {
                    isDraggingProgress = true;
                    isSeeking = true;
                    SeekByMouseX(e.X);
                }
            };
            trkProgress.MouseMove += (s, e) =>
            {
                if (isDraggingProgress && e.Button == MouseButtons.Left)
                {
                    SeekByMouseX(e.X);
                }
            };
            trkProgress.MouseUp += (s, e) =>
            {
                if (e.Button == MouseButtons.Left && isDraggingProgress)
                {
                    isDraggingProgress = false;
                    SeekByMouseX(e.X);
                    isSeeking = false;
                }
            };
        }

        // Tua bài hát theo vị trí ngang chuột trên thanh tiến trình
        private void SeekByMouseX(int mouseX)
        {
            if (trkProgress.Width <= 0 || playerService.GetTotalTime().TotalSeconds <= 0)
            {
                return;
            }

            int padding = 10;
            int usableWidth = Math.Max(1, trkProgress.Width - padding * 2);
            double ratio = Math.Clamp((double)(mouseX - padding) / usableWidth, 0.0, 1.0);

            trkProgress.Value = Math.Clamp(
                (int)Math.Round(ratio * (trkProgress.Maximum - trkProgress.Minimum)) + trkProgress.Minimum,
                trkProgress.Minimum,
                trkProgress.Maximum
            );

            playerService.SeekToRatio(ratio);
            UpdateTimeDisplay();
            trkProgress.Invalidate();
        }

        // Bật chế độ tự vẽ và nền trong suốt cho control thông qua ControlStyles
        private void ConfigureTransparentControl(Control ctrl)
        {
            MethodInfo? setStyleMethod = ctrl.GetType().GetMethod(
                "SetStyle",
                BindingFlags.Instance | BindingFlags.NonPublic
            );

            if (setStyleMethod != null)
            {
                ControlStyles styles =
                    ControlStyles.UserPaint |
                    ControlStyles.AllPaintingInWmPaint |
                    ControlStyles.DoubleBuffer |
                    ControlStyles.SupportsTransparentBackColor;

                setStyleMethod.Invoke(ctrl, new object[] { styles, true });
            }

            ctrl.BackColor = Color.Transparent;
        }

        // Gỡ bỏ các nút cũ ("Dừng", "Phát lại") nếu còn sót trong cây điều khiển
        private void PurgeRemovedButtonTraces(Control parent)
        {
            for (int i = parent.Controls.Count - 1; i >= 0; i--)
            {
                Control ctrl = parent.Controls[i];
                if (ctrl.HasChildren)
                {
                    PurgeRemovedButtonTraces(ctrl);
                }

                if (ctrl is Button btn && (btn.Text == "Dừng" || btn.Text == "Phát lại"))
                {
                    parent.Controls.RemoveAt(i);
                    btn.Dispose();
                }
            }
        }

        // Khởi tạo giá trị mặc định, tải danh sách nhạc và căn chỉnh giao diện khi mở Form
        private void Form1_Load(object? sender, EventArgs e)
        {
            PurgeRemovedButtonTraces(this);

            chkAutoNext.Checked = true;
            chkRepeatOne.Checked = false;

            if (!isLinkedToHome)
            {
                trkVolume.Minimum = 0;
                trkVolume.Maximum = 100;
                trkVolume.Value = 50;
                playerService.SetVolume(0.5f);
                lblVolume.Text = "Âm lượng: 50%";
            }
            else
            {
                trkVolume.Minimum = 0;
                trkVolume.Maximum = 100;
                int currentVolPercent = Math.Clamp((int)Math.Round(playerService.GetVolume() * 100f), 0, 100);
                trkVolume.Value = currentVolPercent;
                lblVolume.Text = "Âm lượng: " + currentVolPercent + "%";
            }

            trkProgress.Minimum = 0;
            trkProgress.Maximum = 100;
            trkProgress.Value = 0;

            StyleInterface();
            CreateBackHomeButton();
            CreateSpeedButtons();
            CreateBackgroundButton();
            RebuildAutoHideControlsList();

            if (!isLinkedToHome)
            {
                EnsureMusicFolderAndLoad();
            }
            else
            {
                RefreshPlaylistUI();
            }

            ApplySongDiscImage(playlist.GetCurrentSong());
            UpdateVinylSpinState(resetAngle: false);
            UpdateTimeDisplay();
            UpdateStatusDisplay();
            LayoutResponsiveControls();
        }

        // Áp dụng bảng màu tối và kiểu chữ đồng nhất cho giao diện
        private void StyleInterface()
        {
            this.Text = "Ứng dụng nghe nhạc ngoại tuyến - 66130613";
            this.BackgroundImage = null;
            this.BackColor = defaultDarkBg;
            this.ForeColor = Color.FromArgb(240, 240, 240);
            this.Font = new Font("Segoe UI", 9.5F, FontStyle.Regular);

            pnlMarquee.BackColor = Color.Transparent;

            lblStatus.BackColor = Color.Transparent;
            lblStatus.Font = new Font("Segoe UI", 9.5F, FontStyle.Italic);
            lblStatus.ForeColor = Color.FromArgb(220, 220, 220);

            lblTime.BackColor = Color.Transparent;
            lblTime.Font = new Font("Segoe UI", 9.5F, FontStyle.Bold);
            lblTime.ForeColor = Color.FromArgb(245, 245, 245);

            lblVolume.BackColor = Color.Transparent;
            lblVolume.Font = new Font("Segoe UI", 9.5F, FontStyle.Bold);
            lblVolume.ForeColor = Color.FromArgb(245, 245, 245);

            btnPlayPause.BackColor = Color.Transparent;
            btnPlayPause.ForeColor = Color.White;
            btnPlayPause.Font = new Font("Segoe UI", 9.5F, FontStyle.Bold);

            StyleNavButton(btnPrev);
            StyleNavButton(btnNext);
            btnPrev.Text = "◀";
            btnPrev.Font = new Font("Segoe UI", 11F, FontStyle.Bold);
            btnNext.Text = "▶";
            btnNext.Font = new Font("Segoe UI", 11F, FontStyle.Bold);

            chkAutoNext.BackColor = Color.Transparent;
            chkAutoNext.ForeColor = Color.FromArgb(245, 245, 245);

            chkRepeatOne.BackColor = Color.Transparent;
            chkRepeatOne.ForeColor = Color.FromArgb(245, 245, 245);

            foreach (Control ctrl in this.Controls)
            {
                if (ctrl is Panel pnl && pnl != pnlMarquee && pnl.Name != "pnlSpeed" && pnl.Name != "pnlVinylDisc" && pnl.Name != "pnlSongCard")
                {
                    pnl.BackColor = Color.FromArgb(26, 26, 26);
                }
            }
        }

        // Tạo cụm nút chọn tốc độ phát (0.75x, 1x, 1.25x, 1.5x)
        private void CreateSpeedButtons()
        {
            if (this.Controls["pnlSpeed"] is Control existing)
            {
                this.Controls.Remove(existing);
                existing.Dispose();
            }

            FlowLayoutPanel pnlSpeed = new FlowLayoutPanel
            {
                Name = "pnlSpeed",
                Size = new Size(275, 36),
                BackColor = Color.FromArgb(30, 30, 30),
                FlowDirection = FlowDirection.LeftToRight,
                WrapContents = false,
                Padding = new Padding(6, 3, 6, 3)
            };

            Label lblSpeedTitle = new Label
            {
                Text = "Tốc độ:",
                AutoSize = true,
                ForeColor = Color.FromArgb(220, 220, 220),
                Font = new Font("Segoe UI", 9F, FontStyle.Bold),
                Margin = new Padding(0, 6, 6, 0)
            };
            pnlSpeed.Controls.Add(lblSpeedTitle);

            speedButtons = new Button[speedValues.Length];
            for (int i = 0; i < speedValues.Length; i++)
            {
                float spd = speedValues[i];
                Button btnSpd = new Button
                {
                    Text = spd.ToString("0.00").TrimEnd('0').TrimEnd('.') + "x",
                    Tag = spd,
                    Size = new Size(48, 26),
                    Margin = new Padding(2, 1, 2, 0),
                    Cursor = Cursors.Hand,
                    FlatStyle = FlatStyle.Flat,
                    Font = new Font("Segoe UI", 8.5F, FontStyle.Bold)
                };
                btnSpd.FlatAppearance.BorderSize = 1;
                btnSpd.Click += SpeedButton_Click;

                speedButtons[i] = btnSpd;
                pnlSpeed.Controls.Add(btnSpd);
            }

            this.Controls.Add(pnlSpeed);
            pnlSpeed.BringToFront();
            HighlightActiveSpeedButton(playerService.GetSpeed());
        }

        // Tạo nút chọn ảnh đĩa cho bài hát hiện tại
        private void CreateBackgroundButton()
        {
            if (this.Controls["btnPickBg"] is Control existing)
            {
                this.Controls.Remove(existing);
                existing.Dispose();
            }

            Button btnPickBg = new Button
            {
                Name = "btnPickBg",
                Text = "Chọn ảnh đĩa",
                Size = new Size(115, 32),
                Cursor = Cursors.Hand,
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI", 9F, FontStyle.Bold),
                BackColor = Color.FromArgb(45, 45, 55),
                ForeColor = Color.FromArgb(240, 240, 240)
            };
            btnPickBg.FlatAppearance.BorderSize = 1;
            btnPickBg.FlatAppearance.BorderColor = Color.FromArgb(90, 90, 110);
            btnPickBg.Click += BtnPickBg_Click;

            this.Controls.Add(btnPickBg);
            btnPickBg.BringToFront();
        }

        // Mở hộp thoại chọn ảnh, lưu bản sao vào thư mục "backgrounds" và áp dụng lên đĩa/thẻ bài hát
        private void BtnPickBg_Click(object? sender, EventArgs e)
        {
            Song? targetSong = playlist.GetCurrentSong();

            if (targetSong == null)
            {
                MessageBox.Show(
                    "Hãy chọn hoặc thêm một bài hát trước khi đặt ảnh đĩa.",
                    "Thông báo",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Information
                );
                return;
            }

            using (OpenFileDialog dialog = new OpenFileDialog())
            {
                dialog.Title = "Chọn ảnh đĩa cho bài: " + targetSong.GetDisplayInfo();
                dialog.Filter = "Tệp hình ảnh (*.jpg;*.jpeg;*.png;*.bmp;*.webp)|*.jpg;*.jpeg;*.png;*.bmp;*.webp";
                dialog.Multiselect = false;

                if (dialog.ShowDialog() == DialogResult.OK)
                {
                    string chosenImage = dialog.FileName;

                    try
                    {
                        bool savedInHomeLibrary = homeForm != null &&
                            homeForm.TrySaveDiscImageForSong(targetSong, chosenImage);

                        if (!savedInHomeLibrary)
                        {
                            Directory.CreateDirectory(AppPaths.BackgroundsDir);
                            string songBaseName = ArtistLibraryService.ToSlug(targetSong.Title);
                            if (string.IsNullOrWhiteSpace(songBaseName))
                                songBaseName = "song-" + Guid.NewGuid().ToString("N")[..8];

                            string ext = Path.GetExtension(chosenImage).ToLowerInvariant();
                            string savedPath = Path.Combine(AppPaths.BackgroundsDir, songBaseName + ext);
                            File.Copy(chosenImage, savedPath, overwrite: true);
                            targetSong.BackgroundImagePath = savedPath;
                        }
                    }
                    catch (Exception ex)
                    {
                        MessageBox.Show("Không thể lưu ảnh đĩa:\n" + ex.Message,
                            "Lỗi lưu ảnh", MessageBoxButtons.OK, MessageBoxIcon.Error);
                        return;
                    }

                    ApplySongDiscImage(targetSong);
                }
            }
        }

        private void SpeedButton_Click(object? sender, EventArgs e)
        {
            if (sender is Button btn && btn.Tag is float spd)
            {
                playerService.SetSpeed(spd);
                HighlightActiveSpeedButton(spd);
            }
        }

        // Làm nổi bật nút tốc độ đang được chọn
        private void HighlightActiveSpeedButton(float activeSpeed)
        {
            foreach (Button btn in speedButtons)
            {
                if (btn.Tag is float spd && Math.Abs(spd - activeSpeed) < 0.01f)
                {
                    btn.BackColor = Color.FromArgb(30, 215, 96);
                    btn.ForeColor = Color.Black;
                    btn.FlatAppearance.BorderColor = Color.FromArgb(30, 215, 96);
                }
                else
                {
                    btn.BackColor = Color.FromArgb(42, 42, 42);
                    btn.ForeColor = Color.FromArgb(235, 235, 235);
                    btn.FlatAppearance.BorderColor = Color.FromArgb(75, 75, 75);
                }
            }
        }

        // Nạp ảnh đại diện của bài hát (tạo bản sao Bitmap để tránh khóa file trên đĩa) và vẽ lại đĩa/thẻ
        private void ApplySongDiscImage(Song? song)
        {
            currentDiscImage?.Dispose();
            currentDiscImage = null;

            if (song != null && song.HasBackgroundImage())
            {
                try
                {
                    using (Image temp = Image.FromFile(song.BackgroundImagePath))
                    {
                        currentDiscImage = new Bitmap(temp);
                    }
                }
                catch
                {
                    currentDiscImage = null;
                }
            }

            pnlVinylDisc?.Invalidate();
            pnlSongCard?.Invalidate();
        }

        private void StyleNavButton(Button btn)
        {
            btn.FlatStyle = FlatStyle.Flat;
            btn.FlatAppearance.BorderSize = 1;
            btn.FlatAppearance.BorderColor = Color.FromArgb(70, 70, 70);
            btn.FlatAppearance.MouseOverBackColor = Color.FromArgb(60, 60, 60);
            btn.FlatAppearance.MouseDownBackColor = Color.FromArgb(80, 80, 80);
            btn.BackColor = Color.FromArgb(38, 38, 38);
            btn.ForeColor = Color.FromArgb(240, 240, 240);
            btn.Font = new Font("Segoe UI", 9.5F, FontStyle.Bold);
            btn.Cursor = Cursors.Hand;
        }

        // Thiết lập chữ cho thanh chạy tiêu đề; tự cuộn ngang nếu chữ dài hơn khung
        private void SetMarqueeText(string text)
        {
            marqueeText = text ?? "";
            Size textSize = TextRenderer.MeasureText(marqueeText, marqueeFont);

            if (textSize.Width > pnlMarquee.Width - 10)
            {
                isMarqueeNeeded = true;
                marqueeX = pnlMarquee.Width;
                tmrMarquee.Start();
            }
            else
            {
                isMarqueeNeeded = false;
                marqueeX = Math.Max(5f, (pnlMarquee.Width - textSize.Width) / 2f);
                tmrMarquee.Stop();
            }

            pnlMarquee.Invalidate();
        }

        // Dịch chuyển chữ chạy từ phải sang trái và lặp lại khi chạy hết khung
        private void TmrMarquee_Tick(object? sender, EventArgs e)
        {
            if (!isMarqueeNeeded)
            {
                return;
            }

            marqueeX -= 2.0f;
            Size textSize = TextRenderer.MeasureText(marqueeText, marqueeFont);

            if (marqueeX + textSize.Width < 0)
            {
                marqueeX = pnlMarquee.Width;
            }

            pnlMarquee.Invalidate();
        }

        // Tự vẽ nội dung chữ lên panel pnlMarquee mỗi khi cần hiển thị hoặc cập nhật vị trí/nội dung
        private void PnlMarquee_Paint(object? sender, PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;

            using (Brush textBrush = new SolidBrush(Color.FromArgb(30, 215, 96)))
            {
                float yPos = Math.Max(0f, (pnlMarquee.Height - marqueeFont.Height) / 2.0f);
                g.DrawString(marqueeText, marqueeFont, textBrush, marqueeX, yPos);
            }
        }

        // Đảm bảo thư mục "music" tồn tại và nạp danh sách nhạc ngoại tuyến
        private void EnsureMusicFolderAndLoad()
        {
            if (!Directory.Exists(musicFolderPath))
            {
                Directory.CreateDirectory(musicFolderPath);
            }

            playlist.Songs.Clear();
            playlist.CurrentIndex = 0;
            playlist.LoadFromFolder(musicFolderPath);
            RefreshPlaylistUI();
        }

        // Đồng bộ tiêu đề marquee và thẻ bài hát theo bài hát hiện tại
        private void RefreshPlaylistUI()
        {
            if (playlist.Songs.Count > 0 && playlist.CurrentIndex >= 0 && playlist.CurrentIndex < playlist.Songs.Count)
            {
                Song? current = playlist.GetCurrentSong();
                if (current != null)
                {
                    SetMarqueeText("Bài hiện tại: " + current.GetDisplayInfo());
                }
            }
            else
            {
                SetMarqueeText("Chưa có bài hát nào trong thư mục music");
            }

            pnlSongCard?.Invalidate();
        }

        // Phát bài hát tại vị trí index và cập nhật toàn bộ giao diện liên quan
        private void PlaySongAtIndex(int index)
        {
            if (index < 0 || index >= playlist.Songs.Count)
            {
                return;
            }

            playlist.CurrentIndex = index;
            Song? targetSong = playlist.GetCurrentSong();
            if (targetSong == null)
            {
                return;
            }

            ApplySongDiscImage(targetSong);
            try
            {
                playerService.Play(targetSong.FilePath);
                tmrMarquee.Start();
                SetMarqueeText("Đang phát: " + targetSong.GetDisplayInfo());
                UpdateVinylSpinState(resetAngle: true);
                UpdateStatusDisplay();
                UpdateTimeDisplay();
            }
            catch (Exception ex)
            {
                tmrMarquee.Stop();
                UpdateVinylSpinState(resetAngle: true);
                UpdateStatusDisplay();
                MessageBox.Show("Không thể phát bài hát này:\n" + ex.Message,
                    "Lỗi phát nhạc", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        // Chuyển đổi giữa Phát / Tạm dừng / Phát tiếp hoặc phát bài hiện tại
        private void BtnPlayPause_Click(object? sender, EventArgs e)
        {
            string currentStatus = playerService.GetStatus();

            if (currentStatus == "Playing")
            {
                playerService.Pause();
                tmrMarquee.Stop();
                UpdateVinylSpinState(resetAngle: false);
                UpdateStatusDisplay();
            }
            else if (currentStatus == "Paused")
            {
                playerService.Resume();
                tmrMarquee.Start();
                UpdateVinylSpinState(resetAngle: false);
                UpdateStatusDisplay();
            }
            else if (playlist.Songs.Count > 0)
            {
                int startIdx = Math.Clamp(playlist.CurrentIndex, 0, playlist.Songs.Count - 1);
                PlaySongAtIndex(startIdx);
            }
            else
            {
                MessageBox.Show(
                    "Thư mục 'music' hiện chưa có tệp .mp3 hoặc .wav nào.\nHãy thêm bài hát ở Trang chủ rồi thử lại.",
                    "Thông báo",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Information
                );
            }
        }

        private void BtnPrev_Click(object? sender, EventArgs e)
        {
            if (playlist.Songs.Count == 0)
            {
                return;
            }

            playlist.PrevSong();
            PlaySongAtIndex(playlist.CurrentIndex);
        }

        private void BtnNext_Click(object? sender, EventArgs e)
        {
            if (playlist.Songs.Count == 0)
            {
                return;
            }

            playlist.NextSong();
            PlaySongAtIndex(playlist.CurrentIndex);
        }

        private void TrkVolume_Scroll(object? sender, EventArgs e)
        {
            int volPercent = trkVolume.Value;
            playerService.SetVolume(volPercent / 100.0f);
            lblVolume.Text = "Âm lượng: " + volPercent + "%";
            trkVolume.Invalidate();
        }

        private void TmrPlayer_Tick(object? sender, EventArgs e)
        {
            if (!isSeeking && !isDraggingProgress)
            {
                UpdateTimeDisplay();
            }
        }

        // Hiển thị lỗi thiết bị/luồng âm thanh trên UI thread và đồng bộ trạng thái trình phát.
        private void PlayerService_PlaybackError(object? sender, AudioPlaybackErrorEventArgs e)
        {
            if (IsDisposed || !IsHandleCreated) return;
            try
            {
                BeginInvoke(new Action(() =>
                {
                    if (IsDisposed) return;
                    tmrMarquee.Stop();
                    UpdateVinylSpinState(resetAngle: true);
                    UpdateStatusDisplay();
                    MessageBox.Show("Thiết bị phát âm thanh gặp lỗi:\n" + e.Exception.Message,
                        "Lỗi âm thanh", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }));
            }
            catch (InvalidOperationException) { }
        }

        // Đưa xử lý hết bài về UI thread bất đồng bộ để tránh xung đột với luồng dừng của WaveOut
        private void PlayerService_PlaybackFinished(object? sender, EventArgs e)
        {
            if (this.IsDisposed || !this.IsHandleCreated)
            {
                return;
            }

            if (this.InvokeRequired)
            {
                this.BeginInvoke(new Action(HandlePlaybackFinished));
            }
            else
            {
                HandlePlaybackFinished();
            }
        }

        // Xử lý khi bài hát kết thúc: lặp 1 bài, tự chuyển bài kế tiếp hoặc dừng hẳn
        private void HandlePlaybackFinished()
        {
            if (this.IsDisposed)
            {
                return;
            }

            tmrMarquee.Stop();
            trkProgress.Value = 0;

            if (chkRepeatOne.Checked && playlist.Songs.Count > 0)
            {
                int repeatIndex = Math.Clamp(playlist.CurrentIndex, 0, playlist.Songs.Count - 1);
                PlaySongAtIndex(repeatIndex);
                return;
            }

            if (chkAutoNext.Checked && playlist.Songs.Count > 0)
            {
                playlist.NextSong();
                PlaySongAtIndex(playlist.CurrentIndex);
                return;
            }

            UpdateVinylSpinState(resetAngle: true);
            UpdateStatusDisplay();
            UpdateTimeDisplay();
        }

        private void UpdateStatusDisplay()
        {
            string st = playerService.GetStatus();
            if (st == "Playing")
            {
                lblStatus.Text = "Trạng thái: Đang phát";
                btnPlayPause.Text = "Tạm dừng";
            }
            else if (st == "Paused")
            {
                lblStatus.Text = "Trạng thái: Đã tạm dừng";
                btnPlayPause.Text = "Phát tiếp";
            }
            else
            {
                lblStatus.Text = "Trạng thái: Đã dừng";
                btnPlayPause.Text = "Phát";
            }

            btnPlayPause.Invalidate();
        }

        // Cập nhật nhãn thời gian chạy/tổng và vị trí thanh tiến trình theo tiến độ phát
        private void UpdateTimeDisplay()
        {
            TimeSpan current = playerService.GetCurrentTime();
            TimeSpan total = playerService.GetTotalTime();

            lblTime.Text = "Thời gian: " + playerService.FormatTime(current) + " / " + playerService.FormatTime(total);

            if (!isDraggingProgress && !isSeeking)
            {
                trkProgress.Value = total.TotalSeconds > 0
                    ? Math.Clamp((int)((current.TotalSeconds / total.TotalSeconds) * 100), 0, 100)
                    : 0;
                trkProgress.Invalidate();
            }
        }

        // Nếu đang liên kết với TrangChu và người dùng bấm đóng Form1 thì chỉ ẩn đi để giữ nhạc phát tiếp; ngược lại giải phóng toàn bộ tài nguyên
        private void Form1_FormClosing(object? sender, FormClosingEventArgs e)
        {
            if (isLinkedToHome && e.CloseReason == CloseReason.UserClosing && homeForm != null && !homeForm.IsDisposed)
            {
                e.Cancel = true;
                ReturnToHome();
                return;
            }

            playerService.PlaybackFinished -= PlayerService_PlaybackFinished;
            playerService.PlaybackError -= PlayerService_PlaybackError;

            playerTimer?.Stop();
            playerTimer?.Dispose();
            playerTimer = null;

            tmrMarquee.Stop();
            marqueeFont.Dispose();

            vinylTimer?.Stop();
            vinylTimer?.Dispose();
            vinylTimer = null;

            hoverVisibilityTimer?.Stop();
            hoverVisibilityTimer?.Dispose();
            hoverVisibilityTimer = null;

            slideAnimTimer?.Stop();
            slideAnimTimer?.Dispose();
            slideAnimTimer = null;

            playerService.Stop();
            currentDiscImage?.Dispose();
            currentDiscImage = null;
        }

        private void lblStatus_Click(object sender, EventArgs e)
        {

        }
    }
}
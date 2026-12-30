using MusicPlayer_66130613;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Linq;
using System.Windows.Forms;

namespace Musicplayer_66130613
{
    public partial class Form1 : Form
    {
        private readonly Playlist playlist;
        private readonly AudioPlayerService playerService;
        private readonly TrangChu? homeForm;
        private readonly bool isLinkedToHome;
        private readonly string musicFolderPath;

        private Button? btnBackHome;
        private Panel? pnlVolumePill;
        private System.Windows.Forms.Timer? volumeAnimTimer;
        private float volPillWidth = 44f;
        private float volPillTargetWidth = 44f;
        private int volumeBeforeMute = 50;

        private bool isHoverProgress;
        private bool isHoverVolume;

        private bool isSeeking;
        private bool isDraggingProgress;
        private bool isDraggingVolume;

        private string marqueeText = "";
        private float marqueeX = 5f;
        private bool isMarqueeNeeded;
        private int lastMarqueeLayoutWidth = -1;
        private readonly Font marqueeFont = new Font("Segoe UI", 12F, FontStyle.Bold);

        private System.Windows.Forms.Timer? playerTimer;
        private readonly float[] speedValues = { 0.75f, 1.0f, 1.25f, 1.5f };

        private Button? btnGearSettings;
        private Panel? pnlGearPopup;
        private Panel? pnlGearMainMenu;
        private Panel? pnlGearSpeedMenu;
        private Label? lblGearSpeedSummary;
        private Label? lblSpeedBigValue;
        private TrackBar? trkSpeedPopup;
        private bool isSyncingSpeedUi;
        private Panel? swAutoNext;
        private Panel? swRepeatOne;

        private readonly Color defaultDarkBg = Color.FromArgb(18, 18, 18);
        private readonly Color accentGreen = Color.FromArgb(30, 215, 96);
        private readonly Color accentBlue = Color.FromArgb(14, 165, 233);

        private Panel? pnlVinylDisc;
        private System.Windows.Forms.Timer? vinylTimer;
        private readonly Stopwatch vinylStopwatch = new Stopwatch();
        private long lastVinylElapsedMs;
        private float vinylAngle;
        private Image? currentDiscImage;

        private Panel? pnlSongCard;

        private System.Windows.Forms.Timer? hoverVisibilityTimer;
        private bool controlsVisible = true;
        private readonly List<Control> autoHideControls = new List<Control>();
        private readonly Dictionary<Control, Point> targetControlPositions = new Dictionary<Control, Point>();

        public Form1()
        {
            InitializeComponent();
            playlist = new Playlist();
            playerService = new AudioPlayerService();
            musicFolderPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "music");
            isLinkedToHome = false;
            SetupEvents();
        }

        public Form1(TrangChu home, Playlist sharedPlaylist, AudioPlayerService sharedPlayerService)
        {
            InitializeComponent();
            homeForm = home;
            playlist = sharedPlaylist;
            playerService = sharedPlayerService;
            musicFolderPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "music");
            isLinkedToHome = true;
            SetupEvents();
        }

        private static void EnableDoubleBuffered(Control? ctrl)
        {
            if (ctrl == null) return;
            typeof(Control).GetProperty(
                "DoubleBuffered",
                System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic
            )?.SetValue(ctrl, true);
        }

        private static void ForceOwnerDrawTrackBar(TrackBar bar)
        {
            typeof(Control).GetMethod(
                "SetStyle",
                System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic
            )?.Invoke(bar, new object[]
            {
                ControlStyles.UserPaint |
                ControlStyles.AllPaintingInWmPaint |
                ControlStyles.OptimizedDoubleBuffer,
                true
            });

            typeof(Control).GetMethod(
                "UpdateStyles",
                System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic
            )?.Invoke(bar, null);

            bar.Invalidate();
        }

        public void PlaySongFromHome(int index)
        {
            RefreshPlaylistUI();
            PlaySongAtIndex(index);
        }

        private void ReturnToHome()
        {
            CloseGearPopup();
            if (homeForm != null && !homeForm.IsDisposed)
            {
                this.Hide();
                homeForm.Show();
                homeForm.BringToFront();
            }
        }

        private void CreateBackHomeButton()
        {
            if (this.Controls["btnBackHome"] is Control existing)
            {
                this.Controls.Remove(existing);
                existing.Dispose();
                btnBackHome = null;
            }

            if (!isLinkedToHome) return;

            btnBackHome = new Button
            {
                Name = "btnBackHome",
                Text = "← Trang chủ",
                Size = new Size(112, 32),
                ForeColor = Color.White,
                BackColor = Color.FromArgb(32, 33, 38),
                Font = new Font("Segoe UI", 9.5F, FontStyle.Bold),
                FlatStyle = FlatStyle.Flat,
                Cursor = Cursors.Hand,
                TabStop = false
            };
            btnBackHome.FlatAppearance.BorderSize = 0;
            btnBackHome.FlatAppearance.MouseOverBackColor = Color.FromArgb(32, 33, 38);
            btnBackHome.FlatAppearance.MouseDownBackColor = Color.FromArgb(32, 33, 38);
            btnBackHome.Click += (s, e) => ReturnToHome();
            btnBackHome.Paint += BackHomeButton_Paint;
            btnBackHome.MouseEnter += (s, e) => btnBackHome.Invalidate();
            btnBackHome.MouseLeave += (s, e) => btnBackHome.Invalidate();

            this.Controls.Add(btnBackHome);
            btnBackHome.BringToFront();
        }

        private void BackHomeButton_Paint(object? sender, PaintEventArgs e)
        {
            if (sender is not Button btn) return;

            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;

            bool hovered = btn.ClientRectangle.Contains(btn.PointToClient(Cursor.Position));
            bool pressed = Control.MouseButtons == MouseButtons.Left && hovered;

            RectangleF rect = new RectangleF(1f, 1f, btn.Width - 2f, btn.Height - 2f);
            using GraphicsPath path = CreateRoundedRectanglePath(rect.X, rect.Y, rect.Width, rect.Height, 9f);

            Color fill = pressed ? Color.FromArgb(72, 75, 86) : (hovered ? Color.FromArgb(54, 56, 65) : Color.FromArgb(32, 33, 38));
            Color border = hovered ? Color.FromArgb(200, accentGreen) : Color.FromArgb(75, 255, 255, 255);

            using Brush bgBrush = new SolidBrush(fill);
            using Pen borderPen = new Pen(border, 1.1f);
            g.FillPath(bgBrush, path);
            g.DrawPath(borderPen, path);

            TextRenderer.DrawText(
                g,
                btn.Text,
                btn.Font,
                new Rectangle(0, 0, btn.Width, btn.Height),
                Color.White,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter
            );
        }

        private void CreateVolumePill()
        {
            if (this.Controls["btnMuteVolume"] is Control oldBtn)
            {
                this.Controls.Remove(oldBtn);
                oldBtn.Dispose();
            }
            if (this.Controls["pnlVolumePill"] is Control oldPill)
            {
                this.Controls.Remove(oldPill);
                oldPill.Dispose();
                pnlVolumePill = null;
            }

            pnlVolumePill = new Panel
            {
                Name = "pnlVolumePill",
                Size = new Size(44, 40),
                BackColor = defaultDarkBg,
                Cursor = Cursors.Hand,
                TabStop = false
            };
            EnableDoubleBuffered(pnlVolumePill);

            pnlVolumePill.MouseEnter += (s, e) => UpdateVolumePillTarget();
            pnlVolumePill.MouseLeave += (s, e) => UpdateVolumePillTarget();
            pnlVolumePill.MouseDown += (s, e) =>
            {
                if (e.Button != MouseButtons.Left) return;
                if (e.X <= 42)
                {
                    ToggleMuteVolume();
                }
                else
                {
                    isDraggingVolume = true;
                    SetVolumeFromPillX(e.X);
                }
            };
            pnlVolumePill.MouseMove += (s, e) =>
            {
                if (isDraggingVolume && e.Button == MouseButtons.Left)
                    SetVolumeFromPillX(e.X);
            };
            pnlVolumePill.MouseUp += (s, e) =>
            {
                if (e.Button == MouseButtons.Left)
                {
                    isDraggingVolume = false;
                    UpdateVolumePillTarget();
                }
            };
            pnlVolumePill.Paint += VolumePill_Paint;

            this.Controls.Add(pnlVolumePill);
            pnlVolumePill.BringToFront();

            volumeAnimTimer?.Stop();
            volumeAnimTimer?.Dispose();
            volumeAnimTimer = new System.Windows.Forms.Timer { Interval = 16 };
            volumeAnimTimer.Tick += (s, e) =>
            {
                if (this.IsDisposed || pnlVolumePill == null || pnlVolumePill.IsDisposed) return;

                UpdateVolumePillTarget();
                float diff = volPillTargetWidth - volPillWidth;
                if (Math.Abs(diff) < 0.8f)
                {
                    if (Math.Abs(volPillWidth - volPillTargetWidth) > 0.001f)
                    {
                        volPillWidth = volPillTargetWidth;
                        LayoutBottomControls();
                    }
                    return;
                }

                volPillWidth += diff * 0.28f;
                LayoutBottomControls();
            };
            volumeAnimTimer.Start();
        }

        private void UpdateVolumePillTarget()
        {
            if (pnlVolumePill == null || pnlVolumePill.IsDisposed) return;
            bool inside = pnlVolumePill.ClientRectangle.Contains(pnlVolumePill.PointToClient(Cursor.Position));
            volPillTargetWidth = (inside || isDraggingVolume) ? 182f : 44f;
        }

        private void SetVolumeFromPillX(int x)
        {
            if (pnlVolumePill == null) return;
            int trackLeft = 46;
            int trackRight = pnlVolumePill.Width - 18;
            double ratio = Math.Clamp((double)(x - trackLeft) / Math.Max(1, trackRight - trackLeft), 0.0, 1.0);
            int val = (int)Math.Round(ratio * 100.0);

            if (val > 0) volumeBeforeMute = val;
            trkVolume.Value = val;
            playerService.SetVolume(val / 100.0f);
            lblVolume.Text = val + "%";
            pnlVolumePill.Invalidate();
        }

        private void ToggleMuteVolume()
        {
            if (trkVolume.Value > 0)
            {
                volumeBeforeMute = trkVolume.Value;
                trkVolume.Value = 0;
                playerService.SetVolume(0f);
                lblVolume.Text = "0%";
            }
            else
            {
                int restore = volumeBeforeMute > 0 ? volumeBeforeMute : 50;
                trkVolume.Value = restore;
                playerService.SetVolume(restore / 100.0f);
                lblVolume.Text = restore + "%";
            }
            pnlVolumePill?.Invalidate();
            trkVolume.Invalidate();
        }

        private void VolumePill_Paint(object? sender, PaintEventArgs e)
        {
            if (pnlVolumePill == null) return;

            Graphics g = e.Graphics;
            g.Clear(defaultDarkBg);
            g.SmoothingMode = SmoothingMode.AntiAlias;

            int w = pnlVolumePill.Width;
            int h = pnlVolumePill.Height;
            bool expanded = w > 56 || isDraggingVolume;

            RectangleF pillRect = new RectangleF(0.5f, 0.5f, w - 1f, h - 1f);
            using GraphicsPath path = CreateRoundedRectanglePath(pillRect.X, pillRect.Y, pillRect.Width, pillRect.Height, h / 2f);
            using Brush bg = new SolidBrush(expanded ? Color.FromArgb(46, 48, 56) : Color.FromArgb(36, 37, 44));
            using Pen border = new Pen(expanded ? Color.FromArgb(145, accentGreen) : Color.FromArgb(95, 255, 255, 255), 1.15f);
            g.FillPath(bg, path);
            g.DrawPath(border, path);

            float cx = 20f;
            float cy = h / 2f;
            PointF[] speaker =
            {
                new PointF(cx - 6f, cy - 3.5f),
                new PointF(cx - 1.5f, cy - 3.5f),
                new PointF(cx + 3.5f, cy - 7.5f),
                new PointF(cx + 3.5f, cy + 7.5f),
                new PointF(cx - 1.5f, cy + 3.5f),
                new PointF(cx - 6f, cy + 3.5f)
            };
            using Brush white = new SolidBrush(Color.White);
            g.FillPolygon(white, speaker);

            int vol = trkVolume.Value;
            using Pen wavePen = new Pen(vol == 0 ? Color.FromArgb(248, 113, 113) : Color.White, 1.8f)
            {
                StartCap = LineCap.Round,
                EndCap = LineCap.Round
            };
            if (vol == 0)
            {
                g.DrawLine(wavePen, cx + 6.5f, cy - 3.5f, cx + 11.5f, cy + 3.5f);
                g.DrawLine(wavePen, cx + 11.5f, cy - 3.5f, cx + 6.5f, cy + 3.5f);
            }
            else
            {
                g.DrawArc(wavePen, cx + 4.5f, cy - 5.5f, 6f, 11f, -55f, 110f);
                if (vol >= 50)
                    g.DrawArc(wavePen, cx + 7f, cy - 8.5f, 9f, 17f, -55f, 110f);
            }

            if (expanded && w > 82)
            {
                int trackLeft = 46;
                int trackRight = w - 18;
                int trackW = Math.Max(10, trackRight - trackLeft);
                int trackY = h / 2;

                using Pen railBg = new Pen(Color.FromArgb(95, 255, 255, 255), 3f)
                {
                    StartCap = LineCap.Round,
                    EndCap = LineCap.Round
                };
                g.DrawLine(railBg, trackLeft, trackY, trackRight, trackY);

                double ratio = Math.Clamp(vol / 100.0, 0.0, 1.0);
                float knobX = trackLeft + (float)(trackW * ratio);

                using Pen railFg = new Pen(accentGreen, 3f)
                {
                    StartCap = LineCap.Round,
                    EndCap = LineCap.Round
                };
                g.DrawLine(railFg, trackLeft, trackY, knobX, trackY);

                float r = 6.5f;
                using Brush knobBrush = new SolidBrush(Color.White);
                using Pen knobRing = new Pen(accentGreen, 1.6f);
                g.FillEllipse(knobBrush, knobX - r, trackY - r, r * 2f, r * 2f);
                g.DrawEllipse(knobRing, knobX - r, trackY - r, r * 2f, r * 2f);
            }
        }

        private void SetupEvents()
        {
            this.KeyPreview = true;
            this.DoubleBuffered = true;
            this.KeyDown += Form1_KeyDown;
            this.Load += Form1_Load;
            this.FormClosing += Form1_FormClosing;
            this.SizeChanged += Form1_SizeChanged;
            this.MouseDown += (s, e) => CloseGearPopupIfOutside(e.Location);

            btnPlayPause.Click += BtnPlayPause_Click;
            btnPrev.Click += BtnPrev_Click;
            btnNext.Click += BtnNext_Click;
            trkVolume.Scroll += TrkVolume_Scroll;

            SetupProgressSeek();
            SetupCustomTrackBar(trkProgress, accentGreen, isVolume: false);
            SetupCustomTrackBar(trkVolume, accentBlue, isVolume: true);

            StyleTimePillLabel();
            StyleVolumeLabel();

            tmrMarquee.Interval = 30;
            tmrMarquee.Tick += TmrMarquee_Tick;

            playerTimer = new System.Windows.Forms.Timer { Interval = 300 };
            playerTimer.Tick += TmrPlayer_Tick;
            playerTimer.Start();

            playerService.PlaybackFinished += PlayerService_PlaybackFinished;

            pnlMarquee.BackColor = defaultDarkBg;
            EnableDoubleBuffered(pnlMarquee);
            EnableDoubleBuffered(lblStatus);
            pnlMarquee.Paint += PnlMarquee_Paint;

            SetupPlayPauseButton();
            SetupNavRoundButton(btnPrev, isNext: false);
            SetupNavRoundButton(btnNext, isNext: true);

            SetupSongCard();
            SetupVinylDisc();
            SetupHoverVisibilityWatcher();
        }

        private void StyleTimePillLabel()
        {
            lblTime.AutoSize = false;
            lblTime.Dock = DockStyle.None;
            lblTime.RightToLeft = RightToLeft.No;
            lblTime.TextAlign = ContentAlignment.MiddleCenter;
            lblTime.ForeColor = Color.White;
            lblTime.Font = new Font("Segoe UI", 9.5F, FontStyle.Bold);
            lblTime.BackColor = defaultDarkBg;
            lblTime.Paint -= LblTime_Paint;
            lblTime.Paint += LblTime_Paint;
        }

        private void LblTime_Paint(object? sender, PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.Clear(defaultDarkBg);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;

            RectangleF r = new RectangleF(0.5f, 0.5f, lblTime.Width - 1f, lblTime.Height - 1f);
            float rad = Math.Min(r.Height / 2f, 16f);
            using GraphicsPath path = CreateRoundedRectanglePath(r.X, r.Y, r.Width, r.Height, rad);
            using Brush bg = new SolidBrush(Color.FromArgb(34, 35, 40));
            using Pen border = new Pen(Color.FromArgb(75, 255, 255, 255), 1f);
            g.FillPath(bg, path);
            g.DrawPath(border, path);

            TextRenderer.DrawText(
                g,
                lblTime.Text,
                lblTime.Font,
                lblTime.ClientRectangle,
                Color.White,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter
            );
        }

        private void StyleVolumeLabel()
        {
            lblVolume.AutoSize = false;
            lblVolume.Dock = DockStyle.None;
            lblVolume.RightToLeft = RightToLeft.No;
            lblVolume.TextAlign = ContentAlignment.MiddleLeft;
            lblVolume.ForeColor = Color.FromArgb(225, 228, 235);
            lblVolume.Font = new Font("Segoe UI", 9.5F, FontStyle.Bold);
            lblVolume.BackColor = defaultDarkBg;
            lblVolume.Visible = false;
        }

        private void SetupPlayPauseButton()
        {
            btnPlayPause.FlatStyle = FlatStyle.Flat;
            btnPlayPause.FlatAppearance.BorderSize = 0;
            btnPlayPause.BackColor = defaultDarkBg;
            btnPlayPause.Cursor = Cursors.Hand;
            btnPlayPause.Text = "";
            btnPlayPause.TabStop = false;

            btnPlayPause.SizeChanged += (s, e) => ApplyCircularRegion(btnPlayPause);
            btnPlayPause.MouseEnter += (s, e) => btnPlayPause.Invalidate();
            btnPlayPause.MouseLeave += (s, e) => btnPlayPause.Invalidate();
            btnPlayPause.MouseDown += (s, e) => btnPlayPause.Invalidate();
            btnPlayPause.MouseUp += (s, e) => btnPlayPause.Invalidate();
            btnPlayPause.Paint += PlayPauseButton_Paint;
        }

        private void PlayPauseButton_Paint(object? sender, PaintEventArgs e)
        {
            if (sender is not Button btn) return;

            Graphics g = e.Graphics;
            g.Clear(defaultDarkBg);
            g.SmoothingMode = SmoothingMode.AntiAlias;

            bool hovered = btn.ClientRectangle.Contains(btn.PointToClient(Cursor.Position));
            bool pressed = Control.MouseButtons == MouseButtons.Left && hovered;
            bool isPlaying = playerService.GetStatus() == "Playing";

            float d = Math.Min(btn.Width, btn.Height);
            RectangleF circle = new RectangleF(1.5f, 1.5f, d - 3f, d - 3f);

            Color fill = pressed ? Color.FromArgb(78, 82, 92) : (hovered ? Color.FromArgb(62, 65, 75) : Color.FromArgb(36, 37, 44));
            Color border = isPlaying ? Color.FromArgb(220, accentGreen) : Color.FromArgb(95, 255, 255, 255);

            using Brush bg = new SolidBrush(fill);
            using Pen pen = new Pen(border, 1.5f);
            g.FillEllipse(bg, circle);
            g.DrawEllipse(pen, circle);

            float cx = btn.Width / 2f;
            float cy = btn.Height / 2f;
            using Brush iconBrush = new SolidBrush(Color.White);

            if (isPlaying)
            {
                float barW = d * 0.11f;
                float barH = d * 0.35f;
                float gap = d * 0.10f;
                g.FillRectangle(iconBrush, cx - gap / 2f - barW, cy - barH / 2f, barW, barH);
                g.FillRectangle(iconBrush, cx + gap / 2f, cy - barH / 2f, barW, barH);
            }
            else
            {
                float r = d * 0.21f;
                PointF[] tri =
                {
                    new PointF(cx - r * 0.62f, cy - r),
                    new PointF(cx + r * 1.05f, cy),
                    new PointF(cx - r * 0.62f, cy + r)
                };
                g.FillPolygon(iconBrush, tri);
            }
        }

        private void SetupNavRoundButton(Button btn, bool isNext)
        {
            btn.FlatStyle = FlatStyle.Flat;
            btn.FlatAppearance.BorderSize = 0;
            btn.BackColor = defaultDarkBg;
            btn.Cursor = Cursors.Hand;
            btn.Text = "";
            btn.TabStop = false;
            btn.Tag = isNext;

            btn.SizeChanged += (s, e) => ApplyCircularRegion(btn);
            btn.MouseEnter += (s, e) => btn.Invalidate();
            btn.MouseLeave += (s, e) => btn.Invalidate();
            btn.MouseDown += (s, e) => btn.Invalidate();
            btn.MouseUp += (s, e) => btn.Invalidate();
            btn.Paint += NavRoundButton_Paint;
        }

        private void NavRoundButton_Paint(object? sender, PaintEventArgs e)
        {
            if (sender is not Button btn) return;

            Graphics g = e.Graphics;
            g.Clear(defaultDarkBg);
            g.SmoothingMode = SmoothingMode.AntiAlias;

            bool hovered = btn.ClientRectangle.Contains(btn.PointToClient(Cursor.Position));
            bool pressed = Control.MouseButtons == MouseButtons.Left && hovered;
            bool isNext = btn.Tag is bool b && b;

            float d = Math.Min(btn.Width, btn.Height);
            RectangleF circle = new RectangleF(1.5f, 1.5f, d - 3f, d - 3f);

            Color fill = pressed ? Color.FromArgb(95, 98, 112) : (hovered ? Color.FromArgb(72, 75, 88) : Color.FromArgb(42, 44, 52));
            Color border = hovered ? Color.FromArgb(220, accentGreen) : Color.FromArgb(110, 255, 255, 255);

            using Brush bg = new SolidBrush(fill);
            using Pen pen = new Pen(border, 1.3f);
            g.FillEllipse(bg, circle);
            g.DrawEllipse(pen, circle);

            float cx = btn.Width / 2f;
            float cy = btn.Height / 2f;
            float size = d * 0.22f;

            PointF[] arrow = isNext
                ? new[] { new PointF(cx - size * 0.55f, cy - size), new PointF(cx + size * 0.9f, cy), new PointF(cx - size * 0.55f, cy + size) }
                : new[] { new PointF(cx + size * 0.55f, cy - size), new PointF(cx - size * 0.9f, cy), new PointF(cx + size * 0.55f, cy + size) };

            using Brush arrowBrush = new SolidBrush(Color.White);
            g.FillPolygon(arrowBrush, arrow);
        }

        private void ApplyCircularRegion(Button btn)
        {
            int size = Math.Min(btn.Width, btn.Height);
            if (size <= 2) return;

            using GraphicsPath path = new GraphicsPath();
            path.AddEllipse(0, 0, size, size);
            Region? old = btn.Region;
            btn.Region = new Region(path);
            old?.Dispose();
        }

        private void SetupCustomTrackBar(TrackBar bar, Color activeColor, bool isVolume)
        {
            bar.AutoSize = false;
            bar.BackColor = defaultDarkBg;
            bar.Cursor = Cursors.Hand;
            bar.TickStyle = TickStyle.None;
            ForceOwnerDrawTrackBar(bar);
            bar.HandleCreated += (s, e) => ForceOwnerDrawTrackBar(bar);

            bar.MouseEnter += (s, e) =>
            {
                if (isVolume) isHoverVolume = true;
                else isHoverProgress = true;
                bar.Invalidate();
            };
            bar.MouseLeave += (s, e) =>
            {
                if (isVolume) isHoverVolume = false;
                else isHoverProgress = false;
                bar.Invalidate();
            };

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
                    ApplyTrackBarValueFromMouseX(bar, e.X, isVolume);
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
                g.Clear(defaultDarkBg);
                g.SmoothingMode = SmoothingMode.AntiAlias;

                bool activeHover = isVolume ? (isHoverVolume || isDraggingVolume) : (isHoverProgress || isDraggingProgress);
                int pad = 10;
                int trackLeft = pad;
                int trackWidth = Math.Max(1, bar.Width - pad * 2);
                int trackH = activeHover ? 6 : 4;
                int trackY = (bar.Height - trackH) / 2;

                using GraphicsPath railPath = CreateRoundedRectanglePath(trackLeft, trackY, trackWidth, trackH, trackH / 2f);
                using Brush railBg = new SolidBrush(Color.FromArgb(65, 255, 255, 255));
                g.FillPath(railBg, railPath);

                double range = Math.Max(1, bar.Maximum - bar.Minimum);
                double ratio = Math.Clamp((double)(bar.Value - bar.Minimum) / range, 0.0, 1.0);
                int fillW = Math.Max(trackH, (int)Math.Round(trackWidth * ratio));

                using GraphicsPath fillPath = CreateRoundedRectanglePath(trackLeft, trackY, fillW, trackH, trackH / 2f);
                using Brush railFg = new SolidBrush(activeColor);
                g.FillPath(railFg, fillPath);

                int knobX = trackLeft + (int)Math.Round(trackWidth * ratio);
                int knobY = bar.Height / 2;
                int knobR = activeHover ? 7 : 5;

                if (activeHover)
                {
                    using Brush halo = new SolidBrush(Color.FromArgb(65, activeColor));
                    g.FillEllipse(halo, knobX - knobR - 4, knobY - knobR - 4, (knobR + 4) * 2, (knobR + 4) * 2);
                }

                using Brush knobBrush = new SolidBrush(Color.White);
                using Pen knobBorder = new Pen(activeColor, 2f);
                g.FillEllipse(knobBrush, knobX - knobR, knobY - knobR, knobR * 2, knobR * 2);
                g.DrawEllipse(knobBorder, knobX - knobR, knobY - knobR, knobR * 2, knobR * 2);
            };
        }

        private void ApplyTrackBarValueFromMouseX(TrackBar bar, int mouseX, bool isVolume)
        {
            int pad = 10;
            int usable = Math.Max(1, bar.Width - pad * 2);
            double ratio = Math.Clamp((double)(mouseX - pad) / usable, 0.0, 1.0);

            int newValue = Math.Clamp(
                (int)Math.Round(ratio * (bar.Maximum - bar.Minimum)) + bar.Minimum,
                bar.Minimum,
                bar.Maximum
            );

            if (bar.Value != newValue)
            {
                bar.Value = newValue;
                bar.Invalidate();
            }

            if (isVolume)
            {
                if (newValue > 0) volumeBeforeMute = newValue;
                playerService.SetVolume(newValue / 100.0f);
                lblVolume.Text = newValue + "%";
                pnlVolumePill?.Invalidate();
            }
        }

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
                if (isDraggingProgress && e.Button == MouseButtons.Left) SeekByMouseX(e.X);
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

        private void SeekByMouseX(int mouseX)
        {
            if (trkProgress.Width <= 0 || playerService.GetTotalTime().TotalSeconds <= 0) return;

            int pad = 10;
            int usable = Math.Max(1, trkProgress.Width - pad * 2);
            double ratio = Math.Clamp((double)(mouseX - pad) / usable, 0.0, 1.0);

            int nextVal = Math.Clamp(
                (int)Math.Round(ratio * (trkProgress.Maximum - trkProgress.Minimum)) + trkProgress.Minimum,
                trkProgress.Minimum,
                trkProgress.Maximum
            );
            if (trkProgress.Value != nextVal)
            {
                trkProgress.Value = nextVal;
                trkProgress.Invalidate();
            }
            playerService.SeekToRatio(ratio);
            UpdateTimeDisplay();
        }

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
                BackColor = defaultDarkBg
            };
            EnableDoubleBuffered(pnlSongCard);
            pnlSongCard.Paint += PnlSongCard_Paint;
            this.Controls.Add(pnlSongCard);
            pnlSongCard.BringToFront();
        }

        private void PnlSongCard_Paint(object? sender, PaintEventArgs e)
        {
            if (pnlSongCard == null) return;

            Graphics g = e.Graphics;
            g.Clear(defaultDarkBg);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;

            int w = pnlSongCard.Width;
            int h = pnlSongCard.Height;
            RectangleF rect = new RectangleF(1f, 1f, w - 2f, h - 2f);
            using GraphicsPath path = CreateRoundedRectanglePath(rect.X, rect.Y, rect.Width, rect.Height, 12f);
            using Brush bg = new SolidBrush(Color.FromArgb(28, 28, 34));
            using Pen border = new Pen(Color.FromArgb(90, 255, 255, 255), 1.1f);
            g.FillPath(bg, path);
            g.DrawPath(border, path);

            int coverSize = 48;
            RectangleF coverRect = new RectangleF(9f, (h - coverSize) / 2f, coverSize, coverSize);
            using GraphicsPath clip = CreateRoundedRectanglePath(coverRect.X, coverRect.Y, coverRect.Width, coverRect.Height, 8f);
            GraphicsState st = g.Save();
            g.SetClip(clip);
            g.Clear(Color.FromArgb(45, 45, 54));
            if (currentDiscImage != null) g.DrawImage(currentDiscImage, coverRect);
            g.Restore(st);

            Song? song = playlist.GetCurrentSong();
            string title = song != null ? song.Title : "Chưa chọn bài hát";
            string artist = song != null ? song.Artist : "—";

            int textLeft = (int)(coverRect.Right + 12);
            int textW = Math.Max(40, w - textLeft - 12);
            using Font titleFont = new Font("Segoe UI", 10.5F, FontStyle.Bold);
            using Font artistFont = new Font("Segoe UI", 9F);
            TextRenderer.DrawText(g, title, titleFont, new Rectangle(textLeft, 10, textW, 22), Color.White, TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
            TextRenderer.DrawText(g, artist, artistFont, new Rectangle(textLeft, 33, textW, 20), Color.FromArgb(185, 190, 200), TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
        }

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
                Size = new Size(300, 300),
                BackColor = defaultDarkBg
            };
            EnableDoubleBuffered(pnlVinylDisc);
            pnlVinylDisc.Paint += PnlVinylDisc_Paint;
            this.Controls.Add(pnlVinylDisc);
            pnlVinylDisc.BringToFront();

            vinylTimer = new System.Windows.Forms.Timer { Interval = 16 };
            vinylTimer.Tick += VinylTimer_Tick;
        }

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
            long now = vinylStopwatch.ElapsedMilliseconds;
            double dt = Math.Max(0.0, (now - lastVinylElapsedMs) / 1000.0);
            lastVinylElapsedMs = now;
            vinylAngle = (vinylAngle + (float)(dt * 36.0)) % 360f;
            pnlVinylDisc?.Invalidate();
        }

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

        private void PnlVinylDisc_Paint(object? sender, PaintEventArgs e)
        {
            if (pnlVinylDisc == null) return;

            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.InterpolationMode = InterpolationMode.Bilinear;

            int diameter = Math.Min(pnlVinylDisc.Width, pnlVinylDisc.Height) - 6;
            float cx = pnlVinylDisc.Width / 2f;
            float cy = pnlVinylDisc.Height / 2f;
            RectangleF discRect = new RectangleF(cx - diameter / 2f, cy - diameter / 2f, diameter, diameter);

            using GraphicsPath clip = new GraphicsPath();
            clip.AddEllipse(discRect);
            GraphicsState st = g.Save();
            g.SetClip(clip);
            using (Brush bg = new SolidBrush(Color.FromArgb(28, 28, 34))) g.FillEllipse(bg, discRect);

            if (currentDiscImage != null)
            {
                g.TranslateTransform(cx, cy);
                g.RotateTransform(vinylAngle);
                float drawSize = diameter * 1.15f;
                g.DrawImage(currentDiscImage, -drawSize / 2f, -drawSize / 2f, drawSize, drawSize);
                g.ResetTransform();
            }
            g.Restore(st);

            using Pen outer = new Pen(accentGreen, 2.5f);
            g.DrawEllipse(outer, discRect);

            float holeR = 8f;
            using Brush holeBg = new SolidBrush(defaultDarkBg);
            using Pen holePen = new Pen(Color.FromArgb(220, 220, 220), 1.5f);
            g.FillEllipse(holeBg, cx - holeR, cy - holeR, holeR * 2f, holeR * 2f);
            g.DrawEllipse(holePen, cx - holeR, cy - holeR, holeR * 2f, holeR * 2f);
        }

        private GraphicsPath CreateRoundedRectanglePath(float x, float y, float width, float height, float radius)
        {
            GraphicsPath path = new GraphicsPath();
            float r = Math.Min(radius, Math.Min(width, height) / 2f);
            float d = r * 2f;
            path.AddArc(x, y, d, d, 180, 90);
            path.AddArc(x + width - d, y, d, d, 270, 90);
            path.AddArc(x + width - d, y + height - d, d, d, 0, 90);
            path.AddArc(x, y + height - d, d, d, 90, 90);
            path.CloseFigure();
            return path;
        }

        private void SetupHoverVisibilityWatcher()
        {
            hoverVisibilityTimer = new System.Windows.Forms.Timer { Interval = 150 };
            hoverVisibilityTimer.Tick += HoverVisibilityTimer_Tick;
            hoverVisibilityTimer.Start();
        }

        private void RebuildAutoHideControlsList()
        {
            autoHideControls.Clear();
            Control?[] items =
            {
                btnBackHome, btnPrev, btnNext,
                trkProgress, lblTime, btnPlayPause,
                pnlVolumePill, btnGearSettings
            };
            foreach (Control? c in items)
            {
                if (c != null && !autoHideControls.Contains(c)) autoHideControls.Add(c);
            }
        }

        private void HoverVisibilityTimer_Tick(object? sender, EventArgs e)
        {
            if (this.IsDisposed || !this.IsHandleCreated) return;

            bool popupOpen = pnlGearPopup?.Visible == true;
            bool inside = this.WindowState != FormWindowState.Minimized &&
                this.RectangleToScreen(this.ClientRectangle).Contains(Cursor.Position);
            bool activeOrNull = Form.ActiveForm == this || Form.ActiveForm == null;
            bool shouldShow = inside || isDraggingProgress || isDraggingVolume || popupOpen || !activeOrNull;

            if (shouldShow == controlsVisible) return;
            controlsVisible = shouldShow;

            foreach (Control ctrl in autoHideControls)
            {
                if (ctrl.IsDisposed) continue;
                if (targetControlPositions.TryGetValue(ctrl, out Point basePos) && ctrl.Location != basePos)
                    ctrl.Location = basePos;
                if (ctrl.Visible != controlsVisible)
                {
                    ctrl.Visible = controlsVisible;
                    ctrl.Invalidate();
                }
            }
        }

        private void Form1_SizeChanged(object? sender, EventArgs e) => LayoutResponsiveControls();

        private void LayoutBottomControls()
        {
            int w = this.ClientSize.Width;
            int h = this.ClientSize.Height;
            if (w <= 200 || h <= 200) return;

            int marginX = Math.Clamp((int)(w * 0.025), 20, 64);
            int bottomFooterY = Math.Max(260, h - 52);
            int progressHeight = 24;
            int progressY = Math.Max(180, bottomFooterY - 66);

            int rowY = progressY + progressHeight + 12;
            int playSize = 40;
            int gap = 10;
            int playX = marginX;

            int pillWidthNow = (int)Math.Round(volPillWidth);
            int volX = playX + playSize + gap;

            if (pnlVolumePill != null && !pnlVolumePill.IsDisposed)
            {
                Point volPos = new Point(volX, rowY);
                targetControlPositions[pnlVolumePill] = volPos;
                if (pnlVolumePill.Size.Width != pillWidthNow || pnlVolumePill.Location != volPos)
                {
                    pnlVolumePill.SuspendLayout();
                    pnlVolumePill.Size = new Size(pillWidthNow, playSize);
                    pnlVolumePill.Location = volPos;
                    pnlVolumePill.ResumeLayout(false);
                    pnlVolumePill.Invalidate();
                }
            }

            int timeW = 176;
            int timeH = 36;
            int timeX = volX + pillWidthNow + gap;
            Point timePos = new Point(timeX, rowY + (playSize - timeH) / 2);
            targetControlPositions[lblTime] = timePos;

            if (lblTime.Size.Width != timeW || lblTime.Location != timePos)
            {
                lblTime.Size = new Size(timeW, timeH);
                lblTime.Location = timePos;
                lblTime.Invalidate();
            }

            trkProgress.SendToBack();
            btnPlayPause.BringToFront();
            pnlVolumePill?.BringToFront();
            lblTime.BringToFront();
        }

        private void LayoutResponsiveControls()
        {
            int w = this.ClientSize.Width;
            int h = this.ClientSize.Height;
            if (w <= 200 || h <= 200) return;

            int marginX = Math.Clamp((int)(w * 0.025), 20, 64);

            if (btnBackHome != null)
            {
                btnBackHome.Anchor = AnchorStyles.None;
                SetTargetPosition(btnBackHome, new Point(marginX, 16));
            }

            int marqueeWidth = Math.Clamp((int)(w * 0.44), 280, 780);
            pnlMarquee.Size = new Size(marqueeWidth, 34);
            pnlMarquee.Location = new Point((w - marqueeWidth) / 2, 16);
            lblStatus.Location = new Point((w - lblStatus.Width) / 2, pnlMarquee.Bottom + 4);

            int bottomFooterY = Math.Max(260, h - 52);
            if (btnGearSettings != null)
            {
                btnGearSettings.Anchor = AnchorStyles.None;
                SetTargetPosition(
                    btnGearSettings,
                    new Point(Math.Max(marginX, w - marginX - btnGearSettings.Width), bottomFooterY + 2)
                );
            }

            int progressHeight = 24;
            int progressY = Math.Max(180, bottomFooterY - 66);
            trkProgress.Anchor = AnchorStyles.None;
            trkProgress.AutoSize = false;
            trkProgress.Size = new Size(Math.Max(160, w - marginX * 2), progressHeight);
            SetTargetPosition(trkProgress, new Point(marginX, progressY));

            trkVolume.Visible = false;
            lblVolume.Visible = false;

            int rowY = progressY + progressHeight + 12;
            int playSize = 40;

            btnPlayPause.Anchor = AnchorStyles.None;
            btnPlayPause.Size = new Size(playSize, playSize);
            ApplyCircularRegion(btnPlayPause);
            SetTargetPosition(btnPlayPause, new Point(marginX, rowY));

            LayoutBottomControls();

            chkAutoNext.Visible = false;
            chkRepeatOne.Visible = false;

            int centerTop = lblStatus.Bottom + 16;
            int centerBottom = progressY - 18;
            int centerHeight = Math.Max(140, centerBottom - centerTop);

            int discSize = Math.Clamp((int)(Math.Min(w * 0.26, centerHeight * 0.90)), 140, 360);
            if (pnlVinylDisc != null)
            {
                pnlVinylDisc.Size = new Size(discSize, discSize);
                pnlVinylDisc.Location = new Point(
                    (w - discSize) / 2,
                    centerTop + Math.Max(0, (centerHeight - discSize) / 2)
                );
                pnlVinylDisc.Invalidate();
            }

            if (pnlSongCard != null)
            {
                int cardWidth = Math.Clamp((int)(w * 0.24), 240, 380);
                pnlSongCard.Size = new Size(cardWidth, 66);
                int topAnchorY = btnBackHome != null ? btnBackHome.Bottom + 12 : 56;
                pnlSongCard.Location = new Point(marginX, Math.Max(topAnchorY, lblStatus.Bottom + 8));
                pnlSongCard.Invalidate();
            }

            int navSize = 54;
            btnPrev.Size = new Size(navSize, navSize);
            btnNext.Size = new Size(navSize, navSize);
            ApplyCircularRegion(btnPrev);
            ApplyCircularRegion(btnNext);

            int navY = pnlVinylDisc != null
                ? pnlVinylDisc.Top + (pnlVinylDisc.Height - navSize) / 2
                : centerTop + centerHeight / 2 - navSize / 2;

            int navGap = Math.Clamp((int)(w * 0.08), 56, 150);
            int prevX = pnlVinylDisc != null ? Math.Max(marginX, pnlVinylDisc.Left - navGap - navSize) : marginX;
            int nextX = pnlVinylDisc != null ? Math.Min(w - marginX - navSize, pnlVinylDisc.Right + navGap) : w - marginX - navSize;

            SetTargetPosition(btnPrev, new Point(prevX, navY));
            SetTargetPosition(btnNext, new Point(nextX, navY));

            foreach (Control ctrl in autoHideControls)
            {
                if (!ctrl.IsDisposed && targetControlPositions.TryGetValue(ctrl, out Point basePos) && ctrl.Location != basePos)
                    ctrl.Location = basePos;
            }

            if (pnlGearPopup?.Visible == true)
            {
                pnlGearPopup.BringToFront();
                PositionGearPopup();
            }

            if (pnlMarquee.Width != lastMarqueeLayoutWidth)
            {
                lastMarqueeLayoutWidth = pnlMarquee.Width;
                SetMarqueeText(marqueeText);
            }
        }

        private void PositionGearPopup()
        {
            if (pnlGearPopup == null || btnGearSettings == null) return;
            Point gearPos = targetControlPositions.TryGetValue(btnGearSettings, out Point p) ? p : btnGearSettings.Location;
            int popX = Math.Clamp(gearPos.X + btnGearSettings.Width - pnlGearPopup.Width, 16, Math.Max(16, this.ClientSize.Width - pnlGearPopup.Width - 16));
            int popY = Math.Max(16, gearPos.Y - pnlGearPopup.Height - 10);
            pnlGearPopup.Location = new Point(popX, popY);
            pnlGearPopup.BringToFront();
        }

        private void SetTargetPosition(Control? ctrl, Point target)
        {
            if (ctrl != null) targetControlPositions[ctrl] = target;
        }

        private void Form1_KeyDown(object? sender, KeyEventArgs e)
        {
            if (e.Alt || e.Control || e.Shift) return;
            if (e.KeyCode == Keys.Escape && pnlGearPopup?.Visible == true) { CloseGearPopup(); e.Handled = true; return; }

            switch (e.KeyCode)
            {
                case Keys.Space: e.Handled = e.SuppressKeyPress = true; BtnPlayPause_Click(this, EventArgs.Empty); break;
                case Keys.Left: e.Handled = e.SuppressKeyPress = true; SeekBySeconds(-10.0); break;
                case Keys.Right: e.Handled = e.SuppressKeyPress = true; SeekBySeconds(10.0); break;
                case Keys.Up: e.Handled = e.SuppressKeyPress = true; AdjustVolumeByStep(5); break;
                case Keys.Down: e.Handled = e.SuppressKeyPress = true; AdjustVolumeByStep(-5); break;
                case Keys.M: e.Handled = e.SuppressKeyPress = true; ToggleMuteVolume(); break;
            }
        }

        private void SeekBySeconds(double deltaSeconds)
        {
            TimeSpan total = playerService.GetTotalTime();
            if (total.TotalSeconds <= 0) return;
            double ratio = Math.Clamp((playerService.GetCurrentTime().TotalSeconds + deltaSeconds) / total.TotalSeconds, 0.0, 1.0);
            playerService.SeekToRatio(ratio);
            if (!isDraggingProgress && !isSeeking) trkProgress.Value = (int)Math.Round(ratio * 100.0);
            UpdateTimeDisplay();
            trkProgress.Invalidate();
        }

        private void AdjustVolumeByStep(int delta)
        {
            int v = Math.Clamp(trkVolume.Value + delta, trkVolume.Minimum, trkVolume.Maximum);
            if (v == trkVolume.Value) return;
            if (v > 0) volumeBeforeMute = v;
            trkVolume.Value = v;
            playerService.SetVolume(v / 100.0f);
            lblVolume.Text = v + "%";
            pnlVolumePill?.Invalidate();
        }

        private void Form1_Load(object? sender, EventArgs e)
        {
            chkAutoNext.Checked = true;
            chkRepeatOne.Checked = false;

            trkVolume.Minimum = 0;
            trkVolume.Maximum = 100;
            if (!isLinkedToHome)
            {
                trkVolume.Value = 50;
                volumeBeforeMute = 50;
                playerService.SetVolume(0.5f);
                lblVolume.Text = "50%";
            }
            else
            {
                int vol = Math.Clamp((int)Math.Round(playerService.GetVolume() * 100f), 0, 100);
                trkVolume.Value = vol;
                if (vol > 0) volumeBeforeMute = vol;
                lblVolume.Text = vol + "%";
            }

            trkProgress.Minimum = 0;
            trkProgress.Maximum = 100;
            trkProgress.Value = 0;

            StyleInterface();
            CreateBackHomeButton();
            CreateVolumePill();
            CreateGearSettingsButtonAndPopup();
            RebuildAutoHideControlsList();

            if (!isLinkedToHome) EnsureMusicFolderAndLoad();
            else RefreshPlaylistUI();

            ApplySongDiscImage(playlist.GetCurrentSong());
            UpdateVinylSpinState(resetAngle: false);
            UpdateTimeDisplay();
            UpdateStatusDisplay();
            SyncGearPopupState(playerService.GetSpeed());
            LayoutResponsiveControls();
        }

        private void StyleInterface()
        {
            this.Text = "Ứng dụng nghe nhạc ngoại tuyến - 66130613";
            this.BackgroundImage = null;
            this.BackColor = defaultDarkBg;
            this.ForeColor = Color.FromArgb(240, 240, 240);
            this.Font = new Font("Segoe UI", 9.5F);

            lblStatus.BackColor = defaultDarkBg;
            lblStatus.Font = new Font("Segoe UI", 9.5F, FontStyle.Italic);
            lblStatus.ForeColor = Color.FromArgb(220, 220, 220);

            StyleTimePillLabel();
            StyleVolumeLabel();

            chkAutoNext.Visible = false;
            chkRepeatOne.Visible = false;
        }

        private void CreateGearSettingsButtonAndPopup()
        {
            if (this.Controls["btnGearSettings"] is Control oldBtn) { this.Controls.Remove(oldBtn); oldBtn.Dispose(); }
            if (this.Controls["pnlGearPopup"] is Control oldPop) { this.Controls.Remove(oldPop); oldPop.Dispose(); }

            btnGearSettings = new Button
            {
                Name = "btnGearSettings",
                Size = new Size(46, 40),
                Cursor = Cursors.Hand,
                FlatStyle = FlatStyle.Flat,
                Text = ""
            };
            btnGearSettings.FlatAppearance.BorderSize = 0;
            btnGearSettings.Paint += GearButton_Paint;
            btnGearSettings.Click += (s, e) => ToggleGearPopup();
            this.Controls.Add(btnGearSettings);

            pnlGearPopup = new Panel
            {
                Name = "pnlGearPopup",
                Size = new Size(340, 296),
                Visible = false,
                BackColor = Color.FromArgb(30, 31, 36)
            };
            pnlGearPopup.Paint += (s, e) =>
            {
                Graphics g = e.Graphics;
                g.SmoothingMode = SmoothingMode.AntiAlias;
                RectangleF r = new RectangleF(0.5f, 0.5f, pnlGearPopup.Width - 1f, pnlGearPopup.Height - 1f);
                using GraphicsPath path = CreateRoundedRectanglePath(r.X, r.Y, r.Width, r.Height, 14f);
                using Brush bg = new SolidBrush(Color.FromArgb(242, 30, 31, 36));
                using Pen border = new Pen(Color.FromArgb(120, 255, 255, 255), 1.1f);
                g.FillPath(bg, path);
                g.DrawPath(border, path);
            };

            BuildGearMainMenu();
            BuildGearSpeedMenu();
            this.Controls.Add(pnlGearPopup);
        }

        private void BuildGearMainMenu()
        {
            if (pnlGearPopup == null) return;
            pnlGearMainMenu = new Panel { Size = pnlGearPopup.Size, BackColor = Color.Transparent };

            int rowW = pnlGearPopup.Width - 24;
            Panel rowSpeed = CreateGearActionRow(14, rowW, "◔", "Tốc độ phát", "1.0 >", out lblGearSpeedSummary, (s, e) => ShowGearSpeedView());
            Panel rowAutoNext = CreateToggleSettingRow(78, "⇄", "Tự động chuyển bài", chkAutoNext.Checked, v => chkAutoNext.Checked = v, out swAutoNext);
            Panel rowRepeat = CreateToggleSettingRow(142, "↻", "Lặp lại", chkRepeatOne.Checked, v => chkRepeatOne.Checked = v, out swRepeatOne);
            Panel rowPickImage = CreateGearActionRow(206, rowW, "🖼", "Chọn ảnh đĩa", "›", out _, (s, e) =>
            {
                CloseGearPopup();
                PickBackgroundImage();
            });

            pnlGearMainMenu.Controls.AddRange(new Control[] { rowSpeed, rowAutoNext, rowRepeat, rowPickImage });
            pnlGearPopup.Controls.Add(pnlGearMainMenu);
        }

        private Panel CreateGearActionRow(int y, int width, string icon, string title, string trailing, out Label trailingLabel, EventHandler onClick)
        {
            Panel row = new Panel { Location = new Point(12, y), Size = new Size(width, 52), Cursor = Cursors.Hand, BackColor = Color.Transparent };
            row.Paint += (s, e) => DrawGearRowCard(e.Graphics, row.ClientRectangle);

            Label lblIcon = new Label { Text = icon, Location = new Point(12, 11), Size = new Size(28, 30), ForeColor = Color.White, Font = new Font("Segoe UI", 13F, FontStyle.Bold), TextAlign = ContentAlignment.MiddleCenter, BackColor = Color.Transparent };
            Label lblTitle = new Label { Text = title, Location = new Point(46, 13), Size = new Size(165, 26), ForeColor = Color.White, Font = new Font("Segoe UI", 10F, FontStyle.Bold), TextAlign = ContentAlignment.MiddleLeft, BackColor = Color.Transparent };
            trailingLabel = new Label { Text = trailing, Location = new Point(width - 82, 13), Size = new Size(70, 26), ForeColor = Color.FromArgb(205, 208, 216), Font = new Font("Segoe UI", 9.5F, FontStyle.Bold), TextAlign = ContentAlignment.MiddleRight, BackColor = Color.Transparent };

            row.Click += onClick; lblIcon.Click += onClick; lblTitle.Click += onClick; trailingLabel.Click += onClick;
            row.Controls.AddRange(new Control[] { lblIcon, lblTitle, trailingLabel });
            return row;
        }

        private Panel CreateToggleSettingRow(int y, string icon, string title, bool initialState, Action<bool> onChanged, out Panel switchControl)
        {
            int width = (pnlGearPopup?.Width ?? 340) - 24;
            Panel row = new Panel { Location = new Point(12, y), Size = new Size(width, 52), BackColor = Color.Transparent };
            row.Paint += (s, e) => DrawGearRowCard(e.Graphics, row.ClientRectangle);

            Label lblIcon = new Label { Text = icon, Location = new Point(12, 11), Size = new Size(28, 30), ForeColor = Color.White, Font = new Font("Segoe UI", 13F, FontStyle.Bold), TextAlign = ContentAlignment.MiddleCenter, BackColor = Color.Transparent };
            Label lblTitle = new Label { Text = title, Location = new Point(46, 13), Size = new Size(195, 26), ForeColor = Color.White, Font = new Font("Segoe UI", 10F, FontStyle.Bold), TextAlign = ContentAlignment.MiddleLeft, BackColor = Color.Transparent };

            Panel toggle = new Panel { Location = new Point(width - 66, 12), Size = new Size(52, 28), Cursor = Cursors.Hand, BackColor = Color.Transparent, Tag = initialState };
            toggle.Paint += (s, e) =>
            {
                Graphics g = e.Graphics;
                g.SmoothingMode = SmoothingMode.AntiAlias;
                bool isOn = toggle.Tag is bool b && b;
                RectangleF track = new RectangleF(0.5f, 0.5f, toggle.Width - 1f, toggle.Height - 1f);
                using GraphicsPath path = CreateRoundedRectanglePath(track.X, track.Y, track.Width, track.Height, track.Height / 2f);
                using Brush brush = new SolidBrush(isOn ? accentGreen : Color.FromArgb(95, 98, 108));
                g.FillPath(brush, path);

                float knobSize = toggle.Height - 6f;
                float knobX = isOn ? toggle.Width - knobSize - 3f : 3f;
                using Brush knobBrush = new SolidBrush(Color.White);
                g.FillEllipse(knobBrush, knobX, 3f, knobSize, knobSize);
            };

            EventHandler flip = (s, e) =>
            {
                bool next = !(toggle.Tag is bool b && b);
                toggle.Tag = next;
                toggle.Invalidate();
                onChanged(next);
            };
            toggle.Click += flip; row.Click += flip; lblTitle.Click += flip; lblIcon.Click += flip;

            switchControl = toggle;
            row.Controls.AddRange(new Control[] { lblIcon, lblTitle, toggle });
            return row;
        }

        private void BuildGearSpeedMenu()
        {
            if (pnlGearPopup == null) return;
            pnlGearSpeedMenu = new Panel { Size = pnlGearPopup.Size, Visible = false, BackColor = Color.Transparent };

            Button btnBackSpeed = new Button { Text = "‹  Tốc độ phát", Location = new Point(10, 8), Size = new Size(165, 32), FlatStyle = FlatStyle.Flat, ForeColor = Color.White, BackColor = Color.Transparent, Font = new Font("Segoe UI", 10F, FontStyle.Bold), TextAlign = ContentAlignment.MiddleLeft, Cursor = Cursors.Hand };
            btnBackSpeed.FlatAppearance.BorderSize = 0;
            btnBackSpeed.Click += (s, e) => ShowGearMainMenu();

            lblSpeedBigValue = new Label { Text = "1.00x", Location = new Point(0, 42), Size = new Size(pnlGearPopup.Width, 34), ForeColor = Color.White, Font = new Font("Segoe UI", 16F, FontStyle.Bold), TextAlign = ContentAlignment.MiddleCenter, BackColor = Color.Transparent };

            Button btnMinus = new Button { Text = "-", Location = new Point(14, 86), Size = new Size(34, 34), FlatStyle = FlatStyle.Flat, BackColor = Color.FromArgb(62, 65, 74), ForeColor = Color.White, Font = new Font("Segoe UI", 13F, FontStyle.Bold), Cursor = Cursors.Hand };
            btnMinus.FlatAppearance.BorderSize = 0;
            btnMinus.Click += (s, e) => ApplyPlaybackSpeed((float)Math.Round(playerService.GetSpeed() - 0.05f, 2));

            trkSpeedPopup = new TrackBar { Location = new Point(54, 88), Size = new Size(pnlGearPopup.Width - 108, 36), Minimum = 50, Maximum = 200, Value = 100, TickFrequency = 25, BackColor = Color.FromArgb(30, 31, 36) };
            trkSpeedPopup.Scroll += (s, e) => { if (!isSyncingSpeedUi) ApplyPlaybackSpeed(trkSpeedPopup.Value / 100f); };

            Button btnPlus = new Button { Text = "+", Location = new Point(pnlGearPopup.Width - 48, 86), Size = new Size(34, 34), FlatStyle = FlatStyle.Flat, BackColor = Color.FromArgb(62, 65, 74), ForeColor = Color.White, Font = new Font("Segoe UI", 13F, FontStyle.Bold), Cursor = Cursors.Hand };
            btnPlus.FlatAppearance.BorderSize = 0;
            btnPlus.Click += (s, e) => ApplyPlaybackSpeed((float)Math.Round(playerService.GetSpeed() + 0.05f, 2));

            int chipGap = 8;
            int chipW = (pnlGearPopup.Width - 28 - chipGap * (speedValues.Length - 1)) / speedValues.Length;
            for (int i = 0; i < speedValues.Length; i++)
            {
                float spd = speedValues[i];
                Button btnChip = new Button
                {
                    Text = spd.ToString("0.00").TrimEnd('0').TrimEnd('.') + "x",
                    Tag = spd,
                    Location = new Point(14 + i * (chipW + chipGap), 144),
                    Size = new Size(chipW, 38),
                    FlatStyle = FlatStyle.Flat,
                    Font = new Font("Segoe UI", 9.5F, FontStyle.Bold),
                    Cursor = Cursors.Hand
                };
                btnChip.FlatAppearance.BorderSize = 1;
                btnChip.Click += (s, e) => ApplyPlaybackSpeed(spd);
                pnlGearSpeedMenu.Controls.Add(btnChip);
            }

            pnlGearSpeedMenu.Controls.AddRange(new Control[] { btnBackSpeed, lblSpeedBigValue, btnMinus, trkSpeedPopup, btnPlus });
            pnlGearPopup.Controls.Add(pnlGearSpeedMenu);
        }

        private void DrawGearRowCard(Graphics g, Rectangle rect)
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            RectangleF r = new RectangleF(0.5f, 0.5f, rect.Width - 1f, rect.Height - 1f);
            using GraphicsPath path = CreateRoundedRectanglePath(r.X, r.Y, r.Width, r.Height, 11f);
            using Brush brush = new SolidBrush(Color.FromArgb(52, 54, 62));
            g.FillPath(brush, path);
        }

        private void GearButton_Paint(object? sender, PaintEventArgs e)
        {
            if (sender is not Button btn) return;

            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            bool open = pnlGearPopup?.Visible == true;

            Color bgColor = open ? Color.FromArgb(85, 88, 102) : Color.FromArgb(175, 42, 44, 52);
            Color borderColor = open ? Color.FromArgb(200, accentGreen) : Color.FromArgb(110, 255, 255, 255);

            RectangleF pill = new RectangleF(0.5f, 0.5f, btn.Width - 1f, btn.Height - 1f);
            using GraphicsPath pillPath = CreateRoundedRectanglePath(pill.X, pill.Y, pill.Width, pill.Height, pill.Height / 2f);
            using Brush bg = new SolidBrush(bgColor);
            using Pen border = new Pen(borderColor, 1.1f);
            g.FillPath(bg, pillPath);
            g.DrawPath(border, pillPath);

            float cx = btn.Width / 2f;
            float cy = btn.Height / 2f;
            int teeth = 6;
            float outerR = 11.2f;
            float innerR = 8.4f;

            using GraphicsPath gearPath = new GraphicsPath();
            List<PointF> pts = new List<PointF>();
            for (int i = 0; i < teeth; i++)
            {
                double baseA = i * (Math.PI * 2.0 / teeth);
                double[] offsets = { -0.32, -0.18, 0.18, 0.32 };
                float[] radii = { innerR, outerR, outerR, innerR };
                for (int k = 0; k < 4; k++)
                {
                    double a = baseA + offsets[k];
                    pts.Add(new PointF(cx + (float)(Math.Cos(a) * radii[k]), cy + (float)(Math.Sin(a) * radii[k])));
                }
            }
            gearPath.AddPolygon(pts.ToArray());

            using Pen gearPen = new Pen(Color.White, 1.9f) { LineJoin = LineJoin.Round };
            g.DrawPath(gearPen, gearPath);

            float holeR = 3.8f;
            using Pen holePen = new Pen(Color.White, 1.9f);
            g.DrawEllipse(holePen, cx - holeR, cy - holeR, holeR * 2f, holeR * 2f);
        }

        private void ToggleGearPopup()
        {
            if (pnlGearPopup == null) return;
            if (pnlGearPopup.Visible) CloseGearPopup();
            else { ShowGearMainMenu(); PositionGearPopup(); pnlGearPopup.Visible = true; pnlGearPopup.BringToFront(); btnGearSettings?.Invalidate(); }
        }

        private void CloseGearPopup() { if (pnlGearPopup != null) { pnlGearPopup.Visible = false; btnGearSettings?.Invalidate(); } }

        private void CloseGearPopupIfOutside(Point pt)
        {
            if (pnlGearPopup?.Visible != true) return;
            if (pnlGearPopup.Bounds.Contains(pt) || (btnGearSettings?.Bounds.Contains(pt) == true)) return;
            CloseGearPopup();
        }

        private void ShowGearMainMenu() { if (pnlGearMainMenu != null) pnlGearMainMenu.Visible = true; if (pnlGearSpeedMenu != null) pnlGearSpeedMenu.Visible = false; }
        private void ShowGearSpeedView() { if (pnlGearMainMenu != null) pnlGearMainMenu.Visible = false; if (pnlGearSpeedMenu != null) pnlGearSpeedMenu.Visible = true; SyncGearPopupState(playerService.GetSpeed()); }

        private void ApplyPlaybackSpeed(float speed)
        {
            float clamped = Math.Clamp(speed, 0.50f, 2.00f);
            playerService.SetSpeed(clamped);
            SyncGearPopupState(clamped);
        }

        private void SyncGearPopupState(float speed)
        {
            if (lblGearSpeedSummary != null) lblGearSpeedSummary.Text = speed.ToString("0.00").TrimEnd('0').TrimEnd('.') + " >";
            if (lblSpeedBigValue != null) lblSpeedBigValue.Text = speed.ToString("0.00") + "x";
            if (trkSpeedPopup != null)
            {
                isSyncingSpeedUi = true;
                trkSpeedPopup.Value = Math.Clamp((int)Math.Round(speed * 100f), trkSpeedPopup.Minimum, trkSpeedPopup.Maximum);
                isSyncingSpeedUi = false;
            }
            if (swAutoNext != null) { swAutoNext.Tag = chkAutoNext.Checked; swAutoNext.Invalidate(); }
            if (swRepeatOne != null) { swRepeatOne.Tag = chkRepeatOne.Checked; swRepeatOne.Invalidate(); }

            if (pnlGearSpeedMenu == null) return;
            foreach (Control ctrl in pnlGearSpeedMenu.Controls)
            {
                if (ctrl is Button btn && btn.Tag is float spd)
                {
                    bool active = Math.Abs(spd - speed) < 0.01f;
                    btn.BackColor = active ? accentGreen : Color.FromArgb(54, 56, 65);
                    btn.ForeColor = active ? Color.Black : Color.FromArgb(235, 235, 235);
                    btn.FlatAppearance.BorderColor = active ? accentGreen : Color.FromArgb(85, 88, 98);
                }
            }
        }

        private void PickBackgroundImage()
        {
            Song? targetSong = playlist.GetCurrentSong();
            if (targetSong == null)
            {
                MessageBox.Show("Hãy chọn hoặc thêm một bài hát trước khi đặt ảnh đĩa.", "Thông báo", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            using OpenFileDialog dialog = new OpenFileDialog
            {
                Title = "Chọn ảnh đĩa cho bài: " + targetSong.GetDisplayInfo(),
                Filter = "Tệp hình ảnh (*.jpg;*.jpeg;*.png;*.bmp;*.webp)|*.jpg;*.jpeg;*.png;*.bmp;*.webp"
            };

            if (dialog.ShowDialog() == DialogResult.OK)
            {
                try
                {
                    string bgFolder = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "backgrounds");
                    Directory.CreateDirectory(bgFolder);
                    string songBase = !string.IsNullOrWhiteSpace(targetSong.FilePath) ? Path.GetFileNameWithoutExtension(targetSong.FilePath) : targetSong.Title;
                    string savedPath = Path.Combine(bgFolder, songBase + Path.GetExtension(dialog.FileName).ToLower());
                    File.Copy(dialog.FileName, savedPath, overwrite: true);
                    targetSong.BackgroundImagePath = savedPath;
                }
                catch { targetSong.BackgroundImagePath = dialog.FileName; }

                ApplySongDiscImage(targetSong);
            }
        }

        private void ApplySongDiscImage(Song? song)
        {
            currentDiscImage?.Dispose();
            currentDiscImage = null;
            if (song != null && song.HasBackgroundImage())
            {
                try
                {
                    using Image temp = Image.FromFile(song.BackgroundImagePath);
                    const int maxDim = 900;
                    int w = temp.Width;
                    int h = temp.Height;
                    if (Math.Max(w, h) > maxDim)
                    {
                        float scale = maxDim / (float)Math.Max(w, h);
                        w = Math.Max(1, (int)Math.Round(w * scale));
                        h = Math.Max(1, (int)Math.Round(h * scale));
                        Bitmap resized = new Bitmap(w, h);
                        using Graphics g = Graphics.FromImage(resized);
                        g.InterpolationMode = InterpolationMode.Bilinear;
                        g.DrawImage(temp, 0, 0, w, h);
                        currentDiscImage = resized;
                    }
                    else
                    {
                        currentDiscImage = new Bitmap(temp);
                    }
                }
                catch { currentDiscImage = null; }
            }
            pnlVinylDisc?.Invalidate();
            pnlSongCard?.Invalidate();
        }

        private void SetMarqueeText(string text)
        {
            marqueeText = text ?? "";
            Size sz = TextRenderer.MeasureText(marqueeText, marqueeFont);
            if (sz.Width > pnlMarquee.Width - 10) { isMarqueeNeeded = true; marqueeX = pnlMarquee.Width; tmrMarquee.Start(); }
            else { isMarqueeNeeded = false; marqueeX = Math.Max(5f, (pnlMarquee.Width - sz.Width) / 2f); tmrMarquee.Stop(); }
            pnlMarquee.Invalidate();
        }

        private void TmrMarquee_Tick(object? sender, EventArgs e)
        {
            if (!isMarqueeNeeded) return;
            marqueeX -= 2.0f;
            if (marqueeX + TextRenderer.MeasureText(marqueeText, marqueeFont).Width < 0) marqueeX = pnlMarquee.Width;
            pnlMarquee.Invalidate();
        }

        private void PnlMarquee_Paint(object? sender, PaintEventArgs e)
        {
            e.Graphics.Clear(defaultDarkBg);
            using Brush b = new SolidBrush(accentGreen);
            e.Graphics.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;
            e.Graphics.DrawString(marqueeText, marqueeFont, b, marqueeX, Math.Max(0f, (pnlMarquee.Height - marqueeFont.Height) / 2f));
        }

        private void EnsureMusicFolderAndLoad()
        {
            Directory.CreateDirectory(musicFolderPath);
            playlist.Songs.Clear();
            playlist.CurrentIndex = 0;
            playlist.LoadFromFolder(musicFolderPath);
            RefreshPlaylistUI();
        }

        private void RefreshPlaylistUI()
        {
            Song? current = playlist.GetCurrentSong();
            SetMarqueeText(current != null ? "Bài hiện tại: " + current.GetDisplayInfo() : "Chưa có bài hát nào trong thư mục music");
            pnlSongCard?.Invalidate();
        }

        private void PlaySongAtIndex(int index)
        {
            if (index < 0 || index >= playlist.Songs.Count) return;
            playlist.CurrentIndex = index;
            Song? target = playlist.GetCurrentSong();
            if (target == null) return;

            ApplySongDiscImage(target);
            playerService.Play(target.FilePath);
            tmrMarquee.Start();
            SetMarqueeText("Đang phát: " + target.GetDisplayInfo());
            UpdateVinylSpinState(resetAngle: true);
            UpdateStatusDisplay();
            UpdateTimeDisplay();
        }

        private void BtnPlayPause_Click(object? sender, EventArgs e)
        {
            string st = playerService.GetStatus();
            if (st == "Playing") { playerService.Pause(); tmrMarquee.Stop(); UpdateVinylSpinState(false); UpdateStatusDisplay(); }
            else if (st == "Paused") { playerService.Resume(); tmrMarquee.Start(); UpdateVinylSpinState(false); UpdateStatusDisplay(); }
            else if (playlist.Songs.Count > 0) PlaySongAtIndex(Math.Clamp(playlist.CurrentIndex, 0, playlist.Songs.Count - 1));
            else MessageBox.Show("Thư mục 'music' hiện chưa có tệp nhạc nào.", "Thông báo", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        private void BtnPrev_Click(object? sender, EventArgs e) { if (playlist.Songs.Count > 0) { playlist.PrevSong(); PlaySongAtIndex(playlist.CurrentIndex); } }
        private void BtnNext_Click(object? sender, EventArgs e) { if (playlist.Songs.Count > 0) { playlist.NextSong(); PlaySongAtIndex(playlist.CurrentIndex); } }

        private void TrkVolume_Scroll(object? sender, EventArgs e)
        {
            if (trkVolume.Value > 0) volumeBeforeMute = trkVolume.Value;
            playerService.SetVolume(trkVolume.Value / 100.0f);
            lblVolume.Text = trkVolume.Value + "%";
            pnlVolumePill?.Invalidate();
        }

        private void TmrPlayer_Tick(object? sender, EventArgs e) { if (!isSeeking && !isDraggingProgress) UpdateTimeDisplay(); }

        private void PlayerService_PlaybackFinished(object? sender, EventArgs e)
        {
            if (this.IsDisposed || !this.IsHandleCreated) return;
            if (this.InvokeRequired) this.BeginInvoke(new Action(HandlePlaybackFinished));
            else HandlePlaybackFinished();
        }

        private void HandlePlaybackFinished()
        {
            if (this.IsDisposed) return;
            tmrMarquee.Stop();
            trkProgress.Value = 0;

            if (chkRepeatOne.Checked && playlist.Songs.Count > 0) { PlaySongAtIndex(Math.Clamp(playlist.CurrentIndex, 0, playlist.Songs.Count - 1)); return; }
            if (chkAutoNext.Checked && playlist.Songs.Count > 0) { playlist.NextSong(); PlaySongAtIndex(playlist.CurrentIndex); return; }

            UpdateVinylSpinState(resetAngle: true);
            UpdateStatusDisplay();
            UpdateTimeDisplay();
        }

        private void UpdateStatusDisplay()
        {
            string st = playerService.GetStatus();
            string nextText = st == "Playing" ? "Trạng thái: Đang phát" : (st == "Paused" ? "Trạng thái: Đã tạm dừng" : "Trạng thái: Đã dừng");
            if (lblStatus.Text != nextText)
            {
                lblStatus.Text = nextText;
                lblStatus.Invalidate();
            }
            btnPlayPause.Invalidate();
        }

        private void UpdateTimeDisplay()
        {
            TimeSpan current = playerService.GetCurrentTime();
            TimeSpan total = playerService.GetTotalTime();
            string nextText = playerService.FormatTime(current) + " / " + playerService.FormatTime(total);
            if (lblTime.Text != nextText)
            {
                lblTime.Text = nextText;
                lblTime.Invalidate();
            }

            if (!isDraggingProgress && !isSeeking)
            {
                int nextVal = total.TotalSeconds > 0 ? Math.Clamp((int)((current.TotalSeconds / total.TotalSeconds) * 100), 0, 100) : 0;
                if (trkProgress.Value != nextVal)
                {
                    trkProgress.Value = nextVal;
                    trkProgress.Invalidate();
                }
            }
        }

        private void Form1_FormClosing(object? sender, FormClosingEventArgs e)
        {
            if (isLinkedToHome && e.CloseReason == CloseReason.UserClosing && homeForm != null && !homeForm.IsDisposed)
            {
                e.Cancel = true;
                ReturnToHome();
                return;
            }

            volumeAnimTimer?.Stop();
            volumeAnimTimer?.Dispose();
            playerTimer?.Dispose();
            tmrMarquee.Stop();
            marqueeFont.Dispose();
            vinylTimer?.Dispose();
            hoverVisibilityTimer?.Dispose();
            playerService.Stop();
            currentDiscImage?.Dispose();
        }
    }
}
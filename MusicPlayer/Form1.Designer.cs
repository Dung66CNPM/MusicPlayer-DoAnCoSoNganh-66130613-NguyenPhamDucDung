namespace Musicplayer_66130613
{
    partial class Form1
    {
        /// <summary>
        /// Required designer variable.
        /// </summary>
        private System.ComponentModel.IContainer components = null;

        /// <summary>
        /// Clean up any resources being used.
        /// </summary>
        /// <param name="disposing">true if managed resources should be disposed; otherwise, false.</param>
        protected override void Dispose(bool disposing)
        {
            if (disposing && (components != null))
            {
                components.Dispose();
            }
            base.Dispose(disposing);
        }

        #region Windows Form Designer generated code

        /// <summary>
        /// Required method for Designer support - do not modify
        /// the contents of this method with the code editor.
        /// </summary>
        private void InitializeComponent()
        {
            components = new System.ComponentModel.Container();
            pnlMarquee = new Panel();
            lblStatus = new Label();
            lblTime = new Label();
            trkProgress = new TrackBar();
            btnPlayPause = new Button();
            btnPrev = new Button();
            btnNext = new Button();
            chkAutoNext = new CheckBox();
            chkRepeatOne = new CheckBox();
            lblVolume = new Label();
            trkVolume = new TrackBar();
            tmrMarquee = new System.Windows.Forms.Timer(components);
            ((System.ComponentModel.ISupportInitialize)trkProgress).BeginInit();
            ((System.ComponentModel.ISupportInitialize)trkVolume).BeginInit();
            SuspendLayout();
            // 
            // pnlMarquee
            // 
            pnlMarquee.Location = new Point(452, 45);
            pnlMarquee.Name = "pnlMarquee";
            pnlMarquee.Size = new Size(414, 54);
            pnlMarquee.TabIndex = 0;
            // 
            // lblStatus
            // 
            lblStatus.AutoSize = true;
            lblStatus.Location = new Point(548, 102);
            lblStatus.Name = "lblStatus";
            lblStatus.Size = new Size(233, 20);
            lblStatus.TabIndex = 1;
            lblStatus.Text = "Đang phát / Tạm dừng / Đã dừng";
            lblStatus.Click += lblStatus_Click;
            // 
            // lblTime
            // 
            lblTime.AutoSize = true;
            lblTime.Location = new Point(102, 459);
            lblTime.Name = "lblTime";
            lblTime.Size = new Size(93, 20);
            lblTime.TabIndex = 2;
            lblTime.Text = "00:00 / 00:00";
            // 
            // trkProgress
            // 
            trkProgress.Location = new Point(90, 479);
            trkProgress.Maximum = 100;
            trkProgress.Name = "trkProgress";
            trkProgress.Size = new Size(1143, 56);
            trkProgress.TabIndex = 3;
            // 
            // btnPlayPause
            // 
            btnPlayPause.Location = new Point(23, 464);
            btnPlayPause.Name = "btnPlayPause";
            btnPlayPause.Size = new Size(61, 56);
            btnPlayPause.TabIndex = 4;
            btnPlayPause.Text = "Phát / Tạm dừng";
            btnPlayPause.UseVisualStyleBackColor = true;
            // 
            // btnPrev
            // 
            btnPrev.Location = new Point(226, 247);
            btnPrev.Name = "btnPrev";
            btnPrev.Size = new Size(44, 62);
            btnPrev.TabIndex = 5;
            btnPrev.Text = "Bài trước";
            btnPrev.UseVisualStyleBackColor = true;
            // 
            // btnNext
            // 
            btnNext.Location = new Point(962, 247);
            btnNext.Name = "btnNext";
            btnNext.Size = new Size(42, 62);
            btnNext.TabIndex = 6;
            btnNext.Text = "Bài tiếp";
            btnNext.UseVisualStyleBackColor = true;
            // 
            // chkAutoNext
            // 
            chkAutoNext.AutoSize = true;
            chkAutoNext.Location = new Point(928, 562);
            chkAutoNext.Name = "chkAutoNext";
            chkAutoNext.Size = new Size(162, 24);
            chkAutoNext.TabIndex = 7;
            chkAutoNext.Text = "Tự động chuyển bài";
            chkAutoNext.UseVisualStyleBackColor = true;
            // 
            // chkRepeatOne
            // 
            chkRepeatOne.AutoSize = true;
            chkRepeatOne.Location = new Point(929, 595);
            chkRepeatOne.Name = "chkRepeatOne";
            chkRepeatOne.Size = new Size(75, 24);
            chkRepeatOne.TabIndex = 8;
            chkRepeatOne.Text = "Lặp lại";
            chkRepeatOne.UseVisualStyleBackColor = true;
            // 
            // lblVolume
            // 
            lblVolume.AutoSize = true;
            lblVolume.Location = new Point(141, 538);
            lblVolume.Name = "lblVolume";
            lblVolume.Size = new Size(110, 20);
            lblVolume.TabIndex = 9;
            lblVolume.Text = "Âm lượng: 50%";
            // 
            // trkVolume
            // 
            trkVolume.Location = new Point(112, 576);
            trkVolume.Maximum = 100;
            trkVolume.Name = "trkVolume";
            trkVolume.Size = new Size(158, 56);
            trkVolume.TabIndex = 10;
            trkVolume.Value = 50;
            // 
            // Form1
            // 
            AutoScaleDimensions = new SizeF(8F, 20F);
            AutoScaleMode = AutoScaleMode.Font;
            ClientSize = new Size(1255, 778);
            Controls.Add(pnlMarquee);
            Controls.Add(lblStatus);
            Controls.Add(lblTime);
            Controls.Add(trkProgress);
            Controls.Add(btnPlayPause);
            Controls.Add(btnPrev);
            Controls.Add(btnNext);
            Controls.Add(chkAutoNext);
            Controls.Add(chkRepeatOne);
            Controls.Add(lblVolume);
            Controls.Add(trkVolume);
            Name = "Form1";
            Text = "Form1";
            ((System.ComponentModel.ISupportInitialize)trkProgress).EndInit();
            ((System.ComponentModel.ISupportInitialize)trkVolume).EndInit();
            ResumeLayout(false);
            PerformLayout();
        }

        #endregion

        private Panel pnlMarquee;
        private Label lblStatus;
        private Label lblTime;
        private TrackBar trkProgress;
        private Button btnPlayPause;
        private Button btnPrev;
        private Button btnNext;
        private CheckBox chkAutoNext;
        private CheckBox chkRepeatOne;
        private Label lblVolume;
        private TrackBar trkVolume;
        private System.Windows.Forms.Timer tmrMarquee;
    }
}
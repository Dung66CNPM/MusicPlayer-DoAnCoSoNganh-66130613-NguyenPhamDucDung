using NAudio.Wave;
using NAudio.Wave.SampleProviders;
using System;
using System.IO;

namespace Musicplayer_66130613
{
    public sealed class AudioPlaybackErrorEventArgs : EventArgs
    {
        public Exception Exception { get; }
        public AudioPlaybackErrorEventArgs(Exception exception) => Exception = exception;
    }

    public class AudioPlayerService
    {
        private readonly object syncLock = new object();

        private IWavePlayer? waveOut;
        private AudioFileReader? audioReader;
        private SpeedSampleProvider? speedProvider;
        private SampleChannel? sampleChannel;

        private float currentVolume;
        private float currentSpeed;
        private string currentFilePath;
        private string status;
        private bool isManualStop;

        // Phát ra khi bài hát chạy đến hết tự nhiên (không do người dùng dừng/tua)
        public event EventHandler? PlaybackFinished;
        public event EventHandler<AudioPlaybackErrorEventArgs>? PlaybackError;

        public AudioPlayerService()
        {
            currentVolume = 0.5f;
            currentSpeed = 1.0f;
            currentFilePath = string.Empty;
            status = "Stopped";
            isManualStop = false;
        }

        // Trả về trạng thái hiện tại: "Playing", "Paused" hoặc "Stopped"
        public string GetStatus()
        {
            lock (syncLock)
            {
                return status;
            }
        }

        // Đặt âm lượng trong khoảng [0.0 .. 1.0] và áp dụng lên pipeline hiện tại
        public void SetVolume(float volume)
        {
            lock (syncLock)
            {
                currentVolume = Math.Clamp(volume, 0.0f, 1.0f);

                if (sampleChannel != null)
                {
                    sampleChannel.Volume = currentVolume;
                }
                else if (audioReader != null)
                {
                    audioReader.Volume = currentVolume;
                }
            }
        }

        public float GetVolume()
        {
            lock (syncLock)
            {
                return currentVolume;
            }
        }

        // Đặt tốc độ phát trong khoảng [0.5 .. 2.0] thay đổi tốc độ phát bằng nội suy/resample nên cao độ cũng thay đổi theo.
        public void SetSpeed(float speed)
        {
            lock (syncLock)
            {
                currentSpeed = Math.Clamp(speed, 0.5f, 2.0f);

                if (speedProvider != null)
                {
                    speedProvider.PlaybackRate = currentSpeed;
                }
            }
        }

        public float GetSpeed()
        {
            lock (syncLock)
            {
                return currentSpeed;
            }
        }

        // Tua tới vị trí theo tỷ lệ [0.0 .. 1.0] của tổng thời lượng
        public void SeekToRatio(double ratio)
        {
            lock (syncLock)
            {
                if (audioReader == null || audioReader.TotalTime.TotalSeconds <= 0)
                {
                    return;
                }

                double clampedRatio = Math.Clamp(ratio, 0.0, 1.0);
                double targetSeconds = audioReader.TotalTime.TotalSeconds * clampedRatio;
                SeekToSecondsInternal(targetSeconds);
            }
        }

        // Tua tới mốc thời gian tính bằng giây
        public void SeekToSeconds(double seconds)
        {
            lock (syncLock)
            {
                SeekToSecondsInternal(seconds);
            }
        }

        private void SeekToSecondsInternal(double seconds)
        {
            if (audioReader == null || audioReader.TotalTime.TotalSeconds <= 0)
            {
                return;
            }

            double clampedSeconds = Math.Clamp(seconds, 0.0, audioReader.TotalTime.TotalSeconds);
            audioReader.CurrentTime = TimeSpan.FromSeconds(clampedSeconds);

            // Xóa bộ đệm nội suy cũ để tránh lẫn sample của vị trí trước khi tua
            speedProvider?.ResetBuffer();
        }

        // Phát tệp nhạc mới từ đầu
        public void Play(string filePath)
        {
            if (string.IsNullOrWhiteSpace(filePath))
                throw new ArgumentException("Đường dẫn bài hát không được để trống.", nameof(filePath));
            if (!File.Exists(filePath))
                throw new FileNotFoundException("Không tìm thấy tệp nhạc.", filePath);

            string extension = Path.GetExtension(filePath).ToLowerInvariant();
            if (extension != ".mp3" && extension != ".wav")
                throw new NotSupportedException("Ứng dụng hiện hỗ trợ định dạng MP3 và WAV.");

            lock (syncLock)
            {
                StopInternal();
                isManualStop = false;
                currentFilePath = filePath;

                try
                {
                    audioReader = new AudioFileReader(filePath);
                    BuildOutputPipeline();
                    if (waveOut == null)
                        throw new InvalidOperationException("Không thể khởi tạo thiết bị phát âm thanh.");

                    status = "Playing";
                    waveOut.Play();
                }
                catch
                {
                    StopInternal();
                    currentFilePath = filePath;
                    throw;
                }
            }
        }

        // Phát lại bài hiện tại từ đầu (ưu tiên tái sử dụng reader nếu còn mở)
        public void Replay()
        {
            lock (syncLock)
            {
                if (audioReader != null && waveOut != null)
                {
                    audioReader.CurrentTime = TimeSpan.Zero;
                    speedProvider?.ResetBuffer();
                    isManualStop = false;
                    waveOut.Play();
                    status = "Playing";
                }
                else if (!string.IsNullOrWhiteSpace(currentFilePath))
                {
                    Play(currentFilePath);
                }
            }
        }

        public void Pause()
        {
            lock (syncLock)
            {
                if (waveOut != null && status == "Playing")
                {
                    waveOut.Pause();
                    status = "Paused";
                }
            }
        }

        public void Resume()
        {
            lock (syncLock)
            {
                if (waveOut != null && status == "Paused")
                {
                    waveOut.Play();
                    status = "Playing";
                }
            }
        }

        // Dừng phát và giải phóng tài nguyên âm thanh hiện tại
        public void Stop()
        {
            lock (syncLock)
            {
                StopInternal();
            }
        }

        private void StopInternal()
        {
            isManualStop = true;

            if (waveOut != null)
            {
                waveOut.PlaybackStopped -= WaveOut_PlaybackStopped;
                waveOut.Stop();
                waveOut.Dispose();
                waveOut = null;
            }

            sampleChannel = null;
            speedProvider = null;

            if (audioReader != null)
            {
                audioReader.Dispose();
                audioReader = null;
            }

            status = "Stopped";
        }

        public TimeSpan GetCurrentTime()
        {
            lock (syncLock)
            {
                return audioReader != null ? audioReader.CurrentTime : TimeSpan.Zero;
            }
        }

        public TimeSpan GetTotalTime()
        {
            lock (syncLock)
            {
                return audioReader != null ? audioReader.TotalTime : TimeSpan.Zero;
            }
        }

        public string FormatTime(TimeSpan time)
        {
            int totalMinutes = Math.Max(0, (int)time.TotalMinutes);
            int seconds = Math.Max(0, time.Seconds);
            return $"{totalMinutes:00}:{seconds:00}";
        }

        // Khởi tạo chuỗi xử lý: Nguồn -> Đổi tốc độ -> Âm lượng/Stereo -> Thiết bị phát
        private void BuildOutputPipeline()
        {
            if (audioReader == null)
            {
                return;
            }

            speedProvider = new SpeedSampleProvider(audioReader)
            {
                PlaybackRate = currentSpeed
            };

            sampleChannel = new SampleChannel(speedProvider.ToWaveProvider(), forceStereo: true)
            {
                Volume = currentVolume
            };

            waveOut = new WaveOutEvent();
            waveOut.Init(sampleChannel);
            waveOut.PlaybackStopped += WaveOut_PlaybackStopped;
        }

        private void WaveOut_PlaybackStopped(object? sender, StoppedEventArgs e)
        {
            EventHandler? finishedHandler = null;
            EventHandler<AudioPlaybackErrorEventArgs>? errorHandler = null;
            lock (syncLock)
            {
                if (isManualStop)
                    return;

                status = "Stopped";
                if (e.Exception != null)
                    errorHandler = PlaybackError;
                else
                    finishedHandler = PlaybackFinished;
            }

            // Không gọi mã giao diện khi đang giữ khóa nội bộ của trình phát.
            if (e.Exception != null)
                errorHandler?.Invoke(this, new AudioPlaybackErrorEventArgs(e.Exception));
            else
                finishedHandler?.Invoke(this, EventArgs.Empty);
        }
    }

    // Bộ điều chỉnh tốc độ phát bằng nội suy tuyến tính trên luồng sample float
    internal class SpeedSampleProvider : ISampleProvider
    {
        private readonly ISampleProvider source;
        private readonly int channels;
        private readonly float[] readBuffer;
        private int bufferedFrames;
        private double framePosition;
        private float playbackRate;

        public SpeedSampleProvider(ISampleProvider sourceProvider)
        {
            source = sourceProvider ?? throw new ArgumentNullException(nameof(sourceProvider));
            channels = Math.Max(1, source.WaveFormat.Channels);
            readBuffer = new float[channels * 4096];
            bufferedFrames = 0;
            framePosition = 0.0;
            playbackRate = 1.0f;
        }

        public WaveFormat WaveFormat => source.WaveFormat;

        public float PlaybackRate
        {
            get => playbackRate;
            set => playbackRate = Math.Clamp(value, 0.5f, 2.0f);
        }

        // Đặt lại bộ đệm và con trỏ đọc khi tua hoặc phát lại từ đầu
        public void ResetBuffer()
        {
            bufferedFrames = 0;
            framePosition = 0.0;
        }

        // Chuẩn ISampleProvider của NAudio, chuyển tiếp sang Span<float>
        public int Read(float[] buffer, int offset, int count)
        {
            if (buffer == null || offset < 0 || count < 0 || offset + count > buffer.Length)
            {
                return 0;
            }

            return Read(buffer.AsSpan(offset, count));
        }

        public int Read(Span<float> buffer)
        {
            if (buffer.IsEmpty || channels <= 0)
            {
                return 0;
            }

            int framesRequested = buffer.Length / channels;
            int framesWritten = 0;
            double step = Math.Abs(playbackRate - 1.0f) < 0.001f ? 1.0 : playbackRate;
            int maxCapacityFrames = readBuffer.Length / channels;

            while (framesWritten < framesRequested)
            {
                int idx0 = (int)Math.Floor(framePosition);
                int idx1 = idx0 + 1;

                // Nạp thêm sample vào readBuffer cho tới khi có đủ idx1 để nội suy
                while (idx1 >= bufferedFrames)
                {
                    if (bufferedFrames > 0 && idx0 > 0)
                    {
                        // Dồn phần chưa dùng về đầu buffer để nhường chỗ nạp dữ liệu mới
                        int remainingFrames = Math.Max(0, bufferedFrames - idx0);
                        if (remainingFrames > 0)
                        {
                            Array.Copy(readBuffer, idx0 * channels, readBuffer, 0, remainingFrames * channels);
                        }

                        bufferedFrames = remainingFrames;
                        framePosition = Math.Max(0.0, framePosition - idx0);
                        idx0 = 0;
                        idx1 = 1;
                    }
                    else if (bufferedFrames >= maxCapacityFrames)
                    {
                        // Buffer đã đầy; giữ idx1 trong giới hạn hợp lệ để thoát nạp an toàn
                        idx1 = Math.Max(0, bufferedFrames - 1);
                        break;
                    }

                    int startSample = bufferedFrames * channels;
                    int spaceSamples = readBuffer.Length - startSample;
                    if (spaceSamples <= 0)
                    {
                        break;
                    }

                    int samplesRead = source.Read(readBuffer.AsSpan(startSample, spaceSamples));
                    int framesRead = samplesRead / channels;

                    if (framesRead == 0)
                    {
                        if (bufferedFrames == 0)
                        {
                            return framesWritten * channels;
                        }

                        idx1 = bufferedFrames - 1;
                        break;
                    }

                    bufferedFrames += framesRead;
                }

                if (idx0 >= bufferedFrames)
                {
                    break;
                }

                // Nội suy tuyến tính giữa sample idx0 và idx1 theo phần lẻ frac
                double frac = framePosition - idx0;
                int outSampleBase = framesWritten * channels;

                for (int ch = 0; ch < channels; ch++)
                {
                    float s0 = readBuffer[idx0 * channels + ch];
                    float s1 = (idx1 < bufferedFrames) ? readBuffer[idx1 * channels + ch] : s0;
                    buffer[outSampleBase + ch] = (float)(s0 + (s1 - s0) * frac);
                }

                framesWritten++;
                framePosition += step;
            }

            return framesWritten * channels;
        }
    }
}
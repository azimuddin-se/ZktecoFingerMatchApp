using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;
using libzkfpcsharp;
using ZKTecoService.Entity;

namespace ZKTecoService.Service
{
    public class FingerprintService : IDisposable
    {
        private IntPtr _devHandle = IntPtr.Zero;
        private IntPtr _dbHandle = IntPtr.Zero;

        private int _imgW;
        private int _imgH;
        private volatile bool _capturing;
        private byte[] _lastTemplate;

        public const int TemplateSize = 2048;
        private const int MatchThreshold = 70;      // score for a “match”

        public event Action<string> OnStatusChanged;
        public event Action<Bitmap> OnFingerprintImageReady;
        public event Action<string> OnVerificationResult;

        public bool InitializeDevice()
        {
            int ret = zkfp2.Init();
            if (ret != zkfp.ZKFP_ERR_OK) { Fire($"SDK init failed: {ret}"); return false; }

            if (zkfp2.GetDeviceCount() <= 0)
            {
                Fire("No scanner detected.");
                zkfp2.Terminate();
                return false;
            }

            _devHandle = zkfp2.OpenDevice(0);
            if (_devHandle == IntPtr.Zero)
            {
                Fire("OpenDevice failed.");
                zkfp2.Terminate();
                return false;
            }

            _dbHandle = zkfp2.DBInit();
            if (_dbHandle == IntPtr.Zero)
            {
                zkfp2.CloseDevice(_devHandle);
                zkfp2.Terminate();
                Fire("DBInit failed.");
                return false;
            }

            byte[] buf = new byte[4];
            int sz = 4;
            zkfp2.GetParameters(_devHandle, 1, buf, ref sz); _imgW = BitConverter.ToInt32(buf, 0);
            zkfp2.GetParameters(_devHandle, 2, buf, ref sz); _imgH = BitConverter.ToInt32(buf, 0);

            Fire($"Device ready ({_imgW} × {_imgH}).");
            return true;
        }

        public void StartCapture()
        {
            if (_capturing) return;
            _capturing = true;
            new Thread(CaptureLoop) { IsBackground = true }.Start();
            Fire("Place finger on the scanner…");
        }

        public void StopCapture() => _capturing = false;

        public byte[] GetLastTemplate() => _lastTemplate;

        private void CaptureLoop()
        {
            var img = new byte[_imgW * _imgH];
            var tpl = new byte[TemplateSize];

            while (_capturing)
            {
                int len = tpl.Length;
                int ret = zkfp2.AcquireFingerprint(_devHandle, img, tpl, ref len);
                if (ret == zkfp.ZKFP_ERR_OK)
                {
                    _lastTemplate = tpl;

                    Fire("Fingerprint captured.");
                    ShowImage(img);
                    _capturing = false;          // auto‑stop after one capture; remove if not desired
                }
                Thread.Sleep(60);
            }
        }

        private void ShowImage(byte[] raw)
        {
            var bmp = new Bitmap(_imgW, _imgH, PixelFormat.Format8bppIndexed);
            var data = bmp.LockBits(new Rectangle(0, 0, _imgW, _imgH),
                                    ImageLockMode.WriteOnly, bmp.PixelFormat);

            Marshal.Copy(raw, 0, data.Scan0, raw.Length);
            bmp.UnlockBits(data);

            var pal = bmp.Palette;
            for (int i = 0; i < 256; i++) pal.Entries[i] = Color.FromArgb(i, i, i);
            bmp.Palette = pal;

            OnFingerprintImageReady?.Invoke((Bitmap)bmp.Clone());
        }

        public void Verify(byte[] storedTemplate)
        {
            if (_lastTemplate == null)
            {
                Fire("Capture a finger first.");
                return;
            }

            int score = zkfp2.DBMatch(_dbHandle, storedTemplate, _lastTemplate);
            OnVerificationResult?.Invoke(score >= MatchThreshold
                ? $"✓  Match!  (score {score})"
                : $"✗  No match. (score {score})");
        }

        public int? FindMatchParallel(string capturedRaw, List<TFinger> all)
        {
            if (string.IsNullOrWhiteSpace(capturedRaw)) return null;
            if (all == null || all.Count == 0) return null;

            byte[] probe = Convert.FromBase64String(capturedRaw);

            const int chunkSize = 5_000;   // tune to taste
            var queue = new BlockingCollection<List<TFinger>>(Environment.ProcessorCount * 2);

            Task producer = Task.Run(() =>
            {
                for (int i = 0; i < all.Count; i += chunkSize)
                    queue.Add(all.GetRange(i, Math.Min(chunkSize, all.Count - i)));
                queue.CompleteAdding();
            });

            int matchedId = -1;                  // -1 ⇒ none yet
            var cts = new CancellationTokenSource();
            int workers = Environment.ProcessorCount;
            var tasks = new Task[workers];

            for (int w = 0; w < workers; w++)
            {
                tasks[w] = Task.Run(() =>
                {
                    IntPtr hDb = zkfp2.DBInit();     // thread‑local DB handle
                    if (hDb == IntPtr.Zero) return;

                    try
                    {
                        foreach (var chunk in queue.GetConsumingEnumerable(cts.Token))
                        {
                            foreach (var fp in chunk)
                            {
                                if (cts.IsCancellationRequested) return;
                                if (string.IsNullOrEmpty(fp.Finger)) continue;

                                byte[] candidate = Convert.FromBase64String(fp.Finger);
                                int score = zkfp2.DBMatch(hDb, candidate, probe);

                                if (score >= MatchThreshold)
                                {
                                    Interlocked.CompareExchange(ref matchedId, fp.UserId, -1);
                                    cts.Cancel();
                                    return;
                                }
                            }
                        }
                    }
                    catch (OperationCanceledException) { /* ignore */ }
                    finally { zkfp2.DBFree(hDb); }
                }, cts.Token);
            }

            Task.WaitAll(tasks);
            producer.Wait();

            return matchedId == -1 ? (int?)null : matchedId;
        }

        private void Fire(string msg) => OnStatusChanged?.Invoke(msg);

        public void Dispose()
        {
            _capturing = false;
            if (_dbHandle != IntPtr.Zero) zkfp2.DBFree(_dbHandle);
            if (_devHandle != IntPtr.Zero) zkfp2.CloseDevice(_devHandle);
            zkfp2.Terminate();
            Fire("Device closed.");
        }
    }
}

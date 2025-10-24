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
    public class ZKTecoFingerprintService : IDisposable
    {
        private IntPtr _devHandle = IntPtr.Zero;
        private IntPtr _dbHandle = IntPtr.Zero;
        private IntPtr _dbHandleCache = IntPtr.Zero;

        private int _imgW;
        private int _imgH;
        private volatile bool _capturing;
        private byte[] _lastTemplate;
        private bool _isInitialized;

        public const int TemplateSize = 2048;
        private const int MatchThreshold = 70;

        public event Action<string> OnStatusChanged;
        public event Action<Bitmap> OnFingerprintImageReady;

        public bool IsInitialized => _isInitialized;

        public int GetDeviceCount() => zkfp2.GetDeviceCount();

        public bool InitializeSDK()
        {
            if (_isInitialized) return true;

            int ret = zkfp2.Init();
            if (ret != zkfp.ZKFP_ERR_OK)
            {
                Fire($"SDK init failed: {ret}");
                return false;
            }

            _dbHandleCache = zkfp2.DBInit();
            if (_dbHandleCache == IntPtr.Zero)
            {
                Fire("DBInit for cache failed.");
                zkfp2.Terminate();
                return false;
            }

            _dbHandle = zkfp2.DBInit();
            if (_dbHandle == IntPtr.Zero)
            {
                Fire("DBInit failed.");
                zkfp2.DBFree(_dbHandleCache);
                zkfp2.Terminate();
                return false;
            }

            _isInitialized = true;
            Fire("SDK Initialized.");
            return true;
        }

        public bool OpenDevice()
        {
            if (_devHandle != IntPtr.Zero) return true;

            if (GetDeviceCount() <= 0)
            {
                Fire("No scanner detected.");
                return false;
            }

            _devHandle = zkfp2.OpenDevice(0);
            if (_devHandle == IntPtr.Zero)
            {
                Fire("OpenDevice failed.");
                return false;
            }

            byte[] buf = new byte[4];
            int sz = 4;
            zkfp2.GetParameters(_devHandle, 1, buf, ref sz);
            _imgW = BitConverter.ToInt32(buf, 0);
            zkfp2.GetParameters(_devHandle, 2, buf, ref sz);
            _imgH = BitConverter.ToInt32(buf, 0);

            Fire("Device opened.");
            return true;
        }

        public void CloseDevice()
        {
            StopCapture();
            if (_devHandle != IntPtr.Zero)
            {
                zkfp2.CloseDevice(_devHandle);
                _devHandle = IntPtr.Zero;
                Fire("Device closed.");
            }
        }

        public void ClearCache()
        {
            if (_dbHandleCache != IntPtr.Zero)
            {
                zkfp2.DBClear(_dbHandleCache);
            }
        }

        public void LoadAllTemplatesIntoCache(List<TFinger> allFingers)
        {
            if (_dbHandleCache == IntPtr.Zero) return;

            int count = 0;
            foreach (var finger in allFingers)
            {
                if (finger.FingerTemplate != null && finger.FingerTemplate.Length > 0)
                {
                    zkfp2.DBAdd(_dbHandleCache, finger.UserId, finger.FingerTemplate);
                    count++;
                }
            }
            Fire($"{count:N0} templates loaded into cache.");
        }

        public int? Identify(byte[] capturedTemplate)
        {
            if (_dbHandleCache == IntPtr.Zero || capturedTemplate == null || capturedTemplate.Length == 0) return null;

            int userId = 0;
            int score = 0;
            int ret = zkfp2.DBIdentify(_dbHandleCache, capturedTemplate, ref userId, ref score);

            if (ret == zkfp.ZKFP_ERR_OK && score >= MatchThreshold)
            {
                return userId;
            }
            return null;
        }

        public void StartCapture()
        {
            if (_capturing) return;
            if (_devHandle == IntPtr.Zero)
            {
                Fire("Cannot start capture: Device is not open.");
                return;
            }
            _capturing = true;
            new Thread(CaptureLoop) { IsBackground = true, Name = "ZKFPCapture" }.Start();
        }

        public void StopCapture()
        {
            _capturing = false;
            Thread.Sleep(200);
        }

        public byte[] GetLastTemplate() => _lastTemplate;

        private void CaptureLoop()
        {
            var img = new byte[_imgW * _imgH];
            var tpl = new byte[TemplateSize];

            while (_capturing)
            {
                int len = tpl.Length;
                if (_devHandle != IntPtr.Zero)
                {
                    int ret = zkfp2.AcquireFingerprint(_devHandle, img, tpl, ref len);
                    if (ret == zkfp.ZKFP_ERR_OK)
                    {
                        _lastTemplate = new byte[len];
                        Array.Copy(tpl, _lastTemplate, len);
                        ShowImage(img);
                        _capturing = false;
                    }
                }
                Thread.Sleep(100);
            }
        }

        private void ShowImage(byte[] raw)
        {
            var bmp = new Bitmap(_imgW, _imgH, PixelFormat.Format8bppIndexed);
            BitmapData data = bmp.LockBits(new Rectangle(0, 0, _imgW, _imgH), ImageLockMode.WriteOnly, bmp.PixelFormat);
            try { Marshal.Copy(raw, 0, data.Scan0, raw.Length); }
            finally { bmp.UnlockBits(data); }

            ColorPalette pal = bmp.Palette;
            for (int i = 0; i < 256; i++) pal.Entries[i] = Color.FromArgb(i, i, i);
            bmp.Palette = pal;

            OnFingerprintImageReady?.Invoke((Bitmap)bmp.Clone());
            bmp.Dispose();
        }

        private void Fire(string msg) => OnStatusChanged?.Invoke(msg);

        public void Dispose()
        {
            CloseDevice();
            if (_dbHandle != IntPtr.Zero) zkfp2.DBFree(_dbHandle);
            if (_dbHandleCache != IntPtr.Zero) zkfp2.DBFree(_dbHandleCache);
            if (_isInitialized) zkfp2.Terminate();

            _dbHandle = IntPtr.Zero;
            _dbHandleCache = IntPtr.Zero;
            _isInitialized = false;
        }
    }
}

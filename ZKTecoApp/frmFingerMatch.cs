using System.Threading.Tasks;
using System.Windows.Forms;
using System;
using ZKTecoService.Service;
using System.Collections.Generic;
using System.Drawing;
using System.Threading;
using ZKTecoService.Entity;
using ZKTecoService.IService;
using System.Configuration;
using System.Web.Configuration;
using System.Text;

namespace ZKTecoApp
{
    public partial class frmFingerMatch : Form
    {
        private readonly ZKTecoFingerprintService _svc = new ZKTecoFingerprintService();
        private readonly IZKTecoRepo _repo;
        private List<TFinger> _fingerCache;
        private readonly SynchronizationContext _ui;
        private bool _isScannerActive;
        private bool _isDataLoaded;
        private readonly System.Windows.Forms.Timer _deviceCheckTimer;

        public frmFingerMatch(IZKTecoRepo repo)
        {
            InitializeComponent();
            _ui = SynchronizationContext.Current;
            _repo = repo;

            // This event is now only used for debugging if needed.
            // _svc.OnStatusChanged += msg => Console.WriteLine(msg);

            _svc.OnFingerprintImageReady += img =>
            {
                _ui.Post(_ =>
                {
                    picFingerprint.Image?.Dispose();
                    picFingerprint.Image = img;
                }, null);
            };

            _deviceCheckTimer = new System.Windows.Forms.Timer { Interval = 2500 };
            _deviceCheckTimer.Tick += DeviceCheckTimer_Tick;
        }

        private void frmFingerMatch_Load(object sender, EventArgs e)
        {
            btnOpen.Enabled = false;
            btnClose.Enabled = false;
            btnSyncData.Enabled = false;

            if (!_svc.InitializeSDK())
            {
                SetStatus("FATAL: Could not initialize SDK. Please restart.", true);
                return;
            }

            SetStatus("Please connect the fingerprint scanner...");
            _deviceCheckTimer.Start();
        }

        private async void DeviceCheckTimer_Tick(object sender, EventArgs e)
        {
            if (_svc.GetDeviceCount() > 0)
            {
                _deviceCheckTimer.Stop();
                SetStatus("Device connected. Initializing data...");
                await InitializeData();
            }
        }

        private async Task InitializeData()
        {
            _isDataLoaded = false;
            await SyncData();
            _isDataLoaded = true;

            SetStatus("Initialization complete. Click 'Open' to start scanning.");
            btnOpen.Enabled = true;
            btnSyncData.Enabled = true;
        }

        private void btnOpen_Click(object sender, EventArgs e)
        {
            if (!_isDataLoaded)
            {
                SetStatus("Please wait, data is not yet loaded.", true);
                return;
            }

            if (!_svc.OpenDevice())
            {
                SetStatus("Could not open device. Please reconnect and try again.", true);
                _deviceCheckTimer.Start(); // Start checking again
                return;
            }

            _isScannerActive = true;
            StartMatchingLoop();

            btnOpen.Enabled = false;
            btnClose.Enabled = true;
            btnSyncData.Enabled = false; // Disable sync while active
            SetStatus("Scanner is active. Please place your finger on the device.");
        }

        private void btnClose_Click(object sender, EventArgs e)
        {
            _isScannerActive = false;
            _svc.CloseDevice();

            picFingerprint.Image?.Dispose();
            picFingerprint.Image = null;

            btnOpen.Enabled = true;
            btnClose.Enabled = false;
            btnSyncData.Enabled = true;
            SetStatus("Scanner stopped. Click 'Open' to start again.");
        }

        private async void btnSyncData_Click(object sender, EventArgs e)
        {
            btnSyncData.Enabled = false;
            btnOpen.Enabled = false;

            SetStatus("Syncing data, please wait...");
            await SyncData();
            SetStatus("Data sync complete. Click 'Open' to start scanning.");

            btnSyncData.Enabled = true;
            btnOpen.Enabled = true;
        }

        private async Task SyncData()
        {
            await Task.Run(() => _svc.ClearCache());

            string value = WebConfigurationManager.AppSettings["Location"]?.ToString();
            _fingerCache = await Task.Run(() => _repo.GetFingerList(value));

            await Task.Run(() =>
            {
                foreach (var finger in _fingerCache)
                {
                    if (!string.IsNullOrEmpty(finger.Finger))
                    {
                        finger.FingerTemplate = Convert.FromBase64String(finger.Finger);
                    }
                }
            });

            await Task.Run(() => _svc.LoadAllTemplatesIntoCache(_fingerCache));
        }

        private void frmFingerMatch_FormClosed(object sender, FormClosedEventArgs e)
        {
            _deviceCheckTimer.Stop();
            _svc.Dispose();
        }

        private void StartMatchingLoop()
        {
            if (!_isScannerActive) return;
            _svc.OnFingerprintImageReady += MatchCapturedFingerprint;
            _svc.StartCapture();
        }

        private async void MatchCapturedFingerprint(Bitmap _)
        {
            _svc.OnFingerprintImageReady -= MatchCapturedFingerprint;

            byte[] capturedBytes = _svc.GetLastTemplate();
            if (capturedBytes == null || capturedBytes.Length == 0)
            {
                await RestartCapture("Capture failed.");
                return;
            }

            int? matchedId = await Task.Run(() => _svc.Identify(capturedBytes));

            if (matchedId.HasValue)
            {
                TFinger staffDetails = await Task.Run(() => _repo.GetFingerDetails(matchedId.Value));
                if (staffDetails != null)
                {
                    var message = new StringBuilder();
                    message.AppendLine("✓  Match Found!");
                    message.AppendLine("--------------------------------");
                    message.AppendLine($"Staff ID:   {staffDetails.StaffId}");
                    message.AppendLine($"Name:       {staffDetails.UserName}");
                    message.AppendLine($"Location:   {staffDetails.LocationName}");
                    message.AppendLine($"Status:     {staffDetails.Status}");
                    message.AppendLine($"NID:        {staffDetails.NID}");
                    message.AppendLine($"Remarks:    {staffDetails.Remarks}");
                    SetStatus(message.ToString());
                }
                else
                {
                    SetStatus($"Match for UserId {matchedId.Value}, but failed to get details.", true);
                }
            }
            else
            {
                SetStatus("✗  No matching fingerprint found.", true);
            }

            await RestartCapture();
        }

        private async Task RestartCapture(string message = null)
        {
            // The delay gives the user time to see the result before the status changes.
            //await Task.Delay(3000);
            if (_isScannerActive)
            {
                //SetStatus(message ?? "Scanner is active. Please place your finger on the device.");
                StartMatchingLoop();
            }
        }

        /// <summary>
        /// Sets the text of the main status box, clearing any previous text.
        /// </summary>
        private void SetStatus(string msg, bool isError = false)
        {
            if (InvokeRequired)
            {
                Invoke(new Action(() => SetStatus(msg, isError)));
                return;
            }
            txtStatus.ForeColor = isError ? Color.Red : Color.Black;
            txtStatus.Text = msg;
        }
    }
}

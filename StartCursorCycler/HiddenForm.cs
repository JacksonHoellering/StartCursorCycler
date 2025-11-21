using System;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace StartCursorCycler
{
    public class HiddenForm : Form
    {
        // Win32 imports

        [DllImport("user32.dll")]
        private static extern bool GetCursorPos(out POINT lpPoint);

        [DllImport("user32.dll")]
        private static extern IntPtr LoadCursor(IntPtr hInstance, int lpCursorName);

        [DllImport("user32.dll")]
        private static extern bool SetSystemCursor(IntPtr hcur, uint id);

        [DllImport("user32.dll")]
        private static extern bool SystemParametersInfo(
            uint uiAction, uint uiParam, IntPtr pvParam, uint fWinIni);

        private const uint SPI_SETCURSORS = 0x0057;
        private const uint SPIF_SENDCHANGE = 0x0002;

        // System cursor IDs

        private const uint OCR_NORMAL = 32512;  // Arrow
        private const uint OCR_IBEAM = 32513;  // Text I beam
        private const uint OCR_WAIT = 32514;  // Hourglass / busy
        private const uint OCR_CROSS = 32515;  // Crosshair
        private const uint OCR_UP = 32516;  // Up arrow
        private const uint OCR_SIZE = 32640;  // Old size cursor
        private const uint OCR_ICON = 32641;  // Icon
        private const uint OCR_SIZENWSE = 32642;  // Diagonal resize NW-SE
        private const uint OCR_SIZENESW = 32643;  // Diagonal resize NE-SW
        private const uint OCR_SIZEWE = 32644;  // Horizontal resize
        private const uint OCR_SIZENS = 32645;  // Vertical resize
        private const uint OCR_SIZEALL = 32646;  // Move (four way)
        private const uint OCR_NO = 32648;  // "No" symbol
        private const uint OCR_HAND = 32649;  // Hand pointer
        private const uint OCR_APPSTARTING = 32650;  // Arrow + spinner
        private const uint OCR_HELP = 32651;  // Arrow + question mark

        [StructLayout(LayoutKind.Sequential)]
        private struct POINT
        {
            public int X;
            public int Y;
        }

        private Timer _pollTimer;
        private Timer _cycleTimer;

        // 3 inch activation radius in pixels (we compute this from DPI at runtime)
        private double _activationRadiusPixels = 3.0 * 96.0; // default, will be overwritten

        private bool _insideRadius = false;

        // Speed range in milliseconds
        private const int MinIntervalMs = 1;    // fastest, when right on the Start button
        private const int MaxIntervalMs = 75;  // slowest, at the edge of the 3 inch radius

        // Cursor list to cycle through
        private readonly uint[] _cursorIds =
        {
            OCR_NORMAL,
            OCR_IBEAM,
            OCR_WAIT,
            OCR_CROSS,
            OCR_UP,
            OCR_SIZE,
            OCR_ICON,
            OCR_SIZENWSE,
            OCR_SIZENESW,
            OCR_SIZEWE,
            OCR_SIZENS,
            OCR_SIZEALL,
            OCR_NO,
            OCR_HAND,
            OCR_APPSTARTING,
            OCR_HELP
        };

        private int _cursorIndex = 0;

        public HiddenForm()
        {
            // Hide the form
            ShowInTaskbar = false;
            WindowState = FormWindowState.Minimized;
            Opacity = 0;
            FormBorderStyle = FormBorderStyle.FixedToolWindow;

            Shown += HiddenForm_Shown;
            FormClosing += HiddenForm_FormClosing;
        }

        private void HiddenForm_Shown(object sender, EventArgs e)
        {
            // Figure out pixels per inch so 3 inches is roughly correct
            try
            {
                using (Graphics g = Graphics.FromHwnd(IntPtr.Zero))
                {
                    // Horizontal DPI is enough for radius calculation
                    float dpiX = g.DpiX;
                    _activationRadiusPixels = 3.0 * dpiX;
                }
            }
            catch
            {
                // If something fails, we keep the default 3 * 96 pixels
                _activationRadiusPixels = 3.0 * 96.0;
            }

            // Timer to check mouse position
            _pollTimer = new Timer();
            _pollTimer.Interval = 30; // how often we check distance to the Start button
            _pollTimer.Tick += PollTimer_Tick;
            _pollTimer.Start();

            // Timer to cycle cursor
            _cycleTimer = new Timer();
            _cycleTimer.Interval = MaxIntervalMs;
            _cycleTimer.Tick += CycleTimer_Tick;
        }

        private void HiddenForm_FormClosing(object sender, FormClosingEventArgs e)
        {
            // Make sure we restore system cursors on exit
            ResetSystemCursors();
        }

        private void PollTimer_Tick(object sender, EventArgs e)
        {
            if (!GetCursorPos(out POINT p))
                return;

            // Reference point: approximate center of Start button area (bottom left)
            Rectangle screen = Screen.PrimaryScreen.Bounds;
            int startAreaWidth = 80;
            int startAreaHeight = 80;

            int startCenterX = startAreaWidth / 2;
            int startCenterY = screen.Height - (startAreaHeight / 2);

            double dx = p.X - startCenterX;
            double dy = p.Y - startCenterY;
            double distancePixels = Math.Sqrt(dx * dx + dy * dy);

            bool inside = distancePixels <= _activationRadiusPixels;

            if (inside)
            {
                // Map distance to speed: closer = faster
                int newInterval = ComputeIntervalFromDistance(distancePixels);

                // Update timer interval if it changed
                if (newInterval != _cycleTimer.Interval)
                {
                    _cycleTimer.Interval = newInterval;
                }

                if (!_insideRadius)
                {
                    _insideRadius = true;
                    _cursorIndex = 0;
                    _cycleTimer.Start();
                }
            }
            else
            {
                if (_insideRadius)
                {
                    _insideRadius = false;
                    _cycleTimer.Stop();
                    ResetSystemCursors();
                }
            }
        }

        private int ComputeIntervalFromDistance(double distancePixels)
        {
            if (distancePixels <= 0)
                return MinIntervalMs;

            double radius = _activationRadiusPixels;
            if (radius <= 0)
                return MaxIntervalMs;

            // t goes from 0 (at center) to 1 (at edge of radius)
            double t = distancePixels / radius;
            if (t > 1.0) t = 1.0;
            if (t < 0.0) t = 0.0;

            // Linear interpolation: close = MinIntervalMs, edge = MaxIntervalMs
            double interval = MinIntervalMs + t * (MaxIntervalMs - MinIntervalMs);

            int intervalInt = (int)Math.Round(interval);
            if (intervalInt < MinIntervalMs) intervalInt = MinIntervalMs;
            if (intervalInt > MaxIntervalMs) intervalInt = MaxIntervalMs;

            return intervalInt;
        }

        private void CycleTimer_Tick(object sender, EventArgs e)
        {
            uint cursorId = _cursorIds[_cursorIndex];

            IntPtr hCursor = LoadCursor(IntPtr.Zero, (int)cursorId);
            if (hCursor != IntPtr.Zero)
            {
                // Apply as the default arrow cursor
                SetSystemCursor(hCursor, OCR_NORMAL);
            }

            _cursorIndex = (_cursorIndex + 1) % _cursorIds.Length;
        }

        private void ResetSystemCursors()
        {
            SystemParametersInfo(SPI_SETCURSORS, 0, IntPtr.Zero, SPIF_SENDCHANGE);
        }

        private void InitializeComponent()
        {
            this.SuspendLayout();
            // 
            // HiddenForm
            // 
            this.ClientSize = new System.Drawing.Size(351, 261);
            this.Name = "HiddenForm";
            this.ResumeLayout(false);

        }
    }
}

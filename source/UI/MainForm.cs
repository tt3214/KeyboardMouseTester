using System;
using System.Drawing;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using KeyboardMouseTester.Core;
using WUH.Shared;

namespace KeyboardMouseTester.UI
{
    /// <summary>
    /// Keys are read only from this window's own messages, so only while it is focused.
    /// There are no keyboard or mouse hooks, and nothing is stored or sent.
    /// </summary>
    public sealed class MainForm : UtilityForm
    {
        private const int KeyDownMsg = 0x100, KeyUpMsg = 0x101, SysKeyDownMsg = 0x104, SysKeyUpMsg = 0x105;

        private readonly bool _sample = Environment.GetEnvironmentVariable("WUH_SAMPLE") != null;
        private readonly Session _session;
        private readonly StatusPanel _status;
        private readonly KeyboardView _keyboard;
        private readonly MouseView _mouse;
        private readonly Label _counters;
        private readonly CheckBox _laptop;
        private string _otherKey;

        public MainForm() : this(Unit()) { }

        private MainForm(float unit) : base("Keyboard and Mouse Tester",
            "Press every key and button to see that it works. Nothing is recorded or saved.", (int)Math.Ceiling(unit * KeyLayout.FullWidth))
        {
            _session = _sample ? Session.Sample() : new Session();
            var u = ContentWidth / KeyLayout.FullWidth;

            _status = NewStatusPanel();
            _status.Margin = new Padding(0, 0, 0, S(8));
            Root.Controls.Add(_status);

            _counters = new Label
            {
                AutoSize = false,
                Size = new Size(ContentWidth, S(22)),
                Font = new Font("Segoe UI Semibold", 9.75f),
                Margin = new Padding(0, 0, 0, S(4)),
                UseMnemonic = false,
            };
            Root.Controls.Add(_counters);

            _keyboard = new KeyboardView(Theme, _session.Keys, u)
            {
                Size = new Size(ContentWidth, (int)Math.Ceiling(u * KeyLayout.Height)),
                Margin = Padding.Empty,
            };
            Root.Controls.Add(_keyboard);
            Root.Controls.Add(HintLabel("Blue: held now.  Green: tested.  Orange with !: possible double-typing (pressed again within " +
                PressTracker.ChatterMs + " ms)."));

            _mouse = new MouseView(Theme, _session, new Size(ContentWidth, (int)(u * 4.6f))) { Frozen = _sample, Margin = new Padding(0, S(4), 0, S(10)) };
            _mouse.Changed += () => _keyboard.Focus();
            Root.Controls.Add(_mouse);

            _laptop = Option("Laptop layout (hide the number pad)");
            _laptop.TabStop = false;
            _laptop.CheckedChanged += (s, e) =>
            {
                _keyboard.Laptop = _laptop.Checked;
                Refreshed();
                _keyboard.Focus();
            };
            var reset = PrimaryButton("Reset", 96);
            var close = SecondaryButton("Close", 80);
            reset.TabStop = close.TabStop = false;
            reset.Click += (s, e) =>
            {
                _session.Reset();
                _otherKey = null;
                _mouse.ClearTrail();
                Refreshed();
                _keyboard.Focus();
            };
            close.Click += (s, e) => Close();
            var row = new TableLayoutPanel { ColumnCount = 2, AutoSize = true, Margin = Padding.Empty, Width = ContentWidth };
            row.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, ContentWidth - S(96 + 80 + 8)));
            row.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            row.Controls.Add(_laptop, 0, 0);
            var buttons = new FlowLayoutPanel { AutoSize = true, WrapContents = false, Margin = Padding.Empty };
            reset.Margin = new Padding(0, 0, S(8), 0);
            close.Margin = Padding.Empty;
            buttons.Controls.Add(reset);
            buttons.Controls.Add(close);
            row.Controls.Add(buttons, 1, 0);
            Root.Controls.Add(row);
            Root.Controls.Add(FooterLabel("Version " + Version + "  ·  Reads keys only while this window is focused. No hooks, no logging, " +
                "no network. Alt+F4 closes."));
            Refreshed();
        }

        /// <summary>Size of one key in 96-DPI pixels, chosen so the window fits the screen.</summary>
        private static float Unit()
        {
            float scale;
            using (var g = Graphics.FromHwnd(IntPtr.Zero)) scale = g.DpiX / 96f;
            var area = Screen.PrimaryScreen.WorkingArea;
            var byWidth = (area.Width / scale - 70) / KeyLayout.FullWidth;
            var byHeight = (area.Height / scale - 340) / (KeyLayout.Height + 4.6f);
            return Math.Max(28f, Math.Min(40f, Math.Min(byWidth, byHeight)));
        }

        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);
            _keyboard.Focus();
            if (_sample) _mouse.SampleTrail();
        }

        protected override void OnActivated(EventArgs e)
        {
            base.OnActivated(e);
            Refreshed();
        }

        protected override void OnDeactivate(EventArgs e)
        {
            base.OnDeactivate(e);
            if (_sample) return;
            // Releases that happen elsewhere never reach this window.
            _session.Keys.ReleaseAll();
            _session.Buttons.ReleaseAll();
            Refreshed(focused: false);
        }

        private void Refreshed(bool focused = true)
        {
            var keys = _session.Keys;
            var shown = KeyLayout.Visible(_keyboard.Laptop, keys.Tested).ToList();
            var counted = shown.Count(k => keys.Tested.Contains(k.Id));
            _counters.Text = "Keys tested: " + counted + " of " + shown.Count + "      Key presses: " + keys.Presses +
                             "      Double-typing flags: " + keys.ChatterEvents;
            if (keys.Chattered.Count > 0)
                _status.Show(StatusKind.Warning, "Possible double-typing on: " +
                    string.Join(", ", keys.Chattered.Select(id => KeyLayout.Find(id)?.Label ?? id)) + ".",
                    "Press it a few more times slowly. If it is flagged again, the switch may be faulty.");
            else if (_otherKey != null)
                _status.Show(StatusKind.Info, "A key that is not on the drawing was detected: " + _otherKey + ".");
            else if (!focused)
                _status.Show(StatusKind.Info, "Paused: click this window to carry on testing.");
            else
                _status.Show(StatusKind.Info, counted == 0 ? "Press any key, or click and scroll in the mouse area below the keyboard."
                    : "Testing. Keys that turn green work.");
            _keyboard.Invalidate();
            _mouse.Invalidate();
        }

        private void HandleKey(Message m, bool down)
        {
            if (_sample) return;
            var vk = (Keys)(int)(m.WParam.ToInt64() & 0xFF);
            var flags = m.LParam.ToInt64();
            var key = KeyLayout.Resolve(vk, (int)(flags >> 16) & 0xFF, (flags & (1 << 24)) != 0);
            if (key == null)
            {
                if (down && vk != Keys.ShiftKey) { _otherKey = vk.ToString(); Refreshed(); }
                return;
            }
            var repeat = down && (flags & (1L << 30)) != 0;
            if (repeat && _session.Keys.Held.Contains(key.Id)) return; // nothing to redraw
            if (down) _session.Keys.Down(key.Id, GetMessageTime(), repeat);
            else if (key.Id == "PrintScreen") _session.Keys.ReleaseOnly(key.Id);
            else _session.Keys.Up(key.Id, GetMessageTime());
            _otherKey = null;
            Refreshed();
        }

        // Key presses, including Tab, arrows, Alt and F10, stop here so that they do not move focus or open menus.
        protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
        {
            if (msg.Msg != KeyDownMsg && msg.Msg != SysKeyDownMsg) return base.ProcessCmdKey(ref msg, keyData);
            HandleKey(msg, true);
            if (keyData == (Keys.Alt | Keys.F4)) Close(); // the one shortcut that keeps its usual job
            return true;
        }

        protected override bool ProcessKeyPreview(ref Message m)
        {
            if (m.Msg == KeyUpMsg || m.Msg == SysKeyUpMsg) HandleKey(m, false);
            return true;
        }

        protected override void WndProc(ref Message m)
        {
            // Stops a lone Alt or F10 from moving into the window menu.
            if (m.Msg == 0x112 /* WM_SYSCOMMAND */ && (m.WParam.ToInt64() & 0xFFF0) == 0xF100 /* SC_KEYMENU */) return;
            if ((m.Msg == KeyUpMsg || m.Msg == SysKeyUpMsg) && _keyboard != null) { HandleKey(m, false); return; }
            base.WndProc(ref m);
        }

        // Scrolling anywhere in the window counts: Windows sends the wheel to the focused or hovered control,
        // and unhandled wheel messages arrive here once.
        protected override void OnMouseWheel(MouseEventArgs e)
        {
            base.OnMouseWheel(e);
            if (_sample) return;
            _session.Wheel.Add(e.Delta);
            _mouse.Invalidate();
        }

        [DllImport("user32.dll")]
        private static extern int GetMessageTime();
    }
}

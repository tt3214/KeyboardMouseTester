using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using KeyboardMouseTester.Core;
using WUH.Shared;

namespace KeyboardMouseTester.UI
{
    /// <summary>The mouse test area: a drawn mouse, the counters and a pad that shows the pointer trail.</summary>
    public sealed class MouseView : Control
    {
        private const int MaxPoints = 600;

        private readonly Theme _theme;
        private readonly Session _session;
        private readonly List<List<Point>> _trail = new List<List<Point>>();
        private bool _inPad;

        public event Action Changed;

        /// <summary>Screenshot mode: the made-up state must not be changed by the real pointer.</summary>
        public bool Frozen { get; set; }

        public MouseView(Theme theme, Session session, Size size)
        {
            _theme = theme;
            _session = session;
            Size = size;
            DoubleBuffered = true;
            SetStyle(ControlStyles.Selectable, false);
            AccessibleName = "Mouse test area. Click, scroll and move the pointer here.";
        }

        private Rectangle Pad => new Rectangle(Width * 54 / 100, 0, Width - Width * 54 / 100 - 1, Height - 1);

        public void ClearTrail()
        {
            _trail.Clear();
            _inPad = false;
            Invalidate();
        }

        public void SampleTrail()
        {
            var pad = Pad;
            var line = new List<Point>();
            for (var i = 0; i <= 120; i++)
            {
                var t = i / 120.0;
                line.Add(new Point(pad.X + (int)(pad.Width * (0.08 + 0.84 * t)),
                    pad.Y + (int)(pad.Height * (0.55 + 0.3 * Math.Sin(t * 9) * (1 - 0.4 * t)))));
            }
            _trail.Add(line);
            Invalidate();
        }

        private static string Id(MouseButtons b)
        {
            switch (b)
            {
                case MouseButtons.Left: return "Left";
                case MouseButtons.Right: return "Right";
                case MouseButtons.Middle: return "Middle";
                case MouseButtons.XButton1: return "X1";
                case MouseButtons.XButton2: return "X2";
                default: return null;
            }
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            var id = Id(e.Button);
            if (id == null || Frozen) return;
            var time = GetMessageTime();
            _session.Buttons.Down(id, time);
            if (id == "Left") _session.DoubleClick.Press(time);
            Invalidate();
            Changed?.Invoke();
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            var id = Id(e.Button);
            if (id == null) return;
            _session.Buttons.Up(id, GetMessageTime());
            Invalidate();
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            if (Frozen) return;
            var pad = Pad;
            if (!pad.Contains(e.Location)) { _inPad = false; return; }
            if (!_inPad) { _trail.Add(new List<Point>()); _inPad = true; }
            _trail[_trail.Count - 1].Add(e.Location);
            var total = 0;
            foreach (var line in _trail) total += line.Count;
            while (total > MaxPoints)
            {
                _trail[0].RemoveAt(0);
                total--;
                if (_trail[0].Count == 0) _trail.RemoveAt(0);
            }
            Invalidate(pad);
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            _inPad = false;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.Clear(_theme.Background);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            var u = Height / 100f; // the drawing is laid out on a height of 100

            // The mouse: body, two main buttons, wheel and two side buttons.
            var body = new RectangleF(16 * u, 2 * u, 62 * u, 96 * u);
            using (var path = KeyboardView.Rounded(body, 30 * u))
            {
                using (var fill = new SolidBrush(_theme.Surface)) g.FillPath(fill, path);
                var state = g.Save();
                g.SetClip(path);
                Part(g, "Left", new RectangleF(body.X, body.Y, body.Width / 2, 40 * u));
                Part(g, "Right", new RectangleF(body.X + body.Width / 2, body.Y, body.Width / 2, 40 * u));
                g.Restore(state);
                using (var pen = new Pen(_theme.MutedText, 1.5f)) g.DrawPath(pen, path);
            }
            Part(g, "Middle", new RectangleF(body.X + body.Width / 2 - 7 * u, 10 * u, 14 * u, 24 * u));
            Part(g, "X2", new RectangleF(6 * u, 42 * u, 13 * u, 17 * u));
            Part(g, "X1", new RectangleF(6 * u, 62 * u, 13 * u, 17 * u));

            using (var font = new Font("Segoe UI", Math.Max(11f, 7.4f * u), GraphicsUnit.Pixel))
            using (var bold = new Font("Segoe UI Semibold", Math.Max(11f, 7.4f * u), GraphicsUnit.Pixel))
            {
                var x = (int)(88 * u);
                var width = Pad.X - x - 4;
                var y = 2f;
                void Line(string text, Font f, Color color)
                {
                    var area = new Rectangle(x, (int)y, width, (int)(13 * u));
                    TextRenderer.DrawText(g, text, f, area, color, TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
                    y += 13 * u;
                }
                var b = _session.Buttons;
                Line("Buttons tested: " + b.Tested.Count + " of 5", bold, _theme.Text);
                Line("Left, right, middle, back (X1), forward (X2)", font, _theme.MutedText);
                Line("Wheel up: " + _session.Wheel.Up + "     Wheel down: " + _session.Wheel.Down, bold, _theme.Text);
                Line("Double-click speed", bold, _theme.Text);
                Line(DoubleClickMeter.Describe(_session.DoubleClick.GapMs, SystemInformation.DoubleClickTime), font, _theme.MutedText);
                if (b.ChatterEvents > 0)
                    Line("! Possible double-click fault: " + string.Join(", ", b.Chattered), bold, _theme.Warning);

                var pad = Pad;
                using (var fill = new SolidBrush(_theme.InputBackground)) g.FillRectangle(fill, pad);
                using (var pen = new Pen(_theme.Border)) g.DrawRectangle(pen, pad);
                TextRenderer.DrawText(g, "Move the pointer here to draw its trail", font, new Rectangle(pad.X + 6, pad.Y + 4, pad.Width - 12, (int)(14 * u)),
                    _theme.MutedText, TextFormatFlags.Left | TextFormatFlags.EndEllipsis);
                g.SetClip(pad);
                using (var pen = new Pen(_theme.Primary, 2f))
                    foreach (var line in _trail)
                        if (line.Count > 1) g.DrawLines(pen, line.ToArray());
                g.ResetClip();
            }
        }

        private void Part(Graphics g, string id, RectangleF r)
        {
            var b = _session.Buttons;
            var fill = _theme.InputBackground;
            var edge = _theme.MutedText;
            if (b.Tested.Contains(id)) { fill = _theme.SuccessBackground; edge = _theme.Success; }
            if (b.Chattered.Contains(id)) { fill = _theme.WarningBackground; edge = _theme.Warning; }
            if (b.Held.Contains(id)) { fill = _theme.Primary; edge = _theme.Primary; }
            using (var brush = new SolidBrush(fill)) g.FillRectangle(brush, r);
            using (var pen = new Pen(edge, 1.5f)) g.DrawRectangle(pen, r.X, r.Y, r.Width, r.Height);
        }

        [DllImport("user32.dll")]
        private static extern int GetMessageTime();
    }
}

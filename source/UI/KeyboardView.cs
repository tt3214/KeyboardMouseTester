using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using KeyboardMouseTester.Core;
using WUH.Shared;

namespace KeyboardMouseTester.UI
{
    /// <summary>The drawn keyboard. It holds the focus so key messages reach the window.</summary>
    public sealed class KeyboardView : Control
    {
        private readonly Theme _theme;
        private readonly PressTracker _keys;
        private readonly float _unit;
        private bool _laptop;

        public KeyboardView(Theme theme, PressTracker keys, float unit)
        {
            _theme = theme;
            _keys = keys;
            _unit = unit;
            DoubleBuffered = true;
            SetStyle(ControlStyles.Selectable, true);
            TabStop = true;
            AccessibleName = "Keyboard drawing. Pressed keys light up.";
        }

        public bool Laptop
        {
            get => _laptop;
            set { _laptop = value; Invalidate(); }
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            Focus();
            base.OnMouseDown(e);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.Clear(_theme.Background);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            var left = (Width - (_laptop ? KeyLayout.LaptopWidth : KeyLayout.FullWidth) * _unit) / 2;
            var gap = Math.Max(1f, _unit * 0.05f);
            using (var font = new Font("Segoe UI", _unit * 0.27f, GraphicsUnit.Pixel))
            using (var bold = new Font("Segoe UI", _unit * 0.3f, FontStyle.Bold, GraphicsUnit.Pixel))
            {
                foreach (var k in KeyLayout.Visible(_laptop, _keys.Tested))
                {
                    var w = k.W;
                    // The left Shift gives up room to the extra ISO key once that has been seen.
                    if (k.Id == "LShift" && _keys.Tested.Contains("Iso")) w = 1.25f;
                    var box = new RectangleF(left + k.X * _unit + gap, k.Y * _unit + gap, w * _unit - 2 * gap, k.H * _unit - 2 * gap);
                    Color fill = _theme.InputBackground, edge = _theme.Border, text = _theme.Text;
                    var thick = 1f;
                    var chatter = _keys.Chattered.Contains(k.Id);
                    if (_keys.Tested.Contains(k.Id)) { fill = _theme.SuccessBackground; edge = _theme.Success; thick = 2f; }
                    if (chatter) { fill = _theme.WarningBackground; edge = _theme.Warning; thick = 2f; }
                    if (_keys.Held.Contains(k.Id)) { fill = _theme.Primary; edge = _theme.Primary; text = _theme.OnPrimary; }
                    using (var path = Rounded(box, _unit * 0.14f))
                    using (var brush = new SolidBrush(fill))
                    using (var pen = new Pen(edge, thick))
                    {
                        g.FillPath(brush, path);
                        g.DrawPath(pen, path);
                    }
                    TextRenderer.DrawText(g, k.Label, font, Rectangle.Round(box), text,
                        TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
                    if (chatter)
                        TextRenderer.DrawText(g, "!", bold, Rectangle.Round(box), _keys.Held.Contains(k.Id) ? text : _theme.Warning,
                            TextFormatFlags.Right | TextFormatFlags.Top | TextFormatFlags.NoPrefix);
                }
            }
        }

        internal static GraphicsPath Rounded(RectangleF r, float radius)
        {
            var d = Math.Max(1f, radius * 2);
            var p = new GraphicsPath();
            p.AddArc(r.X, r.Y, d, d, 180, 90);
            p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
            p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
            p.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
            p.CloseFigure();
            return p;
        }
    }
}

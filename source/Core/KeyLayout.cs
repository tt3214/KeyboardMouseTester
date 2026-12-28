using System.Collections.Generic;
using System.Linq;
using System.Windows.Forms;

namespace KeyboardMouseTester.Core
{
    /// <summary>One drawn key. Position and size are in key units; Scan has 0x100 added for extended keys.</summary>
    public sealed class KeyDef
    {
        public string Id;
        public string Label;
        public float X, Y, W = 1, H = 1;
        public Keys Vk;
        public int Scan;
        public bool Numpad;
        /// <summary>Drawn only once it has been pressed (the extra key of ISO keyboards).</summary>
        public bool Optional;
        public bool Extended => (Scan & 0x100) != 0;
    }

    /// <summary>
    /// A full-size keyboard drawn by physical position (scan code), so it lights the key that was pressed
    /// whatever the Windows input language is. Labels are those of a US keyboard.
    /// </summary>
    public static class KeyLayout
    {
        public const float FullWidth = 22.5f;
        public const float LaptopWidth = 18.25f;
        public const float Height = 6.5f;

        public static readonly IReadOnlyList<KeyDef> All = Build();
        private static readonly Dictionary<int, KeyDef> ByScan = All.ToDictionary(k => k.Scan);

        /// <summary>The keys shown, given the layout choice and whether the ISO key has appeared.</summary>
        public static IEnumerable<KeyDef> Visible(bool laptop, ICollection<string> tested) =>
            All.Where(k => !(laptop && k.Numpad) && (!k.Optional || tested.Contains(k.Id)));

        /// <summary>Finds the drawn key for a key message, or null if this key is not on the drawing.</summary>
        public static KeyDef Resolve(Keys vk, int scan, bool extended)
        {
            // Pause and Num Lock share a scan code, and Ctrl+Pause arrives as "Cancel".
            if (vk == Keys.Pause || vk == Keys.Cancel) return Find("Pause");
            if (vk == Keys.NumLock) return Find("NumLock");
            if (vk == Keys.PrintScreen) return Find("PrintScreen"); // shares a scan code with numpad *
            if (scan != 0)
            {
                if (scan == 0x36) return Find("RShift"); // right Shift may or may not be marked extended
                if (scan == 0x2A && extended) return null; // Windows adds a fake Shift around some keys
                if (ByScan.TryGetValue(scan | (extended ? 0x100 : 0), out var byScan)) return byScan;
            }
            // No usable scan code (some on-screen or remapped keyboards): use the key code.
            if (vk == Keys.ShiftKey) return Find("LShift");
            if (vk == Keys.ControlKey) return Find(extended ? "RCtrl" : "LCtrl");
            if (vk == Keys.Menu) return Find(extended ? "RAlt" : "LAlt");
            if (vk == Keys.Enter) return Find(extended ? "NumEnter" : "Enter");
            return All.FirstOrDefault(k => k.Vk == vk);
        }

        public static KeyDef Find(string id) => All.FirstOrDefault(k => k.Id == id);

        private static List<KeyDef> Build()
        {
            var list = new List<KeyDef>();
            KeyDef Add(string id, string label, Keys vk, int scan, float x, float y, float w = 1, float h = 1)
            {
                var k = new KeyDef { Id = id, Label = label, Vk = vk, Scan = scan, X = x, Y = y, W = w, H = h, Numpad = x >= 18.5f };
                list.Add(k);
                return k;
            }
            void Run(float x, float y, int scan, params (string label, Keys vk)[] keys)
            {
                for (var i = 0; i < keys.Length; i++) Add(keys[i].vk.ToString(), keys[i].label, keys[i].vk, scan + i, x + i, y);
            }

            Add("Esc", "Esc", Keys.Escape, 0x01, 0, 0);
            for (var i = 0; i < 12; i++)
            {
                var x = 2 + i + (i / 4) * 0.5f;
                var scan = i < 10 ? 0x3B + i : 0x57 + i - 10;
                Add("F" + (i + 1), "F" + (i + 1), Keys.F1 + i, scan, x, 0);
            }
            Add("PrintScreen", "PrtSc", Keys.PrintScreen, 0x137, 15.25f, 0);
            Add("Scroll", "ScrLk", Keys.Scroll, 0x46, 16.25f, 0);
            Add("Pause", "Pause", Keys.Pause, 0x45, 17.25f, 0);

            const float r1 = 1.5f, r2 = 2.5f, r3 = 3.5f, r4 = 4.5f, r5 = 5.5f;
            Add("Tilde", "`", Keys.Oemtilde, 0x29, 0, r1);
            Run(1, r1, 0x02, ("1", Keys.D1), ("2", Keys.D2), ("3", Keys.D3), ("4", Keys.D4), ("5", Keys.D5), ("6", Keys.D6),
                ("7", Keys.D7), ("8", Keys.D8), ("9", Keys.D9), ("0", Keys.D0), ("-", Keys.OemMinus), ("=", Keys.Oemplus));
            Add("Back", "Backspace", Keys.Back, 0x0E, 13, r1, 2);
            Add("Tab", "Tab", Keys.Tab, 0x0F, 0, r2, 1.5f);
            Run(1.5f, r2, 0x10, ("Q", Keys.Q), ("W", Keys.W), ("E", Keys.E), ("R", Keys.R), ("T", Keys.T), ("Y", Keys.Y),
                ("U", Keys.U), ("I", Keys.I), ("O", Keys.O), ("P", Keys.P), ("[", Keys.OemOpenBrackets), ("]", Keys.OemCloseBrackets));
            Add("Backslash", "\\", Keys.OemPipe, 0x2B, 13.5f, r2, 1.5f);
            Add("Caps", "Caps", Keys.CapsLock, 0x3A, 0, r3, 1.75f);
            Run(1.75f, r3, 0x1E, ("A", Keys.A), ("S", Keys.S), ("D", Keys.D), ("F", Keys.F), ("G", Keys.G), ("H", Keys.H),
                ("J", Keys.J), ("K", Keys.K), ("L", Keys.L), (";", Keys.OemSemicolon), ("'", Keys.OemQuotes));
            Add("Enter", "Enter", Keys.Enter, 0x1C, 12.75f, r3, 2.25f);
            Add("LShift", "Shift", Keys.LShiftKey, 0x2A, 0, r4, 2.25f);
            Add("Iso", "<>", Keys.OemBackslash, 0x56, 1.25f, r4).Optional = true;
            Run(2.25f, r4, 0x2C, ("Z", Keys.Z), ("X", Keys.X), ("C", Keys.C), ("V", Keys.V), ("B", Keys.B), ("N", Keys.N),
                ("M", Keys.M), (",", Keys.Oemcomma), (".", Keys.OemPeriod), ("/", Keys.OemQuestion));
            Add("RShift", "Shift", Keys.RShiftKey, 0x36, 12.25f, r4, 2.75f);
            Add("LCtrl", "Ctrl", Keys.LControlKey, 0x1D, 0, r5, 1.25f);
            Add("LWin", "Win", Keys.LWin, 0x15B, 1.25f, r5, 1.25f);
            Add("LAlt", "Alt", Keys.LMenu, 0x38, 2.5f, r5, 1.25f);
            Add("Space", "Space", Keys.Space, 0x39, 3.75f, r5, 6.25f);
            Add("RAlt", "Alt", Keys.RMenu, 0x138, 10, r5, 1.25f);
            Add("RWin", "Win", Keys.RWin, 0x15C, 11.25f, r5, 1.25f);
            Add("Apps", "Menu", Keys.Apps, 0x15D, 12.5f, r5, 1.25f);
            Add("RCtrl", "Ctrl", Keys.RControlKey, 0x11D, 13.75f, r5, 1.25f);

            Add("Insert", "Ins", Keys.Insert, 0x152, 15.25f, r1);
            Add("Home", "Home", Keys.Home, 0x147, 16.25f, r1);
            Add("PageUp", "PgUp", Keys.PageUp, 0x149, 17.25f, r1);
            Add("Delete", "Del", Keys.Delete, 0x153, 15.25f, r2);
            Add("End", "End", Keys.End, 0x14F, 16.25f, r2);
            Add("PageDown", "PgDn", Keys.PageDown, 0x151, 17.25f, r2);
            Add("Up", "↑", Keys.Up, 0x148, 16.25f, r4);
            Add("Left", "←", Keys.Left, 0x14B, 15.25f, r5);
            Add("Down", "↓", Keys.Down, 0x150, 16.25f, r5);
            Add("Right", "→", Keys.Right, 0x14D, 17.25f, r5);

            Add("NumLock", "Num", Keys.NumLock, 0x145, 18.5f, r1);
            Add("Divide", "/", Keys.Divide, 0x135, 19.5f, r1);
            Add("Multiply", "*", Keys.Multiply, 0x37, 20.5f, r1);
            Add("Subtract", "-", Keys.Subtract, 0x4A, 21.5f, r1);
            Add("NumPad7", "7", Keys.NumPad7, 0x47, 18.5f, r2);
            Add("NumPad8", "8", Keys.NumPad8, 0x48, 19.5f, r2);
            Add("NumPad9", "9", Keys.NumPad9, 0x49, 20.5f, r2);
            Add("Add", "+", Keys.Add, 0x4E, 21.5f, r2, 1, 2);
            Add("NumPad4", "4", Keys.NumPad4, 0x4B, 18.5f, r3);
            Add("NumPad5", "5", Keys.NumPad5, 0x4C, 19.5f, r3);
            Add("NumPad6", "6", Keys.NumPad6, 0x4D, 20.5f, r3);
            Add("NumPad1", "1", Keys.NumPad1, 0x4F, 18.5f, r4);
            Add("NumPad2", "2", Keys.NumPad2, 0x50, 19.5f, r4);
            Add("NumPad3", "3", Keys.NumPad3, 0x51, 20.5f, r4);
            Add("NumEnter", "Enter", Keys.Enter, 0x11C, 21.5f, r4, 1, 2);
            Add("NumPad0", "0", Keys.NumPad0, 0x52, 18.5f, r5, 2);
            Add("Decimal", ".", Keys.Decimal, 0x53, 20.5f, r5);
            return list;
        }
    }
}

using System.Collections.Generic;

namespace KeyboardMouseTester.Core
{
    /// <summary>
    /// Which keys or buttons are held, have been tested, or "chatter": pressed again within 30 ms of being
    /// released, which a finger cannot normally do. Times are Windows message times in milliseconds.
    /// </summary>
    public sealed class PressTracker
    {
        public const int ChatterMs = 30;

        private readonly Dictionary<string, int> _released = new Dictionary<string, int>();

        public HashSet<string> Held { get; } = new HashSet<string>();
        public HashSet<string> Tested { get; } = new HashSet<string>();
        public HashSet<string> Chattered { get; } = new HashSet<string>();
        public int Presses { get; private set; }
        public int ChatterEvents { get; private set; }

        /// <summary>Returns true if this press looks like chatter. Auto-repeat of a held key is ignored.</summary>
        public bool Down(string id, int time, bool autoRepeat = false)
        {
            if (autoRepeat || !Held.Add(id)) return false;
            Tested.Add(id);
            Presses++;
            // Unsigned difference stays right when the millisecond counter wraps round.
            if (!_released.TryGetValue(id, out var last) || unchecked((uint)(time - last)) > ChatterMs) return false;
            Chattered.Add(id);
            ChatterEvents++;
            return true;
        }

        public void Up(string id, int time)
        {
            if (Held.Remove(id)) _released[id] = time;
        }

        /// <summary>For Print Screen, which Windows only reports when it is released.</summary>
        public void ReleaseOnly(string id)
        {
            Held.Remove(id);
            if (Tested.Add(id)) Presses++;
        }

        /// <summary>The window lost focus, so releases will not arrive.</summary>
        public void ReleaseAll()
        {
            Held.Clear();
            _released.Clear();
        }

        public void Reset()
        {
            ReleaseAll();
            Tested.Clear();
            Chattered.Clear();
            Presses = ChatterEvents = 0;
        }
    }

    /// <summary>Counts wheel notches. Touchpads send small steps, which are added up to whole notches.</summary>
    public sealed class WheelCounter
    {
        public const int Notch = 120;
        private int _rest;

        public int Up { get; private set; }
        public int Down { get; private set; }

        public void Add(int delta)
        {
            if ((delta > 0 && _rest < 0) || (delta < 0 && _rest > 0)) _rest = 0;
            _rest += delta;
            while (_rest >= Notch) { Up++; _rest -= Notch; }
            while (_rest <= -Notch) { Down++; _rest += Notch; }
        }

        public void Reset() => Up = Down = _rest = 0;
    }

    /// <summary>Time between the last two presses of the left button.</summary>
    public sealed class DoubleClickMeter
    {
        private const int IdleMs = 2000;
        private int? _last;

        public int? GapMs { get; private set; }

        public void Press(int time)
        {
            if (_last.HasValue)
            {
                var gap = unchecked((uint)(time - _last.Value));
                if (gap <= IdleMs) GapMs = (int)gap;
            }
            _last = time;
        }

        public void Reset()
        {
            _last = null;
            GapMs = null;
        }

        public static string Describe(int? gap, int windowsLimit) =>
            gap == null ? "Double-click the pad to measure"
            : gap + " ms: " + (gap <= windowsLimit ? "a double-click" : "two single clicks") + " (limit " + windowsLimit + " ms)";
    }

    public sealed class Session
    {
        public PressTracker Keys { get; } = new PressTracker();
        public PressTracker Buttons { get; } = new PressTracker();
        public WheelCounter Wheel { get; } = new WheelCounter();
        public DoubleClickMeter DoubleClick { get; } = new DoubleClickMeter();

        public void Reset()
        {
            Keys.Reset();
            Buttons.Reset();
            Wheel.Reset();
            DoubleClick.Reset();
        }

        /// <summary>A made-up half-finished test, for screenshots.</summary>
        public static Session Sample()
        {
            var s = new Session();
            var t = 1000;
            foreach (var id in ("Esc F1 F2 F3 F4 F5 Tilde D1 D2 D3 D4 D5 D6 Tab Q W E R T Y U I Caps A S D F G H J K L " +
                "LShift Z X C V B N M LCtrl LWin LAlt Space Enter Back Up Left Down Right NumPad4 NumPad5 NumPad6 NumEnter").Split(' '))
            {
                s.Keys.Down(id, t += 100);
                s.Keys.Up(id, t += 80);
            }
            s.Keys.Down("E", t += 500);
            s.Keys.Up("E", t += 90);
            s.Keys.Down("E", t += 12);
            s.Keys.Up("E", t += 60);
            s.Keys.Down("LShift", t += 300);
            s.Keys.Down("K", t + 120);
            foreach (var b in new[] { "Left", "Right", "Middle", "X1" })
            {
                s.Buttons.Down(b, t += 200);
                if (b != "X1") s.Buttons.Up(b, t += 90);
            }
            s.DoubleClick.Press(5000);
            s.DoubleClick.Press(5142);
            for (var i = 0; i < 7; i++) s.Wheel.Add(WheelCounter.Notch);
            for (var i = 0; i < 5; i++) s.Wheel.Add(-WheelCounter.Notch);
            return s;
        }
    }
}

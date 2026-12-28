using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows.Forms;
using KeyboardMouseTester.Core;

namespace KeyboardMouseTester.Tests
{
    internal static class Program
    {
        private static int _passed;
        private static readonly List<string> Failures = new List<string>();

        private static int Main()
        {
            var all = KeyLayout.All;
            Run("Layout: 104 keys plus the optional ISO key", () =>
            {
                Assert(all.Count(k => !k.Optional) == 104);
                Assert(all.Count(k => k.Optional) == 1);
                Assert(all.Count(k => k.Numpad) == 17);
            });
            Run("Layout: ids and scan codes are unique", () =>
            {
                Assert(all.Select(k => k.Id).Distinct().Count() == all.Count);
                Assert(all.Select(k => k.Scan).Distinct().Count() == all.Count);
            });
            Run("Layout: every Keys value used resolves to a drawn key", () =>
            {
                foreach (var k in all)
                {
                    var found = KeyLayout.Resolve(k.Vk, 0, k.Extended);
                    Assert(found != null && found.Vk == k.Vk, k.Id);
                    Assert(k.W > 0 && k.H > 0 && k.X >= 0 && k.Y >= 0 && k.X + k.W <= KeyLayout.FullWidth && k.Y + k.H <= KeyLayout.Height, k.Id);
                }
            });
            Run("Layout: every key resolves from its own scan code", () =>
            {
                foreach (var k in all) Assert(KeyLayout.Resolve(k.Vk, k.Scan & 0xFF, k.Extended) == k, k.Id);
            });
            Run("Layout: drawn keys do not overlap", () =>
            {
                var keys = all.Where(k => !k.Optional).ToList();
                for (var i = 0; i < keys.Count; i++)
                    for (var j = i + 1; j < keys.Count; j++)
                    {
                        KeyDef a = keys[i], b = keys[j];
                        Assert(a.X + a.W <= b.X || b.X + b.W <= a.X || a.Y + a.H <= b.Y || b.Y + b.H <= a.Y, a.Id + "/" + b.Id);
                    }
            });
            Run("Layout: laptop hides the number pad and stays narrower", () =>
            {
                var laptop = KeyLayout.Visible(true, new HashSet<string>()).ToList();
                Assert(laptop.Count == 87 && laptop.All(k => !k.Numpad && k.X + k.W <= KeyLayout.LaptopWidth));
                Assert(KeyLayout.Visible(false, new HashSet<string>()).Count() == 104);
                Assert(KeyLayout.Visible(false, new HashSet<string> { "Iso" }).Count() == 105);
            });
            Run("Mapping: left and right modifiers from real message codes", () =>
            {
                Assert(KeyLayout.Resolve(Keys.ShiftKey, 0x2A, false).Id == "LShift");
                Assert(KeyLayout.Resolve(Keys.ShiftKey, 0x36, false).Id == "RShift");
                Assert(KeyLayout.Resolve(Keys.ShiftKey, 0x36, true).Id == "RShift");
                Assert(KeyLayout.Resolve(Keys.ControlKey, 0x1D, true).Id == "RCtrl");
                Assert(KeyLayout.Resolve(Keys.Menu, 0x38, false).Id == "LAlt");
                Assert(KeyLayout.Resolve(Keys.Menu, 0, true).Id == "RAlt");
                Assert(KeyLayout.Resolve(Keys.ShiftKey, 0x2A, true) == null);
            });
            Run("Mapping: number pad with Num Lock off stays on the number pad", () =>
            {
                Assert(KeyLayout.Resolve(Keys.Home, 0x47, false).Id == "NumPad7");
                Assert(KeyLayout.Resolve(Keys.Home, 0x47, true).Id == "Home");
                Assert(KeyLayout.Resolve(Keys.Clear, 0x4C, false).Id == "NumPad5");
                Assert(KeyLayout.Resolve(Keys.Enter, 0x1C, true).Id == "NumEnter");
                Assert(KeyLayout.Resolve(Keys.Delete, 0x53, false).Id == "Decimal");
            });
            Run("Mapping: Pause, Num Lock, Print Screen, other layouts, unknown keys", () =>
            {
                Assert(KeyLayout.Resolve(Keys.Pause, 0x45, false).Id == "Pause");
                Assert(KeyLayout.Resolve(Keys.NumLock, 0x45, true).Id == "NumLock");
                Assert(KeyLayout.Resolve(Keys.Cancel, 0x46, true).Id == "Pause");
                Assert(KeyLayout.Resolve(Keys.PrintScreen, 0x54, false).Id == "PrintScreen");
                Assert(KeyLayout.Resolve(Keys.PrintScreen, 0x37, false).Id == "PrintScreen");
                Assert(KeyLayout.Resolve(Keys.A, 0x10, false).Id == "Q"); // AZERTY: the key in the Q position
                Assert(KeyLayout.Resolve(Keys.MediaPlayPause, 0x22, true) == null);
            });

            Run("Chatter: threshold is 30 ms after release", () =>
            {
                foreach (var gap in new[] { 0, 12, 30 })
                {
                    var t = new PressTracker();
                    t.Down("A", 1000); t.Up("A", 1100);
                    Assert(t.Down("A", 1100 + gap), "gap " + gap);
                    Assert(t.Chattered.Contains("A") && t.ChatterEvents == 1);
                }
                var slow = new PressTracker();
                slow.Down("A", 1000); slow.Up("A", 1100);
                Assert(!slow.Down("A", 1131) && slow.Chattered.Count == 0);
            });
            Run("Chatter: auto-repeat, other keys and first press are not flagged", () =>
            {
                var t = new PressTracker();
                Assert(!t.Down("A", 0));
                Assert(!t.Down("A", 5, autoRepeat: true));
                Assert(!t.Down("A", 6)); // already held
                t.Up("A", 10);
                Assert(!t.Down("B", 11));
                Assert(t.Presses == 2 && t.ChatterEvents == 0);
            });
            Run("Chatter: survives the millisecond counter wrapping", () =>
            {
                var t = new PressTracker();
                t.Down("A", int.MaxValue - 50); t.Up("A", int.MaxValue - 5);
                Assert(t.Down("A", unchecked(int.MaxValue + 10)));
                t.Up("A", -100);
                Assert(!t.Down("A", 100));
            });
            Run("Chatter: losing focus forgets earlier releases", () =>
            {
                var t = new PressTracker();
                t.Down("A", 0); t.Up("A", 10); t.ReleaseAll();
                Assert(!t.Down("A", 15));
                t.ReleaseAll();
                Assert(t.Held.Count == 0 && t.Tested.Contains("A"));
            });
            Run("Counters: held, tested, presses, Print Screen, reset", () =>
            {
                var t = new PressTracker();
                t.Down("A", 0); t.Down("B", 100);
                Assert(t.Held.Count == 2 && t.Tested.Count == 2 && t.Presses == 2);
                t.Up("A", 200); t.Up("C", 200);
                Assert(t.Held.SetEquals(new[] { "B" }) && !t.Tested.Contains("C"));
                t.ReleaseOnly("PrintScreen");
                Assert(t.Tested.Contains("PrintScreen") && t.Presses == 3);
                t.Reset();
                Assert(t.Held.Count + t.Tested.Count + t.Chattered.Count + t.Presses + t.ChatterEvents == 0);
            });
            Run("Counters: wheel notches, small touchpad steps, direction change", () =>
            {
                var w = new WheelCounter();
                w.Add(120); w.Add(240); w.Add(-120);
                Assert(w.Up == 3 && w.Down == 1);
                for (var i = 0; i < 4; i++) w.Add(30);
                Assert(w.Up == 4);
                w.Add(100); w.Add(-100);
                Assert(w.Down == 1);
                w.Reset();
                Assert(w.Up == 0 && w.Down == 0);
            });
            Run("Counters: double-click meter", () =>
            {
                var m = new DoubleClickMeter();
                m.Press(1000);
                Assert(m.GapMs == null);
                m.Press(1142);
                Assert(m.GapMs == 142);
                m.Press(9000);
                Assert(m.GapMs == 142); // a long pause starts a new pair
                Assert(DoubleClickMeter.Describe(142, 500).Contains("a double-click"));
                Assert(DoubleClickMeter.Describe(700, 500).Contains("two single clicks"));
                m.Reset();
                Assert(m.GapMs == null);
            });
            Run("Sample: half-finished test with one chattering key", () =>
            {
                var s = Session.Sample();
                Assert(s.Keys.Chattered.SetEquals(new[] { "E" }));
                Assert(s.Keys.Held.SetEquals(new[] { "LShift", "K" }));
                Assert(s.Keys.Tested.All(id => KeyLayout.Find(id) != null));
                Assert(s.Buttons.Held.SetEquals(new[] { "X1" }) && s.Buttons.Chattered.Count == 0);
                Assert(s.Wheel.Up == 7 && s.Wheel.Down == 5 && s.DoubleClick.GapMs == 142);
                s.Reset();
                Assert(s.Keys.Tested.Count == 0 && s.Buttons.Tested.Count == 0 && s.Wheel.Up == 0 && s.DoubleClick.GapMs == null);
            });

            foreach (var f in Failures) Console.WriteLine("FAIL " + f);
            Console.WriteLine(_passed + " passed, " + Failures.Count + " failed");
            return Failures.Count == 0 ? 0 : 1;
        }

        private static void Run(string name, Action test)
        {
            try { test(); _passed++; }
            catch (Exception ex) { Failures.Add(name + ": " + ex.Message); }
        }

        private static void Assert(bool condition, string detail = null)
        {
            if (!condition) throw new Exception("assertion failed " + detail);
        }
    }
}

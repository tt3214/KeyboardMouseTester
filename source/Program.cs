using System;
using KeyboardMouseTester.UI;
using WUH.Shared;

namespace KeyboardMouseTester
{
    internal static class Program
    {
        [STAThread]
        private static void Main() => UtilityForm.RunApp("Keyboard and Mouse Tester", () => new MainForm());
    }
}

# Keyboard and Mouse Tester

Lights up every key and mouse button as you press it and flags double-typing. Part of Windows Utility Hub.
One small `.exe`, no installer, no administrator rights, no network.

## Privacy
Keys are read only from this window's own messages (`ProcessCmdKey` / `ProcessKeyPreview`), so only while it is
focused. There are **no global hooks**, nothing is written to disk and nothing is sent anywhere.

## What it does
- Full-size keyboard (laptop layout hides the number pad); held, tested and chattering keys are marked.
- Chatter: pressed again within 30 ms of release (auto-repeat ignored). Also applied to mouse buttons.
- Five mouse buttons, wheel counters, double-click timing, pointer trail pad, Reset.
- Alt+F4 closes. Every other key, including Tab and Esc, is captured for testing.

## Limits
Windows handles Win+L, Alt+Tab, Ctrl+Alt+Del and the Start menu; Fn never reaches programs. Labels are US.

## Build and test
```powershell
cd source; dotnet build -c Release
cd ..\tests; dotnet run -c Release          # layout, key mapping, chatter timing, counters
```
`WUH_SAMPLE=1` shows a made-up half-finished test and ignores real input (screenshots only).

## Download and verify
- Download `KeyboardMouseTester.exe` and `SHA256.txt` from the [latest release](https://github.com/tt3214/KeyboardMouseTester/releases/latest).
- Check the file before running it: `(Get-FileHash .\KeyboardMouseTester.exe -Algorithm SHA256).Hash` must equal the value in `SHA256.txt`.
- Or build it yourself from this source with the .NET SDK: `dotnet build source -c Release`, and run the tests with `dotnet run -c Release --project tests`.
- The exe is not code-signed yet, so Windows SmartScreen may warn on first run.

## Repository layout
- `source/`: the app. `tests/`: dependency-free test runner. `docs/`: testing notes. `assets/`: icon and screenshots.
- `shared/`: the window, theme and button code that every NeatExe tool compiles into its exe (an identical copy is in each tool's repository).

## More free Windows tools
Part of **[NeatExe](https://neatexe.com)**, a collection of free, portable Windows tools. See the [full list of tools](https://github.com/tt3214/windows-utility-hub), each open source with checksummed releases.

Tool page with download and checksum: https://neatexe.com/tools/keyboard-mouse-tester

## Licence
[MIT](LICENSE).

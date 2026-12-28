# Keyboard and Mouse Tester: testing record

Only results that were actually observed are recorded here.

## Environment
Windows 11 Home 26H2 (build 26300), 2026-12-28.

## Automated tests
`dotnet run -c Release`: 17 passed, 0 failed. Layout size, no overlaps, every key resolves from its Keys value and
scan code, left/right modifiers, number pad with Num Lock off, chatter timing (0, 12, 30, 31 ms, auto-repeat,
counter wrap, focus loss), press, wheel and double-click counters, sample data. No window, no input.

## Real app checks (release exe)
- Window stayed responsive (60/60 polls over 6 s); no CPU used when idle and untouched.
- Key messages posted to the app's own window (Q twice, Tab, F10, Print Screen release) were counted and the fast
  repeat of Q was flagged. The window stayed responsive (no menu mode) and closed normally.
- Light and dark screenshots from sample data.

## Not tested
- [ ] Pressing physical keys one by one and checking each lights the right spot; ISO, AltGr and non-US keyboards.
- [ ] Windows key, Alt on its own, Alt+F4, Pause, media keys and number pad with Num Lock off on real hardware.
- [ ] Mouse buttons (including X1/X2), wheel, touchpad scrolling, double-click timing, trail pad by hand.
- [ ] A really chattering switch; Reset and the laptop layout toggle in the running window.
- [ ] Windows 10, 125% / 150% scaling and small screens.

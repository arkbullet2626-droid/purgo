# M0 test list (v0.1.0-m0)

M0 doesn't change anything on the PC, so **tests 1-24 are safe on your main Windows 11 Pro PC**.
Tests 25-28 need a VM or a second account, as noted.

Tick each one. If something fails, note what you saw and send a screenshot plus the newest file from the logs folder
(Settings > Open logs folder).

## Install and first launch
1. Run `Purgo-Setup-0.1.0-m0-x64.exe`. SmartScreen may warn: More info > Run anyway. Setup should install without errors.
2. Setup offers "Open Purgo now". Leave it ticked and finish. Purgo opens **without** a second permission prompt.
3. A "Welcome to Purgo" note appears, explaining the permission prompt, privacy and 13+. Click **Got it**.
4. Close Purgo and open it from the Start menu. Windows shows the permission (UAC) prompt; choose Yes. The welcome note does **not** appear again.
5. Start menu has a "Purgo" entry with the amber P icon. The taskbar and the window's title bar show the same icon.

## Window
6. The title bar shows the P icon, "Purgo" and "by Opifex Studios", in Opifex colours with no white strip.
7. Drag the window by its title bar. It moves.
8. Minimise, maximise, restore and close all work. Hovering the maximise button shows Snap Layouts.
9. Double-clicking the title bar maximises and restores.
10. Resize from all edges and corners. The window stops shrinking at roughly 960×640, and nothing overlaps or gets cut off.
11. Move it to a second monitor, or change display scaling to 125% or 150%. Text stays sharp and the layout holds.
12. Colours: near-black background, slightly lighter cards, cream text, amber accents. No purple or blue anywhere.

## Navigation
13. Click each sidebar item: Home, Apps, Privacy, Startup, Fresh PC, Undo Center, Settings. Each page loads, and the selected item has an amber marker.
14. Apps, Privacy, Startup, Fresh PC and Undo Center each show a "Coming in Mx" badge and a list of what's planned.
15. Keyboard only: press Tab to reach the sidebar, arrow keys to move through it and Enter or Space to open a page. A focus outline is always visible.

## Home
16. The "This PC" card shows the right Windows name ("Windows 11 Pro", **not** "Windows 10 Pro"), edition "Pro", and version plus build. Compare with Win+R > `winver`.
17. Free space matches File Explorer > This PC for C: (within rounding), and the bar looks about right.
18. Last Purgo session says "Purgo hasn't changed anything on this PC yet".
19. "Clean my PC" is greyed out and says "Coming in a later preview".
20. No warning banners appear on your normal admin account.

## Settings
21. The data folder shows `C:\Users\<you>\AppData\Roaming\Opifex\Purgo`. "Open data folder" opens it in Explorer and shows `logs`, `journal`, `reports` and `settings.json`.
22. "Open logs folder" opens `logs`, which holds today's `purgo-YYYYMMDD.log`. Open the log: it has a start line and a "System: build ..." line, and doesn't include your name.
23. Turn both toggles off, close Purgo and reopen it. They're still off. Turn them back on.
24. Discord (sidebar) and "Join our Discord" (Settings) open https://discord.gg/u6D34HzhQx in your normal browser.
    Check in Task Manager > Details that the browser is **not** running as admin (add the "Elevated" column: it should say No).

## Single copy
25. With Purgo open, launch it again from the Start menu and accept the permission prompt. No second window opens, and the existing window comes to the front (also if it was minimised).

## VM or second account
26. **Windows 11 Home VM:** Home shows edition "Home" and no warnings.
27. **Windows 10 22H2 VM:** Purgo installs and opens. Home shows "Windows 10 ..." with build 19045 and no "not supported" warning.
28. **Different account (any VM):** create a *standard* (non-admin) user, sign in as that user and open Purgo. When UAC asks, type the admin account's password. Home shows the yellow "Purgo is running as a different account" warning.

## Uninstall
29. Settings > Apps > Installed apps > Purgo > Uninstall. It asks whether to delete settings, logs and change history. Choose **No**: `%AppData%\Opifex\Purgo` is kept. Reinstall, then uninstall again and choose **Yes**: the folder is gone.
30. After uninstalling, `C:\Program Files\Opifex\Purgo` is gone and the Start menu entry is removed.

## Portable zip
31. Unzip `Purgo-0.1.0-m0-portable-x64.zip` to a folder (e.g. Desktop\PurgoPortable) and run `Purgo.exe`. It works the same and uses the same data folder.

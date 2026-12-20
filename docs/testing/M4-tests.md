# M4 test list (v0.6.0-m4)

M4 adds the **Startup** page. Everything here is on your main PC and can be undone.
Tests 1–8 change nothing. Tests 9–15 turn one app off at startup and back on.
If anything fails: screenshot, plus the newest log from Settings > Open logs folder.

## Install
1. Run `Purgo-Setup-0.6.0-m4-x64.exe` over the old version. The sidebar footer says `v0.6.0-m4 · M4 preview: Startup`.

## Looking (changes nothing)
2. Open **Startup**. The top card says how many apps can start when you sign in and how many are on.
3. Compare with Task Manager (Ctrl+Shift+Esc) > **Startup apps**. The same apps are listed, and each one's On/Off matches Task Manager's Enabled/Disabled.
4. Each app shows a note, where it starts from ("Starts for your account", "Shortcut in your Startup folder"…), whether it's on now, and the command it runs in small grey text.
5. Anything like Windows Security, Realtek audio, touchpad or antivirus says **Keep on** and its switch is greyed out.
6. Flip any switch: its pill changes to "Will turn off" / "Will turn on" and the bottom bar counts it. Click **Reset**: everything goes back and the bar says "No changes yet".
7. **Use Purgo's suggestions** with **A PC I've been using** selected: only "Safe to turn off" apps switch off. With **A new PC**: "Optional" ones (Steam, Discord…) switch off too. Nothing changes on the PC yet. Click Reset.
8. Make the window narrow and wide: nothing is cut off, the bottom bar stays visible.

## Dry run (changes nothing)
9. Settings > Testing > **Dry run** on. Switch one app off > **Apply changes…** > run the dry run. Task Manager still shows it Enabled. Turn Dry run **off**.

## Real change and undo
10. Pick one app you don't need at sign-in (Spotify, Steam, Discord, Edge pre-loading…). Switch it off > **Apply changes…** > confirm. "1 change(s) made." The page reloads and it says "now off".
11. Task Manager > Startup apps (press F5 or reopen): it says **Disabled**. The app itself still opens normally from Start.
12. Restart your PC (or sign out and in): that app doesn't start by itself.
13. Undo Center: a "Startup apps" session is there. Click **Undo this session**.
14. Task Manager > Startup apps: it's **Enabled** again, and Purgo's Startup page says "now on".
15. Turn something on in Purgo that you'd disabled earlier in Task Manager (if you have one): Task Manager shows Enabled. Undo it in the Undo Center: Task Manager shows Disabled again.

# M7 test list (v1.0.0-rc1)

Main PC only. Everything here can be undone. This is the release candidate: if it all passes, it becomes v1.0.

## Installer (the first-run fix)
1. Download `Purgo-Setup-1.0.0-rc1-x64.exe` from the builds page and double-click it. Click **More info** > **Run anyway** on the blue warning.
2. The setup wizard should open on the **first** try. Tell me if it doesn't.
3. Because your current Purgo is installed for all users, setup says it will remove the older version first. Click **OK**. Windows asks for permission once; choose **Yes**.
4. Finish setup with "Open Purgo now" ticked. Windows asks for admin as usual; choose **Yes**. The footer says `v1.0.0-rc1 · Release candidate`.
5. Your settings and history are still there: Undo Center shows your earlier sessions, and Home shows the same new/used PC choice.
6. Windows Settings > Apps > Installed apps: only **one** Purgo is listed.
7. Start menu: search "Purgo" and open it from there.
8. Run the same installer again over itself. It goes straight to the wizard with no "older version" message, and Purgo still works afterwards.

## Update check
9. Settings > **Check for updates** is on. Click **Check now**. Because the repo is still private and has no releases yet, it says no published release was found. That's expected.
10. Turn **Check for updates** off, close and reopen Purgo: no update note on Home. Turn it back on.
(When v1.0 is published, testing that Home shows the "new version" note happens with the next version after it.)

## Keyboard
11. Use Purgo with the keyboard only: **Tab** moves between controls, the arrow keys move in the left menu, **Space** ticks and unticks boxes and switches, **Enter** presses buttons. Every focused control shows an outline.
12. Open Clean my PC, then press **Esc**: the preview closes and nothing changes.

## Screen reader (optional, about 5 minutes)
13. Turn on Narrator (**Ctrl + Win + Enter**). Tab through Home, Apps and Settings: every button, tick box and switch is read with a name, not just "button". Open Clean my PC and untick something: Narrator reads the new count. Turn Narrator off with **Ctrl + Win + Enter**.

## Docs
14. Read `docs/help.md` on GitHub (in the repo's docs folder) and the README. Tell me if anything is unclear or wrong.

## Uninstall
15. Windows Settings > Apps > Installed apps > Purgo > **Uninstall**, and choose **No** to keep your data. Purgo is gone from Start. Then reinstall from the same installer: your Undo Center history is back.

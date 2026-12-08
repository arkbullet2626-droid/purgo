# M1 test list (v0.2.0-m1)

M1 adds the safety engine: restore points, the change journal, the Undo Center, dry run and a harmless "safety test".
The only changes M1 can make are two test values Purgo owns, plus turning on System Protection if you choose to.
**Tests 1–14 are safe on your main PC.** Tests 15–24 need a VM (see `vm-setup.md`); Windows 11 Pro VM unless noted.

If anything fails: screenshot, plus the newest log from Settings > Open logs folder, plus the `journal` folder.

## Upgrade and placeholder fix (main PC)
1. Run `Purgo-Setup-0.2.0-m1-x64.exe` over M0. It upgrades without uninstalling. The sidebar footer says `v0.2.0-m1 · M1 preview`.
2. Apps / Privacy / Startup / Fresh PC pages: make the window narrow, then wide. The "Coming in Mx" line wraps neatly and nothing is cut off. (If this isn't the "not moving correctly" problem you saw, tell me what is.)

## Undo Center basics (main PC)
3. Undo Center shows the System Protection card with a green dot ("On for drive C:") or an orange dot ("Off").
4. With no changes yet it says "Purgo hasn't changed anything on this PC yet", and "Undo everything Purgo did" is greyed out.
5. "Open Windows System Restore" opens Windows' System Restore wizard. Close it with Cancel.

## Dry run (main PC)
6. Settings > Testing > turn **Dry run** on. Click **Run safety test**.
7. The preview shows "Dry run is on", lists 2 changes in plain English, and its button says "Run dry run". Cancel is the default (pressing Enter cancels).
8. Click Run dry run. No restore point is made, and the summary says "2 change(s) would have been made. Nothing was changed."
9. Undo Center shows a "Safety test" session marked "Dry run", with no Undo buttons enabled.
10. Open Registry Editor (Win+R > `regedit`) and check there is **no** `HKEY_CURRENT_USER\Software\Purgo Safety Test` key.
11. Turn Dry run **off** again.

## Real safety test (main PC is fine; it only touches Purgo's own test values)
12. Run safety test > Make these changes. If System Protection is off you're asked about it first (see test 17).
    "Creating a restore point" appears, then "Making changes", then "Done: 2 change(s) made. A restore point was created first."
13. In regedit, both exist with TestValue = 1:
    `HKEY_CURRENT_USER\Software\Purgo Safety Test` and `HKEY_LOCAL_MACHINE\SOFTWARE\Purgo Safety Test`.
    Home now shows today's date and time as the last Purgo session.
14. Undo Center: open the session. Click **Undo** on "Safety test: your account" and confirm. Only the HKCU key disappears (press F5 in regedit); the HKLM one stays.
    Then click **Undo this session**: the HKLM key disappears too. Both entries say "Undone ...".

## The full cycle (VM)
15. **Win 11 Pro VM:** run the safety test, then check regedit (both values exist), **restart the VM**, check again (still there),
    open Purgo > Undo Center > Undo this session, check regedit (both keys gone), restart, check again (still gone).
16. Run the safety test **twice in a row** (within a minute). Both times the summary says a restore point was created.
    Check Control Panel > Recovery > Open System Restore > "Show more restore points": two "Purgo: Safety test" points.
    (This checks the 24-hour limit workaround.)
17. In regedit, `HKEY_LOCAL_MACHINE\SOFTWARE\Microsoft\Windows NT\CurrentVersion\SystemRestore` has **no**
    `SystemRestorePointCreationFrequency` value after tests 15–16 (unless it was there before, in which case it's unchanged).
18. **System Protection off:** in the VM open "Create a restore point" (search Start), select C:, Configure, "Disable system protection", OK.
    In Purgo run the safety test. Purgo explains System Protection and offers "Turn on and continue", "Continue without a restore point" or "Cancel".
    - Choose **Cancel**: nothing changes.
    - Run again and choose **Continue without a restore point**: changes are made, and the Undo Center session says "No restore point: You chose to continue without a restore point."
    - Undo that session.
19. Run again and choose **Turn on and continue**. A restore point is created. In "Create a restore point" > Configure, protection is on and Max Usage is about 5%.
20. Undo Center > **Undo everything Purgo did**: every remaining test change is undone, and the button greys out.
21. **Interrupted session:** run the safety test and, while "Creating a restore point" shows, end Purgo with Task Manager (End task).
    Reopen Purgo. No error appears, and `SystemRestorePointCreationFrequency` is back to how it was (test 17). If a session shows, it's marked "interrupted" and any change it lists can be undone.
22. **Win 11 Home VM:** repeat tests 12–14 and 16. Everything works the same on Home.
23. **Win 10 22H2 VM:** repeat tests 12–14 and 16.
24. **Something else changed it:** run the safety test, then in regedit change HKCU TestValue to 5. Undo the session. The key is removed anyway (undo always goes back to the state before Purgo).

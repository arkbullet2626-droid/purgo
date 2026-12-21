# M6 test list (v0.8.0-m6)

M6 adds **Clean my PC**, the first-run "new PC?" question, the "Windows updated" reminder and report export. Everything is on your main PC and can be undone.
If anything fails: screenshot, plus the newest log from Settings > Open logs folder.

## Install
1. Download `Purgo-Setup-0.8.0-m6-x64.exe` from the builds page and run it over the old version. The footer says `v0.8.0-m6 · M6 preview: One-click clean`.

## The "new PC?" question
2. Because you've already picked an option on earlier pages, Purgo doesn't ask on start. Home shows "Set up for a new PC" or "Set up for a PC in use" under **Clean my PC**.
3. Click **Change** under it: the question appears with "It's a new PC", "I've been using it" and "Not now". Pick **I've been using it**. Home says "Set up for a PC in use". Open Apps/Privacy/Startup: the same option is selected there.
4. (Optional, to see the first-run version) Close Purgo, delete `%AppData%\Opifex\Purgo\settings.json`, open Purgo: after the welcome note it asks the question. Answer it.

## Clean my PC as a dry run (changes nothing)
5. Settings > Testing > **Dry run** on.
6. Home > **Clean my PC**. "Looking at your PC" shows for a few seconds, then the preview lists changes grouped as Apps, the privacy groups and Startup.
7. Check the preview never lists regular programs (things with their own uninstaller), "Your call" apps, or protected things like Windows Security.
8. Run the dry run. The summary says the changes "would have been made". Nothing on the PC changed. Turn Dry run **off**.

## Real one-click clean and undo
9. With **I've been using it** selected, click **Clean my PC** > review the list > confirm. It finishes with "N change(s) made."
10. Spot-check: an app from the list is gone from Start, a privacy setting from the list says "Already done" on Privacy, and a startup app from the list is Disabled in Task Manager.
11. Undo Center: one "Clean my PC" session holds all of it. Click **Undo this session**. Removed Store apps get reinstalled where Purgo can (this can take a few minutes), and settings and startup apps go back.
12. Run **Clean my PC** again right away: if you didn't undo in step 11, it says "Nothing to clean".

## Report
13. Undo Center > **Export report**. A "Report saved" message shows and a folder opens with `Purgo report <date>.txt`.
14. Open it: it lists each session with its changes marked [done], [undone], [failed] or [dry run], and has no personal details (no user name or file paths from your folders).

## Windows updated reminder
15. Can't easily be tested by hand (it needs a Windows feature update). It's covered by the automatic test; skip it.

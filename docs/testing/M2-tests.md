# M2 test list (v0.4.0-m2)

M2 adds the **Apps** page: scan, sort into groups, tick, preview, remove, and reinstall from the Undo Center.
Everything here is on your main PC. Other Windows versions are covered by the automatic Windows test on GitHub and by outside testers.

Tests 1–12 change nothing. Tests 13–19 remove **one** small app of your choice and put it back.
If anything fails: screenshot, plus the newest log from Settings > Open logs folder.

## Install
1. Run `Purgo-Setup-0.4.0-m2-x64.exe` from your `Desktop\purgo` folder over the old version. The sidebar footer says `v0.4.0-m2 · M2 preview: Apps`.

## Scanning (changes nothing)
2. Open **Apps**. Before scanning it says scanning only reads your app list. Click **Scan apps**. A spinner shows, then "Found N apps…" within about 10 seconds.
3. Groups appear in this order (empty ones are hidden): **Safe to remove** and **Probably junk** (open), **Your call**, **Other apps on this PC** (closed).
4. Open each group. Each app has a name, a one-line description, an italic "if you remove it" note, and a grey line with Store app/Program, size or date where known, and whether it can be reinstalled.
5. Check that none of these appear anywhere in the lists: Microsoft Store, App Installer, Edge, WebView2, Windows Security, Xbox Identity Provider / Gaming Services, NVIDIA or Realtek driver software, Visual C++ / .NET runtimes. (They're protected and hidden.)
6. Settings > turn on **Show protected items** (if you have the toggle), go back to Apps and click **Scan again**: a **Protected** group appears with no checkboxes you can tick. Turn it back off.
7. Apps you installed yourself (Discord, Steam, games…) are in **Other apps on this PC** and are **not** ticked.

## Ticks and search (changes nothing)
8. "What kind of PC is this?" > **A new PC**: Safe to remove and Probably junk apps are ticked. Switch to **A PC I've been using**: only Safe to remove apps stay ticked. Close and reopen Purgo, scan: your choice is remembered.
9. The bar at the bottom says how many apps are picked and how many can't be reinstalled by Purgo. It updates when you tick or untick.
10. **Untick everything**: the bar says "Nothing picked yet" and **Remove picked apps…** is greyed out. Use **Tick all** / **Untick all** on one group: only that group changes.
11. Type part of an app name in the search box: only matching apps show, groups with no match disappear. Clear it: everything is back.
12. Make the window narrow and wide: text wraps, nothing is cut off, the bottom bar stays visible.

## Dry run of a removal (changes nothing)
13. Settings > Testing > **Dry run** on. On Apps, tick 2–3 apps and click **Remove picked apps…**.
    The preview lists each app with what it means and, for ones Purgo can't reinstall, says so. Click the dry-run button.
    The summary says the changes "would have been made". The apps are all still in the Start menu. Turn Dry run **off**.

## Real removal of one app and putting it back
Pick **one** app you don't care about that says "can be reinstalled from the Undo Center", ideally **Microsoft News**, **Weather** or **Feedback Hub**.

14. Untick everything, tick only that app, **Remove picked apps…** > confirm in the preview.
    It finishes in a few seconds with "1 change(s) made." The page scans again and the app is gone from the list and from the Start menu.
15. Undo Center shows a "Remove apps" session with that app.
16. Click **Undo** on it. It takes up to a minute (it downloads the app from the Microsoft Store). It says it's undone, and the app is back in the Start menu and opens.
17. On Apps, **Scan again**: the app is back in its group.

## Optional: a regular program
Only if you have a program you really want gone (a trial, a game you don't play).
18. Tick it and remove it. Purgo first explains that its own uninstaller will open. Click through the uninstaller.
    When it finishes, Purgo checks and says "1 change(s) made", and the program is gone from Settings > Apps.
19. Try one where you **cancel** the uninstaller instead: Purgo says it didn't work and the program is still installed. Nothing gets reinstalled or changed.

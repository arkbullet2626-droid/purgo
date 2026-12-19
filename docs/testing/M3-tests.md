# M3 test list (v0.5.0-m3)

M3 adds the **Privacy** page. Everything here is on your main PC, and everything can be undone from the Undo Center.
Tests 1–9 change nothing. Tests 10–16 change real Windows settings and put them back.
If anything fails: screenshot, plus the newest log from Settings > Open logs folder.

## Install
1. Run `Purgo-Setup-0.5.0-m3-x64.exe` from your `Desktop\purgo` folder over the old version. The sidebar footer says `v0.5.0-m3 · M3 preview: Privacy`.

## Looking (changes nothing)
2. Open **Privacy**. Within a couple of seconds the top card says how many settings there are and how many are already done on this PC.
3. Five groups show, all open: Tracking and diagnostics, Ads and suggestions, Search, Activity and history, Copilot and AI. Each header says how many settings it has, how many are already done and how many are picked.
4. Each setting has a name, what it does, an italic "what changes" line, and a pill on the right: Recommended, Optional, Your call, Already done on this PC, or Partly done.
5. "Already done on this PC" settings have a greyed-out checkbox you can't tick.
6. **A new PC** ticks Recommended and Optional. **A PC I've been using** ticks only Recommended. "Stop showing recent files" (Your call) is never ticked for you.
7. The choice is shared with the Apps page: change it here, open Apps, scan, and the same option is selected there.
8. **Untick everything**: the bottom bar says "Nothing picked yet" and **Apply picked settings…** is greyed out. Tick one by hand: the count updates.
9. Make the window narrow and wide: text wraps, nothing is cut off, the bottom bar stays visible.

## Dry run (changes nothing)
10. Settings > Testing > **Dry run** on. Privacy > tick 3 or 4 settings > **Apply picked settings…**. The preview lists each change grouped by category. Run the dry run. The summary says they "would have been made" and nothing on the page changes to "Already done". Turn Dry run **off**.

## Real changes and undo
11. Before: press Win+S and type `weather`. Note whether web/Bing results show.
12. Pick **A PC I've been using**, then **Apply picked settings…** > confirm. The summary says how many changes were made. The page reloads and those settings now say "Already done on this PC".
13. Sign out and back in. Win+S > `weather`: no web results now. Start has no suggested apps or account reminders. Settings > Privacy & security > General: "Let apps show me personalized ads" is off.
14. Undo Center: there's a "Privacy settings" session listing every value that changed. Click **Undo this session**.
15. Back on Privacy, the settings you changed no longer say "Already done" (unless they were already done before step 12).
16. Sign out and back in: web results in search are back the way they were in step 11.

# M5 test list (v0.7.0-m5)

M5 adds the **Fresh PC** page. Everything here is on your main PC and can be undone.
Tests 1–7 change nothing. Tests 8–13 install one small app and uninstall it again. You need an internet connection.
If anything fails: screenshot, plus the newest log from Settings > Open logs folder.

## Install
1. Run `Purgo-Setup-0.7.0-m5-x64.exe` over the old version. The sidebar footer says `v0.7.0-m5 · M5 preview: Fresh PC`.

## Looking (changes nothing)
2. Open **Fresh PC**. It says "Checking which apps you already have…" for a few seconds, then "43 free apps. N are already on this PC."
3. Apps you already have (Discord, Steam, Chrome…) say **Already installed** and their checkbox is greyed out. Apps you don't have say "From winget" or "From Microsoft Store".
4. Groups show how many apps they have, how many are installed and how many are picked.
5. Search for `pdf`: only PDF apps show and empty groups disappear. Clear it.
6. Tick two apps: the bottom bar says "2 apps to install". **Untick everything**: "Nothing picked yet" and the button greys out.
7. Make the window narrow and wide: nothing is cut off, the bottom bar stays visible.

## Dry run (changes nothing)
8. Settings > Testing > **Dry run** on. Tick one app > **Install picked apps…**. The preview lists "Install …" with where it comes from and a note that you accept the app's license. Run the dry run: nothing is installed. Turn Dry run **off**.

## Real install and undo
Pick **one** small app you don't have and don't mind installing for a minute, e.g. **7-Zip**, **Everything**, **WinDirStat** or **CPU-Z**.

9. Tick it > **Install picked apps…** > confirm. A progress window shows "1 of 1: Install …" while it downloads. It finishes with "1 change(s) made."
10. The page reloads and that app now says **Already installed**. It's in the Start menu and opens.
11. Undo Center: an "Install apps" session is there. Click **Undo this session**. It uninstalls the app (can take a minute).
12. The app is gone from Start, and Fresh PC shows it as installable again.
13. Tick an app you **already have**, if one isn't greyed out for some reason, or skip this: Purgo says it was already installed and leaves it alone, and undo never uninstalls it.

# M6 test list (v0.8.1-m6)

Main PC only. Everything here is undoable from the Undo Center.
Tests 1 to 14 passed on v0.8.0-m6, so this list only checks what changed in v0.8.1.

## Install
1. Download `Purgo-Setup-0.8.1-m6-x64.exe` from the builds page and run it over the old version. The footer says `v0.8.1-m6 · M6 preview: One-click clean`.
2. Installer check: after you click **Run anyway** on the blue Windows warning, look at the taskbar for a flashing shield or Setup icon before opening the file again. Tell me whether there was one.

## Pick what Clean my PC changes
3. Home > **Clean my PC**. Every change in the preview has a tick box, all ticked. The button says "Make N changes".
4. Untick two things. The count at the top and on the button both go down by two.
5. Click **Untick all**: the button greys out and the text says nothing will change. Click **Tick all**: everything is ticked again.
6. Untick one app and one privacy setting, then confirm. Afterwards check that the unticked app is still in Start and the unticked setting is not "Already done" on Privacy.

## Restore point choice
7. Check whether System Protection is on: press Win+R, type `SystemPropertiesProtection`, press Enter. Your C: drive shows "On" or "Off". Close it without changing anything.
8. If it's **Off**: every preview (Clean my PC, Apps, Privacy, Startup) says System Protection is off, so there's no restore point. There is no tick box for it.
9. If it's **On**: every preview has "Make a Windows restore point first (recommended)", ticked. Leave it ticked once (you see "Saving a Windows restore point first"), and untick it once (no restore point step).
10. Undo Center > **Export report**. Each session's line says `restore point: yes`, or `no` with the reason, for example `no (System Protection is off on this PC)` or `no (You chose not to make one)`.

## Other pages unchanged
11. Apps, Privacy and Startup previews still have no tick boxes (you choose on the page itself) and still work as before.
12. Undo the sessions from this test in the Undo Center.

# v1.0.0-rc2 test list

Only the installer changed since rc1, so this list is short. Main PC only.

1. Open Purgo (rc1) and leave it open.
2. Download `Purgo-Setup-1.0.0-rc2-x64.exe` from the builds page and run it. Setup says Purgo is running and asks you to close it. There's no "Access is denied" error.
3. Close Purgo, then click **OK** (or **Retry**) in Setup. It finishes. Open Purgo: the footer says `v1.0.0-rc2 · Release candidate`.
4. Leave Purgo open and uninstall it from Windows Settings > Apps > Installed apps. The uninstaller also asks you to close Purgo first. Click **Cancel** to keep it installed.
5. Make some change with Purgo (for example one privacy setting). Then uninstall it for real, and this time choose **No** when asked about deleting settings and history.
6. Reinstall with the same rc2 installer. The Undo Center still shows the change from step 5, and Purgo doesn't ask "Is this a new PC?" again. Undo that change.

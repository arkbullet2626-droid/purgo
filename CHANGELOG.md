# Changelog

All notable changes to Purgo are listed here. Versions follow [Semantic Versioning](https://semver.org/).

## [1.0.0] - 2026-12-23

The first full release of Purgo: a free, open-source app that cleans up Windows for normal people, with a preview before every change and an undo button for (almost) everything.

### Highlights
- **Clean my PC**: one preview of the suggested apps, privacy settings and startup apps for a new PC or one in use. Untick anything you want to keep, and undo it all in one go.
- **Apps**: remove preinstalled apps, with plain notes and risk groups. Protected parts of Windows can't be removed.
- **Privacy**: 24 settings for tracking, ads, suggestions, Bing in Start search, activity history and Copilot.
- **Startup**: switch off apps that start at sign-in, the same way Task Manager does.
- **Fresh PC**: install 43 popular free apps in one go with Microsoft's winget.
- **Undo Center**: put any session back, or export a plain-text report.
- Optional Windows restore point before changes, a daily update check (never downloads anything itself), no telemetry.

### Install
Download `Purgo-Setup-1.0.0-x64.exe` below and run it. Windows may say "Windows protected your PC" because Purgo isn't code-signed yet: click **More info**, then **Run anyway**. Purgo asks for admin rights each time it opens because it changes Windows settings.

## [1.0.0-rc2] - 2026-12-23

### Fixed
- Installing or uninstalling while Purgo is open no longer fails with "Access is denied" on its files. Setup now asks you to close Purgo first.

## [1.0.0-rc1] - 2026-12-23

Release candidate for 1.0.

### Added
- **Update check.** Once a day when Purgo opens, it asks GitHub's public API for the latest release (Settings > Check for updates, with **Check now**). Home shows a note with a button to the release page. Purgo never downloads or runs anything itself, and the request carries no personal data.
- Help guide (`docs/help.md`) and an updated README.
- Release button: Actions > Build > Run workflow > publish release.

### Changed
- **The installer installs just for your account** and no longer asks for admin rights, which stops it closing silently on its first run after SmartScreen's "Run anyway". Purgo itself still asks for admin when it opens. An older all-users install is removed first (Windows asks once) and your data is kept.
- Screen readers announce progress, the Clean my PC count and the update check result as they change.
- The automatic Windows test now also checks every button and switch has a screen reader name, and installs, upgrades and uninstalls Purgo.

## [0.8.1-m6] - 2026-12-23

Fixes from Rythm's M6 testing.

### Changed
- **Clean my PC lets you pick.** Every change in its preview has a tick box (plus Tick all / Untick all), so you can keep anything you don't want touched.
- **Restore points are your choice.** When Windows System Protection is on, every preview has "Make a Windows restore point first (recommended)", ticked by default. When it's off, the preview says so. Purgo still never turns System Protection on.
- The report now says why there was no restore point (System Protection off, or you chose not to).

## [0.8.0-m6] - 2026-12-21

One-click clean.

### Added
- **Clean my PC** on Home: one preview with the suggested Store apps to remove, privacy settings and startup apps to turn off for this kind of PC, applied as one session you can undo in one go. Regular programs (which open their own uninstallers) stay on the Apps page.
- First run asks "Is this a new PC?" once; the answer is shared by Home, Apps, Privacy and Startup and can be changed from Home.
- After a Windows feature update, Home suggests checking again, with a button that runs Clean my PC.
- Undo Center: **Export report** saves a plain-text list of every change Purgo made (no personal details) and opens the folder.
- CI: the smoke test builds the one-click plan for new and used PCs, dry-runs it and exports a report.

## [0.7.0-m5] - 2026-12-21

Fresh PC: install popular free apps in one go.

### Added
- Fresh PC page with 43 free apps in 9 groups (browsers, chat, gaming, media, tools, documents, security, developer tools, cloud storage).
- Apps you already have are detected with one `winget export` and marked "Already installed".
- Installs go through the usual preview, journal and Undo Center, one at a time with progress. Undo uninstalls what Purgo installed; apps you already had are never uninstalled.
- If winget isn't on the PC, the page says so and links to App Installer in the Microsoft Store.
- CI: the smoke test installs and uninstalls a tiny app (jq) for real, and every Fresh PC ID is checked with `winget show`.

## [0.6.0-m4] - 2026-12-20

Startup: choose which apps start when you sign in.

### Added
- Startup page listing everything in the Run keys (your account, all users, 32-bit) and both Startup folders, with an on/off switch for each.
- Notes for 30 well-known startup apps. Drivers, security, typing and antivirus helpers are marked "Keep on" and can't be switched off.
- "Use Purgo's suggestions" switches off the Safe ones (and Optional ones on a new PC). Nothing changes until you press Apply.
- Apps are turned off the same way Task Manager does it (the StartupApproved flag). The app's own entry is never deleted, so Task Manager and Purgo agree, and undo puts the exact old flag back.
- CI: the smoke test adds a test startup entry, turns it off and on through the engine, and removes it.

## [0.5.0-m3] - 2026-12-19

Privacy: turn off tracking, ads and suggestions.

### Added
- Privacy page with 24 settings in five groups: tracking and diagnostics, ads and suggestions, search, activity and history, Copilot and AI.
- Each setting says what it does and what changes if you turn it off, and shows "Already done on this PC" when it's already set.
- Recommended settings are ticked on every PC, Optional ones on new PCs only, and "Your call" ones never. Settings for Windows 11 only are hidden on Windows 10.
- Everything goes through the same preview, journal and Undo Center as before. Undo puts back values that didn't exist by deleting them again.
- CI: the Windows smoke test applies every privacy setting for real, undoes it, and checks every value is back to how it was.

## [0.4.0-m2] - 2026-12-15

Apps: find and remove preinstalled apps.

### Added
- Apps page: scans Microsoft Store apps and regular programs and sorts them into Safe to remove, Probably junk, Your call, Other apps and Protected.
- Plain-English notes for 76 common preinstalled apps (Microsoft extras, games, trials, PC-maker tools), shipped inside Purgo.
- "What kind of PC is this?": a new PC ticks Safe to remove and Probably junk; a PC you've been using ticks only Safe to remove. Your call and unknown apps are never ticked for you.
- Store apps are removed for your account and Windows stops adding them for new accounts.
- Programs are removed with their own uninstaller, one at a time; Purgo checks each one is really gone.
- Undo reinstalls a removed app with winget when Purgo knows where it comes from; the preview says when an app can't be put back.
- A hard-coded never-touch list (Store, App Installer, WebView2, Edge, Windows Security and Update, Xbox sign-in and Gaming Services, runtimes, codecs, drivers, typing and accessibility) that nothing can override.
- CI: the Windows smoke test now scans apps, checks protected apps are never ticked and dry-runs the removal; every reinstall ID in the catalog is checked with winget.

### Changed
- If a removal fails halfway, Purgo doesn't reinstall anything by itself; that only happens when you ask in the Undo Center.

## [0.3.0-m1b] - 2026-12-15

### Changed
- New purple look with bubble icons and a new app icon.
- System Protection is no longer shown or offered. Purgo makes a restore point quietly only if System Protection is already on.

## [0.2.0-m1] - 2026-12-08

The safety engine. Purgo still doesn't clean anything; the only changes it can make are two harmless test values.

### Added
- Change engine: every change is detected, applied, checked, and recorded with its exact before-state. Failed changes are put back.
- Change journal in `%AppData%\Opifex\Purgo\journal` (one file per session, saved after every change, crash-safe).
- A restore point before every session, even when Windows' 24-hour limit would silently skip it, with a check that it really exists.
- Offers to turn on System Protection (capped at 5% of the drive) when it's off, or to continue without a restore point.
- Undo Center: System Protection status, undo one change, a whole session or everything, and a link to Windows System Restore.
- A preview dialog that every change goes through (Cancel is the default).
- Dry run mode and a "safety test" in Settings > Testing.
- Recovery after a crash: puts back Windows' restore point setting and marks interrupted sessions.
- Test VM setup guide (`docs/testing/vm-setup.md`).

### Fixed
- "Coming soon" pages: the line next to the milestone badge now wraps in narrow windows instead of being cut off.

## [0.1.0-m0] - 2026-12-08

First preview: the skeleton. Nothing on the PC is changed yet.

### Added
- Custom Opifex-styled window with its own title bar (draggable, resizable, minimise/maximise/close, Snap Layouts).
- Sidebar navigation: Home, Apps, Privacy, Startup, Fresh PC, Undo Center, Settings (future sections show what's coming).
- Home: Windows name, edition, version/build, free disk space and last Purgo session.
- Warnings for: not running as admin, running as a different account than the signed-in one, unsupported Windows version.
- First-run note explaining the Windows permission (UAC) prompt and Purgo's privacy promise.
- Settings: link to the Opifex Studios privacy policy, show protected items, check for updates (saved for later milestones), open data/logs folders, privacy note, about.
- Data folder `%AppData%\Opifex\Purgo` with settings, rolling logs (14 days) and folders for the journal and reports.
- Only one copy of Purgo runs at a time; opening it again brings the existing window forward.
- Discord link (opens in your normal browser, not as admin).
- Installer (Inno Setup) and portable zip built by GitHub Actions.

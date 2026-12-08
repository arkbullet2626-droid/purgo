# Changelog

All notable changes to Purgo are listed here. Versions follow [Semantic Versioning](https://semver.org/).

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

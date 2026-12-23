# Purgo

**Purgo by Opifex Studios** is a free, open-source app that cleans up a Windows PC for normal people.
It removes preinstalled junk, turns off tracking and ads, tidies startup apps and helps set up a fresh PC,
all with an undo button.

> **Status: release candidate for 1.0.** Everything below works and has an undo button.
> New to Purgo? Read the short [help guide](docs/help.md).

## What it does

| Page | What you can do |
|------|-----------------|
| **Home** | **Clean my PC**: one preview of the suggested apps, privacy settings and startup apps for your kind of PC (new or in use). Untick anything you want to keep. |
| **Apps** | Remove preinstalled apps, grouped as *Safe to remove*, *Probably junk*, *Your call* and *Other apps*, each with a plain note. |
| **Privacy** | Turn off tracking, ads, suggestions, Bing in Start search, activity history and Copilot, 24 settings in all. |
| **Startup** | Switch off apps that start when you sign in, the same way Task Manager does. |
| **Fresh PC** | Install popular free apps in one go (browsers, Discord, Steam, VLC, 7-Zip…) with Microsoft's winget. |
| **Undo Center** | Put back any session, or export a plain-text report of everything Purgo changed. |

## Why Purgo?

Tools like Chris Titus Tech's WinUtil are powerful but built for technical users: they run a remote script in an
admin terminal and offer dozens of tweaks with little explanation. Purgo is for someone who has never opened PowerShell.

- **Nothing changes without a preview.** You see a plain-English list of exactly what will happen, then confirm.
- **Everything is undoable** (or clearly labelled when it isn't). Purgo records the before-state of every change,
  and when Windows System Protection is on it offers a restore point first (ticked by default).
- **No remote code, ever.** Every action is built into the app. Purgo never downloads and runs scripts.
- **Plain English everywhere**, with a risk label on every item.
- **Used PCs are not new PCs.** On a PC you've been using, Purgo only pre-selects things that are safe to remove.
- **Private.** No telemetry, accounts or analytics.

## What it can and can't touch

Purgo will never offer to remove or disable: the Microsoft Store, App Installer (winget), WebView2, Windows Update,
Windows Security / Defender, Windows Firewall, drivers and GPU control panels, Xbox services that games need,
.NET / Visual C++ runtimes, keyboards, language packs, accessibility features, or Microsoft Edge.
PC maker utilities (Dell, HP, Lenovo, ASUS...) are always "Your call" and never pre-selected.

## Requirements

- Windows 11 (Home or Pro) or Windows 10 22H2
- 64-bit (x64) PC. Windows on ARM PCs run the x64 build through Windows' built-in emulation.
- An administrator account

## Install

1. Download `Purgo-Setup-<version>-x64.exe` from the [Releases](../../releases) page.
2. Run it. Windows may show a SmartScreen warning (see below). Setup installs Purgo just for your account, so it
   doesn't ask for admin rights. If an older version (before 1.0) was installed for all users, Setup removes it
   first and Windows asks for permission once.
3. Open Purgo. When Windows asks "Do you want to allow this app to make changes to your device?", choose **Yes**.

Prefer no installer? Download the portable zip, unzip it anywhere and run `Purgo.exe`.

### About the SmartScreen warning

Purgo isn't code-signed yet, so Windows may say **"Windows protected your PC"** the first time you run it.
That warning appears for any new app that hasn't built up a reputation with Microsoft or isn't signed.
It doesn't mean Purgo is harmful, but you should only click past it if you downloaded Purgo from this repository's
Releases page. To continue: click **More info**, then **Run anyway**.
Signing releases (for example with Microsoft Artifact Signing) would remove this warning.

You can check a download hasn't been tampered with by comparing its SHA-256 hash with `SHA256SUMS.txt` on the release:
`Get-FileHash .\Purgo-Setup-*.exe` in PowerShell.

### Why does it ask for administrator rights every time?

Removing apps and changing Windows settings needs admin rights, so Windows asks every time Purgo opens.
Purgo still never changes anything until you've seen the preview and confirmed.

## Updates

Once a day when it opens, Purgo asks GitHub whether there's a newer release (Settings > Check for updates, on by
default, with a **Check now** button). If there is, Home shows a note with a button that opens the release page.
Purgo never downloads or runs the update itself: you download the new installer and run it, and your settings and
change history are kept.

## Where Purgo keeps its data

`%AppData%\Opifex\Purgo\`: settings, logs, the change journal (used for undo) and exported reports.
Uninstalling asks whether to delete this folder; keeping it lets a reinstalled Purgo undo earlier changes.

## Privacy

Purgo collects no data. The only network traffic is winget (for installs you choose in Fresh PC and for reinstalling
removed Store apps from the Undo Center) and the optional daily update check, which asks GitHub's public API for the
latest version number with no personal details, IDs or cookies. Purgo is for people aged 13 and over.
Full policy: [opifexstudios.ca/privacy](https://opifexstudios.ca/privacy/).

## Build it yourself

You need Windows 10/11, the [.NET 10 SDK](https://dotnet.microsoft.com/download) and (optionally) Visual Studio 2026
with the "Windows application development" workload.

```powershell
git clone <this repo>
cd purgo
dotnet test --project tests/Purgo.Tests
dotnet publish src/Purgo.App/Purgo.App.csproj -c Release -r win-x64 -p:Platform=x64 -o out/Purgo
.\out\Purgo\Purgo.exe
```

The installer is built with [Inno Setup 6](https://jrsoftware.org/isinfo.php):
`ISCC.exe /DAppVersion=0.1.0 /DSourceDir=%CD%\out\Purgo /DOutputDir=%CD%\out installer\Purgo.iss`

`Purgo.Core` and the tests also build and run on Linux/macOS (useful for CI), but the app itself needs Windows.

### Project layout

| Folder | What it is |
|--------|------------|
| `src/Purgo.App` | WinUI 3 user interface |
| `src/Purgo.Core` | All scanning, change and undo logic (no UI code) |
| `tests/Purgo.Tests` | Unit tests for Core, using fake registry/apps/services |
| `catalog/` | App, tweak and Fresh PC lists that ship with each release |
| `installer/` | Inno Setup script |

Every push to `main` runs a smoke test on GitHub's Windows machine: it opens every page, checks every button has a
screen reader name, applies and undoes privacy settings and a startup change for real, installs and uninstalls a
small app with winget, and installs, upgrades and uninstalls Purgo itself. Manual test lists are in `docs/testing/`.

### Releasing

Actions > **Build** > **Run workflow** on `main`, tick **publish release**. It tags the commit as
`v<InformationalVersion>` from `Directory.Build.props` and attaches the installer, portable zip and checksums,
with the matching `CHANGELOG.md` section as release notes. Versions with a suffix (`1.0.0-rc1`) are pre-releases.

## Contributing

See [CONTRIBUTING.md](CONTRIBUTING.md), especially for proposing catalog entries. Security issues: [SECURITY.md](SECURITY.md).
Chat with us on [Discord](https://discord.gg/u6D34HzhQx).

## Acknowledgements

- Inspired by [Chris Titus Tech's WinUtil](https://github.com/ChrisTitusTech/winutil) (MIT). Any app list or tweak
  informed by WinUtil will be credited here and in the catalog file it appears in.
- Discord logo from [Simple Icons](https://simpleicons.org/) (CC0).

## Licence

MIT. See [LICENSE](LICENSE). Purgo is not affiliated with Microsoft.

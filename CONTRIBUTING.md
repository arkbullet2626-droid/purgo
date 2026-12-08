# Contributing to Purgo

Thanks for helping! Purgo's users are non-technical, so every change is judged on one question first:
**is it safe and understandable?** If a choice is between "powerful" and "safe and understandable", we pick safe.

## Ground rules

- No remote code. Purgo never downloads and runs scripts, and every action is defined in the app or its bundled catalogs.
- Every change must be previewable and undoable (or clearly labelled as not undoable).
- Plain English. If a technical term is unavoidable, explain it in one short sentence.
- Nothing on the never-touch list (see README) can be removed or disabled, whatever a catalog says.
- No telemetry, analytics or new network calls.

## Proposing a catalog entry

Catalogs live in `catalog/` (`apps.json`, `tweaks.json`, `freshpc.json`). Open an issue or PR that includes:

1. **What it is**, in one or two plain sentences a non-technical person would understand.
2. **What happens if it's removed/changed**, including anything that stops working.
3. **Suggested risk label**: Safe to remove, Probably junk, Your call or Protected, and why.
4. **Default selection** for new PCs and for used PCs. Used-PC defaults may only be on for "Safe to remove".
5. **Which editions/builds** it applies to (Home/Pro, Windows 10 22H2 / Windows 11 builds).
6. **How to undo it**: winget ID / Store link for apps; exact original values for tweaks.
7. **Evidence**: links to Microsoft docs or testing notes. If it came from WinUtil or another project, say so
   (we credit sources).
8. **Testing**: confirm you ran apply → verify → reboot → verify → undo → verify on a VM (never your main PC).

PC maker utilities (Dell, HP, Lenovo, ASUS...) are always "Your call".

## Code changes

- `Purgo.Core` holds all logic and must stay free of UI code. Put Windows access behind interfaces so it can be faked.
- Add unit tests in `Purgo.Tests` for any Core change. `dotnet test --project tests/Purgo.Tests` must pass.
- Use the native Windows APIs where they exist. PowerShell is a last resort, with fixed embedded script text and
  parameters passed safely. Never build a command from user input.
- Logs must not contain personal data beyond what's needed for troubleshooting.
- UI text follows the Opifex palette and stays plain English. Check keyboard navigation and screen reader names.

## Pull requests

Keep PRs focused, describe what changed in plain language, and list how you tested it.

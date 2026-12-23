# Purgo help

Purgo cleans up Windows: it removes preinstalled junk, turns off tracking and ads, tidies startup apps and helps set up
a fresh PC. Nothing changes until you've seen a preview and said yes, and almost everything can be undone.

## The first time you open it

1. Windows asks **"Do you want to allow this app to make changes to your device?"** Choose **Yes**. Purgo needs admin
   rights to change Windows settings, so Windows asks every time Purgo opens.
2. Purgo asks **"Is this a new PC?"**
   - **It's a new PC**: Purgo suggests a deeper clean, since nothing you use is set up yet.
   - **I've been using it**: Purgo only suggests things that are safe to remove.
   You can change this any time with **Change** on Home.

## Cleaning in one click

Home > **Clean my PC**. Purgo looks at your PC for a few seconds, then shows everything it suggests.

- Untick anything you want to keep. **Tick all** and **Untick all** are at the top.
- If Windows System Protection is on, **Make a Windows restore point first** is ticked. Leave it on unless you're in a
  hurry. Windows limits how much space restore points use and deletes old ones by itself.
- Clean my PC never removes regular programs (things with their own uninstaller) or anything marked *Your call*.
  Do those on the Apps page if you want to.

## The pages

- **Apps**: everything installed, in groups. *Safe to remove* and *Probably junk* are pre-ticked on a new PC; *Your
  call* never is. Protected things (Microsoft Store, Windows Security, drivers…) are hidden and can't be removed.
- **Privacy**: settings that stop Windows tracking you or showing ads. "Already done on this PC" means it's already set.
- **Startup**: switch apps off so they don't start when you sign in. They're still installed and you can still open
  them. Things marked *Keep on* (drivers, Windows Security, antivirus) can't be switched off.
- **Fresh PC**: tick free apps and Purgo installs them with winget, Microsoft's official installer. Apps you already
  have are greyed out.
- **Undo Center**: every time you apply changes, it's saved as a session here. **Undo this session** puts it back.
  **Export report** saves a text file listing everything Purgo has changed.

## Undo, explained

- Settings and startup apps go back exactly as they were.
- Removed Store apps are reinstalled where Purgo knows their Store or winget ID. The preview tells you when an app
  can't be put back automatically (you'd reinstall it from the Microsoft Store yourself).
- Apps Purgo installed in Fresh PC are uninstalled.

## Updates

Once a day Purgo checks GitHub for a newer version (you can turn this off in Settings). If there is one, Home shows a
note with **Open download page**. Download the new `Purgo-Setup` file and run it; your settings and change history
are kept. Purgo never downloads or installs anything by itself.

## Common questions

**Windows says "Windows protected your PC".** Purgo isn't code-signed yet. If you downloaded it from Purgo's GitHub
Releases page, click **More info**, then **Run anyway**.

**I ran the installer and nothing happened.** Run it again. This can happen the first time Windows sees a new unsigned
file. Installers from 1.0 on no longer ask for admin rights, which should stop it.

**After a big Windows update, Home says to check again.** Feature updates sometimes bring back apps and ads. Run
Clean my PC again; anything already done is left alone.

**How do I uninstall Purgo?** Windows Settings > Apps > Installed apps > Purgo > Uninstall. It asks whether to delete
Purgo's settings and change history. Keep them if you might reinstall and want to undo earlier changes.

**Where is my data?** `%AppData%\Opifex\Purgo` (settings, logs, change history, reports). Nothing leaves your PC.

**Need help?** Join the [Opifex Studios Discord](https://discord.gg/u6D34HzhQx). Purgo is for ages 13 and up.
[Privacy policy](https://opifexstudios.ca/privacy/).

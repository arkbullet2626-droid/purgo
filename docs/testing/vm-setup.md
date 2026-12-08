# Setting up test VMs for Purgo (Hyper-V on Windows 11 Pro)

From M2 on, Purgo removes apps and changes Windows settings. **Never test those on your main PC.**
Use virtual machines (VMs): a PC inside your PC that you can reset to a clean state in seconds.

You need: Windows 11 **Pro** on the host PC (you have it), 16 GB RAM or more is comfortable, ~150 GB free disk.

## 1. Check virtualization is on

1. Press Ctrl+Shift+Esc to open Task Manager, go to **Performance > CPU**.
2. Look for **Virtualization: Enabled**. If it says Disabled, it has to be turned on in the BIOS/UEFI
   (usually called "Intel VT-x", "Intel Virtualization Technology" or "SVM Mode" on AMD). Search your motherboard model + "enable virtualization".

## 2. Turn on Hyper-V

1. Press Win+R, type `optionalfeatures`, press Enter.
2. Tick **Hyper-V** (both sub-items) and, while you're there, **Windows Sandbox**. Click OK.
3. Restart when asked.

> Hyper-V can conflict with some other virtualisation tools and older anti-cheat. If a game complains afterwards,
> you can untick it again the same way.

## 3. Download Windows

- **Windows 11:** https://www.microsoft.com/software-download/windows11, then "Download Windows 11 Disk Image (ISO)".
  One ISO contains both Home and Pro.
- **Windows 10 22H2:** https://www.microsoft.com/software-download/windows10. Use the Media Creation Tool
  and choose "Create installation media > ISO file".

You don't need product keys. Unactivated Windows is fine for testing (it just shows a watermark).

## 4. Create a VM (repeat for each: Win11 Home, Win11 Pro, Win10 22H2)

1. Open **Hyper-V Manager** from the Start menu.
2. **Action > New > Virtual Machine**:
   - Name: e.g. `Purgo Win11 Home`
   - Generation: **Generation 2**
   - Memory: **4096 MB**, untick "dynamic memory"
   - Network: **Default Switch**
   - Disk: **64 GB**
   - Installation: "Install an operating system from a bootable image file" and pick the ISO.
3. Before starting it, right-click the VM > **Settings**:
   - **Security**: tick **Enable Trusted Platform Module** (Windows 11 needs it).
   - **Processor**: 2 or 4 virtual processors.
   - **Checkpoints**: untick "Use automatic checkpoints".
4. Connect, start it, and press a key when it says "Press any key to boot from CD or DVD".
5. In Windows Setup choose "I don't have a product key", then pick **Windows 11 Home** or **Pro** (or Windows 10 Pro/Home).
6. Finish setup as a normal user would. Windows 11 Home insists on a Microsoft account and internet; a throwaway account is fine.

## 5. Make two flavours

- **Fresh (OEM-style):** straight after setup, run Windows Update once, then stop. This is like a new PC.
- **Lived-in:** a copy where you install a few real apps (a browser, Discord, Steam, Spotify, VLC...),
  change some settings and use it a bit. This checks Purgo respects "used PC" choices.

## 6. Checkpoints: your reset button

After setting up each VM, shut it down and right-click it > **Checkpoint**. Name it `Clean`.

- Before each test round, right-click the checkpoint > **Apply** to go back to a spotless state.
- Testing a Purgo change: install Purgo, then follow apply, check, **restart the VM**, check, undo, check.
  The VM restart is a normal Start > Power > Restart inside the VM.

## 7. Getting Purgo into the VM

Easiest: inside the VM, sign in to GitHub in the browser and download the build from the Actions page, the same way you do on your PC.
Or, with **View > Enhanced Session** on, copy the installer on your PC and paste it into the VM.

## Windows Sandbox (quick checks only)

Windows Sandbox (Start > "Windows Sandbox") is a throwaway Windows 11 Pro desktop that's wiped when you close it.
It's great for a quick "does it install and open" check, but it **can't test reboots** and doesn't have the usual
preinstalled apps. Use the Hyper-V VMs for real tests.

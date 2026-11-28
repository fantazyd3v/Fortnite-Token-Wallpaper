# Fortnite Token Wallpaper

[English](README.md) · [Русский](README.ru.md)

A live ASCII wallpaper for Windows 10 and 11. Individual grayscale glyphs on both hands gently dim and brighten while a gold 3D token rotates between the fingertips. The renderer draws the symbols in real time on the desktop layer behind the icons.

![The golden token between two hands made of grayscale ASCII symbols](media/desktop.png)

![The same live wallpaper with the token turned to show its thickness](media/turned.png)

## Install and use

1. Download [Fortnite Token Wallpaper.exe](installers/Fortnite%20Token%20Wallpaper.exe) using **Download raw file** on GitHub, or use the same installer in the local package.
2. Open the installer on **Windows 10 21H2 (build 19044)**, **Windows 10 22H2 (build 19045)**, or **Windows 11 22H2 and newer**, and confirm. It installs and applies the **Fortnite Token Wallpaper** theme for your Windows account.
3. To switch wallpapers later, open **Settings → Personalization → Themes**. Select **Fortnite Token Wallpaper** to turn it on or choose any other theme to stop the animation.

The renderer starts when you sign in to Windows. It pauses frame rendering while a fullscreen app covers the desktop. The Windows theme gallery uses a still preview, and the desktop displays the live output. No administrator account is required.

Each connected monitor shows its own copy of the scene. The wallpaper fits landscape and portrait displays without splitting a scene between them.

**Verification (v1.1.4).** Installer and rendering checks ran on Windows 11. A simulated layout with a landscape display and a portrait display verified separate rendering on each. A full installation test on a Windows 10 multi-monitor setup is pending.

## Build from source

On 64-bit Windows with .NET Framework 4.x, run this from the repository folder in PowerShell.

    .\build.ps1 -Verify

The installer is saved as **dist/Fortnite Token Wallpaper.exe**. The renderer is built into **dist/app/**. Run the renderer on its own to preview the animation in a window. **F11** toggles fullscreen, **Space** pauses, and **Esc** exits fullscreen or closes the window.

- [src](src/) contains the C# renderer, desktop integration, and installer.
- [assets](assets/) contains the embedded hand data, 3D mesh data, and theme preview.
- [artwork](artwork/) contains the [GLB model](artwork/Fortnite%20Token.glb) and asset-generation scripts.
- [installers](installers/) contains the standalone Windows installer.

This is an unofficial fan project. Fortnite is a trademark of Epic Games.


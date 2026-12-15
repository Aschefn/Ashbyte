![Ashbyte – make your PC great again](docs/banner-en.png)

# Ashbyte

**Fine-tune Windows and turn off features you don't use.**

Ashbyte brings 63 Windows 10 and 11 settings together, including options buried in different menus or only partly exposed in Settings. Set the menu delay to 150 milliseconds, for example, without editing the registry yourself.

**[Download Ashbyte-Setup.exe](https://github.com/Aschefn/Ashbyte/releases/download/v1.4.0/Ashbyte-Setup.exe)** · [Version 1.4.0](https://github.com/Aschefn/Ashbyte/releases/tag/v1.4.0) · Windows x64 · [Deutsch](README.md)

![Ashbyte feature illustration](docs/features-en.png)

*The graphic illustrates the main features. The screenshot below shows the actual application.*

## New in 1.4.0

After a failed WinGet upgrade or an unchanged version, Ashbyte checks for a matching installed Microsoft Store app. It can try one more upgrade using the WinGet msstore source. Updates run in a visible console. Find version checks and errors under **Software → WinGet updates → Open update log**.

![WinGet updates with sample data](docs/updates-en.png)

## Optimize Windows

Choose one of five presets or start with an empty selection. Adjust individual checkboxes and select **Apply all** to review registry changes, services, scheduled tasks and Windows apps together, even across tabs you have not opened.

![Ashbyte with the Ultimate Performance preset](docs/profiles-en.png)

[Search settings](docs/search-en.png) · [Read option descriptions](docs/options-en.png)

## What can you change?

- Show file extensions or open File Explorer at This PC.
- Disable the advertising ID or hide recently used files.
- Adjust game recording or turn off mouse acceleration.
- Save registry selections as a profile. Other tabs are excluded from profile files.

### Before applying

**Removing apps can permanently delete local data.** Disabling services and tasks can affect Windows features. After confirmation Ashbyte creates and verifies a restore point. This may enable System Protection permanently and temporarily change the creation interval.

Registry backups cover the 63 values managed by Ashbyte. History can only undo registry changes. A restore point is not a full backup.

## Installation

Run [Ashbyte-Setup.exe](https://github.com/Aschefn/Ashbyte/releases/download/v1.4.0/Ashbyte-Setup.exe) locally. If you use **Code → Download ZIP**, extract the archive first and run the EXE in the top-level folder. Setup installs directly to `%LOCALAPPDATA%\Ashbyte` and creates a Start menu shortcut.

Requires Windows 10 or 11 x64 with .NET Framework 4.8. The EXE is unsigned. Compare `Get-FileHash .\Ashbyte-Setup.exe -Algorithm SHA256` with the [checksum](SHA256SUMS.txt).

## Optional features

Use WinGet to install apps and check for updates. Startup checks can be disabled in Settings. These features require WinGet and internet access. Ashbyte does not create restore points for software installations or updates.

| Software catalog | Six color styles in light and dark mode |
| --- | --- |
| ![Software](docs/software-en.png) | ![Appearance](docs/themes-en.png) |

To uninstall, undo unwanted tweaks first. Select **Remove** in Settings and delete the folder after closing Ashbyte. Applied settings persist.

To build from source, run `.\build.ps1` in PowerShell from the project root. The output is `dist\Ashbyte-Setup.exe`.

[Icon credits](src/IconCredits.txt) · [Dashboard Icons license](src/Dashboard-LICENSE.txt)

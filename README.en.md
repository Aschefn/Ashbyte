# Ashbyte

**Fine-tune Windows and turn off features you don't use.**

Ashbyte brings 40 Windows 10 and 11 settings together, including options buried in different menus or only partly exposed in Settings. Set the menu delay to 150 milliseconds, for example, without editing the registry yourself.

**[Download Ashbyte-Setup.exe](https://github.com/Aschefn/Ashbyte/releases/download/v1.0.4/Ashbyte-Setup.exe)** · [Version 1.0.4](https://github.com/Aschefn/Ashbyte/releases/tag/v1.0.4) · Windows x64 · [Deutsch](README.md)

![Ashbyte optimization profiles](docs/profiles.png)

## New in 1.0.4

- Expand or collapse six categories with selection counts.
- [Search](docs/search.png) all 40 tweaks and their descriptions. Results expand automatically. Press Esc to restore the previous view. Hidden selections stay active.
- Ashbyte checks GitHub at startup for newer releases. The notification opens the release page without installing anything. Disable the check independently of WinGet in Settings, where you can also read the release notes.

## What can you change?

| Area | Examples |
| --- | --- |
| Privacy | Disable the advertising ID, app launch tracking or automatic clipboard uploads |
| Start and lock screen | Reduce app suggestions and Windows tips or hide recent files |
| Gaming and input | Disable game recording, enable Game Mode or turn off mouse acceleration |
| Explorer and desktop | Show file extensions, run Explorer in a separate process or disable minimize animations |

Start with an everyday, gaming or privacy preset. Choose individual changes, save a reusable `.ashbyte` profile and review the preview before applying it. Ashbyte stops if it cannot verify a new restore point. You can undo saved settings in the history.

Results depend on your Windows version and policies. Ashbyte may enable System Protection permanently and temporarily change the restore point interval. Some actions require administrator rights.

## Installation

Run [Ashbyte-Setup.exe](https://github.com/Aschefn/Ashbyte/releases/download/v1.0.4/Ashbyte-Setup.exe) locally. If you use **Code → Download ZIP**, extract the archive first and run the EXE in the top-level folder. Setup installs directly to `%LOCALAPPDATA%\Ashbyte` and creates a Start menu shortcut.

Requires Windows 10 or 11 x64 with .NET Framework 4.8. The EXE is unsigned. Compare `Get-FileHash .\Ashbyte-Setup.exe -Algorithm SHA256` with the [checksum](SHA256SUMS.txt).

## Optional features

Use WinGet to install apps and check for updates. Startup checks can be disabled in Settings. These features require WinGet and internet access. Ashbyte does not create restore points for software installations or updates.

| Software with sample updates | Six color styles in light and dark mode |
| --- | --- |
| ![Software](docs/software.png) | ![Appearance](docs/themes.png) |

To uninstall, undo unwanted tweaks first. Select **Remove** in Settings and delete the folder after closing Ashbyte. Applied settings persist.

To build from source, run `.\build.ps1` in PowerShell from the project root. The output is `dist\Ashbyte-Setup.exe`.

[Icon credits](src/IconCredits.txt) · [Dashboard Icons license](src/Dashboard-LICENSE.txt)

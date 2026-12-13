# Ashbyte

Set up Windows, install apps in batches and check for updates from one desktop app.

**[Download Ashbyte for Windows x64](https://github.com/Aschefn/Ashbyte/releases/download/v2.0.0-beta.1/Ashbyte-Setup.exe)** · [2.0 Beta 1](https://github.com/Aschefn/Ashbyte/releases/tag/v2.0.0-beta.1) · [Deutsch](README.md)

![Software catalog with sample update data](docs/software.png)

- Pick from 108 apps in 12 categories. WinGet handles installation and checks for available upgrades to installed apps, excluding Ashbyte itself. Disable startup checks in Settings.
- Preview 33 Windows tweaks and save your selection as a reusable `.ashbyte` profile.
- Choose one of six color styles, light or dark mode and German or English.

| Profiles | Aurora in dark mode |
| --- | --- |
| ![Profile editor](docs/profiles.png) | ![Appearance settings](docs/themes.png) |

## Installation

Requires Windows 10 or 11 x64 and .NET Framework 4.8. Software installation requires WinGet and internet access. This beta is unsigned. Compare `Get-FileHash .\Ashbyte-Setup.exe -Algorithm SHA256` with **SHA256SUMS.txt** from the release. Running the installer immediately installs to `%LOCALAPPDATA%\Ashbyte` and creates a Start menu shortcut.

Applying optimizations requires a newly verified restore point. Ashbyte may enable System Protection permanently and temporarily change the restore point interval. Some operations require administrator rights. Ashbyte does not create restore points for software installations or WinGet upgrades.

To uninstall, undo unwanted tweaks first. Select **Remove** in Settings and delete the folder after Ashbyte closes. Applied Windows settings persist.

## Build

Run `.\build.ps1` from the repository root in PowerShell on Windows x64 with .NET Framework 4.8. The output is `dist\Ashbyte-Setup.exe`.

[Report a bug](https://github.com/Aschefn/Ashbyte/issues/new) · [Icon credits](src/IconCredits.txt) · [Dashboard Icons license](src/Dashboard-LICENSE.txt)

Developed by [Asche](https://github.com/Aschefn).

<div align="center">
  <img src="src/Brand.png" width="154" alt="Ashbyte">
  <h1>Ashbyte</h1>
  <p>Windows einrichten, Programme installieren und Updates im Blick behalten.</p>
  <p><strong><a href="https://github.com/Aschefn/Ashbyte/releases/download/v2.0.0-beta.1/Ashbyte-Setup.exe">Installer für Windows x64 herunterladen</a></strong> · <a href="https://github.com/Aschefn/Ashbyte/releases/tag/v2.0.0-beta.1">Version 2.0 Beta 1</a> · <a href="README.en.md">English</a></p>
</div>

![Software auswählen und mit WinGet installieren](docs/software.png)

## Einen neuen PC einrichten

1. **Programme auswählen.** Unter **Software** findest du 108 Programme in zwölf Kategorien. Wähle zum Beispiel Firefox, VLC und 7-Zip aus und starte die Installation gemeinsam. WinGet fragt bei Bedarf nach Lizenzbedingungen.
2. **Windows anpassen.** Starte mit *Alltag*, *Gaming* oder *Privatsphäre*. Prüfe die Auswahl aus 33 Einstellungen, speichere sie als `.ashbyte`-Profil und sieh dir vor dem Anwenden die Änderungen an.
3. **Aktuell bleiben.** Unter **Software → WinGet-Updates** siehst du verfügbare Updates für installierte Programme. Die automatische Suche beim Start kannst du über das Zahnrad ausschalten. Ashbyte selbst bleibt ausgenommen.

| Optimierungen und Profile | Nordlicht im Dunkelmodus |
| --- | --- |
| [![Profil bearbeiten](docs/profiles.png)](docs/profiles.png) | [![Farbstil auswählen](docs/themes.png)](docs/themes.png) |

Über das Zahnrad wechselst du zwischen Deutsch und Englisch und kombinierst sechs Farbstile mit dem hellen oder dunklen Modus. Die Screenshots stammen aus dem Testlauf mit Beispieldaten.

## Installation und Sicherheit

Für Windows 10 und 11 (x64) mit .NET Framework 4.8. Für den Softwarekatalog brauchst du WinGet und eine Internetverbindung.

- Lade **Ashbyte-Setup.exe** aus den [Releases](https://github.com/Aschefn/Ashbyte/releases) herunter. Die ZIP-Datei unter **Code** enthält den Quellcode. Das Setup installiert Ashbyte beim Start direkt unter `%LOCALAPPDATA%\Ashbyte` und erstellt einen Startmenüeintrag.
- Die Beta ist unsigniert. Vergleiche bei Bedarf die Ausgabe von `Get-FileHash .\Ashbyte-Setup.exe -Algorithm SHA256` mit der Datei **SHA256SUMS.txt** aus demselben Release.
- Vor dem Anwenden unter **Optimieren** prüft Ashbyte, ob ein neuer Wiederherstellungspunkt erstellt wurde. Ohne Bestätigung stoppt der Vorgang. Dafür kann Ashbyte den Computerschutz dauerhaft aktivieren und das Erstellungsintervall vorübergehend ändern. Für einzelne Aktionen sind Administratorrechte erforderlich. Softwareinstallationen und WinGet-Updates legen über Ashbyte keinen Wiederherstellungspunkt an.
- Zum Entfernen unter **Einstellungen** auf **Entfernen** klicken und nach dem Schließen den geöffneten Ordner löschen. Bereits angewandte Windows-Einstellungen bleiben bestehen. Mache sie bei Bedarf vorher im Verlauf rückgängig.

## Selbst bauen

Im Projektordner auf einem Windows-x64-System mit .NET Framework 4.8 in PowerShell ausführen.

```powershell
.\build.ps1
```

Der Installer liegt anschließend unter `dist\Ashbyte-Setup.exe`. [Symbolquellen](src/IconCredits.txt) · [Lizenz der Dashboard Icons](src/Dashboard-LICENSE.txt)

Fehler gefunden? [Erstelle ein Issue](https://github.com/Aschefn/Ashbyte/issues/new) mit Windows-Version, Schritten zum Nachstellen und der genauen Fehlermeldung. Entferne persönliche Daten aus Screenshots.

Entwickelt von [Asche](https://github.com/Aschefn).

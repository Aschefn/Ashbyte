![Ashbyte – Feineinstellungen für Windows](docs/banner.png)

# Ashbyte

**Windows gezielt anpassen und unerwünschte Funktionen abschalten.**

Ashbyte bündelt 40 Einstellungen für Windows 10 und 11. Einige sind über mehrere Menüs verteilt, andere lassen sich in der Windows-Oberfläche nur eingeschränkt anpassen. Mit Ashbyte kannst du zum Beispiel die Menüverzögerung auf 150 Millisekunden setzen, ohne selbst die Registry zu bearbeiten.

**[Ashbyte-Setup.exe herunterladen](https://github.com/Aschefn/Ashbyte/releases/download/v1.0.4/Ashbyte-Setup.exe)** · [Version 1.0.4](https://github.com/Aschefn/Ashbyte/releases/tag/v1.0.4) · Windows x64 · [English](README.en.md)

![Ashbyte – Optimieren mit den Vorlagen Alltag, Gaming und Privatsphäre](docs/profiles.png)

## Neu in Version 1.0.4

- **Sechs aufklappbare Kategorien** zeigen, wie viele Optionen ausgewählt sind.
- **[Die Suche](docs/search.png)** durchsucht alle 40 Optionen samt Erklärungen. Treffer öffnen sich automatisch. Mit Esc kehrst du zur vorherigen Ansicht zurück. Auch ausgeblendete Auswahlen bleiben aktiv.
- **Ashbyte-Updates** prüft beim Start auf GitHub, ob eine neuere Version vorliegt. Ein Klick auf den Hinweis öffnet die Release-Seite. Es wird nichts automatisch installiert. Über das Zahnrad kannst du die Prüfung unabhängig von WinGet ausschalten und die Release Notes lesen.

[Beispiel für eine geöffnete Kategorie](docs/options.png)

## Was möchtest du ändern?

| Bereich | Beispiele aus Ashbyte |
| --- | --- |
| Privatsphäre | Werbe-ID deaktivieren, Erfassung von App-Starts abschalten oder den automatischen Upload der Zwischenablage ausschalten |
| Startmenü und Sperrbildschirm | App-Empfehlungen und Windows-Tipps reduzieren, zuletzt verwendete Dateien ausblenden |
| Gaming und Eingabe | Spielaufzeichnung deaktivieren, Spielmodus aktivieren oder Mausbeschleunigung ausschalten |
| Explorer und Desktop | Dateiendungen einblenden, Explorer in einem getrennten Prozess starten oder Fensteranimationen beim Minimieren abschalten |

### Ein Profil für deinen PC

1. Öffne **Optimieren** und wähle **Alltag**, **Gaming** oder **Privatsphäre** als Ausgangspunkt.
2. Passe die Auswahl an. Mit **Profil speichern** kannst du sie als `.ashbyte`-Datei aufbewahren und später wieder laden.
3. Klicke auf **Anwenden** und prüfe die Vorschau. Ashbyte erstellt vor der Änderung einen Wiederherstellungspunkt. Kann Ashbyte den neuen Punkt nicht bestätigen, stoppt der Vorgang.

Im **Verlauf** kannst du gesicherte Einstellungen zurücksetzen. Welche Optionen wirken, hängt von der Windows-Version und den geltenden Richtlinien ab. Für den Wiederherstellungspunkt kann Ashbyte den Computerschutz dauerhaft aktivieren und das Erstellungsintervall vorübergehend ändern. Einzelne Aktionen benötigen Administratorrechte.

## Installation

Lade die [EXE](https://github.com/Aschefn/Ashbyte/releases/download/v1.0.4/Ashbyte-Setup.exe) herunter und öffne sie lokal. Falls du **Code → Download ZIP** verwendest, entpacke das Archiv und starte **Ashbyte-Setup.exe** im Hauptordner. Das Setup installiert Ashbyte direkt unter `%LOCALAPPDATA%\Ashbyte` und erstellt einen Startmenüeintrag.

Ashbyte benötigt Windows 10 oder 11 (x64) mit .NET Framework 4.8. Die EXE ist unsigniert. Du kannst die Ausgabe von `Get-FileHash .\Ashbyte-Setup.exe -Algorithm SHA256` mit der [Prüfsumme](SHA256SUMS.txt) vergleichen.

## Optional in Ashbyte

Unter **Software** kannst du über WinGet Programme installieren und nach Updates für installierte Apps suchen. Die Suche beim Start lässt sich über das Zahnrad ausschalten. Für diese Funktionen brauchst du WinGet und Internetzugang. Ashbyte erstellt für Softwareinstallationen und Updates keine Wiederherstellungspunkte.

| Softwareauswahl | Sechs Farbstile in Hell und Dunkel |
| --- | --- |
| ![Software mit beispielhaften Update-Daten](docs/software.png) | ![Einstellungen im Farbstil Nordlicht](docs/themes.png) |

<details>
<summary>Entfernen und selbst bauen</summary>

**Entfernen** · Mache gewünschte Änderungen zuerst im Verlauf rückgängig. Wähle dann unter Einstellungen **Entfernen** und lösche nach dem Schließen den geöffneten Ordner. Angewandte Windows-Einstellungen bleiben sonst aktiv.

**Selbst bauen** · Führe im Projektordner in PowerShell `.\build.ps1` aus. Der neue Build liegt unter `dist\Ashbyte-Setup.exe`.

[Symbolquellen](src/IconCredits.txt) · [Lizenz der Dashboard Icons](src/Dashboard-LICENSE.txt)

</details>

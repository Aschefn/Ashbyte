![Ashbyte – Hol mehr aus deinem PC heraus](docs/banner.png)

# Ashbyte

**Windows gezielt anpassen und unerwünschte Funktionen abschalten.**

Ashbyte bündelt 63 Einstellungen für Windows 10 und 11. Einige sind über mehrere Menüs verteilt, andere lassen sich in der Windows-Oberfläche nur eingeschränkt anpassen. Mit Ashbyte kannst du zum Beispiel die Menüverzögerung auf 150 Millisekunden setzen, ohne selbst die Registry zu bearbeiten.

**[Ashbyte-Setup.exe herunterladen](https://github.com/Aschefn/Ashbyte/releases/download/v1.4.0/Ashbyte-Setup.exe)** · [Version 1.4.0](https://github.com/Aschefn/Ashbyte/releases/tag/v1.4.0) · Windows x64 · [English](README.en.md)

![Ashbyte – Funktionen im Überblick](docs/features.png)

*Die Grafik zeigt die Funktionen schematisch. Der Screenshot unten zeigt die Anwendung.*

## Neu in Version 1.4.0

Wenn ein WinGet-Update fehlschlägt oder die alte Version installiert bleibt, sucht Ashbyte nach einer passenden Store-Installation. Bei eindeutiger Zuordnung kann Ashbyte das Update einmal über die WinGet-Quelle msstore versuchen. Die Konsole bleibt sichtbar. Versionsprüfungen und Fehler findest du unter **Software → WinGet-Updates → Update-Protokoll öffnen**.

![WinGet-Updates mit Beispieldaten](docs/updates.png)

## Windows optimieren

Wähle unter **Optimieren → Registry** eine der fünf Vorlagen oder beginne mit einer leeren Auswahl. Passe einzelne Häkchen an und klicke auf **Alle anwenden**. Ashbyte prüft Registry, Dienste, geplante Aufgaben und Windows-Apps gemeinsam, auch wenn du die Reiter noch nicht geöffnet hast.

![Ashbyte mit der Vorlage Ultimate Performance](docs/profiles.png)

[Einstellungen suchen](docs/search.png) · [Erklärungen anzeigen](docs/options.png)

## Was möchtest du ändern?

- **Explorer und Desktop** – Blende Dateiendungen ein oder öffne den Explorer direkt mit „Dieser PC“.
- **Datenschutz** – Deaktiviere die Werbe-ID oder blende zuletzt verwendete Dateien aus.
- **Gaming und Eingabe** – Schalte die Mausbeschleunigung aus oder passe die Spielaufzeichnung an.
- **Eigene Profile** – Speichere Registry-Häkchen als Datei. Die Auswahl der anderen Reiter gehört nicht zur Profildatei.

### Vor dem Anwenden

Prüfe besonders die Liste der Apps. **Beim Entfernen können lokale App-Daten verloren gehen.** Auch das Deaktivieren von Diensten und Aufgaben kann Funktionen einschränken. Nach deiner Bestätigung erstellt und prüft Ashbyte einen Wiederherstellungspunkt. Dazu kann es den Computerschutz dauerhaft aktivieren und das Erstellungsintervall vorübergehend ändern.

Über **Registry sichern** speicherst du die 63 von Ashbyte verwalteten Werte. Der Verlauf kann nur Registry-Änderungen rückgängig machen. Ein Wiederherstellungspunkt ersetzt keine Datensicherung.

## Installation

Lade die [EXE](https://github.com/Aschefn/Ashbyte/releases/download/v1.4.0/Ashbyte-Setup.exe) herunter und öffne sie lokal. Falls du **Code → Download ZIP** verwendest, entpacke das Archiv und starte **Ashbyte-Setup.exe** im Hauptordner. Das Setup installiert Ashbyte direkt unter `%LOCALAPPDATA%\Ashbyte` und erstellt einen Startmenüeintrag.

Ashbyte benötigt Windows 10 oder 11 (x64) mit .NET Framework 4.8. Die EXE ist unsigniert. Du kannst die Ausgabe von `Get-FileHash .\Ashbyte-Setup.exe -Algorithm SHA256` mit der [Prüfsumme](SHA256SUMS.txt) vergleichen.

## Optional in Ashbyte

Unter **Software** kannst du über WinGet Programme installieren und nach Updates für installierte Apps suchen. Die Suche beim Start lässt sich über das Zahnrad ausschalten. Für diese Funktionen brauchst du WinGet und Internetzugang. Ashbyte erstellt für Softwareinstallationen und Updates keine Wiederherstellungspunkte.

| Softwareauswahl | Sechs Farbstile in Hell und Dunkel |
| --- | --- |
| ![Softwarekatalog](docs/software.png) | ![Einstellungen im Dunkelmodus](docs/themes.png) |

<details>
<summary>Entfernen und selbst bauen</summary>

**Entfernen** · Mache gewünschte Änderungen zuerst im Verlauf rückgängig. Wähle dann unter Einstellungen **Entfernen** und lösche nach dem Schließen den geöffneten Ordner. Angewandte Windows-Einstellungen bleiben sonst aktiv.

**Selbst bauen** · Führe im Projektordner in PowerShell `.\build.ps1` aus. Der neue Build liegt unter `dist\Ashbyte-Setup.exe`.

[Symbolquellen](src/IconCredits.txt) · [Lizenz der Dashboard Icons](src/Dashboard-LICENSE.txt)

</details>

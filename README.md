# DreamScreen-BLE

Kleine Windows-Fernbedienung für die **DreamScreen HD** über Bluetooth LE: eine portable EXE, ohne Installation und ohne Cloud.

<img src="docs/ansicht.png" alt="Fernbedienung" width="300">

## Funktionen

- **Power:** aus bzw. zurück zum letzten Modus
- **Modus:** Video, Farbe (Ambient statisch), Show (Ambient-Show)
- **Helligkeit:** −/+ (gedrückt halten), Mausrad oder Klick auf die Balken
- **Farben:** 8 Farbtasten und „…“ für den Windows-Farbdialog mit Live-Vorschau (Abbrechen stellt die alte Farbe wieder her)
- **Show:** die 8 eingebauten Shows mit ◀ ▶ durchblättern
- **Zonen:** vier Bögen um den Power-Knopf schalten oben, unten, links und rechts
- **LED** oben links: grün = verbunden, gelb = sucht, rot = getrennt (Tooltip mit Details, Klick verbindet neu)
- **📌** immer im Vordergrund, **✕** beendet die App
- verbindet nach Abbrüchen selbst neu und merkt sich die Box und die Fensterposition

## Voraussetzungen

- Windows 10 (2004) oder neuer, 64 Bit
- Bluetooth 4.0 (BLE)
- Die Box darf nicht gleichzeitig mit dem Handy verbunden sein.
- Die EXE ist unsigniert. SmartScreen fragt beim ersten Start: „Weitere Informationen“ → „Trotzdem ausführen“.

## Daten

`%LOCALAPPDATA%\DreamScreen-BLE` enthält Fensterposition (`fenster.txt`), die Adresse der Box (`box.txt`) und das Verbindungsprotokoll (`protokoll.txt`).

## Bauen

```
dotnet publish src/DreamScreenBle -c Release -o dist
```

## Protokoll

Dienst `ff60`, Befehle als ASCII an `ff61`, Rückmeldungen per Notify über `ff62`.
Quelle: [legioner0/dreamscreen-btle](https://github.com/legioner0/dreamscreen-btle) (nach der offiziellen DreamScreen-BLE-Befehlsliste).

## Credits

- Grafik (Fernbedienung, App-Symbol): SHODAN, Vorlagen und Briefings in `docs/`
- © 2026 Dennis D.

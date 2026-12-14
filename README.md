# DreamScreen-BLE

Kleine Windows-Fernbedienung für die DreamScreen HD per Bluetooth LE. Eine portable EXE, ohne Installation.

## Funktionen

- Box automatisch suchen und verbinden (LED oben links mit Tooltip, rot = anklicken für neuen Versuch)
- Power: Aus / letzter Modus
- Modus: Video, Farbe (Ambient statisch), Show (Ambient-Show)
- Helligkeit in 5er-Schritten (gedrückt halten oder Mausrad) oder direkt per Klick auf die Balken
- Zonen: vier Bögen um den Power-Knopf schalten oben/unten/links/rechts
- 8 Farbtasten und freier Farbwähler
- Ambient-Shows durchblättern
- Immer im Vordergrund (Pin oben rechts), ✕ oben rechts beendet die App
- Fensterposition wird gemerkt, Start immer im sichtbaren Bereich

Grafik (Fernbedienung normal/gedrückt, App-Symbol): SHODAN, Vorlagen in `docs/shodan`.

## Voraussetzungen

- Windows 10 (2004) oder neuer, 64 Bit
- Bluetooth 4.0 (BLE)
- Die Box darf nicht gleichzeitig mit dem Handy verbunden sein

## Bauen

```
dotnet publish src/DreamScreenBle -c Release -o dist
```

## Protokoll

Dienst `ff60`, Befehle als ASCII an `ff61`, Rückmeldungen per Notify über `ff62`.
Quelle: [legioner0/dreamscreen-btle](https://github.com/legioner0/dreamscreen-btle) (nach der offiziellen DreamScreen-BLE-Befehlsliste).

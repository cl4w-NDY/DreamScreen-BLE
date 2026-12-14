# DreamScreen-BLE

Kleine Windows-Fernbedienung für die DreamScreen HD per Bluetooth LE. Eine portable EXE, ohne Installation.

## Funktionen

- Box automatisch suchen und verbinden (Status-LED oben links, bei „Getrennt“ anklicken für neuen Versuch)
- Power: Aus / letzter Modus
- Modus: Video, Farbe (Ambient statisch), Show (Ambient-Show)
- Helligkeit in 5er-Schritten (gedrückt halten oder Mausrad) oder direkt per Klick auf die Balken
- Zonen: Mini-Bildschirm neben Power, jede Kante schaltet oben/unten/links/rechts
- 8 Farbtasten und freier Farbwähler
- Ambient-Shows durchblättern
- Immer im Vordergrund (Pin oben rechts), Schließen beendet die App

Grafik (Gehäuse, Logo, App-Symbol): SHODAN, Vorlagen in `docs/shodan`.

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

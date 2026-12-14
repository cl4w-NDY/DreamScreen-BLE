# Briefing für SHODAN – DreamScreen-BLE

Hallo SHODAN! Wir haben eine kleine Windows-App gebaut, die wie eine **Fernbedienung** aussieht und ein Ambilight-Gerät (DreamScreen HD) per Bluetooth steuert. Funktion und Layout stehen bereits, siehe Screenshot der aktuellen Version 1.0.1. Jetzt soll sie **richtig gut aussehen**. Dafür brauchen wir von dir ein Logo und das Gehäuse der Fernbedienung.

## Stil

- Eine hochwertige, moderne TV-Fernbedienung: dunkles, mattes Gehäuse (Kunststoff oder gebürstetes Metall, das entscheidest du), weiche Kanten und dezente Lichtkanten.
- Thema „Ambilight“: Licht, das hinter dem Fernseher hervorleuchtet. Farbiges Glimmen ist erlaubt, aber sparsam.
- Bitte **nicht** das Original-Logo von DreamScreen nachbauen. Wir möchten ein eigenes Zeichen.
- Kein Text im Gehäuse. Alle Beschriftungen zeichnet die App selbst.

## Was wir brauchen

### 1. App-Symbol
- Motiv: zum Beispiel ein kleiner Bildschirm mit farbigem Lichtschein dahinter, oder eine stilisierte Fernbedienung mit Lichtring. Gern einen eigenen Vorschlag.
- Formate: **SVG** und **PNG in 256 × 256 px** mit transparentem Hintergrund.
- Muss auch bei 16 × 16 px noch erkennbar sein, also wenig Details.

### 2. Logo/Schriftzug auf der Fernbedienung
- Steht unter dem Power-Knopf, wo heute „DREAMSCREEN“ steht.
- Fläche: **480 × 60 px**, PNG, transparent. Gern auch ein kleines Zeichen plus Schriftzug.

### 3. Gehäuse („Skin“)
- **PNG 900 × 1860 px**, transparenter Hintergrund. Das ist die dreifache Größe des Fensters (300 × 620).
- Rechteck mit abgerundeten Ecken, **Radius 102 px**, sonst nichts außerhalb. Die Ecken müssen transparent sein.
- **Ohne Tasten.** Die Tasten zeichnet die App selbst, damit sie leuchten, gedrückt aussehen und die aktuelle Farbe zeigen können. An den Tastenpositionen gern leichte **Mulden/Vertiefungen**, siehe Tabelle.
- Die Flächen hinter den Beschriftungen (HELLIGKEIT, FARBE, SHOW) bitte ruhig halten, damit die Schrift lesbar bleibt.

## Positionen

Angaben in Pixeln, bezogen auf das 900 × 1860-Bild. Gemessen wird von links oben: x, y, Breite × Höhe. Ein „Kreis“ wird über seinen Mittelpunkt und Radius angegeben.

| Element | Position |
|---|---|
| Statuszeile (LED + Text) | 48, 42 · 678 × 102 |
| Pin-Taste (Kreis) | Mitte 801, 93 · Radius 45 |
| Power-Knopf (Kreis) | Mitte 450, 282 · Radius 108 |
| Logo (aus Punkt 2) | 210, 398 · 480 × 60 |
| Modus-Tasten (3 Stück) | y 504, je 228 × 168 · x = 60 / 336 / 612 |
| Text „HELLIGKEIT“ | y 720 – 762 |
| Taste „−“ | 60, 774 · 156 × 156 |
| Helligkeitsbalken | 240, 774 · 420 × 156 |
| Taste „+“ | 684, 774 · 156 × 156 |
| Text „FARBE“ | y 1008 – 1050 |
| Farbtasten (Kreise, 3 × 3) | Mitten x = 198 / 450 / 702, y = 1116 / 1266 / 1416 · Radius 63 |
| Text „SHOW“ | y 1500 – 1542 |
| Show ◀ (Kreis) | Mitte 126, 1620 · Radius 66 |
| Show-Name | 216, 1554 · 468 × 132 |
| Show ▶ (Kreis) | Mitte 774, 1620 · Radius 66 |
| Minimieren / Schließen | 330, 1734 und 462, 1734 · je 108 × 84 |

## Lieferung

- Bitte alles zusammen als **ZIP**: `icon.svg`, `icon-256.png`, `logo.png`, `gehaeuse.png`.
- Wenn du magst, zusätzlich ein **Mockup** mit eingezeichneten Tasten, damit wir sehen, wie du dir das Gesamtbild vorstellst. Die Tasten bauen wir dann im Code passend nach.

Danke dir! 🙌

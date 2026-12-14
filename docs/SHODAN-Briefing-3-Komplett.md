# Briefing 3 für SHODAN – Fernbedienung komplett mit Tasten

Hallo SHODAN! Deine Gehäuse sind toll, und jetzt möchten wir mehr: Zeichne bitte die **komplette Fernbedienung inklusive aller Tasten**, so dass sie wie eine echte, hochwertige Plastikfernbedienung aussieht. Die App legt nur noch die Teile darüber, die sich ändern (Leuchten, Zahlen, Status).

## Stil

- Wie dein Mockup: dunkles Gehäuse, die Tasten sitzen erhaben in Mulden.
- **Dunkle Tasten matt** (Soft-Touch/Gummi), mit leichter Lichtkante oben.
- **Farbtasten glänzend:** gewölbte, glänzende Kunststoffkappen mit Glanzlicht oben und schwachem Reflex unten. Die Farbe sitzt als farbiger Einsatz in einer dunklen Kappe.
- Symbole und Schrift hell (#E8E8EA). Schrift im Stil von Segoe UI.
- Kein Logo, kein „DreamScreen“-Schriftzug.

## Lieferung: zwei Bilder, pixelgleich

1. `fernbedienung.png`: alle Tasten **normal**
2. `fernbedienung-gedrueckt.png`: **alle Tasten gleichzeitig gedrückt**. Etwas dunkler, ca. 3 px tiefer, ohne Lichtkante oben. Bei den Farbtasten ist der Glanz etwas schwächer.

Für beide gilt:
- **900 × 1860 px**, PNG mit transparenten Ecken (Radius 102 px), wie dein Gehäuse
- Außerhalb der Tasten müssen beide Bilder **identisch** sein, also Gehäuse, Mulden und Beschriftungen Pixel für Pixel gleich.
- Jede Taste bleibt **innerhalb ihres Kastens** aus der Tabelle, auch ihr Schatten, damit die App sie sauber ausschneiden kann.

## Bitte frei lassen (die App zeichnet dort selbst)

Diese Flächen sollen nur glattes Gehäuse zeigen, ohne Mulden:

| Fläche | Position (x, y · Breite × Höhe) |
|---|---|
| Kopfzeile (Status-LED, Pin, Schließen) | 0, 0 · 900 × 150 |
| Ring um den Power-Knopf (Zonen-Bögen) | Kreisring um 450, 282 · Radius 120 bis 175 |
| Helligkeitsbalken mit Prozentangabe | 240, 774 · 420 × 156 |

## Tasten

Alle Angaben in Pixeln auf dem 900 × 1860-Bild, gemessen von links oben. Die **Mulde** ist die Vertiefung im Gehäuse, die **Kappe** die Taste darin.

| Taste | Mulde | Kappe | Inhalt |
|---|---|---|---|
| Power | Kreis, Mitte 450, 282 · Radius 114 | Kreis, Radius 99 | Power-Symbol in Rot (#E5484D) |
| Video | 60, 504 · 228 × 168 | 69, 513 · 210 × 150 | Kamera-Symbol + „Video“ |
| Farbe | 336, 504 · 228 × 168 | 345, 513 · 210 × 150 | Paletten-Symbol + „Farbe“ |
| Show | 612, 504 · 228 × 168 | 621, 513 · 210 × 150 | Bildschirm-mit-Play-Symbol + „Show“ |
| Minus | 60, 774 · 156 × 156 | 69, 783 · 138 × 138 | „−“ |
| Plus | 684, 774 · 156 × 156 | 693, 783 · 138 × 138 | „+“ |
| Farbtasten (3 × 3) | Kreise, Mitten x = 198 / 450 / 702, y = 1116 / 1266 / 1416 · Radius 63 | Kreis, Radius 54, farbiger Einsatz Radius 42 | siehe unten |
| Show ◀ | Kreis, Mitte 126, 1620 · Radius 66 | Kreis, Radius 57 | Pfeil links |
| Show-Feld | 216, 1554 · 468 × 132 | 225, 1563 · 450 × 114 | **leer**, die App schreibt den Namen hinein |
| Show ▶ | Kreis, Mitte 774, 1620 · Radius 66 | Kreis, Radius 57 | Pfeil rechts |
| Minimieren | 397, 1734 · 108 × 84 | 406, 1743 · 90 × 66 | „–“ |

**Farbtasten**, von links oben zeilenweise:

| Zeile | links | Mitte | rechts |
|---|---|---|---|
| oben | Rot #FF0000 | Orange #FF6400 | Gelb #FFC800 |
| Mitte | Grün #00FF28 | Cyan #00D2FF | Blau #0028FF |
| unten | Lila #AA00FF | Weiß #FFFFFF | **dunkle Taste mit „···“** (kein Farbeinsatz) |

**Beschriftungen** (klein, gesperrt, Grau #70737A, mittig):

| Text | Höhe (y) |
|---|---|
| HELLIGKEIT | 720 – 762 |
| FARBE | 1008 – 1050 |
| SHOW | 1500 – 1542 |

## Format

Beide PNGs bitte als **ZIP**. Danke dir! 🙌

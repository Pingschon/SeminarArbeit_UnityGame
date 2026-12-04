# Belohnungs-Labor – Anleitung

Ein kleines Unity-Spiel mit zwei Modi für Teil 6 deines Videos:

- **Zufalls-Modus:** Du öffnest eine Kiste. Was drin ist, entscheidet nur der Zufall, mit festen Chancen: 70 % gewöhnlich, 22 % selten, 6 % episch, 2 % legendär. Spannungsaufbau, gelegentlicher Beinahe-Treffer und Statistik sind dabei.
- **Können-Modus:** Ziele bewegen sich über den Bildschirm, du triffst sie. Es gibt Combo, „PERFEKT!“-Treffer und Level, die schneller und kleiner werden. Nach jeder 30-Sekunden-Runde siehst du alle deine Versuche als Balken und erkennst, ob du besser wirst.

Alle Grafiken und Sounds werden im Code erzeugt. Du brauchst keine Bilder, keine Audiodateien und keine Pakete. Der Stil passt zum Video: dieselben Farben, glänzende Kugeln, Schrift Inter und Bungee.

---

## Einbauen (ca. 10 Minuten)

**Voraussetzung:** Unity **2021.3 oder neuer** (getestet für 2021.3 bis Unity 6). Es geht jedes Projekt-Template, am einfachsten ist **2D** oder **Universal 2D**.

1. **Projekt anlegen:** Öffne Unity Hub → *New project* → Template **2D** (oder *Universal 2D*) → Name z. B. `BelohnungsLabor` → *Create*.
2. **Ordner hineinziehen:** Ziehe den ganzen Ordner **`BelohnungsLabor`** aus dem ZIP in das **Project-Fenster** von Unity, direkt in `Assets`. Danach sieht es so aus:
   ```
   Assets/
     BelohnungsLabor/
       Scripts/...
       Resources/BelohnungsLabor/Inter-800.ttf, Bungee-Regular.ttf
   ```
   Warte, bis Unity unten rechts fertig kompiliert hat. In der **Console** darf **kein roter Fehler** stehen.
3. **Szene speichern:** Drücke **Strg + S** und speichere die Szene unter dem Namen **`BelohnungsLabor`**. Der Name muss genau so geschrieben sein, denn das Spiel startet nur in einer Szene mit diesem Namen von selbst.
   *Alternative:* Lege ein leeres GameObject an (*Hierarchy* → Rechtsklick → *Create Empty*) und ziehe das Skript `Game` darauf.
4. **Bildformat einstellen:** Stelle im **Game-Fenster** oben links das Seitenverhältnis von *Free Aspect* auf **16:9** oder **1920×1080**.
5. **Spielen:** Drücke **Play**. Für die Aufnahme maximierst du das Game-Fenster vorher: Rechtsklick auf den Tab „Game“ → *Maximize*, oder **Umschalt + Leertaste**.

### Falls etwas nicht klappt

| Problem | Lösung |
|---|---|
| Nach Play passiert nichts, der Bildschirm bleibt blau oder grau | Die Szene heißt nicht exakt `BelohnungsLabor`. Benenne sie um oder nimm die Alternative aus Schritt 3. |
| Roter Fehler mit `InvalidOperationException … Input` | *Edit → Project Settings → Player → Active Input Handling* auf **Both** stellen. Unity startet dann neu. |
| Die Schrift sieht aus wie Arial | Die `.ttf`-Dateien liegen nicht in einem Ordner `Resources/BelohnungsLabor/`. Prüfe die Ordnerstruktur aus Schritt 2. |
| Kein Ton | Drücke **M** (Ton an/aus) und prüfe, ob im Game-Fenster oben *Mute Audio* aktiv ist. |
| Andere rote Fehler | Mach ein Foto der Console und schick es mir. |

---

## Steuerung

| Taste | Funktion |
|---|---|
| **Maus** | Kugel bzw. Kiste anklicken, Ziele treffen |
| **1** / **2** | Zufalls-Modus / Können-Modus |
| **Tab** | zwischen den Modi wechseln |
| **Leertaste** | Kiste öffnen / nächster Versuch |
| **Esc** | zurück zum Titelbildschirm |
| **M** | Ton an/aus |

## Einstellungen ändern (optional)

Während das Spiel läuft, klickst du in der Hierarchy auf **„Belohnungs-Labor“**. Im Inspector siehst du dann:

- **RandomMode:** die vier Wahrscheinlichkeiten, die Beinahe-Treffer-Chance und die Dauer des Spannungsaufbaus.
- **SkillMode:** Rundendauer, Treffer pro Level, Größe und Tempo der Ziele, Hit-Stop und Wackeln.

Änderungen im Play-Modus gehen nach dem Stoppen verloren, das ist normal in Unity. Dauerhaft änderst du die Werte direkt in `RandomMode.cs` bzw. `SkillMode.cs`.

---

## Aufnahme für Teil 6 (Vorschlag)

Nimm mit **OBS** oder der **Xbox Game Bar** (Win + G) in 1080p und 30 oder 60 fps auf. Sprich live dazu oder nimm die Stimme danach auf.

1. **Titelbildschirm (5–10 s):** Stell die beiden Modi vor.
2. **Zufalls-Modus (60–90 s):** Öffne 10 bis 20 Kisten.
   - Zeig die Chancen-Tafel. Die Statistik füllt sich mit jeder Kiste.
   - Mögliche Kommentare: „Ich kann nichts besser machen, ich klicke nur.“ „Bei 2 % brauche ich im Schnitt 50 Kisten für ein Legendär.“ „Und ich will trotzdem noch eine öffnen.“ Das ist die variable Quote aus Teil 3.
   - Erklär den Beinahe-Treffer: Das goldene Aufleuchten ist reine Show, das Ergebnis stand schon vorher fest. Das passt zu Teil 4.
3. **Können-Modus (90–120 s):** Spiel 2 oder 3 Runden.
   - Am Ende siehst du die Balken deiner Versuche. Wenn du besser wirst, siehst du es direkt.
   - Mögliche Kommentare: Kompetenz und Flow aus Teil 3 und 5. Mit jedem Level wird es schwerer, du wirst aber auch besser.
4. **Fazit (10–20 s):** Was hat sich besser angefühlt, und was würdest du länger spielen?

Schick mir danach die Aufnahme als mp4 und deine Stimme als mp3. Ich baue daraus Teil 6 mit Kapitel-Chip, XP-Leiste und nahtlosem Übergang von Teil 5. Auf dem Clip selbst gibt es keine Einblendungen.

---

## Für deine Dokumentation (Hilfsmittelangabe)

Vorschlag: „Die Skripte des Unity-Prototyps wurden mit KI-Unterstützung (Claude) erstellt. Ich habe sie in Unity eingebaut, getestet, die Spielwerte angepasst und das Spiel selbst gespielt und kommentiert.“ Pass das an das an, was du selbst geändert hast.

**Schriften:** Inter und Bungee stehen unter der SIL Open Font License, die Lizenztexte liegen bei.

---

## Technische Notizen

- **Stil (Art Bible):** wie das Video, also tiefe blau-violette Welt mit glänzenden, leuchtenden Kugeln.
  - Palette: Nacht `#080a33` → `#251772`, Zufall `#3de3ff`, Können `#ffb04f` → `#ff3f8a`, Gold `#ffd23f`, Grün `#3ddc97`, Rot `#ff4f6a`.
  - Alle Farben stehen zentral in `KZArt.cs`.
- **Unabhängig von der Render-Pipeline:** Alles läuft über einen Screen-Space-Overlay-Canvas und funktioniert deshalb in Built-in und in URP gleich.
- **Spielgefühl:**
  - Jede Aktion bekommt sofort ein Bild- und Tonsignal.
  - Treffer haben Hit-Stop (45 ms), Bildschirmwackeln, Partikel, Schockwelle und schwebende Punkte.
  - Zahlen zählen hoch, Leisten füllen sich animiert.
  - Level-up läuft als Moment ab: Blitz, Ton, Banner, Konfetti, dann füllt sich die Leiste neu.
  - Zwischen den Bildschirmen gibt es Blenden.
- **Dateien:**
  - `Scripts/Core/`: KZArt (Grafik), Synth (Sound), FX (Effekte), Tween, UIKit, InputX.
  - `Scripts/Game/`: Game (Titel und Steuerung), RandomMode, SkillMode.

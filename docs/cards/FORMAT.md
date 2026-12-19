# Kartenformat

Alle Karten sind Daten (Konzept 13.4). Das Spiel liest sie über `core/Cards/CardJson.cs`, der Karten-Linter
`tools/karten_linter.py` prüft sie vor jedem Build (CI-Job „Core-Tests“, lokal in `tools/test.ps1` bzw. `tools/test.sh`).

| Datei | Inhalt | ID-Präfix |
| :--- | :--- | :--- |
| `game/data/decks/roles.json` | Rollenkarten | `role.` |
| `game/data/decks/excuses.json` | Ausredekarten mit je 3 Notfall-Stichworten | `excuse.` |
| `game/data/decks/secret_goals.json` | Geheimziele | `goal.` |
| `game/data/decks/bouncer_orders.json` | Türsteher-Aufträge (Bann + Pflicht) | `order.` |
| `game/data/decks/jokers.json` | Joker und Chaos-Karten | `joker.` |
| `game/data/decks/tags.json` | erlaubte Rollen-Tags und Auftrags-Tags | – |
| `game/data/clubs/clubs.json` | Clubs mit Sonderregel | `club.` |

IDs sind englisch, klein, mit Unterstrich (`role.penguin_tux`) und bleiben stabil, auch wenn sich der Text ändert:
Spielstände, Statistiken und Workshop-Decks verweisen auf sie.

## Gemeinsame Felder

- `text` (bzw. `title`, `name`, `rule`): Objekt mit `de` und `en`. Beide Sprachen sind Pflicht.
- `stream_safe`: `true`, wenn die Karte ins Stream-Safe-Deck darf (Konzept 9). Das Grunddeck ist frech, ab 16
  (E-16, 07.12.2026). `false` bekommen Karten mit Alkohol, Rausch, derben Anspielungen auf Sex oder Flirt mit dem
  Türsteher; der Stream-Safe-Schalter filtert sie heraus. Partyszenen zählen dazu, auch ohne Alkohol im Wortlaut
  (Afterparty, Junggesellenabschied, Fahrdienst, Partyhut als Rauschbild): im Zweifel `false` (festgelegt 19.12.2026).
  Der Filter gilt nur für Kartentexte, der Sprachchat bleibt ungefiltert; die Oberfläche sagt das so.
- Jede Datei hat oben `deck` (Name des Stapels) und `cards`; `status` ist ein freier Vermerk für Menschen.

## Je Kartentyp

```json
{ "id": "role.penguin_tux", "text": { "de": "Pinguin im Smoking", "en": "Penguin in a tuxedo" },
  "tags": ["animal", "fancy"], "props": { "body": "penguin", "accessory": "bow_tie" }, "stream_safe": true }
```

Rollen: `tags` aus `tags.json` → `role_tags` (Merkmale, die Bann- und Pflicht-Regeln automatisch prüfen). `props`
verweist je Avatar-Socket (`body`, `hat`, `glasses`, `accessory`) auf ein Prop der Bibliothek (Konzept 4,
Kostüm-Props). Die Prop-IDs stehen in der Bibliothek (3.2, `game/data/props/props.json`); fehlt ein Modell, steht der Gast ohne dieses Prop da.

Das Tag folgt dem Prop: `hat` und `glasses` bekommt eine Rolle nur, wenn ihr Prop im Socket `hat` bzw. `glasses` es
auch zeigt, denn der Türsteher entscheidet nach dem, was er sieht. Kopfbedeckungen, die kein Hut sind (Heiligenschein,
Hörner, Kopfhörer, Stirnband, Ohren, Visierhelm), und Augenklappe oder Schlafmaske zählen nicht. Ebenso `uniform`,
`royal` und `fancy`: nur, wenn Text und Kostüm es tragen.

```json
{ "id": "excuse.head_dj", "text": { "de": "Ich bin der Haupt-DJ.", "en": "I'm the headlining DJ." },
  "emergency": { "de": ["…", "…", "…"], "en": ["…", "…", "…"] }, "stream_safe": true }
```

Ausreden: genau drei Notfall-Stichworte je Sprache, in der Reihenfolge, in der sie auf der Karte stehen.

```json
{ "id": "order.no_animals",
  "ban":  { "text": { "de": "…", "en": "…" }, "check": "tag", "tag": "animal" },
  "duty": { "text": { "de": "…", "en": "…" }, "check": "group" },
  "tags": ["bans_animals"], "stream_safe": true }
```

Aufträge: `check` ist `tag` (das Spiel prüft über das Rollen-Tag in `tag`) oder `group` (die Gruppe prüft nach der
Enthüllung, Konzept 6.2). Bann: kein eingelassener Gast hat das Tag. Pflicht: mindestens ein eingelassener Gast hat
es; stand keiner in der Schlange, gilt sie als erfüllt (`core/Rules/OrderCheck.cs`). Wer per Codewort reinkommt,
zählt für die Pflicht, auch mit Bannmerkmal. Bei einem Gruppen-Bann entscheidet über eine sonst gebrochene Tag-Pflicht
die Gruppe. Eine Pflicht als eigene Handlung („Stell einem Gast eine Frage und lass ihn danach rein“) gilt als
erfüllt, wenn kein zulässiger Gast übrig ist; Pflichtfragen sind auch unter dem Stummfilm-Joker erlaubt. Tag-Regeln
nennen das Merkmal so, wie es die Merkmalzeile der Rolle zeigt (Senior, Schick, Maskiert, Hut …). `tags` sind Auftrags-Tags aus
`tags.json` → `order_tags`; ein Club schließt Aufträge mit diesen Tags aus.

```json
{ "id": "joker.raid", "effect": "raid", "title": { "de": "…", "en": "…" }, "text": { "de": "…", "en": "…" }, "stream_safe": true }
```

Joker: `effect` ist eine der acht Wirkungen aus Konzept 4 (`bribe`, `know_the_boss`, `cut_in_line`,
`identity_theft`, `raid`, `silent_film`, `slow_motion`, `second_chance`). Neue Wirkungen brauchen Code in `JokerEffect`.
Kartentexte sagen, was der Code tut: Vordrängeln nur mit Gästen, die noch nicht geredet haben, Identitätsdiebstahl nicht
vorn in der Schlange, Zeitlupe gibt 15 Sekunden mehr, die zweite Chance lässt den Türsteher über alle neu urteilen und
gilt einmal pro Runde, der Bestechungspunkt verfällt, wenn der Türsteher gefeuert wird.

```json
{ "id": "club.senior_tea_dance", "name": { "de": "…", "en": "…" }, "rule": { "de": "…", "en": "…" },
  "excludes_order_tags": ["address_du"], "prototype": true }
```

Clubs: `excludes_order_tags` verhindert Widersprüche (kein „duz mich“-Auftrag im Seniorentanztee). In jedem Club
muss mindestens ein Auftrag erlaubt bleiben, sonst bricht der Linter ab.

Der Geheimbund-Keller hat zusätzlich `codewords`: eine Liste von Objekten mit `de` und `en` (höchstens 20 Zeichen, mindestens 5 Einträge). Eins davon steht pro Runde auf der Rollenkarte eines zufälligen Gastes.

## Was der Linter prüft

Fehler (Build bricht ab): Aufbau, IDs, fehlende Sprache, drei Stichworte, unbekannte Tags, doppelte Texte,
Rollen-Props, die nicht in `game/data/props/props.json` stehen, zu wenige Karten für eine Runde mit 8 Spielern
(7 Rollen, 14 Ausreden, 7 Geheimziele, 3 Aufträge; im Zoo 7 Tier-Rollen),
Textlänge über der Kartenbox (Grenzen in `MAX_LEN` in `tools/karten_linter.py`, mit dem Karten-Layout in Phase 1
abgleichen), deutsche Anführungszeichen ohne Gegenstück.

Warnungen (Build läuft weiter, `--strict` macht sie zu Fehlern): fast gleiche Texte, Namen aus
`tools/karten_sperrliste.txt` (Marken, Promis, fremde Figuren), Stilmuster aus humanizer-de, Tag-Regeln, die keine
Rolle trifft. Siehe [SCHREIBEN.md](SCHREIBEN.md).

Das Stream-Safe-Deck muss dieselben Mindestmengen erfüllen (sonst Warnung). Den Stand zum Start-Umfang
(~300/200/80/60/20, Umsetzungsplan 5.2) zeigt `python3 tools/karten_linter.py --umfang` als Tabelle.

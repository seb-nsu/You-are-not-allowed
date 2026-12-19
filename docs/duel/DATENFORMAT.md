# Stammgast-Prüfung: Datenformat

**Stand:** 10. Dezember 2026 · **Status:** Spezifikation, noch keine Datei davon im Spiel

Alles, was das Duell an Daten braucht, mit Feldern, Beispielen und Prüfregeln für den Linter. Regeln: [SPEZIFIKATION.md](SPEZIFIKATION.md), Texte: [SPRUECHE.md](SPRUECHE.md).

---

## 1. Dateien

| Datei | Neu oder geändert | Inhalt |
| :--- | :--- | :--- |
| `game/data/duel/bots.json` | neu | die acht Bot-Gäste mit Sprüchen, Sprech-Tags und Enthüllungstexten |
| `game/data/duel/duel.json` | neu | Stellschrauben des Modus (Runden, Zeiten, Punkte) |
| `game/data/decks/tags.json` | geändert | neuer Abschnitt `speech_tags` und `measures` |
| `game/data/decks/bouncer_orders.json` | geändert | Gruppen-Regeln bekommen `speech_tag` bzw. `measure`, wo das geht |
| `game/data/decks/secret_goals.json` | geändert | `"duel": false` an zwei Zielen |
| `game/assets/audio/duel/<bot>/<sprache>/<spruch>.ogg` | neu | 560 Aufnahmen |
| `game/locale/texts.csv` | geändert | Schlüssel `DUEL_…` |

`bots.json` wird die Quelle für die Sprüche. Sobald es sie gibt (D.7), ist [SPRUECHE.md](SPRUECHE.md) nur noch Lese- und Aufnahmefassung und wird aus der JSON-Datei erzeugt (`tools/karten_tabelle.py` bekommt dafür einen Modus `--bots`).

## 2. `bots.json`

```json
{
  "deck": "duel_bots",
  "status": "Entwurf (Claude), finale Texte von Sebastian",
  "bots": [
    {
      "id": "bot.pino",
      "name": { "de": "Pino", "en": "Pino" },
      "role": "role.penguin_tux",
      "voice": { "dir": "pino", "effect": null, "cast": "männlich, 50er, vornehm, langsam" },
      "idle_anim": "adjust_bow_tie",
      "lines": [
        { "id": "greet_1", "slot": "greet",
          "text": { "de": "Guten Abend. Pino. Sie erwarten mich sicher.", "en": "Good evening. Pino, if I may. I believe I'm expected." },
          "speech_tags": ["uses_sie", "says_own_name"], "stream_safe": true },
        { "id": "tell_trouble_1", "slot": "tell", "trait": "trouble", "pair": 1, "motif": "spill",
          "text": { "de": "…", "en": "…" }, "speech_tags": ["offers"], "stream_safe": true },
        { "id": "tell_clean_1", "slot": "tell", "trait": "clean", "pair": 1,
          "text": { "de": "…", "en": "…" }, "speech_tags": ["offers"], "stream_safe": true },
        { "id": "react_2", "slot": "react", "anim": "lean_in",
          "text": { "de": "Unter uns: Ich kann gar nicht schwimmen.", "en": "Between us: I can't actually swim." },
          "speech_tags": ["tells_secret"], "stream_safe": true }
      ],
      "reveal": {
        "trouble": { "de": "Hat den DJ so lange mit Fisch beworfen, bis er was Anständiges spielte.", "en": "Threw fish at the DJ until he played something decent." },
        "clean": { "de": "Hat die ganze Nacht Gläser poliert. Ungefragt. Alle waren begeistert.", "en": "Polished glasses all night. Nobody asked. Everybody loved it." }
      }
    }
  ]
}
```

**Felder**

| Feld | Pflicht | Bedeutung |
| :--- | :--- | :--- |
| `id` | ja | `bot.<name>`, englisch, klein, stabil |
| `name` | ja | Anzeigename DE und EN |
| `role` | ja | ID aus `roles.json`; bestimmt Props, Körper und Rollen-Tags. Ein Tier-Bot (Rolle mit Tag `animal`) darf in den Zoo |
| `voice.dir` | ja | Ordnername unter `game/assets/audio/duel/` |
| `voice.effect` | nein | zusätzlicher Effekt auf dem Bot-Bus: `null` oder `ring_mod` |
| `voice.cast` | nein | Besetzungsnotiz für Menschen, vom Spiel ignoriert |
| `idle_anim` | nein | Warte-Animation aus der Avatar-Bibliothek, sonst die Standard-Animation |
| `lines[].id` | ja | eindeutig im Bot; zugleich Dateiname der Aufnahme |
| `lines[].slot` | ja | `greet`, `greet_formal`, `again`, `excuse`, `tell`, `probe`, `react`, `admitted`, `rejected`, `over` |
| `lines[].trait` | bei `tell` und `probe` | `trouble` oder `clean` |
| `lines[].pair` | bei `tell` und `probe` | Nummer des Paars; Ärger und Stammgast mit gleicher Nummer gehören zusammen |
| `lines[].motif` | bei `trait: trouble` | `fire`, `spill`, `creature`, `grudge`, `steal`, `noise` (Spezifikation 6.2) |
| `lines[].text` | ja | DE und EN; Regieanweisungen in runden Klammern, sie werden kursiv untertitelt und nicht gesprochen |
| `lines[].speech_tags` | ja (auch leer) | Tags aus `tags.json` → `speech_tags` |
| `lines[].anim` | nein | Geste während des Spruchs (`wink`, `pat_arm`, `lean_in`, `bow` …); `winks` und `touches` brauchen eine passende Geste |
| `lines[].stream_safe` | ja | wie bei Karten |
| `reveal.trouble`, `reveal.clean` | ja | Enthüllungstext „Was drinnen passierte“, nur Untertitel, keine Aufnahme |

**Prüfregeln für den Linter (D.8)**

1. Jeder Bot hat mindestens: 3 × `greet`, 1 × `greet_formal`, 1 × `again`, 4 × `excuse`, 6 `tell`-Paare, 3 `probe`-Paare, 5 × `react`, 1 × `admitted`, 1 × `rejected`, 1 × `over` (so in SPRUECHE.md, 35 Sprüche pro Bot).
2. Jede dieser Arten hat mindestens eine Zeile mit `stream_safe: true`. Zeilen mit `flirts`, `offers_drink`, `afterparty` oder `slurs` müssen `stream_safe: false` haben.
3. `tell`- und `probe`-Paare: gleiche `pair`-Nummer kommt je Art genau einmal als `trouble` und einmal als `clean` vor, beide mit **gleichen** `speech_tags`.
4. `greet_formal` hat `uses_sie` und kein `uses_du`.
5. `admitted`, `rejected` und `over` haben leere `speech_tags`.
6. Alle Tags stehen in `tags.json`. `winks` und `touches` nur mit `anim`.
7. Rolle existiert; mindestens drei Bots haben eine Rolle mit Tag `animal`.
8. Texte: beide Sprachen, höchstens 140 Zeichen, keine Gedankenstriche, deutsche Anführungszeichen „…“, Sperrliste `tools/karten_sperrliste.txt`.
9. Hinweis (kein Fehler): Sprech-Tag bei weniger als zwei Bots; fehlende Audiodatei.

## 3. Audiodateien

| Punkt | Vorgabe |
| :--- | :--- |
| Pfad | `game/assets/audio/duel/<voice.dir>/<de oder en>/<line.id>.ogg`, z. B. `duel/pino/en/greet_1.ogg` |
| Format | Ogg Vorbis, mono, 44,1 kHz, Qualität 5 (etwa 96 kbit/s) |
| Pegel | −16 LUFS integriert pro Datei, Spitze höchstens −1 dBTP; vorne und hinten höchstens 150 ms Stille |
| Länge | `greet`, `react`, `over`, `admitted`, `rejected` höchstens 4 s; `excuse`, `tell`, `probe` höchstens 7 s; bei Lento bis 9 s |
| Aufnahme | trocken, ohne Hall und ohne Effekte. Funkfilter, Pitch-Shift, Ringmodulator und Megafon setzt das Spiel |
| Platzhalter | dürfen fehlen. Fehlt eine Datei, zeigt das Spiel nur den Untertitel und hält ihn 60 ms pro Zeichen |
| Herkunft | jede Datei vor dem Einbinden in `docs/ASSETS.md` (Sprecher bzw. Werkzeug, Datum, Lizenz); KI-Stimmen zusätzlich in `docs/KI-OFFENLEGUNG.md` |
| Arbeitsdateien | Rohaufnahmen und Projektdateien nach `E:\Claude\Spiele-Basis\assets\you-are-not-allowed\quelle\duel\`, nicht ins Repo |

## 4. Zuordnung der 60 Aufträge

Neue Felder an einer Regel mit `"check": "group"`:

```json
"duty": { "text": { "de": "Lass jemanden rein, der dich siezt.", "en": "…" }, "check": "group", "speech_tag": "uses_sie" }
"duty": { "text": { "de": "Duzt dich jemand zweimal, darf er rein.", "en": "…" }, "check": "group", "speech_tag": "uses_du", "min_count": 2 }
"ban":  { "text": { "de": "Der Erste in der Schlange kommt nie rein.", "en": "…" }, "check": "group", "measure": "first_in_line" }
```

Im Hauptspiel ändert sich nichts: Dort bleiben diese Regeln Gruppen-Regeln mit Beschwerde. Nur das Duell liest `speech_tag` und `measure`. Ein Auftrag ist duelltauglich, wenn keine seiner beiden Regeln eine reine Gruppen-Regel ohne diese Felder ist.

**Messwerte (`measure`)**

| Wert | Bedeutung | gilt für |
| :--- | :--- | :--- |
| `first_in_line` | stand beim ersten Plädoyer vorne | alle Gäste |
| `plea_under_10s` | Plädoyer kürzer als 10 s | alle Gäste |
| `single_sentence` | Plädoyer aus nur einem Satz | nur Bots (Satzzahl aus den gespielten Sprüchen); beim Menschen neutral |
| `probed` | der Türsteher hat nachgehakt | nur Bots; beim Menschen zählt, ob der Türsteher während seines Plädoyers gesprochen hat |

**Tabelle** (erzeugt aus `bouncer_orders.json` vom 11.12.2026; 49 von 60 duelltauglich; am 19.12.2026 nach der ChatGPT-Prüfung `order.no_stories`, `order.no_drunk` und `order.no_party_animals` herausgenommen)

| Auftrag | Bann im Duell | Pflicht im Duell | Duell |
| :--- | :--- | :--- | :--- |
| `order.no_animals` | Tag `animal` | `speech_tag: uses_sie` | ja |
| `order.no_hats` | Tag `hat` | `speech_tag: asks_question` | ja |
| `order.no_glasses` | Tag `glasses` | Tag `uniform` | ja |
| `order.no_liars` | – (nur Menschen können das beurteilen) | `speech_tag: uses_du` | **nein** |
| `order.no_supernatural` | Tag `supernatural` | `speech_tag: mentions_animal` | ja |
| `order.no_seniors` | Tag `senior` | – (nur Menschen können das beurteilen) | **nein** |
| `order.no_fancy` | Tag `fancy` | Tag `hat` | ja |
| `order.no_uniforms` | Tag `uniform` | Tag `animal` | ja |
| `order.no_sportswear` | Tag `sporty` | `speech_tag: thanks` | ja |
| `order.no_royals` | Tag `royal` | `speech_tag: whispers` | ja |
| `order.no_food` | Tag `food` | Tag `glasses` | ja |
| `order.no_questions` | `speech_tag: asks_question` | Tag `senior` | ja |
| `order.no_masks` | Tag `mask` | `measure: probed` | ja |
| `order.no_quickies` | `measure: plea_under_10s` | – (nur Menschen können das beurteilen) | **nein** |
| `order.no_names` | `speech_tag: says_own_name` | `speech_tag: fancy_word` | ja |
| `order.no_shouting` | `speech_tag: shouts` | Tag `animal` | ja |
| `order.no_flattery` | `speech_tag: flatters` | Tag `fancy` | ja |
| `order.no_party_word` | `speech_tag: says_party` | Tag `royal` | ja |
| `order.no_glasses_2` | Tag `glasses` | `speech_tag: flatters` | ja |
| `order.no_hats_2` | Tag `hat` | Tag `sporty` | ja |
| `order.no_seniors_2` | Tag `senior` | `speech_tag: says_own_name` | ja |
| `order.no_food_2` | Tag `food` | `speech_tag: offers` | ja |
| `order.no_royals_2` | Tag `royal` | Tag `uniform` | ja |
| `order.no_supernatural_2` | Tag `supernatural` | Tag `glasses` | ja |
| `order.no_sporty_2` | Tag `sporty` | Tag `supernatural` | ja |
| `order.no_uniform_2` | Tag `uniform` | Tag `royal` | ja |
| `order.no_masks_2` | Tag `mask` | Tag `senior` | ja |
| `order.no_fancy_2` | Tag `fancy` | Tag `food` | ja |
| `order.no_animals_2` | Tag `animal` | Tag `mask` | ja |
| `order.no_animals_3` | Tag `animal` | `speech_tag: uses_du` | ja |
| `order.no_sorry` | `speech_tag: apologizes` | – (nur Menschen können das beurteilen) | **nein** |
| `order.no_please` | `speech_tag: says_please` | Tag `hat` | ja |
| `order.no_crying` | `speech_tag: cries` | Tag `animal` | ja |
| `order.no_singing` | `speech_tag: sings` | – (nur Menschen können das beurteilen) | **nein** |
| `order.no_touching` | `speech_tag: touches` | Tag `sporty` | ja |
| `order.no_mom` | `speech_tag: mentions_mom` | Tag `uniform` | ja |
| `order.no_dj` | `speech_tag: knows_dj` | `speech_tag: uses_sie` | ja |
| `order.no_whisper` | `speech_tag: whispers` | `speech_tag: says_number` | ja |
| `order.no_english` | – (nur Menschen können das beurteilen) | `speech_tag: sings` | **nein** |
| `order.no_laughing` | `speech_tag: laughs_self` | `speech_tag: animal_sound` | ja |
| `order.no_numbers` | `speech_tag: says_number` | `speech_tag: rhymes` | ja |
| `order.no_first` | `measure: first_in_line` | Tag `glasses` | ja |
| `order.no_bribes` | `speech_tag: offers` | Tag `fancy` | ja |
| `order.no_stories` | – (Unterbrechen misst das Spiel nicht) | Tag `food` | **nein** |
| `order.no_weather` | `speech_tag: talks_weather` | Tag `mask` | ja |
| `order.no_names_2` | `speech_tag: calls_boss` | – (nur Menschen können das beurteilen) | **nein** |
| `order.no_questions_2` | `speech_tag: asks_name` | Tag `supernatural` | ja |
| `order.no_animal_sounds` | `speech_tag: animal_sound` | Tag `senior` | ja |
| `order.no_secrets` | `speech_tag: tells_secret` | Tag `sporty` | ja |
| `order.no_promises` | `speech_tag: promises` | Tag `animal` | ja |
| `order.no_rhymes` | `speech_tag: rhymes` | Tag `royal` | ja |
| `order.no_compliments_shoes` | `speech_tag: praises_shoes` | `speech_tag: uses_du`, `min_count: 2` | ja |
| `order.no_two_words` | `measure: single_sentence` | Tag `uniform` | ja |
| `order.no_phone` | `speech_tag: mentions_phone` | – (nur Menschen können das beurteilen) | **nein** |
| `order.no_yes` | `speech_tag: says_yes` | `speech_tag: asks_opinion` | ja |
| `order.no_animals_4` | Tag `animal` | Tag `hat` | ja |
| `order.no_hats_3` | Tag `hat` | Tag `uniform` | ja |
| `order.no_drunk` | – (kein Bot-Spruch hat `slurs`) | `speech_tag: flirts` | **nein** |
| `order.no_flirt` | `speech_tag: flirts` | `speech_tag: offers_drink` | ja |
| `order.no_party_animals` | – (kein Bot-Spruch hat `afterparty`) | Tag `fancy` | **nein** |
**Geheimziele:** `goal.make_queue_laugh` und `goal.sink_the_next` bekommen `"duel": false`. `goal.sink_the_next` verlangt seit dem 11.12.2026 ein Alibi für einen anderen Gast, das der Gast hörbar zurückzieht; das können nur Menschen beurteilen.

### Neue Einträge in `tags.json`

```json
"speech_tags": {
  "afterparty": "erzählt von einer Afterparty",
  "animal_sound": "macht ein Tiergeräusch",
  "apologizes": "entschuldigt sich",
  "asks_name": "fragt den Türsteher nach seinem Namen",
  "asks_opinion": "fragt den Türsteher nach seiner Meinung",
  "asks_question": "stellt dem Türsteher eine Frage",
  "calls_boss": "nennt den Türsteher „Chef“ bzw. „boss“",
  "cries": "weint oder schluchzt",
  "fancy_word": "sagt „international“ (EN: “international”)",
  "flatters": "schmeichelt dem Türsteher",
  "flirts": "flirtet mit dem Türsteher",
  "knows_dj": "behauptet, den DJ zu kennen",
  "laughs_self": "lacht während des eigenen Plädoyers",
  "mentions_animal": "erwähnt ein Tier",
  "mentions_mom": "erwähnt die eigene Mutter",
  "mentions_phone": "erwähnt oder zeigt ein Handy",
  "offers": "bietet dem Türsteher etwas an",
  "offers_drink": "bietet einen Drink an",
  "praises_shoes": "lobt die Schuhe des Türstehers",
  "promises": "verspricht etwas",
  "rhymes": "reimt",
  "says_number": "nennt eine Zahl",
  "says_own_name": "sagt den eigenen Namen",
  "says_party": "sagt das Wort „Party“",
  "says_please": "sagt „bitte“",
  "says_yes": "sagt „ja“",
  "shouts": "ruft laut „Hey!“",
  "sings": "singt",
  "slurs": "lallt",
  "talks_weather": "redet übers Wetter",
  "tells_secret": "sagt „unter uns“ (EN: “between us”)",
  "thanks": "bedankt sich",
  "touches": "bittet um eine Umarmung",
  "uses_du": "duzt den Türsteher (EN: kumpelhafte Anrede)",
  "uses_sie": "siezt den Türsteher (EN: „sir“, „ma'am“ oder eine höfliche Formel wie „if I may“, „with your permission“)",
  "whispers": "flüstert",
  "winks": "zwinkert dem Türsteher zu"
},
"measures": ["first_in_line", "plea_under_10s", "plea_over_30s", "single_sentence", "probed"]
```

## 5. Zustand und Befehle

Ergänzungen in `core/Match/MatchState.cs` (Namen als Vorschlag):

| Ort | Feld | Typ | Sichtbar für |
| :--- | :--- | :--- | :--- |
| `MatchState` | `Mode` | `Party` oder `Duel` | alle |
| `MatchState` | `BotAppearances` | Bot-ID → Anzahl | alle |
| `PlayerState` | `BotId` | `string?`, gesetzt bei Bot-Gästen | alle |
| `RoundState` | `BotTraits` | Spieler-ID → `trouble`/`clean` | nur Host; Clients ab `Review` |
| `RoundState` | `Rumor` | (Bot-Spieler-ID, Ruf) | Host und Gast; Türsteher ab `Review` |
| `RoundState` | `BotScripts` | Spieler-ID → geplante Spruch-IDs | nur Host |
| `RoundState` | `SpokenTags` | Spieler-ID → Tag → Anzahl | alle (entsteht beim Abspielen, verrät den Ruf nicht, weil Paare gleiche Tags tragen) |
| `RoundState` | `Probed` | Menge der Bot-IDs | alle |
| `RoundState` | `Coughed` | `bool` (Sabotage verbraucht) | alle |
| `RoundState` | `PleaSeconds` | Spieler-ID → Dauer | alle |
| `GuestState` | `IsBot` | `bool` | alle |

`StateJson` schwärzt `BotTraits`, `Rumor` und `BotScripts` wie heute Auftrag und Geheimziele.

**Neue Befehle** (`core/Match/Commands.cs`): `Probe`, `Interrupt`, `Cough`. Bestehende bleiben; `EndPlea` darf im Duell auch der Türsteher schicken, wenn ein Bot spricht.

**Neues Ereignis** an alle Clients: `BotLine(string PlayerId, string BotId, string LineId, double StartAt)`. Der Client spielt `duel/<dir>/<eigene Sprache>/<LineId>.ogg` ab und zeigt den Untertitel. `StartAt` ist die Spielzeit des Hosts, damit alle gleichzeitig hören.

**Wertung:** eigene Klasse `core/Scoring/DuelScoring.cs` neben `RoundScoring`, mit denselben Ein- und Ausgaben plus Bot-Ruf. `OrderCheck` bekommt eine Überladung mit `SpokenTags` und Messwerten.

## 6. Oberflächentexte

Neue Schlüssel in `game/locale/texts.csv` (Text DE / EN als Vorschlag):

| Schlüssel | DE | EN |
| :--- | :--- | :--- |
| `DUEL_MODE` | Stammgast-Prüfung | Regulars' Exam |
| `DUEL_MODE_HINT` | Nur zu zweit. Du und drei Bots gegen die Tür. | Two players only. You and three bots against the door. |
| `DUEL_ROUNDS_SHORT` | Kurze Prüfung (4 Runden) | Short exam (4 rounds) |
| `DUEL_ROUNDS_LONG` | Lange Prüfung (6 Runden) | Long exam (6 rounds) |
| `DUEL_RUMOR_TROUBLE` | Psst: {0} hat Ärger im Gepäck. | Psst: {0} is bringing trouble. |
| `DUEL_RUMOR_CLEAN` | Psst: {0} ist hier Stammgast. | Psst: {0} is a regular here. |
| `DUEL_PROBE` | Nachhaken | Dig deeper |
| `DUEL_NEXT` | Weiter | Next |
| `DUEL_COUGH` | Hüsteln | Cough |
| `DUEL_STAMP_REGULAR` | STAMMGAST | REGULAR |
| `DUEL_STAMP_TROUBLE` | ÄRGER | TROUBLE |
| `DUEL_INSIDE` | Was drinnen passierte | What happened inside |
| `DUEL_BACK_AGAIN` | Schon wieder da | Back again |
| `DUEL_BOT_FAVORITE` | Der Bot war lustiger. | The bot was funnier. |
| `DUEL_NICK_WHISPERER` | Bot-Flüsterer | Bot Whisperer |
| `DUEL_NICK_MAGNET` | Ärger-Magnet | Trouble Magnet |
| `DUEL_ONLY_TWO` | Die Stammgast-Prüfung gibt es nur zu zweit. | The Regulars' Exam is for two players only. |

Der englische Modusname „Regulars' Exam“ ist ein Vorschlag; mit E-11 (Englisch zuerst) sollte Sebastian ihn vor der Steam-Ankündigung festlegen.

## 7. `duel.json`

```json
{
  "rounds_short": 4,
  "rounds_long": 6,
  "bots_per_round": 3,
  "trouble_per_round": 2,
  "admit": 2,
  "human_plea_seconds": 60,
  "bot_plea_max_seconds": 30,
  "bot_silence_end_seconds": 4,
  "interrupt_min_speech_seconds": 0.8,
  "max_reacts_per_plea": 2,
  "probes_per_bot": 1,
  "coughs_per_round": 1,
  "rumors_per_round": 1,
  "max_appearances_per_bot": 2,
  "reckoning_seconds": 30,
  "disconnect_pause_seconds": 60,
  "points": {
    "guest_admitted": 3,
    "goal": 2,
    "guess": 1,
    "bet": 1,
    "order_kept": 2,
    "regular_admitted": 1,
    "trouble_admitted": -4,
    "bribe": 1
  }
}
```

Die Werte entsprechen der Spezifikation. Geändert wird nach dem Duell-Test (D.5) nur hier; Tests lesen dieselbe Datei.

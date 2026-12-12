# Karten schreiben

Kartentexte sind Sprechvorlagen. Ein Gast liest sie in zwei Sekunden und redet dann los. Gut ist, was man laut
sagen kann und was sofort ein Bild erzeugt.

## Regeln

1. **Kurz und gesprochen.** Rollen sind ein Bild in wenigen Wörtern („Gurke im Anzug“). Ausreden sind ein Satz in
   der Ich-Form, so wie man ihn an der Tür sagt („Ich hab da drin mein Ladekabel vergessen.“). Umgangssprache ist
   erwünscht: „hab“, „seh“, „drin“.
2. **Ein Bild schlägt einen Witz.** Die Komik entsteht beim Spielen. Die Karte liefert die Lage, nicht die Pointe.
   „Faultier, das ein Taxi bestellt hat“ funktioniert, weil jeder sofort weiß, wie das klingt.
3. **Notfall-Stichworte sind Argumente, keine Gags.** Jedes ist ein Satzanfang, mit dem man weiterreden kann.
   Sie steigern sich: Das dritte ist das absurdeste und darf am weitesten gehen („Die Jacke hat Gefühle“).
4. **Aufträge eindeutig.** Bann und Pflicht müssen nach der Runde klar entscheidbar sein. Pflicht heißt immer
   „mindestens ein Gast“. Prüft die Gruppe eine Pflicht, steht das auch so da: „Lass mindestens einen rein, der …“
   („Admit at least one guest who …“). Pflichten, die der Türsteher selbst erfüllt („Erzähl
   einem Gast einen Witz und lass ihn danach rein.“), bleiben frei formuliert; für sie gilt die Ausnahme „kein
   passender Gast“ nicht, tut der Türsteher es nicht, hat er die Pflicht gebrochen (Konzept 6.2). Ein Bann nennt das Merkmal so weit wie sein Tag, nicht enger
   („Adel“ statt „Krone“, wenn `royal` geprüft wird). Merkmale der Rollenkarte (Tier, Hut, Brille ...) prüft das Spiel, also `check: "tag"`.
   Alles Gesagte prüft die Gruppe (`check: "group"`).
5. **Du-Form** in allen Anweisungen an Spieler („Sag dreimal …“, „Lass keine Tiere rein.“). Im Englischen
   neutral „they“ für den Türsteher.
6. **Keine echten Personen, Marken oder fremden Figuren** (Konzept 4). Der Linter warnt bei Namen aus
   `tools/karten_sperrliste.txt`; die Liste ergänzen, wenn etwas durchrutscht.
7. **Englisch anpassen, nicht übersetzen.** „Kilometer 41“ wird „mile 25“, „Frau Schmidt“ wird „Mrs. Henderson“,
   „Discofox“ wird „cha-cha“. Das Duzen hat im Englischen keine Entsprechung: „talks to you like an old buddy“.
8. **Abwechslung.** Bei Pflichten, die das Spiel über Tags prüft, nicht jede gleich beginnen: „Einer über 70 muss
   rein.“, „Mindestens eine Brille muss rein.“ Nur Gruppenpflichten haben die feste Form aus Regel 4.
9. **Nicht alles als Relativsatz.** „Nomen, der …“ höchstens bei etwa jeder dritten Rolle (Ziel: unter 35 %), im
   Englischen genauso („Dad singing along too loudly“ statt „Dad who sings …“; kein „looking for“ als Schablone).
   Lieber ein Bild mit „mit“, „im“, „auf“ („Pharaonin mit Sonnenbrand“).
10. **Vielfalt im Deck.** Mindestens 35 % der menschlichen Rollen sind Frauen; Essen, Adel und Senioren je etwa
    30 Rollen. Seniorinnen und Senioren kommen mit etwas, das sie können, nicht mit einem Gebrechen
    („Oma mit Freestyle-Rap“ statt Gebiss oder Hörgerät).
11. **Tag folgt Prop.** `hat` und `glasses` nur, wenn das Prop es zeigt (Details in `FORMAT.md`).
12. **Gleich schwer in beiden Sprachen.** Was auf Deutsch geschenkt ist, darf auf Englisch keine Hürde sein und
    umgekehrt: kein „duzt dich“ (auf Deutsch selbstverständlich), sondern „nennt dich Kumpel“; kein Bann auf
    „englische Wörter“, sondern auf konkrete Wörter („okay“, „cool“, „sorry“).

## Sprachprüfung mit Humanizer

KI-Entwürfe klingen oft glatt: gleiche Satzanfänge, Dreierreihen, Gedankenstrich-Pointen, Werbewörter. Dagegen
läuft jeder Entwurf durch drei Prüfungen.

**1. Karten-Linter** (automatisch in CI): enthält die Muster aus humanizer-de, die auf Kartentexte passen
(Gedankenstrich als Pointe, „nicht nur … sondern auch“, KI-Markerwörter DE/EN, Anführungszeichen).

**2. humanizer-de** ([marmbiz/humanizer-de](https://github.com/marmbiz/humanizer-de), MIT) für die deutschen Texte.
Nur Python-Standardbibliothek, liegt nicht im Repo:

```bash
git clone --depth 1 https://github.com/marmbiz/humanizer-de.git /tmp/humanizer-de
python3 tools/karten_tabelle.py --format prosa --lang de --out /tmp/karten_de.md
python3 /tmp/humanizer-de/scripts/humanizer_audit.py --file /tmp/karten_de.md --mode locker --format md --no-profile
```

So liest man das Ergebnis bei Karten:

- `german_pattern` muss `none` sein. Treffer dort sind echte Muster.
- `particle_overdose` zeigt gehäufte Modalpartikeln (beim ersten Entwurf 14-mal „schon“). Einige streichen; die,
  die den Witz tragen („Der Pokal ist schon graviert“), bleiben.
- `repeated sentence openers` zeigt Satzschablonen. Bei Aufträgen ernst nehmen (Regel 8). Bei Ausreden ist die
  Ich-Form gewollt.
- `low sentence-length variance`, `uniform paragraph lengths` und `subject_initial` sind bei Karten immer rot,
  weil jede Karte ein kurzer Einzelsatz ist. Ignorieren.
- `mixed_address` meldet „Sie“ am Satzanfang. Auf Karten ist das fast immer „sie“ (die Katze, die Mutter).
  Prüfen, ob irgendwo wirklich gesiezt wird.

**3. Humanizer (Englisch)**: der Skill `/humanizer` in Claude Code (blader/humanizer). Für Karten zählen vor allem
§1 „not X but Y“, §2 Fragmentreihen („No undead, no ghosts, no witches.“), §6 Dreierreihen, §8 Gedankenstriche,
§12 KI-Wörter. Ein „It's not a bike, it's a tandem“ darf bleiben, wenn die Korrektur der Witz ist.

Danach entscheidet der Mensch: **Finale Kartentexte schreibt Sebastian** (Konzept 14, Umsetzungsplan 0P.2). Die
Entwürfe von Claude sind Material für den Papier-Test.

## Für den Papier-Test

```bash
python3 tools/karten_tabelle.py --lang de --out karten_de.md   # Lesefassung zum Ausdrucken oder Teilen
python3 tools/karten_tabelle.py --format csv --out karten.csv  # alle Texte DE/EN als Tabelle
```

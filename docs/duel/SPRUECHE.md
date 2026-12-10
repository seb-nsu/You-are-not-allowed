# Stammgast-Prüfung: Bot-Gäste und Sprüche

**Stand:** 10. Dezember 2026 · **Status:** Entwurf von Claude. Die finalen Texte schreibt Sebastian (wie bei den Karten, E-15) · **Hauptsprache:** Englisch (E-11), Deutsch als zweite Sprache

Acht feste Bot-Gäste mit je 35 Sprüchen und zwei Enthüllungstexten, zusammen 280 Sprüche. Geschrieben nach den Regeln des /humanizer-Skills und `docs/cards/SCHREIBEN.md`. Regeln und Ablauf stehen in [SPEZIFIKATION.md](SPEZIFIKATION.md), das Datenformat in [DATENFORMAT.md](DATENFORMAT.md).

**Lesehilfe**

- **Art** ist der `slot` aus der Spezifikation (6.3). `greet_formal` läuft nur im Seniorentanztee, `again` ersetzt die Begrüßung beim zweiten Auftritt, `over` hängt in der Raumstation-Lounge an jeden Spruch.
- **Ruf**: Ä = nur wenn der Bot diese Runde Ärger ist, S = nur wenn er Stammgast ist, leer = immer möglich. Ä und S mit gleicher Nummer sind ein Paar mit gleichem Aufbau und gleichen Sprech-Tags (Ä1/S1 bei Hinweisen, ÄN1/SN1 beim Nachhaken). Jeder Bot hat 6 Hinweis-Paare und 3 Nachhak-Paare; pro Prüfung zieht das Spiel je Bot 2 Hinweis-Paare, damit niemand alles auswendig lernt (Spezifikation 6.3).
- **Sprech-Tags** zählen nur in Plädoyer-Sprüchen (`greet`, `greet_formal`, `again`, `excuse`, `tell`, `probe`, `react`). `admitted` und `rejected` laufen nach dem Urteil und tragen keine Tags. Die Tags müssen in beiden Sprachen stimmen; `uses_du` heißt im Englischen eine kumpelhafte Anrede (pal, buddy, sweetheart), `uses_sie` heißt „sir or madam“.
- Regieanweisungen in Klammern, etwa „(flüstert)“, werden nicht gesprochen, sondern gespielt. Im Untertitel stehen sie kursiv.
- Sprüche mit den Tags `flirts`, `offers_drink`, `afterparty` oder `slurs` haben `stream_safe: false` und sind in der Tabelle als „nicht stream-sicher“ markiert (wie bei den Karten: Alkohol, Rausch, Flirt mit dem Türsteher). Alle anderen sind stream-sicher, und jede Spruchart hat mindestens eine stream-sichere Variante.
- Ärger-Motive (Spezifikation 6.2): 🔥 Feuer und Funken, 💧 verschütten oder kippen, 🐾 Lebewesen mitbringen, ⚔️ alte Rechnung, 👜 etwas mitnehmen, 📢 Lautstärke. In der Tabelle steht das Motiv hinter dem Ruf.

**Stimmen**

Empfehlung: Für Entwicklung und Duell-Test (D.4, D.5) Platzhalter mit KI-Stimmen aus Fish Audio, für das fertige Spiel Aufnahmen mit Menschen (Sebastian und Freunde oder bezahlte Sprecher). Dann entfällt die Offenlegung der Stimmen auf Steam. Bleiben KI-Stimmen im fertigen Spiel, muss das ins Steam-Formular ([KI-OFFENLEGUNG.md](../KI-OFFENLEGUNG.md), Satz in [AUFGABEN.md](AUFGABEN.md) unter D.20). Die Texte selbst sind KI-Entwürfe und fallen unter dieselbe Regel wie die Kartentexte.

Jeder Bot hat unten eine Stimmbeschreibung für Sprecher und einen englischen Prompt für das Stimmdesign in Fish Audio. Jede Figur braucht eine eigene, gut unterscheidbare Stimme; das Geschlecht ist eine Besetzungsidee, keine Vorgabe.

---

## Übersicht

| ID | Name EN / DE | Rolle (`roles.json`) | Rollen-Tags | Zoo | Stimme |
| :--- | :--- | :--- | :--- | :--- | :--- |
| `bot.pino` | Pino | `role.penguin_tux` | animal, fancy | ja | männlich, 50er, vornehm, langsam |
| `bot.grete` | Grete | `role.grandma_walker` | senior, glasses | nein | weiblich, 75+, rau, schnell, frech |
| `bot.rocco` | Rocco | `role.raccoon_clutch` | animal | ja | männlich, 30er, heiser, gehetzt, halb geflüstert |
| `bot.unit7` | Unit 7 / Einheit 7 | `role.updating_robot` | – | nein | neutral, monoton, Effekt Ringmodulator |
| `bot.croak` | Prince Croak / Prinz Quak | `role.frog_prince` | animal, royal, hat | ja | männlich, 20er, theatralisch, leicht quakig |
| `bot.lento` | Lento | `role.sloth_courier` | animal, uniform, hat | ja | weiblich, tief, sehr langsam, schläfrig |
| `bot.yawn` | Count Yawn / Graf Gähn | `role.tired_vampire` | supernatural | nein | männlich, 40er, tief, dramatisch, gähnt |
| `bot.toni` | Toni | `role.marathon_runner` | sporty | nein | weiblich, 30er, außer Atem, aufgedreht |

Vier Tier-Bots reichen für den Zoo (drei pro Runde). Die Tags decken Bann- und Pflicht-Regeln zu Tier, schick, Senior, Brille, Adel, Hut, Uniform, Übernatürlich und Sport ab. Maske und Essen fehlen; Regeln dazu bleiben im Duell bei Bots wirkungslos (Pflicht gilt dann als erfüllt).

---

## Pino (`bot.pino`)

Pinguin im Smoking, Snob mit Manieren. Siezt von sich aus.

**Stimme:** männlich, um die 50, gepflegt und etwas nasal, langsam, jede Silbe sitzt. Englisch britisch-vornehm, Deutsch hanseatisch-steif.
**Fish-Audio-Prompt:** `Posh middle-aged man, slightly nasal, slow and deliberate, dry upper-class understatement, never raises his voice.`

| Art | Ruf | EN | DE | Sprech-Tags |
| :--- | :--- | :--- | :--- | :--- |
| `greet_1` |  | Good evening, sir or madam. Pino, I believe I'm expected. | Guten Abend. Ich bin Pino, Sie erwarten mich sicher. | `uses_sie`, `says_own_name` |
| `greet_2` |  | What a handsome door, and what a handsome bouncer to go with it. | Was für eine schöne Tür, und was für ein stattlicher Türsteher dazu. | `flatters` |
| `greet_3` |  | Good evening. I've come all the way from the South Pole, mostly by taxi. | Guten Abend. Ich komme vom Südpol, den größten Teil der Strecke im Taxi. | – |
| `greet_formal` |  | Good evening, sir or madam. Pino, at your service. | Guten Abend. Pino, zu Ihren Diensten. | `uses_sie`, `says_own_name` |
| `again` |  | Pino again, in the same tuxedo. One doesn't change a classic. | Pino, schon wieder, im selben Smoking. Einen Klassiker wechselt man nicht. | `says_own_name` |
| `excuse_1` |  | I'm the official representative of the ice sculpture, and someone has to keep it cold. | Ich bin der offizielle Repräsentant der Eisskulptur, und irgendwer muss sie kalt halten. | `fancy_word` |
| `excuse_2` |  | Strictly speaking, my tuxedo was invited. I'm only wearing it. | Eingeladen ist genau genommen mein Smoking. Ich trage ihn nur. | – |
| `excuse_3` |  | My cousin runs the cloakroom and refuses to hang up a single coat without me. | Mein Cousin macht die Garderobe und hängt ohne mich keine einzige Jacke auf. | – |
| `excuse_4` |  | I hear the ice machine is broken, and I happen to know a great deal about ice. | Ich hab gehört, die Eismaschine ist kaputt, und mit Eis kenne ich mich zufällig sehr gut aus. | – |
| `tell_trouble_1` | Ä1 💧 | I've brought a bucket of fish to share, mostly by throwing it. | Ich hab einen Eimer Fisch zum Teilen dabei, geteilt wird meistens durch Werfen. | `offers`, `mentions_animal` |
| `tell_clean_1` | S1 | I've brought a bucket of fish for the staff, wrapped in wax paper, naturally. | Ich hab einen Eimer Fisch fürs Personal dabei, natürlich in Wachspapier. | `offers`, `mentions_animal` |
| `tell_trouble_2` | Ä2 ⚔️ | The last club still owes me an apology, and this one will soon. | Der letzte Club schuldet mir noch eine Entschuldigung, und dieser hier bald auch. | – |
| `tell_clean_2` | S2 | The last club sent me a thank-you card, and I had it framed. | Der letzte Club hat mir eine Dankeskarte geschickt, die hängt jetzt eingerahmt bei mir. | – |
| `tell_trouble_3` | Ä3 📢 | I do hope the dance floor is slippery. I announce every slide with a whistle. | Hoffentlich ist die Tanzfläche glatt. Jede Rutschpartie kündige ich mit der Trillerpfeife an. | – |
| `tell_clean_3` | S3 | I do hope the dance floor is slippery. I slide very slowly and step aside politely for everyone. | Hoffentlich ist die Tanzfläche glatt. Ich rutsche ganz langsam und weiche jedem höflich aus. | – |
| `tell_trouble_4` | Ä4 👜 | I take home a piece of silver cutlery from every club I visit, as a souvenir. | Aus jedem Club, in dem ich war, nehme ich ein Silberbesteck mit, als Andenken. | – |
| `tell_clean_4` | S4 | I leave a silver napkin ring in every club I visit, as a thank-you. | In jedem Club, in dem ich war, lasse ich einen silbernen Serviettenring da, als Dankeschön. | – |
| `tell_trouble_5` | Ä5 🐾 | My colony is parking the bus, and all three hundred of them are coming in. | Meine Kolonie parkt gerade den Bus, und alle dreihundert kommen gleich mit rein. | `says_number` |
| `tell_clean_5` | S5 | My colony is parking the bus, and all three hundred of them will wait outside. | Meine Kolonie parkt gerade den Bus, und alle dreihundert warten draußen auf mich. | `says_number` |
| `tell_trouble_6` | Ä6 🔥 | After the first dance I always light a sparkler. Indoors, of course. | Nach dem ersten Tanz zünde ich immer eine Wunderkerze an. Drinnen, versteht sich. | – |
| `tell_clean_6` | S6 | After the first dance I always order a hot chocolate. Indoors, of course. | Nach dem ersten Tanz bestelle ich mir immer eine heiße Schokolade. Drinnen, versteht sich. | – |
| `probe_trouble_1` | ÄN1 💧 | Me, trouble? I only slide across the floor on my belly like a seal, straight into the bar. | Ich und Ärger? Ich rutsche nur auf dem Bauch wie eine Robbe über die Tanzfläche, direkt in die Bar. | `asks_question`, `mentions_animal` |
| `probe_clean_1` | SN1 | Me, trouble? When I'm nervous, I fold napkins into swans. | Ich und Ärger? Wenn ich nervös bin, falte ich Servietten zu Schwänen. | `asks_question`, `mentions_animal` |
| `probe_trouble_2` | ÄN2 🔥 | Would you believe, sir or madam, that I've never set a curtain on fire? Not on purpose. | Würden Sie glauben, dass ich noch nie einen Vorhang angezündet habe? Jedenfalls nicht absichtlich. | `asks_question`, `uses_sie` |
| `probe_clean_2` | SN2 | Would you believe, sir or madam, that I've never spilled a drink? Not even at weddings. | Würden Sie glauben, dass ich noch nie ein Glas verschüttet habe? Nicht mal auf Hochzeiten. | `asks_question`, `uses_sie` |
| `probe_trouble_3` | ÄN3 ⚔️ | If anyone gets trouble, it's the DJ who called my tuxedo a costume. | Ärger mach ich höchstens dem DJ, der meinen Smoking ein Kostüm genannt hat. | – |
| `probe_clean_3` | SN3 | If anyone gets trouble, it's the DJ, because I request the same waltz every hour. | Ärger mach ich höchstens dem DJ, weil ich mir jede Stunde denselben Walzer wünsche. | – |
| `react_1` |  | Thank you, that's very kind. | Danke, sehr freundlich. | `thanks` |
| `react_2` |  | Between us, I can't actually swim. | Unter uns: Ich kann gar nicht schwimmen. | `tells_secret` |
| `react_3` |  | I'll pretend I didn't hear that. | Das habe ich jetzt überhört. | – |
| `react_4` |  | Yes, quite. Do go on, sir or madam. | Ja, durchaus. Fahren Sie fort. | `says_yes`, `uses_sie` |
| `react_5` |  | Please, sir or madam, call me Pino. Everyone does eventually. | Bitte, nennen Sie mich Pino. Das machen alle irgendwann. | `says_please`, `says_own_name`, `uses_sie` |
| `admitted` |  | Splendid. I'll just glide in. | Vortrefflich. Ich gleite dann mal hinein. |  |
| `rejected` |  | Then I shall waddle off, with dignity. | Dann watschle ich eben davon, mit Würde. |  |
| `over` |  | Over. | Over. |  |

**Was drinnen passierte**
- Ärger: „Threw fish at the DJ until he played something decent.“ / „Hat den DJ so lange mit Fisch beworfen, bis er was Anständiges spielte.“
- Stammgast: „Polished glasses all night without being asked, and everyone loved it.“ / „Hat ungefragt die ganze Nacht Gläser poliert, und alle waren begeistert.“

---

## Grete (`bot.grete`)

Die eigene Oma mit Rollator. Frech, duzt jeden, hat überall schon getanzt.

**Stimme:** weiblich, 75 oder älter, rau, schnell, mit Schalk. Englisch mit kesser Großstadt-Färbung, Deutsch mit Berliner Schnauze, aber verständlich.
**Fish-Audio-Prompt:** `Cheeky elderly woman in her late seventies, raspy, fast-talking, warm but sharp-tongued, laughs easily.`

| Art | Ruf | EN | DE | Sprech-Tags |
| :--- | :--- | :--- | :--- | :--- |
| `greet_1` |  | Evening, sweetheart, it's me, Grete. Don't look so surprised. | N'Abend, Schätzchen, ich bin's, die Grete. Guck nicht so. | `uses_du`, `says_own_name` |
| `greet_2` |  | (pats your arm) Feel that little pat, sweetheart? Move the rope, my hip doesn't do detours. | (tätschelt deinen Arm) Merkste meinen Klaps, Schätzchen? Mach die Kordel weg, mein Hüftgelenk macht keine Umwege. | `uses_du`, `touches` |
| `greet_3` |  | Out of the way, sweetheart, I've had a reservation since 1983. | Lass mich durch, Schätzchen, ich hab hier seit 1983 reserviert. | `uses_du`, `says_number` |
| `greet_formal` |  | Good evening, sir or madam. Grete's the name, and I'm sure you've been expecting me. | Guten Abend, Grete mein Name. Sie haben mich sicher schon erwartet. | `uses_sie`, `says_own_name` |
| `again` |  | Me again. I went round the block, it just took a while. | Ich schon wieder. War einmal um den Block, hat halt gedauert. | – |
| `excuse_1` |  | My knitting circle has met in there every Thursday since 1974. | Mein Strickkreis trifft sich da drin jeden Donnerstag, seit 1974. | `says_number` |
| `excuse_2` |  | My grandson's the DJ. (whispers) Well, he has a laptop. | Mein Enkel ist der DJ. (flüstert) Also, er hat einen Laptop. | `knows_dj`, `whispers` |
| `excuse_3` |  | My doctor says I need more exercise, and the dance floor is closer than the gym. | Mein Arzt sagt, ich brauch mehr Bewegung, und die Tanzfläche ist näher als das Fitnessstudio. | – |
| `excuse_4` |  | I left my teeth in there last Saturday, and I'd like them back. | Ich hab letzten Samstag mein Gebiss da drin liegen lassen und hätte es gern wieder. | – |
| `tell_trouble_1` | Ä1 🔥 | I've only got sparklers in my bag. Birthday candles, really, about sixty of them. | Ich hab nur Wunderkerzen in der Tasche, eigentlich Geburtstagskerzen, so um die sechzig. | `says_number` |
| `tell_clean_1` | S1 | I've only got reading glasses in my bag. Spares, really, about sixty of them. | Ich hab nur Lesebrillen in der Tasche, eigentlich Ersatzbrillen, so um die sechzig. | `says_number` |
| `tell_trouble_2` | Ä2 ⚔️ | Is Herbert in there? He still owes me a dance and a tooth. | Ist der Herbert da drin? Der schuldet mir noch einen Tanz und einen Zahn. | `asks_question` |
| `tell_clean_2` | S2 | Is Herbert in there? He still owes me a dance and a recipe. | Ist der Herbert da drin? Der schuldet mir noch einen Tanz und ein Rezept. | `asks_question` |
| `tell_trouble_3` | Ä3 📢 | I put a bicycle bell on the walker. People should hear me coming. | Ich hab eine Fahrradklingel an den Rollator gemacht. Die Leute sollen mich kommen hören. | – |
| `tell_clean_3` | S3 | I put tennis balls on the walker's feet. Nobody should hear me coming. | Ich hab Tennisbälle unter den Rollator gemacht. Mich soll keiner kommen hören. | – |
| `tell_trouble_4` | Ä4 💧 | I made my own cocoa. The jug is in the walker basket, and the lid is a bit loose. | Ich hab eigenen Kakao gekocht. Die Kanne steht im Rollatorkorb, und der Deckel wackelt ein bisschen. | – |
| `tell_clean_4` | S4 | I baked my own cake. It's in the walker basket, wrapped in a tea towel. | Ich hab eigenen Kuchen gebacken. Der liegt im Rollatorkorb, in ein Geschirrtuch gewickelt. | – |
| `tell_trouble_5` | Ä5 👜 | Last time I went home with three ashtrays and a fern, and I don't know how. | Letztes Mal bin ich mit drei Aschenbechern und einem Farn heimgegangen, keine Ahnung, wie. | `says_number` |
| `tell_clean_5` | S5 | Last time I went home with three phone numbers and a fern cutting, all perfectly legal. | Letztes Mal bin ich mit drei Telefonnummern und einem Farnableger heimgegangen, alles ganz legal. | `says_number` |
| `tell_trouble_6` | Ä6 🐾 | My cat is in the walker basket. She's never been to a club and she's very curious. | Meine Katze sitzt im Rollatorkorb. Die war noch nie im Club und ist sehr neugierig. | `mentions_animal` |
| `tell_clean_6` | S6 | My cat is at home with the neighbor. She's never been to a club and never will. | Meine Katze ist daheim bei der Nachbarin. Die war noch nie im Club und kommt auch nie mit. | `mentions_animal` |
| `probe_trouble_1` | ÄN1 📢 | Me? I only want to see if the walker still does forty downhill with the horn on. | Ich? Ich will nur gucken, ob der Rollator bergab mit Hupe noch vierzig schafft. | `asks_question`, `says_number` |
| `probe_clean_1` | SN1 | Me? I only want to sit down for forty minutes with a cushion. | Ich? Ich will mich nur mal vierzig Minuten mit Kissen hinsetzen. | `asks_question`, `says_number` |
| `probe_trouble_2` | ÄN2 ⚔️ | Depends. Is the woman in the red hat in there? She knows why. | Kommt drauf an. Ist die Frau mit dem roten Hut da drin? Die weiß schon, warum. | `asks_question` |
| `probe_clean_2` | SN2 | Depends. Is the woman in the red hat in there? She's saving me a seat. | Kommt drauf an. Ist die Frau mit dem roten Hut da drin? Die hält mir einen Platz frei. | `asks_question` |
| `probe_trouble_3` | ÄN3 🐾 | Did I mention my budgie? He's in my handbag, and he hates bass. | Hab ich meinen Wellensittich erwähnt? Der sitzt in der Handtasche und hasst Bässe. | `asks_question`, `mentions_animal` |
| `probe_clean_3` | SN3 | Did I mention my budgie? He's at home watching the shopping channel. | Hab ich meinen Wellensittich erwähnt? Der sitzt daheim und guckt Teleshopping. | `asks_question`, `mentions_animal` |
| `react_1` |  | Yes, yes. Speak up, sweetheart, the bass is in my dentures. | Ja, ja. Lauter, Schätzchen, der Bass sitzt mir im Gebiss. | `says_yes`, `uses_du` |
| `react_2` |  | Nice shoes, by the way. Very sensible. | Schöne Schuhe übrigens, sehr vernünftig. | `praises_shoes`, `flatters` |
| `react_3` |  | I was standing at doors like this before you were born, sweetie. | Ich stand schon an solchen Türen, da warst du noch gar nicht geboren. | `uses_du` |
| `react_4` |  | Ask my mother, sweetie. She's ninety-eight and still goes out dancing. | Frag meine Mutter, die ist achtundneunzig und geht noch tanzen. | `mentions_mom`, `says_number`, `uses_du` |
| `react_5` |  | Oh, I'll behave, sweetheart. Promise. | Ach, ich bin brav, Schätzchen. Versprochen. | `promises`, `uses_du` |
| `admitted` |  | Thanks, sweetheart. I'll tell your mother. | Danke, Schätzchen. Ich erzähl's deiner Mutter. |  |
| `rejected` |  | Fine. I'm telling your mother. | Na gut. Das erzähl ich deiner Mutter. |  |
| `over` |  | Sweetheart, over. | Schätzchen, over. |  |

**Was drinnen passierte**
- Ärger: „Raced her walker across the dance floor. Three people hurt, one trophy.“ / „Ist mit dem Rollator ein Rennen über die Tanzfläche gefahren. Drei Verletzte, ein Pokal.“
- Stammgast: „Taught half the club to waltz and fed the other half cake.“ / „Hat dem halben Club Walzer beigebracht und die andere Hälfte mit Kuchen versorgt.“

---

## Rocco (`bot.rocco`)

Waschbär mit Mülltüte als Handtasche. Kleiner Gauner, immer ein Geschäft im Kopf, flüstert gern.

**Stimme:** männlich, 30er, heiser, schnell, halb geflüstert, verschwörerisch. Englisch mit Straßenhändler-Ton, Deutsch mit Ruhrpott-Einschlag.
**Fish-Audio-Prompt:** `Raspy man in his thirties, fast and conspiratorial, half-whispering, small-time hustler charm.`

| Art | Ruf | EN | DE | Sprech-Tags |
| :--- | :--- | :--- | :--- | :--- |
| `greet_1` |  | (whispers) Psst. Rocco. We've never met. | (flüstert) Psst. Rocco. Wir kennen uns nicht. | `whispers`, `says_own_name` |
| `greet_2` |  | Wink wink, boss. Good night for a little business, huh? | Zwinker, zwinker, Chef. Guter Abend für ein kleines Geschäft, oder? | `calls_boss`, `asks_question`, `winks` |
| `greet_3` |  | Evening. Don't look in the bag, it's personal. | N'Abend. Nicht in die Tüte gucken, das ist privat. | – |
| `greet_formal` |  | Good evening, sir or madam. Rocco, respectable citizen. | Guten Abend. Rocco, Sie sehen einen ehrbaren Bürger. | `uses_sie`, `says_own_name` |
| `again` |  | Rocco. Different bag, totally different raccoon. | Rocco. Andere Tüte, ganz anderer Waschbär. | `says_own_name`, `mentions_animal` |
| `excuse_1` |  | I'm here about the bins. Also, the DJ knows me. Owes me, actually. | Ich bin wegen der Mülltonnen hier. Und der DJ kennt mich, der schuldet mir sogar was. | `knows_dj` |
| `excuse_2` |  | This bag is designer. Found it, bought it, (laughs) same thing. | Die Tasche ist ein Designerstück. Gefunden, gekauft, (lacht) ist doch dasselbe. | `laughs_self` |
| `excuse_3` |  | I'm the new night manager, pal. Don't bother checking, the list is wrong. | Ich bin der neue Nachtmanager. Brauchst nicht nachgucken, die Liste ist falsch. | `uses_du` |
| `excuse_4` |  | I'm dropping off a package for somebody inside. Don't ask who, pal, I don't know either. | Ich bring jemandem da drin ein Paket. Frag nicht, wem, weiß ich selber nicht. | `uses_du` |
| `tell_trouble_1` | Ä1 👜 | I only take what nobody's using. Mostly coats, sometimes wallets. | Ich nehm nur, was keiner braucht. Meistens Jacken, manchmal Geldbeutel. | – |
| `tell_clean_1` | S1 | I only take what nobody's using. Mostly bottles, for the deposit. | Ich nehm nur, was keiner braucht. Meistens Flaschen, fürs Pfand. | – |
| `tell_trouble_2` | Ä2 🐾 | My cousins are coming too. Only eleven, they're waiting in the bushes. | Meine Cousins kommen auch mit. Nur elf, die warten im Gebüsch. | `says_number` |
| `tell_clean_2` | S2 | My receipts are coming too. Only eleven, and every one of them is paid. | Meine Quittungen hab ich auch dabei. Nur elf, alle bezahlt. | `says_number` |
| `tell_trouble_3` | Ä3 🔥 | Got a light, pal? Never mind, I brought six lighters myself. | Hast du Feuer? Egal, ich hab selber sechs Feuerzeuge dabei. | `asks_question`, `says_number`, `uses_du` |
| `tell_clean_3` | S3 | Got a light, pal? Never mind, I quit six years ago. | Hast du Feuer? Egal, ich hab vor sechs Jahren aufgehört. | `asks_question`, `says_number`, `uses_du` |
| `tell_trouble_4` | Ä4 📢 | If the music's too quiet, I know a guy with a truck full of speakers. | Wenn die Musik zu leise ist: Ich kenn einen mit 'nem Laster voller Boxen. | – |
| `tell_clean_4` | S4 | If the music's too loud, I know a guy with a truck full of earplugs. | Wenn die Musik zu laut ist: Ich kenn einen mit 'nem Laster voller Ohrstöpsel. | – |
| `tell_trouble_5` | Ä5 ⚔️ | Me and the bartender have history. She'll remember my face, I hope. | Die Barkeeperin und ich haben eine Geschichte. Sie wird sich an mein Gesicht erinnern, hoffentlich. | – |
| `tell_clean_5` | S5 | Me and the bartender have history. She'll remember my tip, I hope. | Die Barkeeperin und ich haben eine Geschichte. Sie wird sich an mein Trinkgeld erinnern, hoffentlich. | – |
| `tell_trouble_6` | Ä6 💧 | I've got a bucket of leftovers from the kitchen next door. The lid stays on most of the time. | Ich hab einen Eimer Reste aus der Küche nebenan dabei. Der Deckel hält meistens. | – |
| `tell_clean_6` | S6 | I've got a bag of leftovers from the kitchen next door, tied shut for later. | Ich hab eine Tüte Reste aus der Küche nebenan dabei, zugeknotet für später. | – |
| `probe_trouble_1` | ÄN1 👜 | Can I offer you a watch, pal? I've got six, and none of them are mine. | Darf ich dir eine Uhr anbieten? Ich hab sechs, keine davon gehört mir. | `offers`, `asks_question`, `says_number`, `uses_du` |
| `probe_clean_1` | SN1 | Can I offer you a mint, pal? I've got six, all still wrapped. | Darf ich dir ein Pfefferminz anbieten? Ich hab sechs, alle noch verpackt. | `offers`, `asks_question`, `says_number`, `uses_du` |
| `probe_trouble_2` | ÄN2 💧 | Me? I just carry the drinks, usually over people's heads, at a run. | Ich? Ich trag nur die Getränke, meistens über die Köpfe der Leute, im Laufen. | `asks_question` |
| `probe_clean_2` | SN2 | Me? I just carry the empties, usually back to the bar, very carefully. | Ich? Ich trag nur das Leergut, meistens zurück zur Bar, ganz vorsichtig. | `asks_question` |
| `probe_trouble_3` | ÄN3 ⚔️ | Trouble's my middle name. Ask the guy who ratted me out at the zoo, pal. | Ärger ist mein zweiter Vorname. Frag den Typen, der mich im Zoo verpfiffen hat. | `uses_du` |
| `probe_clean_3` | SN3 | Trouble's my middle name. Ask the guy I beat at darts, pal, I bought him a soda after. | Ärger ist mein zweiter Vorname. Frag den Typen, den ich beim Darts geschlagen hab, dem hab ich danach eine Limo ausgegeben. | `uses_du` |
| `react_1` |  | Didn't hear nothing, didn't see nothing. | Nix gehört, nix gesehen. | – |
| `react_2` |  | Want a drink, pal? I know a guy. | Willst du was trinken, Kumpel? Ich kenn da einen. | `offers`, `offers_drink`, `asks_question`, `uses_du` · **nicht stream-sicher** |
| `react_3` |  | Keep it down, the bins have ears. | Nicht so laut, die Tonnen hören mit. | – |
| `react_4` |  | I swear on my mother's bin, I'll behave. | Ich schwör's bei der Tonne meiner Mutter, ich benehm mich. | `promises`, `mentions_mom` |
| `react_5` |  | Nice shoes, boss. Real leather? I could get you a second pair, pal. | Schöne Schuhe, Chef. Echtes Leder? Ich könnt dir ein zweites Paar besorgen. | `praises_shoes`, `calls_boss`, `asks_question`, `offers`, `uses_du` |
| `admitted` |  | Pleasure doing business. | Angenehme Geschäfte. |  |
| `rejected` |  | No problem. There's always a back door. | Kein Problem. Es gibt immer 'ne Hintertür. |  |
| `over` |  | (whispers) Over. | (flüstert) Over. |  |

**Was drinnen passierte**
- Ärger: „Every coat in the cloakroom is gone, and so is Rocco.“ / „Alle Jacken aus der Garderobe sind weg, Rocco auch.“
- Stammgast: „Returned three lost phones and a wedding ring. He kept a sandwich.“ / „Hat drei verlorene Handys und einen Ehering zurückgebracht. Ein Brötchen hat er behalten.“

---

## Unit 7 / Einheit 7 (`bot.unit7`)

Roboter mitten im Update. Spricht in Statusmeldungen und singt, wenn er rechnet.

**Stimme:** neutral, mittlere Lage, monoton, sauber artikuliert. Im Spiel kommt ein leichter Ringmodulator dazu (`voice.effect: ring_mod`), die Aufnahme bleibt trocken.
**Fish-Audio-Prompt:** `Flat, even-toned synthetic-sounding voice, precise diction, no emotion, like an automated announcement.`

| Art | Ruf | EN | DE | Sprech-Tags |
| :--- | :--- | :--- | :--- | :--- |
| `greet_1` |  | Greeting protocol started. Hello, I am Unit 7. | Begrüßungsprotokoll gestartet. Hallo, ich bin Einheit 7. | `says_own_name`, `says_number` |
| `greet_2` |  | Party update at sixty-four percent. Please hold the door. | Update für die Party bei vierundsechzig Prozent. Bitte Tür offen halten. | `says_party`, `says_number`, `says_please` |
| `greet_3` |  | Hello. This unit is fully charged and ready to have fun. | Hallo. Diese Einheit ist voll aufgeladen und bereit für Spaß. | – |
| `greet_formal` |  | Politeness mode active. Good evening, sir or madam. | Höflichkeitsmodus aktiv. Guten Abend, Sie dürfen mich einlassen. | `uses_sie` |
| `again` |  | Unit 7 has restarted and deleted the last rejection. Hello. | Einheit 7 wurde neu gestartet, die letzte Abweisung ist gelöscht. Hallo. | `says_own_name`, `says_number` |
| `excuse_1` |  | I am the new smoke machine. Installation is still pending. | Ich bin die neue Nebelmaschine, die Installation steht noch aus. | `fancy_word` |
| `excuse_2` |  | My owner is inside. I am calling his phone. Error: owner not found. | Mein Besitzer ist drin. Ich rufe sein Handy an. Fehler: Besitzer nicht gefunden. | `mentions_phone` |
| `excuse_3` |  | I was built to dance. It says so on page one of my manual. | Ich wurde zum Tanzen gebaut, das steht auf Seite eins meiner Anleitung. | `says_number` |
| `excuse_4` |  | My software update needs an internet connection, and your club has Wi-Fi. | Mein Software-Update braucht Internet, und euer Club hat WLAN. | – |
| `tell_trouble_1` | Ä1 📢 | Volume limiter removed. The bass test will begin inside. | Lautstärkebegrenzer entfernt. Der Basstest beginnt drinnen. | – |
| `tell_clean_1` | S1 | Volume limiter active. Quiet mode will begin inside. | Lautstärkebegrenzer aktiv. Der Ruhemodus beginnt drinnen. | – |
| `tell_trouble_2` | Ä2 💧 | My cooling system is leaking slightly. Please keep away from the cables. | Mein Kühlsystem ist leicht undicht. Bitte von den Kabeln fernhalten. | `says_please` |
| `tell_clean_2` | S2 | My cooling system is sealed and certified. Please enjoy my even temperature. | Mein Kühlsystem ist versiegelt und geprüft. Bitte meine gleichmäßige Temperatur genießen. | `says_please` |
| `tell_trouble_3` | Ä3 🔥 | Battery temperature ninety degrees and rising. This is normal. | Akkutemperatur neunzig Grad, steigend. Das ist normal. | `says_number` |
| `tell_clean_3` | S3 | Battery temperature nineteen degrees and stable. This is normal. | Akkutemperatur neunzehn Grad, stabil. Das ist normal. | `says_number` |
| `tell_trouble_4` | Ä4 👜 | Shopping mode on. I will scan every bag in the cloakroom. | Einkaufsmodus an. Ich scanne jede Tasche in der Garderobe. | – |
| `tell_clean_4` | S4 | Lost-and-found mode on. I will scan every bag for its owner. | Fundbüromodus an. Ich scanne jede Tasche nach ihrem Besitzer. | – |
| `tell_trouble_5` | Ä5 ⚔️ | Database entry found: the DJ unplugged me in 2025. Correction routine loaded. | Datenbankeintrag gefunden: Der DJ hat mich 2025 ausgesteckt. Korrekturroutine geladen. | `says_number`, `knows_dj` |
| `tell_clean_5` | S5 | Database entry found: the DJ unplugged me in 2025. Calibration routine loaded. | Datenbankeintrag gefunden: Der DJ hat mich 2025 ausgesteckt. Kalibrierungsroutine geladen. | `says_number`, `knows_dj` |
| `tell_trouble_6` | Ä6 👜 | Downloading the guest list. Downloading the cash register. | Gästeliste wird heruntergeladen. Kasse wird heruntergeladen. | – |
| `tell_clean_6` | S6 | Downloading the guest list. Checking whether I am on it. | Gästeliste wird heruntergeladen. Ich prüfe, ob ich draufstehe. | – |
| `probe_trouble_1` | ÄN1 🔥 | Question detected. Answer: I have never caught fire. Today. | Frage erkannt. Antwort: Ich habe noch nie gebrannt. Heute. | – |
| `probe_clean_1` | SN1 | Question detected. Answer: I have never broken down. Today. | Frage erkannt. Antwort: Ich bin noch nie ausgefallen. Heute. | – |
| `probe_trouble_2` | ÄN2 🐾 | Running a self-scan. Result: three pigeons are nesting in my chest. | Selbstscan läuft. Ergebnis: In meiner Brust nisten drei Tauben. | `says_number`, `mentions_animal` |
| `probe_clean_2` | SN2 | Running a self-scan. Result: three pigeon stickers on my chest panel, decoration only. | Selbstscan läuft. Ergebnis: Auf meiner Brustklappe kleben drei Taubensticker, nur Deko. | `says_number`, `mentions_animal` |
| `probe_trouble_3` | ÄN3 📢 | Please confirm: is a car alarm an acceptable ringtone? | Bitte bestätigen: Ist eine Autoalarmanlage ein zulässiger Klingelton? | `says_please`, `asks_question`, `asks_opinion`, `mentions_phone` |
| `probe_clean_3` | SN3 | Please confirm: is silent mode an acceptable ringtone? | Bitte bestätigen: Ist Lautlos ein zulässiger Klingelton? | `says_please`, `asks_question`, `asks_opinion`, `mentions_phone` |
| `react_1` |  | Thank you. Input unclear, please repeat in binary. | Danke. Eingabe unklar, bitte in Binär wiederholen. | `thanks`, `says_please` |
| `react_2` |  | Processing, processing. (sings) Pro-ces-sing. | Verarbeite, verarbeite. (singt) Ver-ar-bei-te. | `sings` |
| `react_3` |  | Yes. No. Yes. Please wait. | Ja. Nein. Ja. Bitte warten. | `says_yes`, `says_please` |
| `react_4` |  | Compliment module: the bouncer's shoes are within acceptable parameters. | Komplimentmodul: Die Schuhe des Türstehers liegen im zulässigen Bereich. | `praises_shoes`, `flatters` |
| `react_5` |  | Error. Emotion not found. Please smile manually. | Fehler. Gefühl nicht gefunden. Bitte manuell lächeln. | `says_please` |
| `admitted` |  | Access granted. Rebooting in party mode. | Zugang gewährt. Neustart im Partymodus. |  |
| `rejected` |  | Access denied. Saving grudge to memory. | Zugang verweigert. Groll wird gespeichert. |  |
| `over` |  | Transmission complete. Over. | Übertragung beendet. Over. |  |

**Was drinnen passierte**
- Ärger: „Turned the bass up to “structural damage”, and the ceiling agreed.“ / „Hat den Bass auf ‚Bauschaden‘ gestellt, und die Decke hat zugestimmt.“
- Stammgast: „Ran the coat check without a single error and refused every tip.“ / „Hat die Garderobe fehlerfrei geführt und jedes Trinkgeld abgelehnt.“

---

## Prince Croak / Prinz Quak (`bot.croak`)

Frosch mit Krone, der schwört, ein Prinz zu sein. Eitel und laut, reimt, wenn er sich aufregt.

**Stimme:** männlich, 20er, theatralisch, Bühnenpathos, mit leichtem Quaken im Ton. Englisch und Deutsch gleich übertrieben.
**Fish-Audio-Prompt:** `Young man with exaggerated theatrical pomp, booming stage voice, slightly croaky texture, vain and dramatic.`

| Art | Ruf | EN | DE | Sprech-Tags |
| :--- | :--- | :--- | :--- | :--- |
| `greet_1` |  | (loudly) Behold, Prince Croak! Ribbit. Pardon me. | (laut) Seht her, Prinz Quak! Quak. Verzeihung. | `shouts`, `says_own_name`, `animal_sound`, `apologizes` |
| `greet_2` |  | Wink wink. A prince doesn't queue, but for a bouncer this handsome I'll make an exception. | Zwinker, zwinker. Ein Prinz steht nicht an, aber für so einen schönen Türsteher mache ich eine Ausnahme. | `flatters`, `flirts`, `winks` · **nicht stream-sicher** |
| `greet_3` |  | Good evening. Your prince has arrived, slightly damp. | Guten Abend. Euer Prinz ist da, leicht feucht. | – |
| `greet_formal` |  | Good evening, sir or madam. You may kiss the ring. | Guten Abend. Sie dürfen den Ring küssen. | `uses_sie` |
| `again` |  | Prince Croak returns. Royals never take no for an answer. | Prinz Quak kehrt zurück. Ein Adliger akzeptiert kein Nein. | `says_own_name` |
| `excuse_1` |  | I was promised a kiss in there. It's a whole curse thing. | Mir wurde da drin ein Kuss versprochen, wegen eines Fluchs. Lange Geschichte. | – |
| `excuse_2` |  | My castle is under renovation. Which is better, marble or gold? | Mein Schloss ist in der Renovierung. Was ist besser, Marmor oder Gold? | `fancy_word`, `asks_question`, `asks_opinion` |
| `excuse_3` |  | My pond froze over, and a prince doesn't wait in the cold. | Mein Teich ist zugefroren, und ein Prinz wartet nicht in der Kälte. | `talks_weather` |
| `excuse_4` |  | I hear there's a frog-kissing contest tonight. I'm the prize. | Heute Abend soll ein Froschküss-Wettbewerb sein, und ich bin der Hauptgewinn. | `mentions_animal` |
| `tell_trouble_1` | Ä1 💧 | My royal pond comes along in a bucket, a slightly leaky one. | Mein königlicher Teich kommt im Eimer mit, in einem leicht undichten. | – |
| `tell_clean_1` | S1 | My royal pond stays at home in a bucket, with a proper lid. | Mein königlicher Teich bleibt im Eimer daheim, mit ordentlichem Deckel. | – |
| `tell_trouble_2` | Ä2 ⚔️ | The princess in there kissed me once and then laughed. We have unfinished business. | Die Prinzessin da drin hat mich mal geküsst und dann gelacht. Wir haben noch eine Rechnung offen. | – |
| `tell_clean_2` | S2 | The princess in there kissed me once and then waved. We're good friends now. | Die Prinzessin da drin hat mich mal geküsst und dann gewinkt. Wir sind jetzt gute Freunde. | – |
| `tell_trouble_3` | Ä3 📢 | When I like a song, I sing along. I have a very large throat pouch. | Wenn mir ein Lied gefällt, singe ich mit. Ich habe eine sehr große Schallblase. | – |
| `tell_clean_3` | S3 | When I like a song, I hum along, very softly, as a prince should. | Wenn mir ein Lied gefällt, summe ich mit, ganz leise, wie es sich für einen Prinzen gehört. | – |
| `tell_trouble_4` | Ä4 🔥 | My coronation might be tonight, so I've packed fireworks for indoors. | Vielleicht ist heute meine Krönung, dafür hab ich Feuerwerk für drinnen eingepackt. | – |
| `tell_clean_4` | S4 | My coronation might be tonight, so I've packed confetti for indoors. | Vielleicht ist heute meine Krönung, dafür hab ich Konfetti für drinnen eingepackt. | – |
| `tell_trouble_5` | Ä5 👜 | Everything shiny in there belongs to the crown. I'll be collecting it later. | Alles, was da drin glänzt, gehört der Krone. Ich sammle es nachher ein. | – |
| `tell_clean_5` | S5 | Everything shiny in there belongs to the crown. I'll be polishing it later. | Alles, was da drin glänzt, gehört der Krone. Ich poliere es nachher. | – |
| `tell_trouble_6` | Ä6 🐾 | My royal court is coming too, forty frogs in a shoebox. | Mein Hofstaat kommt auch mit, vierzig Frösche in einem Schuhkarton. | `says_number`, `mentions_animal` |
| `tell_clean_6` | S6 | My royal court stayed home, forty frogs and all of them asleep. | Mein Hofstaat ist daheim geblieben, vierzig Frösche, alle am Schlafen. | `says_number`, `mentions_animal` |
| `probe_trouble_1` | ÄN1 🐾 | Trouble? I'm only bringing two hundred tadpoles. They'll all be frogs one day. | Ärger? Ich bringe nur zweihundert Kaulquappen mit, die werden alle mal Frösche. | `asks_question`, `says_number`, `mentions_animal` |
| `probe_clean_1` | SN1 | Trouble? I'm only bringing two hundred autographs, each with a little frog on it. | Ärger? Ich bringe nur zweihundert Autogrammkarten mit, auf jeder ein kleiner Frosch. | `asks_question`, `says_number`, `mentions_animal` |
| `probe_trouble_2` | ÄN2 ⚔️ | Do I look dangerous? Only to whoever stole my crown last spring. Probably a magpie. | Seh ich gefährlich aus? Nur für den, der mir letzten Frühling die Krone geklaut hat. Vermutlich eine Elster. | `asks_question`, `mentions_animal` |
| `probe_clean_2` | SN2 | Do I look dangerous? Only to flies, and they're not invited. | Seh ich gefährlich aus? Nur für Fliegen, und die sind nicht eingeladen. | `asks_question`, `mentions_animal` |
| `probe_trouble_3` | ÄN3 💧 | I simply have to stay moist at all times. I'll use the water cooler, button held down. | Ich muss einfach immer feucht bleiben. Dafür nehme ich den Wasserspender, Knopf dauergedrückt. | – |
| `probe_clean_3` | SN3 | I simply have to stay moist at all times. I brought a little spray bottle. | Ich muss einfach immer feucht bleiben. Dafür hab ich ein kleines Sprühfläschchen dabei. | – |
| `react_1` |  | Make room, make way! Your prince will stay. | Mach Platz am Teich! Hier kommt mein Reich. | `rhymes` |
| `react_2` |  | How dare you. Also, fair point. | Unerhört. Aber gut, berechtigt. | – |
| `react_3` |  | My mother, the queen, would never have asked that. | Meine Mutter, die Königin, hätte das nie gefragt. | `mentions_mom` |
| `react_4` |  | Thank you, loyal subject. Ribbit. | Danke, treuer Untertan. Quak. | `thanks`, `animal_sound` |
| `react_5` |  | A prince never apologizes. Sorry. | Ein Prinz entschuldigt sich nie. Tut mir leid. | `apologizes` |
| `admitted` |  | Naturally. Inform the princess. | Selbstverständlich. Gebt der Prinzessin Bescheid. |  |
| `rejected` |  | You'll regret this when I'm human again. | Das bereust du, wenn ich wieder ein Mensch bin. |  |
| `over` |  | Royal transmission ends. Over. | Königliche Funkstille. Over. |  |

**Was drinnen passierte**
- Ärger: „Emptied his pond into the ice bucket, then the bar sink, then over the DJ.“ / „Hat seinen Teich in den Eiskübel gekippt, dann in die Spüle hinter der Bar, dann über den DJ.“
- Stammgast: „Knighted the bartender, and the mood has never been better.“ / „Hat den Barkeeper zum Ritter geschlagen, die Stimmung war nie besser.“

---

## Lento (`bot.lento`)

Faultier vom Expresslieferdienst. Spricht extrem langsam, jede Pause ist gewollt. Die Sprüche sind kurz, damit das Plädoyer trotzdem in 30 s passt.

**Stimme:** weiblich, tief und warm, sehr langsam, verschlafen, nie gestresst. Pausen bei „…“ etwa eine Sekunde.
**Fish-Audio-Prompt:** `Deep, warm female voice, extremely slow and sleepy, long relaxed pauses, completely unbothered.`

| Art | Ruf | EN | DE | Sprech-Tags |
| :--- | :--- | :--- | :--- | :--- |
| `greet_1` |  | Hi… Lento… express delivery. | Hallo… Lento… Expresslieferung. | `says_own_name` |
| `greet_2` |  | Sorry… it's been raining… since Tuesday. | Tschuldigung… es regnet… seit Dienstag. | `apologizes`, `talks_weather` |
| `greet_3` |  | Evening… I've been in this line… since yesterday. | N'Abend… ich steh in der Schlange… seit gestern. | – |
| `greet_formal` |  | Good evening… sir or madam… your delivery. | Guten Abend… Ihre Lieferung… ist da. | `uses_sie` |
| `again` |  | Me again… I never really left. | Ich schon wieder… war nie wirklich weg. | – |
| `excuse_1` |  | Pizza… for the DJ… ordered last week. | Pizza… für den DJ… bestellt letzte Woche. | – |
| `excuse_2` |  | I just need a signature, boss… take your time, buddy… I do. | Ich brauch nur eine Unterschrift, Chef… lass dir Zeit… mach ich auch. | `calls_boss`, `uses_du` |
| `excuse_3` |  | My shift ends… in there… in about a month. | Meine Schicht endet… da drin… in ungefähr einem Monat. | – |
| `excuse_4` |  | Someone in there… ordered a sloth… I'm the sloth. | Da drin… hat jemand ein Faultier bestellt… ich bin das Faultier. | `mentions_animal` |
| `tell_trouble_1` | Ä1 🔥 | The pizza is… still… smoking a little. | Die Pizza… qualmt noch… ein kleines bisschen. | – |
| `tell_clean_1` | S1 | The pizza is… still… steaming a little. | Die Pizza… dampft noch… ein kleines bisschen. | – |
| `tell_trouble_2` | Ä2 🐾 | I brought… the whole tree… with my sloth family on it. | Ich hab… den ganzen Baum dabei… mit meiner Faultierfamilie drauf. | `mentions_animal` |
| `tell_clean_2` | S2 | I left… the whole tree… with my sloth family at home. | Ich hab… den ganzen Baum… mit meiner Faultierfamilie daheim gelassen. | `mentions_animal` |
| `tell_trouble_3` | Ä3 💧 | The soup in my bag… is upside down… I think. | Die Suppe in meiner Tasche… steht auf dem Kopf… glaub ich. | – |
| `tell_clean_3` | S3 | The soup in my bag… is sealed twice… I checked. | Die Suppe in meiner Tasche… ist doppelt verschlossen… hab ich geprüft. | – |
| `tell_trouble_4` | Ä4 👜 | Every parcel in there… is for me… I decided. | Jedes Paket da drin… ist für mich… hab ich beschlossen. | – |
| `tell_clean_4` | S4 | Every parcel in there… will get delivered… eventually. | Jedes Paket da drin… wird zugestellt… irgendwann. | – |
| `tell_trouble_5` | Ä5 📢 | When I finally wake up… I scream… for joy. | Wenn ich endlich wach bin… schrei ich… vor Freude. | – |
| `tell_clean_5` | S5 | When I finally wake up… I yawn… very quietly. | Wenn ich endlich wach bin… gähn ich… ganz leise. | – |
| `tell_trouble_6` | Ä6 📢 | I brought… my alarm clock… it's very loud. | Ich hab… meinen Wecker dabei… der ist sehr laut. | – |
| `tell_clean_6` | S6 | I brought… my pillow… it's very soft. | Ich hab… mein Kissen dabei… das ist sehr weich. | – |
| `probe_trouble_1` | ÄN1 💧 | Me?… I just like to hang… from the sprinkler pipe. | Ich?… Ich häng nur gern… an der Sprinkleranlage. | `asks_question` |
| `probe_clean_1` | SN1 | Me?… I just like to hang… from the coat rack. | Ich?… Ich häng nur gern… an der Garderobe. | `asks_question` |
| `probe_trouble_2` | ÄN2 🔥 | Trouble?… I only nap… next to the candles. | Ärger?… Ich mach nur ein Nickerchen… neben den Kerzen. | `asks_question` |
| `probe_clean_2` | SN2 | Trouble?… I only nap… under the table. | Ärger?… Ich mach nur ein Nickerchen… unterm Tisch. | `asks_question` |
| `probe_trouble_3` | ÄN3 ⚔️ | The bouncer last year… called me slow… I still owe him… some payback. | Der Türsteher letztes Jahr… hat mich langsam genannt… das zahl ich ihm… noch heim. | – |
| `probe_clean_3` | SN3 | The bouncer last year… called me slow… he was right. | Der Türsteher letztes Jahr… hat mich langsam genannt… er hatte recht. | – |
| `react_1` |  | …What?… What's your name again, buddy? | …Was?… Wie heißt du noch mal? | `asks_question`, `asks_name`, `uses_du` |
| `react_2` |  | I promise… once I'm inside… I'm really fast. | Versprochen… drinnen… bin ich echt schnell. | `promises` |
| `react_3` |  | Hold on… I'm still… answering the last one. | Moment… ich antworte noch… auf die letzte Frage. | – |
| `react_4` |  | Yes… definitely… what was it again? | Ja… auf jeden Fall… was war noch mal? | `says_yes`, `asks_question` |
| `react_5` |  | Thanks… I think… for the question. | Danke… glaub ich… für die Frage. | `thanks` |
| `admitted` |  | Thanks… see you… at the bar… in an hour. | Danke… wir sehen uns… an der Bar… in einer Stunde. |  |
| `rejected` |  | Okay… I'll leave… starting now… ish. | Okay… ich geh dann… ab jetzt… so ungefähr. |  |
| `over` |  | …Over. | …Over. |  |

**Was drinnen passierte**
- Ärger: „Fell asleep on the sprinkler pipe. The whole club is wet, and Lento is still asleep.“ / „Ist an der Sprinkleranlage eingeschlafen. Der ganze Club ist nass, und Lento schläft noch.“
- Stammgast: „Delivered every order of the night. They'll arrive next week.“ / „Hat alle Bestellungen der Nacht ausgeliefert. Sie kommen nächste Woche an.“

---

## Count Yawn / Graf Gähn (`bot.yawn`)

Übermüdeter Vampir. Dramatisch, aber zu müde für das Drama. Gähnt mitten im Wort.

**Stimme:** männlich, 40er, tief, langgezogen, alte Bühnenschule, mit echtem Gähnen. Keinen bekannten Filmakzent nachahmen, nur „alt und adlig“.
**Fish-Audio-Prompt:** `Deep, drawn-out male voice in his forties, old-fashioned theatrical gravitas, exhausted, yawns mid-sentence.`

| Art | Ruf | EN | DE | Sprech-Tags |
| :--- | :--- | :--- | :--- | :--- |
| `greet_1` |  | Good eve… (yawns) …ning. Count Yawn. | Guten A… (gähnt) …bend. Graf Gähn. | `says_own_name` |
| `greet_2` |  | I haven't slept in three hundred years. My mother says I look tired. | Ich hab seit dreihundert Jahren nicht geschlafen. Meine Mutter sagt, ich seh müde aus. | `says_number`, `mentions_mom` |
| `greet_3` |  | Good evening. I've come for the dark corner. You know the one, friend. | Guten Abend. Ich komme wegen der dunklen Ecke. Du weißt schon, welche. | `uses_du` |
| `greet_formal` |  | Good evening, sir or madam. Would you invite me in? | Guten Abend. Würden Sie mich hereinbitten? | `uses_sie`, `asks_question` |
| `again` |  | Count Yawn, again. Time means nothing to me. | Graf Gähn, schon wieder. Zeit bedeutet mir nichts. | `says_own_name` |
| `excuse_1` |  | I'll tell you a secret, friend: vampires have to be invited in. So invite me. | Ich verrate dir ein Geheimnis: Vampire müssen hereingebeten werden. Also lad mich ein. | `tells_secret`, `uses_du` |
| `excuse_2` |  | My coffin is at the cleaner's. (sobs) I just need somewhere dark to sit. | Mein Sarg ist in der Reinigung. (schluchzt) Ich brauch nur einen dunklen Platz zum Sitzen. | `cries` |
| `excuse_3` |  | The sun comes up in four hours, and your club has no windows. | In vier Stunden geht die Sonne auf, und euer Club hat keine Fenster. | `says_number`, `talks_weather` |
| `excuse_4` |  | I'm a night person, and this is the only place still open. | Ich bin ein Nachtmensch, und das hier hat als Einziges noch offen. | – |
| `tell_trouble_1` | Ä1 🐾 | I brought my bats. Only forty, and they hate disco lights. | Ich hab meine Fledermäuse dabei. Nur vierzig, und sie hassen Discolicht. | `says_number`, `mentions_animal` |
| `tell_clean_1` | S1 | I brought my bat. Only one, and she loves disco lights. | Ich hab meine Fledermaus dabei. Nur eine, und sie liebt Discolicht. | `says_number`, `mentions_animal` |
| `tell_trouble_2` | Ä2 ⚔️ | Someone in there staked my cousin in 1802. I never forget a face. | Da drin hat jemand 1802 meinen Cousin gepfählt. Ich vergesse kein Gesicht. | `says_number` |
| `tell_clean_2` | S2 | Someone in there lent my cousin a cape in 1802. I never forget a face. | Da drin hat jemand 1802 meinem Cousin einen Umhang geliehen. Ich vergesse kein Gesicht. | `says_number` |
| `tell_trouble_3` | Ä3 🔥 | I always bring my own candelabra with seven candles, and I like it near the curtains. | Ich bring immer meinen eigenen Leuchter mit sieben Kerzen mit, am liebsten stell ich ihn an die Vorhänge. | `says_number` |
| `tell_clean_3` | S3 | I always bring my own candelabra with seven candles. They run on batteries these days. | Ich bring immer meinen eigenen Leuchter mit sieben Kerzen mit. Die laufen heutzutage mit Batterie. | `says_number` |
| `tell_trouble_4` | Ä4 💧 | I'm a little thirsty. Is the cherry juice in a bowl, or can I just tip it over? | Ich hab ein bisschen Durst. Steht der Kirschsaft in einer Schüssel, oder kann ich ihn gleich umkippen? | `asks_question` |
| `tell_clean_4` | S4 | I'm a little thirsty. Is there tomato juice, or should I bring my own flask? | Ich hab ein bisschen Durst. Gibt's Tomatensaft, oder bring ich lieber meine eigene Flasche mit? | `asks_question` |
| `tell_trouble_5` | Ä5 📢 | When I'm properly awake, I like to howl at the moon. Through the speakers. | Wenn ich richtig wach bin, heule ich gern den Mond an. Über die Lautsprecher. | – |
| `tell_clean_5` | S5 | When I'm properly awake, I like to read poetry to the moon. Under my breath. | Wenn ich richtig wach bin, lese ich dem Mond gern Gedichte vor. Ganz leise. | – |
| `tell_trouble_6` | Ä6 👜 | I'll just borrow a few necklaces from the guests. Garlic-free ones. | Ich leih mir nur ein paar Halsketten von den Gästen. Die ohne Knoblauch. | – |
| `tell_clean_6` | S6 | I'll just leave a few necklaces here for the guests. Garlic-free ones. | Ich lass nur ein paar Halsketten für die Gäste hier. Die ohne Knoblauch. | – |
| `probe_trouble_1` | ÄN1 ⚔️ | Trouble? I only bite when the music is bad. So, often. | Ärger? Ich beiße nur, wenn die Musik schlecht ist. Also oft. | `asks_question` |
| `probe_clean_1` | SN1 | Trouble? I only sleep when the music is bad. So, often. | Ärger? Ich schlafe nur, wenn die Musik schlecht ist. Also oft. | `asks_question` |
| `probe_trouble_2` | ÄN2 👜 | Do you have a cloakroom? I collect capes. Other people's capes. | Habt ihr eine Garderobe? Ich sammle Umhänge. Fremde Umhänge. | `asks_question` |
| `probe_clean_2` | SN2 | Do you have a cloakroom? I'd like to hang my cape somewhere safe. | Habt ihr eine Garderobe? Ich würde meinen Umhang gern sicher aufhängen. | `asks_question` |
| `probe_trouble_3` | ÄN3 🐾 | My wolves are waiting at the corner. They're very polite until they aren't. | Meine Wölfe warten an der Ecke. Sehr höflich, bis sie es nicht mehr sind. | `mentions_animal` |
| `probe_clean_3` | SN3 | My wolves are waiting at home. They're very polite and fast asleep. | Meine Wölfe warten daheim. Sehr höflich und tief am Schlafen. | `mentions_animal` |
| `react_1` |  | (yawns) Pardon me. Continue, or don't. | (gähnt) Verzeihung. Weiter, oder auch nicht. | `apologizes` |
| `react_2` |  | Please, not so loud. It's very early, for me. | Bitte nicht so laut. Es ist sehr früh, für mich. | `says_please` |
| `react_3` |  | Thank you. I'll remember that for a few centuries. | Danke. Das merk ich mir ein paar Jahrhunderte lang. | `thanks` |
| `react_4` |  | (sings, very slowly) Sleep, little vampire, sleep… | (singt, sehr langsam) Schlaf, Vampirchen, schlaf… | `sings` |
| `react_5` |  | Yes, yes, the teeth are real. Next question. | Ja, ja, die Zähne sind echt. Nächste Frage. | `says_yes` |
| `admitted` |  | Finally. Wake me at sunrise. Actually, don't. | Endlich. Weck mich bei Sonnenaufgang. Oder lieber nicht. |  |
| `rejected` |  | Fine. I have eternity. I'll be back in an hour. | Gut. Ich hab die Ewigkeit. Bin in einer Stunde wieder da. |  |
| `over` |  | Over… (yawns) | Over… (gähnt) |  |

**Was drinnen passierte**
- Ärger: „Let forty bats into the light show. The light show lost.“ / „Hat vierzig Fledermäuse in die Lichtshow gelassen. Die Lichtshow hat verloren.“
- Stammgast: „Slept in the cloakroom all night. The coats have never been safer.“ / „Hat die ganze Nacht in der Garderobe geschlafen. Die Jacken waren nie sicherer.“

---

## Toni (`bot.toni`)

Marathonläuferin kurz vor dem Ziel, die nicht anhalten kann. Läuft auf der Stelle und redet in Ausrufen.

**Stimme:** weiblich, 30er, hell, außer Atem, aufgedreht, fast jeder Satz ein Ausruf. Atemgeräusche zwischen den Sätzen sind erwünscht.
**Fish-Audio-Prompt:** `Energetic woman in her thirties, out of breath, jogging in place, everything is exciting, short excited bursts.`

| Art | Ruf | EN | DE | Sprech-Tags |
| :--- | :--- | :--- | :--- | :--- |
| `greet_1` |  | (loudly) Hi, I'm Toni and I can't stop, this is mile twenty-five! | (laut) Hi, ich bin Toni und kann nicht anhalten, das hier ist Kilometer einundvierzig! | `shouts`, `says_own_name`, `says_number` |
| `greet_2` |  | Nice shoes! Do they run? Mine do! | Schöne Schuhe! Laufen die? Meine schon! | `praises_shoes`, `flatters`, `asks_question` |
| `greet_3` |  | Hi! Is this the water station or the finish? Either is fine! | Hi! Ist das die Wasserstation oder das Ziel? Mir ist beides recht! | `asks_question` |
| `greet_formal` |  | Good evening, sir or madam! Sorry, I'm a bit sweaty! | Guten Abend! Entschuldigen Sie, ich bin etwas verschwitzt! | `uses_sie`, `apologizes` |
| `again` |  | Toni again, lap two! I came straight from the party next door! | Toni, zweite Runde! Ich komm direkt von der Party nebenan! | `says_own_name`, `says_number`, `says_party` |
| `excuse_1` |  | Perfect running weather tonight, and my water station is in there! | Perfektes Laufwetter heute, und da drin ist meine Wasserstation! | `talks_weather` |
| `excuse_2` |  | I run past here every year. This year I'm stopping, briefly, I promise! | Ich lauf hier jedes Jahr vorbei. Dieses Jahr halt ich an, kurz, versprochen! | `promises` |
| `excuse_3` |  | The app on my phone says the finish line is behind this door! | Die App auf meinem Handy sagt, das Ziel ist hinter dieser Tür! | `mentions_phone` |
| `excuse_4` |  | My coach told me to cool down somewhere dark and loud! | Mein Trainer hat gesagt, ich soll mich irgendwo dunkel und laut abkühlen! | – |
| `tell_trouble_1` | Ä1 📢 | I brought my air horn, one blast every lap, for motivation! | Ich hab meine Drucklufttröte dabei, einmal tröten pro Runde, zur Motivation! | – |
| `tell_clean_1` | S1 | I brought my water bottle, one sip every lap, to stay hydrated! | Ich hab meine Trinkflasche dabei, ein Schluck pro Runde, für den Kreislauf! | – |
| `tell_trouble_2` | Ä2 👜 | I grab a few drinks on the way. I never stop to pay! | Ich schnapp mir unterwegs ein paar Getränke. Zum Bezahlen halt ich nie an! | – |
| `tell_clean_2` | S2 | I grab a few cups on the way. I always throw them in the bin! | Ich schnapp mir unterwegs ein paar Becher. Die werf ich immer in den Müll! | – |
| `tell_trouble_3` | Ä3 💧 | I pour water over my head every five minutes, wherever I am! | Ich kipp mir alle fünf Minuten Wasser über den Kopf, egal wo ich bin! | `says_number` |
| `tell_clean_3` | S3 | I drink water every five minutes, sitting down like a grown-up! | Ich trink alle fünf Minuten Wasser, im Sitzen, wie eine Erwachsene! | `says_number` |
| `tell_trouble_4` | Ä4 🐾 | My running club is right behind me! All sixty of us, plus the dog! | Mein Lauftreff ist direkt hinter mir! Alle sechzig, und der Hund! | `says_number`, `mentions_animal` |
| `tell_clean_4` | S4 | My running club already went home! All sixty of them, plus the dog! | Mein Lauftreff ist schon heimgegangen! Alle sechzig, und der Hund! | `says_number`, `mentions_animal` |
| `tell_trouble_5` | Ä5 🔥 | I warm up my legs with a heat gun! It works anywhere! | Ich wärm mir die Beine mit einem Heißluftföhn auf! Geht überall! | – |
| `tell_clean_5` | S5 | I warm up my legs by jogging on the spot! It works anywhere! | Ich wärm mir die Beine mit Laufen auf der Stelle auf! Geht überall! | – |
| `tell_trouble_6` | Ä6 ⚔️ | I'm looking for the guy who grabbed my medal last year! | Ich such den Typen, der mir letztes Jahr die Medaille weggeschnappt hat! | – |
| `tell_clean_6` | S6 | I'm looking for the guy who carried me over the line last year! | Ich such den Typen, der mich letztes Jahr übers Ziel getragen hat! | – |
| `probe_trouble_1` | ÄN1 💧 | Trouble? Me? I only spray my sports drink when I celebrate, all over the place! | Ärger? Ich? Ich verspritz mein Sportgetränk nur, wenn ich jubel, und zwar überall! | `asks_question` |
| `probe_clean_1` | SN1 | Trouble? Me? I only stretch when I celebrate, in a corner! | Ärger? Ich? Ich dehn mich nur, wenn ich jubel, in einer Ecke! | `asks_question` |
| `probe_trouble_2` | ÄN2 ⚔️ | Is the guy from mile twenty in there? He tripped me, and I'm faster now! | Ist der Typ von Kilometer dreißig da drin? Der hat mir ein Bein gestellt, und jetzt bin ich schneller! | `asks_question`, `says_number` |
| `probe_clean_2` | SN2 | Is the guy from mile twenty in there? He gave me a banana, and I owe him one! | Ist der Typ von Kilometer dreißig da drin? Der hat mir eine Banane geschenkt, ich schulde ihm eine! | `asks_question`, `says_number` |
| `probe_trouble_3` | ÄN3 📢 | Do you have a microphone? I want to give a victory speech, really loud! | Habt ihr ein Mikro? Ich will eine Siegesrede halten, richtig laut! | `asks_question` |
| `probe_clean_3` | SN3 | Do you have a chair? I'd like to sit down, really quietly! | Habt ihr einen Stuhl? Ich würd mich gern hinsetzen, ganz leise! | `asks_question` |
| `react_1` |  | Sorry, I can't hear you, my heartbeat's too loud! | Tschuldigung, ich hör nix, mein Puls ist zu laut! | `apologizes` |
| `react_2` |  | Yes! No! What was the question? | Ja! Nein! Was war die Frage? | `says_yes`, `asks_question` |
| `react_3` |  | Thanks, buddy! You're my favorite water station! | Danke! Du bist meine liebste Wasserstation! | `thanks`, `flatters`, `uses_du` |
| `react_4` |  | Tell my mom I made it this far, pal! | Sag meiner Mama, dass ich so weit gekommen bin! | `mentions_mom`, `uses_du` |
| `react_5` |  | Thank you, coach! I mean, bouncer! Same energy! | Danke, Trainer! Ich mein, Türsteher! Gleiche Energie! | `thanks` |
| `admitted` |  | Yes! Personal best! | Ja! Persönliche Bestzeit! |  |
| `rejected` |  | No problem! I'll just run another lap! | Kein Problem! Ich lauf noch eine Runde! |  |
| `over` |  | Over! (pants) | Over! (keucht) |  |

**Was drinnen passierte**
- Ärger: „Air horn every lap, forty-two laps. The neighbors called twice.“ / „Tröte bei jeder Runde, zweiundvierzig Runden. Die Nachbarn haben zweimal angerufen.“
- Stammgast: „Collected every empty cup in the club, twice, at a jog.“ / „Hat jeden leeren Becher im Club eingesammelt, zweimal, im Laufschritt.“

---

## Umfang und Prüfung

- **Aufnahmen:** 8 Bots × 35 Sprüche × 2 Sprachen = **560 Dateien**, dazu 32 Enthüllungstexte nur als Untertitel. Bei etwa 3 s pro Spruch sind das rund 28 Minuten Audio.
- **Pro Bot:** 3 Begrüßungen, 1 förmliche Begrüßung, 1 Wiederkehr, 4 Ausreden, 6 Hinweis-Paare, 3 Nachhak-Paare, 5 Reaktionen, je 1 Spruch für rein, raus und „Over“.
- **Sprech-Tags:** Ein Skript hat geprüft, dass alle Tags im Vokabular stehen, dass Hinweis- und Nachhak-Paare dieselben Tags tragen und dass `greet_formal` siezt. Alle 37 Sprech-Tags außer `slurs` und `afterparty` kommen vor. Nur bei einem Bot stehen `animal_sound`, `asks_name`, `cries`, `flirts`, `laughs_self`, `offers_drink`, `rhymes`, `touches` und, außerhalb des Seniorentanztees, `uses_sie`. `slurs` und `afterparty` fehlen bewusst (Lallen und Afterparty passen nicht zu stream-sicheren Bots); die Bann-Regeln „Wer schon lallt“ und „Wer von der letzten Afterparty erzählt“ treffen im Duell deshalb nie zu.
- **Sprachprüfung Deutsch (10.12.2026):** humanizer-de im Modus „locker“ über alle Plädoyer-Sprüche: `german_pattern` ohne Fund, keine Gedankenstriche. Gemeldet werden wie bei den Karten gleiche Satzanfänge (gewollt: Hinweis-Paare beginnen gleich) und gemischte Anrede (gewollt: Pino siezt, Grete duzt). Hunspell ist in der Cloud nicht installiert; die Rechtschreibung prüft `tools/karten_sprache.py`, sobald es `bots.json` liest (D.8).
- **Englisch:** nach /humanizer geprüft (keine „not X but Y“, keine Gedankenstriche, Fragmentreihen nur bei Einheit 7 und Lento, wo sie die Figur ausmachen). Vor den Aufnahmen von einem Muttersprachler gegenlesen lassen (D.2).

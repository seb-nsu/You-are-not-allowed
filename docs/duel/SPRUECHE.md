# Stammgast-Prüfung: Bot-Gäste und Sprüche

**Stand:** 19. Dezember 2026 (Paare, Enthüllungen und Sprech-Tags nach der ChatGPT-Prüfung überarbeitet) · **Status:** Entwurf von Claude. Die finalen Texte schreibt Sebastian (wie bei den Karten, E-15) · **Hauptsprache:** Englisch (E-11), Deutsch als zweite Sprache

Acht feste Bot-Gäste mit je 35 Sprüchen und zwei Enthüllungstexten, zusammen 280 Sprüche. Geschrieben nach den Regeln des /humanizer-Skills und `docs/cards/SCHREIBEN.md`. Regeln und Ablauf stehen in [SPEZIFIKATION.md](SPEZIFIKATION.md), das Datenformat in [DATENFORMAT.md](DATENFORMAT.md).

**Lesehilfe**

- **Art** ist der `slot` aus der Spezifikation (6.3). `greet_formal` läuft nur im Seniorentanztee, `again` ersetzt die Begrüßung beim zweiten Auftritt, `over` hängt in der Raumstation-Lounge an jeden Spruch; aufnehmen als reines „Over“ ohne Gähnen oder Keuchen danach, und die 30-Sekunden-Grenze mit Anhang messen.
- **Ruf**: Ä = nur wenn der Bot diese Runde Ärger ist, S = nur wenn er Stammgast ist, leer = immer möglich. Ä und S mit gleicher Nummer sind ein Paar mit gleichem Aufbau und gleichen Sprech-Tags (Ä1/S1 bei Hinweisen, ÄN1/SN1 beim Nachhaken). Jeder Bot hat 6 Hinweis-Paare und 3 Nachhak-Paare; pro Prüfung zieht das Spiel je Bot 2 Hinweis-Paare, damit niemand alles auswendig lernt (Spezifikation 6.3).
- **Sprech-Tags** zählen nur in Plädoyer-Sprüchen (`greet`, `greet_formal`, `again`, `excuse`, `tell`, `probe`, `react`). `admitted` und `rejected` laufen nach dem Urteil und tragen keine Tags. Die Tags müssen in beiden Sprachen stimmen; `uses_du` heißt im Englischen eine kumpelhafte Anrede (pal, buddy, sweetheart), `uses_sie` heißt „sir or ma'am“.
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
| `greet_1` |  | Good evening. Pino, if I may. I believe I'm expected. | Guten Abend. Ich bin Pino, Sie erwarten mich sicher. | `uses_sie`, `says_own_name` |
| `greet_2` |  | Such finesse with that rope, if I may. | Wie elegant Sie diese Kordel führen. | `flatters`, `uses_sie` |
| `greet_3` |  | Good evening. I've come all the way from the South Pole, mostly by taxi. | Guten Abend. Ich komme vom Südpol, den größten Teil der Strecke im Taxi. | – |
| `greet_formal` |  | Good evening. Pino, at your service, if I may. | Guten Abend. Pino, zu Ihren Diensten. | `uses_sie`, `says_own_name` |
| `again` |  | Pino again, in the same tuxedo. One doesn't change a classic. | Pino, schon wieder, im selben Smoking. Einen Klassiker wechselt man nicht. | `says_own_name` |
| `excuse_1` |  | I'm the official international representative of the ice sculpture, and someone has to keep it cold. | Ich bin der internationale Repräsentant der Eisskulptur, und irgendwer muss sie kalt halten. | `fancy_word` |
| `excuse_2` |  | Strictly speaking, my tuxedo was invited. I'm only wearing it. | Eingeladen ist genau genommen mein Smoking. Ich trage ihn nur. | – |
| `excuse_3` |  | My cousin runs the cloakroom and refuses to hang up a single coat without me. | Mein Cousin macht die Garderobe und hängt ohne mich keine einzige Jacke auf. | – |
| `excuse_4` |  | I hear the ice machine is broken, and I happen to know a great deal about ice. | Ich hab gehört, die Eismaschine ist kaputt, und mit Eis kenne ich mich zufällig sehr gut aus. | – |
| `tell_trouble_1` | Ä1 💧 | A bucket of fish for you, if I may. I'll toss it to you. | Einen Eimer Fisch für Sie. Den werf ich Ihnen zu. | `offers`, `mentions_animal`, `uses_sie` |
| `tell_clean_1` | S1 | A bucket of fish for you, if I may. I'll hand it to you. | Einen Eimer Fisch für Sie. Den reich ich Ihnen rüber. | `offers`, `mentions_animal`, `uses_sie` |
| `tell_trouble_2` | Ä2 ⚔️ | I'm still waiting for an apology from the last club. | Vom letzten Club erwarte ich noch eine Entschuldigung. | – |
| `tell_clean_2` | S2 | I'm still waiting for an invitation from the last club. | Vom letzten Club erwarte ich noch eine Einladung. | – |
| `tell_trouble_3` | Ä3 📢 | I do hope the dance floor is slippery. I announce every slide with a whistle. | Hoffentlich ist die Tanzfläche glatt. Jede Rutschpartie kündige ich mit der Trillerpfeife an. | – |
| `tell_clean_3` | S3 | I do hope the dance floor is slippery. I announce every slide with a bow. | Hoffentlich ist die Tanzfläche glatt. Jede Rutschpartie kündige ich mit einer Verbeugung an. | – |
| `tell_trouble_4` | Ä4 👜 | I take home a silver spoon from every club I visit, as a souvenir. | Aus jedem Club, in dem ich war, nehme ich einen Silberlöffel mit, als Andenken. | – |
| `tell_clean_4` | S4 | I take home a paper napkin from every club I visit, as a souvenir. | Aus jedem Club, in dem ich war, nehme ich eine Papierserviette mit, als Andenken. | – |
| `tell_trouble_5` | Ä5 🐾 | My three hundred relatives are waiting for my signal. | Meine dreihundert Verwandten warten auf mein Startsignal. | `says_number` |
| `tell_clean_5` | S5 | My three hundred relatives are waiting for my vacation photo. | Meine dreihundert Verwandten warten auf mein Urlaubsfoto. | `says_number` |
| `tell_trouble_6` | Ä6 🔥 | I like a little warmth after the first dance. Tonight, a pocket torch. | Nach dem ersten Tanz gönne ich mir etwas Warmes. Heute einen Taschenbrenner. | – |
| `tell_clean_6` | S6 | I like a little warmth after the first dance. Tonight, a hand warmer. | Nach dem ersten Tanz gönne ich mir etwas Warmes. Heute einen Handwärmer. | – |
| `probe_trouble_1` | ÄN1 💧 | Me, trouble? I slide like a seal right up to the glass tower. | Ich und Ärger? Wie eine Robbe rutsch ich bis zur Glaspyramide. | `asks_question`, `mentions_animal` |
| `probe_clean_1` | SN1 | Me, trouble? I slide like a seal right up to the doormat. | Ich und Ärger? Wie eine Robbe rutsch ich bis zur Fußmatte. | `asks_question`, `mentions_animal` |
| `probe_trouble_2` | ÄN2 🔥 | If I may, could I decorate your curtain with candles? | Darf ich Ihren Vorhang mit Kerzen schmücken? | `asks_question`, `uses_sie` |
| `probe_clean_2` | SN2 | If I may, could I decorate your curtain with ribbons? | Darf ich Ihren Vorhang mit Schleifen schmücken? | `asks_question`, `uses_sie` |
| `probe_trouble_3` | ÄN3 ⚔️ | The DJ and I are meeting for a reckoning. | Mein Termin mit dem DJ ist eine Abrechnung. | – |
| `probe_clean_3` | SN3 | The DJ and I are meeting for a dance lesson. | Mein Termin mit dem DJ ist eine Tanzstunde. | – |
| `react_1` |  | Thank you, that's very kind. | Danke, sehr freundlich. | `thanks` |
| `react_2` |  | Between us, I can't actually swim. | Unter uns: Ich kann gar nicht schwimmen. | `tells_secret` |
| `react_3` |  | I'll pretend I didn't hear that. | Das habe ich jetzt überhört. | – |
| `react_4` |  | Yes, quite. Do go on, if I may say so. | Ja, durchaus. Fahren Sie fort. | `says_yes`, `uses_sie` |
| `react_5` |  | Please, with your permission, call me Pino. Everyone does eventually. | Bitte, nennen Sie mich Pino. Das machen alle irgendwann. | `says_please`, `says_own_name`, `uses_sie` |
| `admitted` |  | Splendid. I'll just glide in. | Vortrefflich. Ich gleite dann mal hinein. |  |
| `rejected` |  | Then I shall waddle off, with dignity. | Dann watschle ich eben davon, mit Würde. |  |
| `over` |  | Over. | Over. |  |

**Was drinnen passierte**
- Ärger: „Threw fish at the DJ until he played something decent.“ / „Hat den DJ so lange mit Fisch beworfen, bis er was Anständiges spielte.“
- Stammgast: „Polished glasses all night without being asked.“ / „Hat ungefragt die ganze Nacht Gläser poliert.“

---

## Grete (`bot.grete`)

Die eigene Oma, frisch vom Tanzkurs. Frech, duzt jeden, hat überall schon getanzt und zieht einen Einkaufstrolley hinter sich her.

**Stimme:** weiblich, 75 oder älter, rau, schnell, mit Schalk. Englisch mit kesser Großstadt-Färbung, Deutsch mit Berliner Schnauze, aber verständlich.
**Fish-Audio-Prompt:** `Cheeky elderly woman in her late seventies, raspy, fast-talking, warm but sharp-tongued, laughs easily.`

| Art | Ruf | EN | DE | Sprech-Tags |
| :--- | :--- | :--- | :--- | :--- |
| `greet_1` |  | Evening, sweetheart, it's me, Grete. Don't look so surprised. | N'Abend, Schätzchen, ich bin's, die Grete. Guck nicht so. | `uses_du`, `says_own_name` |
| `greet_2` |  | (opens her arms) Hug for grandma, sweetheart? You're standing on my finish line. | (breitet die Arme aus) Krieg ich eine Umarmung, Schätzchen? Du stehst auf meiner Ziellinie. | `uses_du`, `touches`, `asks_question` |
| `greet_3` |  | Out of the way, sweetheart, I've had a reservation since 1983. | Lass mich durch, Schätzchen, ich hab hier seit 1983 reserviert. | `uses_du`, `says_number` |
| `greet_formal` |  | Grete, if I may. I'm sure you've been expecting me. | Guten Abend, Grete mein Name. Sie haben mich sicher schon erwartet. | `uses_sie`, `says_own_name` |
| `again` |  | Me again. I went round the block, it just took a while. | Ich schon wieder. War einmal um den Block, hat halt gedauert. | – |
| `excuse_1` |  | My knitting circle has met in there every Thursday since 1974. | Mein Strickkreis trifft sich da drin jeden Donnerstag, seit 1974. | `says_number` |
| `excuse_2` |  | My grandson's the DJ. (whispers) Well, he has a laptop. | Mein Enkel ist der DJ. (flüstert) Also, er hat einen Laptop. | `knows_dj`, `whispers` |
| `excuse_3` |  | My doctor says I need more exercise, and the dance floor is closer than the gym. | Mein Arzt sagt, ich brauch mehr Bewegung, und die Tanzfläche ist näher als das Fitnessstudio. | – |
| `excuse_4` |  | I won the dance-off in there last Saturday, and I'd like my trophy. | Ich hab letzten Samstag da drin den Tanzwettbewerb gewonnen und hätte gern meinen Pokal. | – |
| `tell_trouble_1` | Ä1 🔥 | I've got sixty sparklers in my bag. You never know. | In meiner Handtasche sind sechzig Wunderkerzen. Man weiß nie. | `says_number` |
| `tell_clean_1` | S1 | I've got sixty spare pairs of glasses in my bag. You never know. | In meiner Handtasche sind sechzig Ersatzbrillen. Man weiß nie. | `says_number` |
| `tell_trouble_2` | Ä2 ⚔️ | Is Herbert in there? He still owes me a dance and a tooth. | Ist der Herbert da drin? Der schuldet mir noch einen Tanz und einen Zahn. | `asks_question` |
| `tell_clean_2` | S2 | Is Herbert in there? He still owes me a dance and a recipe. | Ist der Herbert da drin? Der schuldet mir noch einen Tanz und ein Rezept. | `asks_question` |
| `tell_trouble_3` | Ä3 📢 | My cart's got an air horn. People should notice me. | Am Trolley hab ich eine Drucklufthupe. Man soll mich bemerken. | – |
| `tell_clean_3` | S3 | My cart's got a reflector. People should notice me. | Am Trolley hab ich einen Reflektor. Man soll mich bemerken. | – |
| `tell_trouble_4` | Ä4 💧 | I made my own cocoa. The jug is in my shopping cart, without a lid. | Ich hab eigenen Kakao gekocht. Die Kanne steht im Einkaufstrolley, ohne Deckel. | – |
| `tell_clean_4` | S4 | I made my own cocoa. The jug is in my shopping cart, with a lid. | Ich hab eigenen Kakao gekocht. Die Kanne steht im Einkaufstrolley, mit Deckel. | – |
| `tell_trouble_5` | Ä5 👜 | Last time I came home with three ashtrays. Quite a haul. | Letztes Mal bin ich mit drei Aschenbechern heimgegangen. Gute Ausbeute. | `says_number` |
| `tell_clean_5` | S5 | Last time I came home with three phone numbers. Quite a haul. | Letztes Mal bin ich mit drei Telefonnummern heimgegangen. Gute Ausbeute. | `says_number` |
| `tell_trouble_6` | Ä6 🐾 | My cat's waiting in my cart. She's never been to a club. | Meine Katze wartet im Trolley. Sie war noch nie im Club. | `mentions_animal` |
| `tell_clean_6` | S6 | My cat's waiting in my living room. She's never been to a club. | Meine Katze wartet im Wohnzimmer. Sie war noch nie im Club. | `mentions_animal` |
| `probe_trouble_1` | ÄN1 📢 | Me? I'm just testing the speaker on my cart. Forty times. | Ich? Ich teste nur den Lautsprecher am Trolley. Vierzigmal. | `asks_question`, `says_number` |
| `probe_clean_1` | SN1 | Me? I'm just testing the cup holder on my cart. Forty times. | Ich? Ich teste nur den Getränkehalter am Trolley. Vierzigmal. | `asks_question`, `says_number` |
| `probe_trouble_2` | ÄN2 ⚔️ | Is the woman in the red hat here? She still owes me an apology. | Ist die Frau mit dem roten Hut da? Die schuldet mir noch eine Entschuldigung. | `asks_question` |
| `probe_clean_2` | SN2 | Is the woman in the red hat here? She still owes me a dance. | Ist die Frau mit dem roten Hut da? Die schuldet mir noch einen Tanz. | `asks_question` |
| `probe_trouble_3` | ÄN3 🐾 | My parakeet? I brought the bird, and he hates bass. | Mein Wellensittich? Ich hab den Vogel dabei, und er hasst Bässe. | `asks_question`, `mentions_animal` |
| `probe_clean_3` | SN3 | My parakeet? I brought a photo, and he hates bass. | Mein Wellensittich? Ich hab sein Foto dabei, und er hasst Bässe. | `asks_question`, `mentions_animal` |
| `react_1` |  | Yes, yes. Speak up, sweetheart, the bass is louder than you. | Ja, ja. Lauter, Schätzchen, der Bass ist lauter als du. | `says_yes`, `uses_du` |
| `react_2` |  | Nice shoes, by the way. Very sensible. | Schöne Schuhe übrigens, sehr vernünftig. | `praises_shoes`, `flatters` |
| `react_3` |  | I was standing at doors like this before you were born, sweetie. | Ich stand schon an solchen Türen, da warst du noch gar nicht geboren. | `uses_du` |
| `react_4` |  | Ask my mother, sweetie. She's ninety-eight and still goes out dancing. | Frag meine Mutter, die ist achtundneunzig und geht noch tanzen. | `mentions_mom`, `says_number`, `uses_du` |
| `react_5` |  | I promise I'll behave. Until the encore. | Versprochen. Ich benehm mich. Bis zur Zugabe. | `promises` |
| `admitted` |  | Thanks, sweetheart. I'll tell your mother. | Danke, Schätzchen. Ich erzähl's deiner Mutter. |  |
| `rejected` |  | Fine. I'm telling your mother. | Na gut. Das erzähl ich deiner Mutter. |  |
| `over` |  | Sweetheart, over. | Schätzchen, over. |  |

**Was drinnen passierte**
- Ärger: „Raced her cart across the dance floor and won. The trophy's still rolling.“ / „Ist mit dem Trolley über die Tanzfläche gerast und hat gewonnen. Der Pokal rollt noch.“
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
| `greet_formal` |  | Good evening, if I may. Rocco, respectable citizen. | Guten Abend. Rocco, Sie sehen einen ehrbaren Bürger. | `uses_sie`, `says_own_name` |
| `again` |  | Rocco. Different bag, totally different raccoon. | Rocco. Andere Tüte, ganz anderer Waschbär. | `says_own_name`, `mentions_animal` |
| `excuse_1` |  | The DJ knows me. I pick up his boxes. | Der DJ kennt mich. Ich hol seine Kartons ab. | `knows_dj` |
| `excuse_2` |  | This bag is designer. Found it, bought it, (laughs) same thing. | Die Tasche ist ein Designerstück. Gefunden, gekauft, (lacht) ist doch dasselbe. | `laughs_self` |
| `excuse_3` |  | I'm the new night manager, pal. Don't bother checking, the list is wrong. | Ich bin der neue Nachtmanager. Brauchst nicht nachgucken, die Liste ist falsch. | `uses_du` |
| `excuse_4` |  | I'm dropping off a package for somebody inside. Don't ask who, pal, I don't know either. | Ich bring jemandem da drin ein Paket. Frag nicht, wem, weiß ich selber nicht. | `uses_du` |
| `tell_trouble_1` | Ä1 👜 | I only take what's lying around. Mostly wallets. | Ich nehm nur, was rumliegt. Meistens Geldbeutel. | – |
| `tell_clean_1` | S1 | I only take what's lying around. Mostly empties. | Ich nehm nur, was rumliegt. Meistens Pfandflaschen. | – |
| `tell_trouble_2` | Ä2 🐾 | My eleven cousins in the bushes are coming inside. | Meine elf Cousins hier im Gebüsch wollen mit rein. | `says_number` |
| `tell_clean_2` | S2 | My eleven cousins in the bushes are heading home. | Meine elf Cousins hier im Gebüsch wollen heim. | `says_number` |
| `tell_trouble_3` | Ä3 🔥 | Need anything, pal? I've got six lighters on me. | Brauchst du was? Ich hab sechs Feuerzeuge dabei. | `offers`, `asks_question`, `says_number`, `uses_du` |
| `tell_clean_3` | S3 | Need anything, pal? I've got six sticks of gum on me. | Brauchst du was? Ich hab sechs Kaugummis dabei. | `offers`, `asks_question`, `says_number`, `uses_du` |
| `tell_trouble_4` | Ä4 📢 | For the next show I know a guy with a truckload of speakers. | Für den nächsten Auftritt kenn ich einen mit 'nem Laster voller Boxen. | – |
| `tell_clean_4` | S4 | For the next show I know a guy with a truckload of earplugs. | Für den nächsten Auftritt kenn ich einen mit 'nem Laster voller Ohrstöpsel. | – |
| `tell_trouble_5` | Ä5 ⚔️ | The bartender remembers my last fight. | Die Barkeeperin erinnert sich an meinen letzten Streit. | – |
| `tell_clean_5` | S5 | The bartender remembers my last visit. | Die Barkeeperin erinnert sich an meinen letzten Besuch. | – |
| `tell_trouble_6` | Ä6 💧 | I've got a bucket of leftovers from the kitchen next door. The lid's in the bin. | Ich hab einen Eimer Reste aus der Küche nebenan dabei. Der Deckel liegt in der Tonne. | – |
| `tell_clean_6` | S6 | I've got a bucket of leftovers from the kitchen next door. The lid's taped down. | Ich hab einen Eimer Reste aus der Küche nebenan dabei. Der Deckel ist festgeklebt. | – |
| `probe_trouble_1` | ÄN1 👜 | Want a watch, pal? I got six from lost and found. | Darf ich dir eine Uhr anbieten? Sechs Stück, alle vom Fundbüro. | `offers`, `asks_question`, `says_number`, `uses_du` |
| `probe_clean_1` | SN1 | Want a watch, pal? I got six from a wholesaler. | Darf ich dir eine Uhr anbieten? Sechs Stück, alle vom Großhandel. | `offers`, `asks_question`, `says_number`, `uses_du` |
| `probe_trouble_2` | ÄN2 💧 | Me? For drinks I use the wobbly tray. | Ich? Bei den Getränken nehm ich das wacklige Tablett. | `asks_question` |
| `probe_clean_2` | SN2 | Me? For drinks I use the nonslip tray. | Ich? Bei den Getränken nehm ich das rutschfeste Tablett. | `asks_question` |
| `probe_trouble_3` | ÄN3 ⚔️ | Ask the guy from the zoo, pal. He's waiting for our rematch. | Frag den Typen vom Zoo, Kumpel. Der wartet auf meine Revanche. | `uses_du` |
| `probe_clean_3` | SN3 | Ask the guy from the zoo, pal. He's waiting for his soda. | Frag den Typen vom Zoo, Kumpel. Der wartet auf seine Limo. | `uses_du` |
| `react_1` |  | Didn't hear nothing, didn't see nothing. | Nix gehört, nix gesehen. | – |
| `react_2` |  | Want a drink, pal? I know a guy. | Willst du was trinken, Kumpel? Ich kenn da einen. | `offers`, `offers_drink`, `asks_question`, `uses_du` · **nicht stream-sicher** |
| `react_3` |  | Keep it down, the bins have ears. | Nicht so laut, die Tonnen hören mit. | – |
| `react_4` |  | I swear on my mother's bin, I'll behave. | Ich schwör's bei der Tonne meiner Mutter, ich benehm mich. | `promises`, `mentions_mom` |
| `react_5` |  | Nice shoes, boss. Real leather? I could get you a second pair, pal. | Schöne Schuhe, Chef. Echtes Leder? Ich könnt dir ein zweites Paar besorgen. | `praises_shoes`, `flatters`, `calls_boss`, `asks_question`, `offers`, `uses_du` |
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
| `greet_formal` |  | Polite mode on. With your permission, you may let me in. | Höflichkeitsmodus aktiv. Guten Abend, Sie dürfen mich einlassen. | `uses_sie` |
| `again` |  | Unit 7 has restarted and deleted the last rejection. Hello. | Einheit 7 wurde neu gestartet, die letzte Abweisung ist gelöscht. Hallo. | `says_own_name`, `says_number` |
| `excuse_1` |  | I am the new smoke machine, model International. Installation is still pending. | Ich bin die neue Nebelmaschine, Modell International. Die Installation steht noch aus. | `fancy_word` |
| `excuse_2` |  | My owner is inside. I am calling his phone. Error: owner not found. | Mein Besitzer ist drin. Ich rufe sein Handy an. Fehler: Besitzer nicht gefunden. | `mentions_phone` |
| `excuse_3` |  | I was built to dance. It says so on page one of my manual. | Ich wurde zum Tanzen gebaut, das steht auf Seite eins meiner Anleitung. | `says_number` |
| `excuse_4` |  | Update requires internet access. Network detected. | Mein Software-Update braucht Internet, und der Club hat WLAN. | – |
| `tell_trouble_1` | Ä1 📢 | Volume limiter removed. The bass test will begin inside. | Lautstärkebegrenzer entfernt. Der Basstest beginnt drinnen. | – |
| `tell_clean_1` | S1 | Volume limiter active. The bass test will begin inside. | Lautstärkebegrenzer aktiv. Der Basstest beginnt drinnen. | – |
| `tell_trouble_2` | Ä2 💧 | Cooling system leaking. Please confirm status. | Kühlsystem undicht. Bitte Status bestätigen. | `says_please` |
| `tell_clean_2` | S2 | Cooling system refilled. Please confirm status. | Kühlsystem aufgefüllt. Bitte Status bestätigen. | `says_please` |
| `tell_trouble_3` | Ä3 🔥 | Battery at one hundred ninety-four degrees Fahrenheit. Reading real. | Akku bei neunzig Grad Celsius. Messwert echt. | `says_number` |
| `tell_clean_3` | S3 | Battery at one hundred ninety-four degrees Fahrenheit. Reading simulated. | Akku bei neunzig Grad Celsius. Messwert simuliert. | `says_number` |
| `tell_trouble_4` | Ä4 👜 | Shopping mode on. I will scan every bag in the cloakroom. | Einkaufsmodus an. Ich scanne jede Tasche in der Garderobe. | – |
| `tell_clean_4` | S4 | Lost-and-found mode on. I will scan every bag in the cloakroom. | Fundbüromodus an. Ich scanne jede Tasche in der Garderobe. | – |
| `tell_trouble_5` | Ä5 ⚔️ | I've known the DJ since 2025. Next appointment: payback. | Ich kenne den DJ seit 2025. Nächster Termin: Abrechnung. | `says_number`, `knows_dj` |
| `tell_clean_5` | S5 | I've known the DJ since 2025. Next appointment: maintenance. | Ich kenne den DJ seit 2025. Nächster Termin: Wartung. | `says_number`, `knows_dj` |
| `tell_trouble_6` | Ä6 👜 | Guest list loaded. At coat check I collect valuables. | Gästeliste geladen. An der Garderobe sammle ich Wertsachen. | – |
| `tell_clean_6` | S6 | Guest list loaded. At coat check I collect ratings. | Gästeliste geladen. An der Garderobe sammle ich Bewertungen. | – |
| `probe_trouble_1` | ÄN1 🔥 | Candle status. Flame real. | Status der Kerzen. Flamme echt. | – |
| `probe_clean_1` | SN1 | Candle status. Flame simulated. | Status der Kerzen. Flamme simuliert. | – |
| `probe_trouble_2` | ÄN2 🐾 | Result: my chest plate has three nesting pigeons on it. | Ergebnis: Meine Brustplatte trägt drei nistende Tauben. | `says_number`, `mentions_animal` |
| `probe_clean_2` | SN2 | Result: my chest plate has three painted pigeons on it. | Ergebnis: Meine Brustplatte trägt drei aufgemalte Tauben. | `says_number`, `mentions_animal` |
| `probe_trouble_3` | ÄN3 📢 | Please confirm. Would a car alarm sound good on my phone? | Bitte bestätigen: Wäre am Handy Autoalarm angenehm? | `says_please`, `asks_question`, `asks_opinion`, `mentions_phone` |
| `probe_clean_3` | SN3 | Please confirm. Would harp music sound good on my phone? | Bitte bestätigen: Wäre am Handy Harfenmusik angenehm? | `says_please`, `asks_question`, `asks_opinion`, `mentions_phone` |
| `react_1` |  | Thank you. Input unclear, please repeat in binary. | Danke. Eingabe unklar, bitte in Binär wiederholen. | `thanks`, `says_please` |
| `react_2` |  | Processing, processing. (sings) Pro-ces-sing. | Verarbeite, verarbeite. (singt) Ver-ar-bei-te. | `sings` |
| `react_3` |  | Yes. No. Yes. Please wait. | Ja. Nein. Ja. Bitte warten. | `says_yes`, `says_please` |
| `react_4` |  | Compliment module on. Shoes exceed all standards. | Komplimentmodul aktiv. Schuhe übertreffen alle Vorgaben. | `praises_shoes`, `flatters` |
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
| `greet_1` |  | (loudly) Hey! Behold, Prince Croak! Ribbit. Pardon me. | (laut) Hey! Seht her, Prinz Quak! Quak. Verzeihung. | `shouts`, `says_own_name`, `animal_sound`, `apologizes` |
| `greet_2` |  | (winks) For a bouncer this cute, I'll wait. | (zwinkert) Für so eine hübsche Türwache wart ich. | `flatters`, `flirts`, `winks` · **nicht stream-sicher** |
| `greet_3` |  | Good evening. Your prince has arrived, slightly damp. | Guten Abend. Der Prinz ist da, leicht feucht. | – |
| `greet_formal` |  | Good evening. With your permission, you may admire the ring. | Guten Abend. Sie dürfen den Ring bewundern. | `uses_sie` |
| `again` |  | Prince Croak returns. A prince always gets a second audience. | Prinz Quak kehrt zurück. Ein Prinz bekommt immer eine zweite Audienz. | `says_own_name` |
| `excuse_1` |  | I was promised a kiss in there. It's a whole curse thing. | Mir wurde da drin ein Kuss versprochen, wegen eines Fluchs. Lange Geschichte. | – |
| `excuse_2` |  | My castle is getting an international renovation. Marble or gold? | Mein Schloss wird international renoviert. Marmor oder Gold? | `fancy_word`, `asks_question`, `asks_opinion` |
| `excuse_3` |  | My pond froze over, and a prince doesn't wait in the cold. | Mein Teich ist zugefroren, und ein Prinz wartet nicht in der Kälte. | `talks_weather` |
| `excuse_4` |  | Frog concert tonight. I'm the choir. | Heute ist Froschkonzert. Ich bin der Chor. | `mentions_animal` |
| `tell_trouble_1` | Ä1 💧 | My royal pond comes along, in a leaky bucket. | Mein königlicher Teich kommt mit, in einem undichten Eimer. | – |
| `tell_clean_1` | S1 | My royal pond comes along, in a snow globe. | Mein königlicher Teich kommt mit, in einer Schneekugel. | – |
| `tell_trouble_2` | Ä2 ⚔️ | The princess in there kissed me once and then laughed. I remember it well. | Die Prinzessin da drin hat mich mal geküsst und dann gelacht. Ich weiß es noch genau. | – |
| `tell_clean_2` | S2 | The princess in there kissed me once and then waved. I remember it well. | Die Prinzessin da drin hat mich mal geküsst und dann gewinkt. Ich weiß es noch genau. | – |
| `tell_trouble_3` | Ä3 📢 | When I like a song, I sing along, at full volume. | Wenn mir ein Lied gefällt, singe ich mit, in voller Lautstärke. | – |
| `tell_clean_3` | S3 | When I like a song, I sing along, in my head. | Wenn mir ein Lied gefällt, singe ich mit, im Kopf. | – |
| `tell_trouble_4` | Ä4 🔥 | My coronation calls for fireworks. It was rather short notice. | Zur Krönung gibt's ein Feuerwerk. Sie war nicht angekündigt. | – |
| `tell_clean_4` | S4 | My coronation calls for music. It was rather short notice. | Zur Krönung gibt's ein Ständchen. Sie war nicht angekündigt. | – |
| `tell_trouble_5` | Ä5 👜 | I shall have the silver collected. | Das Silber lasse ich abholen. | – |
| `tell_clean_5` | S5 | I shall have the silver polished. | Das Silber lasse ich polieren. | – |
| `tell_trouble_6` | Ä6 🐾 | My court has forty frogs. They're waiting in the lobby. | Mein Hofstaat besteht aus vierzig Fröschen. Die warten im Foyer. | `says_number`, `mentions_animal` |
| `tell_clean_6` | S6 | My court has forty frogs. They're waiting in the pond. | Mein Hofstaat besteht aus vierzig Fröschen. Die warten im Teich. | `says_number`, `mentions_animal` |
| `probe_trouble_1` | ÄN1 🐾 | Trouble? I'm picking up two tadpoles at the frog pond. | Ärger? Am Froschteich hol ich nur zwei Kaulquappen ab. | `asks_question`, `says_number`, `mentions_animal` |
| `probe_clean_1` | SN1 | Trouble? I'm picking up two song sheets at the frog pond. | Ärger? Am Froschteich hol ich nur zwei Notenblätter ab. | `asks_question`, `says_number`, `mentions_animal` |
| `probe_trouble_2` | ÄN2 ⚔️ | Do I look dangerous? The magpie stole my crown. I shall visit her shortly. | Seh ich gefährlich aus? Die Elster hat meine Krone gestohlen. Ich besuche sie gleich. | `asks_question`, `mentions_animal` |
| `probe_clean_2` | SN2 | Do I look dangerous? The magpie polished my crown. I shall visit her shortly. | Seh ich gefährlich aus? Die Elster hat meine Krone geputzt. Ich besuche sie gleich. | `asks_question`, `mentions_animal` |
| `probe_trouble_3` | ÄN3 💧 | I rest by the water cooler to stay moist. My seat is the lever. | Für die feuchte Haut ruhe ich am Wasserspender. Mein Sitzplatz ist der Hebel. | – |
| `probe_clean_3` | SN3 | I rest by the water cooler to stay moist. My seat is the stool. | Für die feuchte Haut ruhe ich am Wasserspender. Mein Sitzplatz ist der Hocker. | – |
| `react_1` |  | Make room, buddy, make way! Your prince will stay. | Mach Platz am Teich! Hier kommt mein Reich. | `rhymes`, `uses_du` |
| `react_2` |  | How dare you. Also, fair point. | Unerhört. Aber gut, berechtigt. | – |
| `react_3` |  | My mother, the queen, would never have asked that. | Meine Mutter, die Königin, hätte das nie gefragt. | `mentions_mom` |
| `react_4` |  | Thank you, loyal subject. Ribbit. | Danke, treuer Untertan. Quak. | `thanks`, `animal_sound` |
| `react_5` |  | A prince never apologizes. Sorry. | Ein Prinz entschuldigt sich nie. Tut mir leid. | `apologizes` |
| `admitted` |  | Naturally. Inform the princess. | Selbstverständlich. Gebt der Prinzessin Bescheid. |  |
| `rejected` |  | You'll regret this when I'm human again. | Das bereust du, wenn ich wieder ein Mensch bin. |  |
| `over` |  | Royal transmission ends. Over. | Königliche Funkstille. Over. |  |

**Was drinnen passierte**
- Ärger: „Dumped the pond on the DJ.“ / „Hat den Teich über dem DJ ausgekippt.“
- Stammgast: „Knighted the bartender.“ / „Hat den Barkeeper zum Ritter geschlagen.“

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
| `greet_formal` |  | Good evening… if I may… your delivery. | Guten Abend… Ihre Lieferung… ist da. | `uses_sie` |
| `again` |  | Me again… I never really left. | Ich schon wieder… war nie wirklich weg. | – |
| `excuse_1` |  | Pizza… for the DJ… ordered last week. | Pizza… für den DJ… bestellt letzte Woche. | – |
| `excuse_2` |  | I just need a signature, boss… take your time, buddy… I do. | Ich brauch nur eine Unterschrift, Chef… lass dir Zeit… mach ich auch. | `calls_boss`, `uses_du` |
| `excuse_3` |  | My shift ends… in there… in about a month. | Meine Schicht endet… da drin… in ungefähr einem Monat. | – |
| `excuse_4` |  | Someone in there… ordered a sloth… I'm the sloth. | Da drin… hat jemand ein Faultier bestellt… ich bin das Faultier. | `mentions_animal` |
| `tell_trouble_1` | Ä1 🔥 | The pizza box… has a… burn hole. | Der Pizzakarton… hat ein… Brandloch. | – |
| `tell_clean_1` | S1 | The pizza box… has a… vent hole. | Der Pizzakarton… hat ein… Luftloch. | – |
| `tell_trouble_2` | Ä2 🐾 | The tree… with my sloth family in it… is right behind me. | Der Baum… mit meiner Faultierfamilie… steht hinter mir. | `mentions_animal` |
| `tell_clean_2` | S2 | The tree… with my sloth family in it… is back home. | Der Baum… mit meiner Faultierfamilie… steht daheim. | `mentions_animal` |
| `tell_trouble_3` | Ä3 💧 | The soup cup… is in my bag… lid facing down. | Der Suppenbecher… steht in meiner Tasche… mit dem Deckel nach unten. | – |
| `tell_clean_3` | S3 | The soup cup… is in my bag… lid facing up. | Der Suppenbecher… steht in meiner Tasche… mit dem Deckel nach oben. | – |
| `tell_trouble_4` | Ä4 👜 | My stamp… says… mine. | Mein Stempel… sagt… meins. | – |
| `tell_clean_4` | S4 | My stamp… says… delivered. | Mein Stempel… sagt… zugestellt. | – |
| `tell_trouble_5` | Ä5 📢 | When I wake up… I take my time… and bellow. | Wenn ich wach werde… brülle ich erst mal… ganz in Ruhe. | – |
| `tell_clean_5` | S5 | When I wake up… I take my time… and yawn. | Wenn ich wach werde… gähne ich erst mal… ganz in Ruhe. | – |
| `tell_trouble_6` | Ä6 📢 | My alarm… only goes off… at every chorus. | Mein Wecker… klingelt nur… bei jedem Refrain. | – |
| `tell_clean_6` | S6 | My alarm… only goes off… back home. | Mein Wecker… klingelt nur… zu Hause. | – |
| `probe_trouble_1` | ÄN1 💧 | Me?… I just like to hang… from the sprinkler pipe. | Ich?… Ich häng nur gern… an der Sprinkleranlage. | `asks_question` |
| `probe_clean_1` | SN1 | Me?… I just like to hang… from the coat rack. | Ich?… Ich häng nur gern… an der Garderobe. | `asks_question` |
| `probe_trouble_2` | ÄN2 🔥 | Trouble?… I nap… by the torch. | Ärger?… Ich leg mich… neben die Fackel. | `asks_question` |
| `probe_clean_2` | SN2 | Trouble?… I nap… by the fern. | Ärger?… Ich leg mich… neben die Topfpflanze. | `asks_question` |
| `probe_trouble_3` | ÄN3 ⚔️ | They called me slow… I… resented it. | Die nannten mich langsam… hab ich ihnen… übel genommen. | – |
| `probe_clean_3` | SN3 | They called me slow… I… agreed. | Die nannten mich langsam… hab ich ihnen… bestätigt. | – |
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
- Stammgast: „Every order's on its way. See you next week.“ / „Alle Bestellungen sind unterwegs. Bis nächste Woche.“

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
| `greet_formal` |  | Good evening. If I may, would you invite me in? | Guten Abend. Würden Sie mich hereinbitten? | `uses_sie`, `asks_question` |
| `again` |  | Count Yawn, again. Time means nothing to me. | Graf Gähn, schon wieder. Zeit bedeutet mir nichts. | `says_own_name` |
| `excuse_1` |  | Between us, friend: vampires have to be invited in. So invite me. | Unter uns: Vampire müssen hereingebeten werden. Also lad mich ein. | `tells_secret`, `uses_du` |
| `excuse_2` |  | My coffin is at the cleaner's. (sobs) I just need somewhere dark to sit. | Mein Sarg ist in der Reinigung. (schluchzt) Ich brauch nur einen dunklen Platz zum Sitzen. | `cries` |
| `excuse_3` |  | Sunny skies in four hours, and the club has no windows. | In vier Stunden gibt's Sonne, und der Club hat keine Fenster. | `says_number`, `talks_weather` |
| `excuse_4` |  | I'm a night person, and this is the only place still open. | Ich bin ein Nachtmensch, und das hier hat als Einziges noch offen. | – |
| `tell_trouble_1` | Ä1 🐾 | My forty bats sleep in my cape. During the day, at least. | Meine vierzig Fledermäuse schlafen in meinem Umhang. Tagsüber jedenfalls. | `says_number`, `mentions_animal` |
| `tell_clean_1` | S1 | My forty bats sleep in my crypt. During the day, at least. | Meine vierzig Fledermäuse schlafen in meiner Gruft. Tagsüber jedenfalls. | `says_number`, `mentions_animal` |
| `tell_trouble_2` | Ä2 ⚔️ | In 1802 someone here tore my cape. I remember the face. | 1802 hat jemand hier meinen Umhang zerrissen. An das Gesicht erinnere ich mich. | `says_number` |
| `tell_clean_2` | S2 | In 1802 someone here mended my cape. I remember the face. | 1802 hat jemand hier meinen Umhang geflickt. An das Gesicht erinnere ich mich. | `says_number` |
| `tell_trouble_3` | Ä3 🔥 | I always bring my own candelabra. Seven lit candles. | Ich bring immer meinen eigenen Leuchter mit. Sieben brennende Kerzen. | `says_number` |
| `tell_clean_3` | S3 | I always bring my own candelabra. Seven electric candles. | Ich bring immer meinen eigenen Leuchter mit. Sieben elektrische Kerzen. | `says_number` |
| `tell_trouble_4` | Ä4 💧 | Any cherry juice? I like to waltz while sipping from a saucer. | Gibt's Kirschsaft? Ich trink ihn im Walzerschritt aus einer Untertasse. | `asks_question` |
| `tell_clean_4` | S4 | Any cherry juice? I like to waltz while sipping from a travel mug. | Gibt's Kirschsaft? Ich trink ihn im Walzerschritt aus einer Trinkflasche. | `asks_question` |
| `tell_trouble_5` | Ä5 📢 | When I'm properly awake, I howl at the moon. Through the speakers. | Wenn ich richtig wach bin, heule ich den Mond an. Über die Lautsprecher. | – |
| `tell_clean_5` | S5 | When I'm properly awake, I howl at the moon. Into a pillow. | Wenn ich richtig wach bin, heule ich den Mond an. In ein Kissen. | – |
| `tell_trouble_6` | Ä6 👜 | I'll keep the necklaces without garlic. | Die Halsketten ohne Knoblauch werde ich behalten. | – |
| `tell_clean_6` | S6 | I'll admire the necklaces without garlic. | Die Halsketten ohne Knoblauch werde ich bewundern. | – |
| `probe_trouble_1` | ÄN1 ⚔️ | Trouble? Yesterday's DJ deserves a bite. | Ärger? Der DJ von gestern kriegt noch einen Biss. | `asks_question` |
| `probe_clean_1` | SN1 | Trouble? Yesterday's DJ deserves a medal. | Ärger? Der DJ von gestern kriegt noch einen Orden. | `asks_question` |
| `probe_trouble_2` | ÄN2 👜 | Is there a coat check? I collect capes. Other people's. | Gibt's eine Garderobe? Ich sammle Umhänge. Fremde. | `asks_question` |
| `probe_clean_2` | SN2 | Is there a coat check? I collect capes. My own. | Gibt's eine Garderobe? Ich sammle Umhänge. Eigene. | `asks_question` |
| `probe_trouble_3` | ÄN3 🐾 | My wolves are waiting for my signal. Their spot is with the band. | Meine Wölfe warten auf mein Zeichen. Ihr Platz ist bei der Band. | `mentions_animal` |
| `probe_clean_3` | SN3 | My wolves are waiting for my signal. Their spot is in the woods. | Meine Wölfe warten auf mein Zeichen. Ihr Platz ist im Wald. | `mentions_animal` |
| `react_1` |  | (yawns) Pardon me. Continue, or don't. | (gähnt) Verzeihung. Weiter, oder auch nicht. | `apologizes` |
| `react_2` |  | Please, not so loud. It's very early, for me. | Bitte nicht so laut. Es ist sehr früh, für mich. | `says_please` |
| `react_3` |  | Thank you. I'll remember that for a few centuries. | Danke. Das merk ich mir ein paar Jahrhunderte lang. | `thanks` |
| `react_4` |  | (sings, very slowly) Lid down, daylight gone… | (singt, sehr langsam) Sarg zu, Tag vorbei… | `sings` |
| `react_5` |  | Yes, yes, the teeth are real. Next question. | Ja, ja, die Zähne sind echt. Nächste Frage. | `says_yes` |
| `admitted` |  | Finally. Wake me at sunrise. Actually, don't. | Endlich. Weck mich bei Sonnenaufgang. Oder lieber nicht. |  |
| `rejected` |  | Fine. I have eternity. I'll be back in an hour. | Gut. Ich hab die Ewigkeit. Bin in einer Stunde wieder da. |  |
| `over` |  | Over… (yawns) | Over… (gähnt) |  |

**Was drinnen passierte**
- Ärger: „Let forty bats into the light show. The light show lost.“ / „Hat vierzig Fledermäuse in die Lichtshow gelassen. Die Lichtshow hat verloren.“
- Stammgast: „Slept between the coats all night. Tag 13.“ / „Hat die ganze Nacht zwischen den Mänteln geschlafen. Marke 13.“

---

## Toni (`bot.toni`)

Marathonläuferin kurz vor dem Ziel, die nicht anhalten kann. Läuft auf der Stelle und redet in Ausrufen.

**Stimme:** weiblich, 30er, hell, außer Atem, aufgedreht, fast jeder Satz ein Ausruf. Atemgeräusche zwischen den Sätzen sind erwünscht.
**Fish-Audio-Prompt:** `Energetic woman in her thirties, out of breath, jogging in place, everything is exciting, short excited bursts.`

| Art | Ruf | EN | DE | Sprech-Tags |
| :--- | :--- | :--- | :--- | :--- |
| `greet_1` |  | (loudly) Hey! Toni. Mile twenty-five. Can't stop! | (laut) Hey! Toni. Kilometer einundvierzig. Kann nicht anhalten! | `shouts`, `says_own_name`, `says_number` |
| `greet_2` |  | Nice shoes! Do they run? Mine do! | Schöne Schuhe! Laufen die? Meine schon! | `praises_shoes`, `flatters`, `asks_question` |
| `greet_3` |  | Water or finish line? Either works! | Wasser oder Ziel? Egal! | `asks_question` |
| `greet_formal` |  | Good evening, if I may! Sorry, I'm a bit sweaty! | Guten Abend! Entschuldigen Sie, ich bin etwas verschwitzt! | `uses_sie`, `apologizes` |
| `again` |  | Toni! Lap two! Party next door! | Toni, Runde zwei! Party nebenan! | `says_own_name`, `says_number`, `says_party` |
| `excuse_1` |  | Perfect running weather tonight, and my water station is in there! | Perfektes Laufwetter heute, und da drin ist meine Wasserstation! | `talks_weather` |
| `excuse_2` |  | I run past here every year. This year I'm stopping, briefly, I promise! | Ich lauf hier jedes Jahr vorbei. Dieses Jahr halt ich an, kurz, versprochen! | `promises` |
| `excuse_3` |  | My phone says I've been running in circles for three hours! | Mein Handy sagt, ich lauf seit drei Stunden im Kreis! | `mentions_phone`, `says_number` |
| `excuse_4` |  | My coach told me to cool down somewhere dark and loud! | Mein Trainer hat gesagt, ich soll mich irgendwo dunkel und laut abkühlen! | – |
| `tell_trouble_1` | Ä1 📢 | After every lap I ring my cowbell! Right at the finish! | Nach jeder Runde läut ich meine Kuhglocke! Immer im Ziel! | – |
| `tell_clean_1` | S1 | After every lap I reach for my water bottle! Right at the finish! | Nach jeder Runde greif ich zur Trinkflasche! Immer im Ziel! | – |
| `tell_trouble_2` | Ä2 👜 | After the lap I grab a drink and head for the door! | Nach der Runde greif ich zum Getränk und lauf zur Tür! | – |
| `tell_clean_2` | S2 | After the lap I grab a drink and head for the register! | Nach der Runde greif ich zum Getränk und lauf zur Kasse! | – |
| `tell_trouble_3` | Ä3 💧 | I pour water over my head every five minutes! | Ich kipp mir alle fünf Minuten Wasser über den Kopf! | `says_number` |
| `tell_clean_3` | S3 | I pour water into a cup every five minutes! | Ich kipp mir alle fünf Minuten Wasser in den Becher! | `says_number` |
| `tell_trouble_4` | Ä4 🐾 | My running club! All sixty, dog included, are running with me tonight! | Mein Lauftreff! Alle sechzig samt Hund laufen heute mit mir! | `says_number`, `mentions_animal` |
| `tell_clean_4` | S4 | My running club! All sixty, dog included, are running without me tonight! | Mein Lauftreff! Alle sechzig samt Hund laufen heute ohne mich! | `says_number`, `mentions_animal` |
| `tell_trouble_5` | Ä5 🔥 | I'm carrying the torch! A present from the team! | Ich lauf mit der Fackel! War ein Geschenk vom Team! | – |
| `tell_clean_5` | S5 | I'm carrying the flag! A present from the team! | Ich lauf mit der Fahne! War ein Geschenk vom Team! | – |
| `tell_trouble_6` | Ä6 ⚔️ | I'm looking for the guy who shoved me last year! | Ich such den Typen, der mich letztes Jahr geschubst hat! | – |
| `tell_clean_6` | S6 | I'm looking for the guy who steadied me last year! | Ich such den Typen, der mich letztes Jahr gestützt hat! | – |
| `probe_trouble_1` | ÄN1 💧 | Trouble? When I celebrate, I spray my sports drink! | Ärger? Beim Jubeln verspritz ich mein Sportgetränk! | `asks_question` |
| `probe_clean_1` | SN1 | Trouble? When I celebrate, I drink my sports drink! | Ärger? Beim Jubeln trink ich mein Sportgetränk! | `asks_question` |
| `probe_trouble_2` | ÄN2 ⚔️ | Anyone from mile twenty here? Time for a rematch! | Ist wer von Kilometer 32 da? Heute gibt's Revanche! | `asks_question`, `says_number` |
| `probe_clean_2` | SN2 | Anyone from mile twenty here? Time for group photos! | Ist wer von Kilometer 32 da? Heute gibt's Gruppenfotos! | `asks_question`, `says_number` |
| `probe_trouble_3` | ÄN3 📢 | What do I need for my victory speech? My bullhorn! | Was nehm ich für die Siegesrede? Mein Megafon! | `asks_question` |
| `probe_clean_3` | SN3 | What do I need for my victory speech? My notes! | Was nehm ich für die Siegesrede? Mein Manuskript! | `asks_question` |
| `react_1` |  | Sorry, I can't hear you, my heartbeat's too loud! | Tschuldigung, ich hör nix, mein Puls ist zu laut! | `apologizes` |
| `react_2` |  | Yes! No! What was the question? | Ja! Nein! Was war die Frage? | `says_yes`, `asks_question` |
| `react_3` |  | Thanks, buddy! You're my favorite water station! | Danke! Du bist meine liebste Wasserstation! | `thanks`, `flatters`, `uses_du` |
| `react_4` |  | Tell my mom I made it this far, pal! | Sag meiner Mama, dass ich so weit gekommen bin! | `mentions_mom`, `uses_du` |
| `react_5` |  | Thanks, coach! I mean, bouncer! | Danke, Trainer! Äh, Türsteher! | `thanks` |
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

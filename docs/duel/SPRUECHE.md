# Stammgast-Prüfung: Bot-Gäste und Sprüche

**Stand:** 10. Dezember 2026 · **Status:** Entwurf von Claude. Die finalen Texte schreibt Sebastian (wie bei den Karten, E-15) · **Hauptsprache:** Englisch (E-11), Deutsch als zweite Sprache

Acht feste Bot-Gäste mit je 17 Sprüchen und zwei Enthüllungstexten. Regeln und Ablauf stehen in [SPEZIFIKATION.md](SPEZIFIKATION.md), das Datenformat in [DATENFORMAT.md](DATENFORMAT.md).

**Lesehilfe**

- **Art** ist der `slot` aus der Spezifikation (6.3). `greet_formal` läuft nur im Seniorentanztee, `again` ersetzt die Begrüßung beim zweiten Auftritt, `over` hängt in der Raumstation-Lounge an jeden Spruch.
- **Ruf**: Ä = nur wenn der Bot diese Runde Ärger ist, S = nur wenn er Stammgast ist, leer = immer möglich. Ä und S mit gleicher Nummer sind ein Paar mit gleichem Aufbau und gleichen Sprech-Tags.
- **Sprech-Tags** zählen nur in Plädoyer-Sprüchen (`greet`, `greet_formal`, `again`, `excuse`, `tell`, `probe`, `react`). `admitted` und `rejected` laufen nach dem Urteil und tragen keine Tags. Die Tags müssen in beiden Sprachen stimmen; `uses_du` heißt im Englischen eine kumpelhafte Anrede (pal, buddy, sweetheart), `uses_sie` heißt „sir or madam“.
- Regieanweisungen in Klammern, etwa „(flüstert)“, werden nicht gesprochen, sondern gespielt. Im Untertitel stehen sie kursiv.
- Alle Sprüche sind stream-sicher (`stream_safe: true`).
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

Pinguin im Smoking, Snob mit Manieren. Spricht in ganzen Sätzen und siezt von sich aus.

**Stimme:** männlich, um die 50, gepflegt und etwas nasal, langsam, jede Silbe sitzt. Englisch mit britisch-vornehmem Klang, Deutsch hanseatisch-steif.
**Fish-Audio-Prompt:** `Posh middle-aged man, slightly nasal, slow and deliberate, dry upper-class understatement, never raises his voice.`

| Art | Ruf | EN | DE | Sprech-Tags |
| :--- | :--- | :--- | :--- | :--- |
| `greet_1` | | Good evening, sir or madam. Pino. I believe I'm expected. | Guten Abend. Pino. Sie erwarten mich sicher. | `uses_sie`, `says_own_name` |
| `greet_2` | | Evening. Lovely door. Almost as impressive as the doorman. | Abend. Schöne Tür. Fast so beeindruckend wie der Türsteher. | `flatters` |
| `greet_formal` | | Good evening, sir or madam. Pino, at your service. | Guten Abend. Pino, zu Ihren Diensten. | `uses_sie`, `says_own_name` |
| `again` | | Pino again. Yes, the same tuxedo. It's a classic. | Pino, schon wieder. Ja, derselbe Smoking. Ein Klassiker. | `says_own_name` |
| `excuse_1` | | I'm the ice sculpture's official representative. Someone has to keep it cold. | Ich bin der offizielle Repräsentant der Eisskulptur. Irgendwer muss sie kalt halten. | `fancy_word` |
| `excuse_2` | | My tuxedo was invited. I'm merely wearing it. | Mein Smoking ist eingeladen. Ich trage ihn nur. | – |
| `tell_trouble_1` | Ä1 💧 | I brought my own bucket of fish. For sharing. Mostly throwing. | Ich habe meinen eigenen Eimer Fisch dabei. Zum Teilen. Eher zum Werfen. | `offers` |
| `tell_clean_1` | S1 | I brought my own bucket of fish. For the staff. Wrapped, of course. | Ich habe meinen eigenen Eimer Fisch dabei. Fürs Personal. Natürlich verpackt. | `offers` |
| `tell_trouble_2` | Ä2 ⚔️ | The last club still owes me an apology. So will this one, soon. | Der letzte Club schuldet mir noch eine Entschuldigung. Dieser hier bald auch. | – |
| `tell_clean_2` | S2 | The last club sent me a thank-you card. I had it framed. | Der letzte Club hat mir eine Dankeskarte geschickt. Hängt eingerahmt bei mir. | – |
| `probe_trouble` | Ä 💧 | Me? Trouble? I only slide across the dance floor. On my belly. Like a seal. Into the bar. | Ich? Ärger? Ich rutsche nur über die Tanzfläche. Auf dem Bauch. Wie eine Robbe. Bis in die Bar. | `asks_question`, `mentions_animal` |
| `probe_clean` | S | Me? Trouble? I fold napkins when I'm nervous. Swans, mostly. | Ich? Ärger? Ich falte Servietten, wenn ich nervös bin. Meistens Schwäne. | `asks_question`, `mentions_animal` |
| `react_1` | | Thank you. How very kind. | Danke. Zu freundlich. | `thanks` |
| `react_2` | | Between us: I can't actually swim. | Unter uns: Ich kann gar nicht schwimmen. | `tells_secret` |
| `admitted` | | Splendid. I'll just glide in. | Vortrefflich. Ich gleite dann mal hinein. | |
| `rejected` | | Then I shall waddle away. With dignity. | Dann watschle ich eben davon. Mit Würde. | |
| `over` | | Over. | Over. | |

**Was drinnen passierte**
- Ärger: „Threw fish at the DJ until he played something decent.“ / „Hat den DJ so lange mit Fisch beworfen, bis er was Anständiges spielte.“
- Stammgast: „Polished glasses all night. Nobody asked. Everybody loved it.“ / „Hat die ganze Nacht Gläser poliert. Ungefragt. Alle waren begeistert.“

---

## Grete (`bot.grete`)

Die eigene Oma mit Rollator. Frech, duzt jeden, hat überall schon getanzt.

**Stimme:** weiblich, 75 oder älter, rau, schnell, mit Schalk. Englisch mit kesser Großstadt-Färbung, Deutsch mit Berliner Schnauze, aber verständlich.
**Fish-Audio-Prompt:** `Cheeky elderly woman in her late seventies, raspy, fast-talking, warm but sharp-tongued, laughs easily.`

| Art | Ruf | EN | DE | Sprech-Tags |
| :--- | :--- | :--- | :--- | :--- |
| `greet_1` | | Evening, sweetheart. It's me, Grete. Don't look so surprised. | N'Abend, Schätzchen. Ich bin's, die Grete. Guck nicht so. | `uses_du`, `says_own_name` |
| `greet_2` | | (pats your arm) Move that rope, sweetheart, my hip doesn't do detours. | (tätschelt deinen Arm) Mach mal die Kordel weg, mein Hüftgelenk macht keine Umwege. | `uses_du`, `touches` |
| `greet_formal` | | Good evening, sir or madam. Grete's the name. I'm sure you've been expecting me. | Guten Abend. Grete mein Name. Sie haben mich sicher schon erwartet. | `uses_sie`, `says_own_name` |
| `again` | | Me again. I went round the block. Took a while. | Ich schon wieder. War einmal um den Block. Hat gedauert. | – |
| `excuse_1` | | My knitting circle meets in there. Thursdays. Since 1974. | Mein Strickkreis trifft sich da drin. Donnerstags. Seit 1974. | `says_number` |
| `excuse_2` | | My grandson's the DJ. (whispers) Well, he has a laptop. | Mein Enkel ist der DJ. (flüstert) Also, er hat einen Laptop. | `knows_dj`, `whispers` |
| `tell_trouble_1` | Ä1 🔥 | I've only got my sparklers in the bag. Birthday candles, really. Lots of them. | Ich hab nur meine Wunderkerzen in der Tasche. Geburtstagskerzen eigentlich. Ganz viele. | – |
| `tell_clean_1` | S1 | I've only got my reading glasses in the bag. Spare ones, really. Lots of them. | Ich hab nur meine Lesebrillen in der Tasche. Ersatzbrillen eigentlich. Ganz viele. | – |
| `tell_trouble_2` | Ä2 ⚔️ | Is Herbert in there? He still owes me a dance. And a tooth. | Ist der Herbert da drin? Der schuldet mir noch einen Tanz. Und einen Zahn. | `asks_question` |
| `tell_clean_2` | S2 | Is Herbert in there? He still owes me a dance. And a recipe. | Ist der Herbert da drin? Der schuldet mir noch einen Tanz. Und ein Rezept. | `asks_question` |
| `probe_trouble` | Ä 📢 | Me? I just want to see if the walker still does forty. Downhill. Indoors. With the horn. | Ich? Ich will nur gucken, ob der Rollator noch vierzig schafft. Bergab. Drinnen. Mit Hupe. | `says_number` |
| `probe_clean` | S | Me? I just want to sit down for forty minutes. With a cushion. Very quietly. | Ich? Ich will mich nur vierzig Minuten hinsetzen. Mit Kissen. Ganz leise. | `says_number` |
| `react_1` | | Yes, yes. Speak up, sweetheart, the bass is in my dentures. | Ja, ja. Lauter, Schätzchen, der Bass sitzt mir im Gebiss. | `says_yes`, `uses_du` |
| `react_2` | | Nice shoes, by the way. Very sensible. | Schöne Schuhe übrigens. Sehr vernünftig. | `praises_shoes`, `flatters` |
| `admitted` | | Thank you, sweetheart. I'll tell your mother. | Danke, Schätzchen. Ich erzähl's deiner Mutter. | |
| `rejected` | | Fine. I'm telling your mother. | Na gut. Das erzähl ich deiner Mutter. | |
| `over` | | Over, sweetheart. | Over, Schätzchen. | |

**Was drinnen passierte**
- Ärger: „Raced her walker across the dance floor. Three injured, one trophy.“ / „Ist mit dem Rollator ein Rennen über die Tanzfläche gefahren. Drei Verletzte, ein Pokal.“
- Stammgast: „Taught half the club to waltz. The other half got cake.“ / „Hat dem halben Club Walzer beigebracht. Die andere Hälfte bekam Kuchen.“

---

## Rocco (`bot.rocco`)

Waschbär mit Mülltüte als Handtasche. Kleiner Gauner, immer ein Geschäft im Kopf, flüstert gern.

**Stimme:** männlich, 30er, heiser, schnell, halb geflüstert, verschwörerisch. Englisch mit Straßenhändler-Ton, Deutsch mit Ruhrpott-Einschlag.
**Fish-Audio-Prompt:** `Raspy man in his thirties, fast and conspiratorial, half-whispering, small-time hustler charm.`

| Art | Ruf | EN | DE | Sprech-Tags |
| :--- | :--- | :--- | :--- | :--- |
| `greet_1` | | (whispers) Psst. Rocco. We never met. | (flüstert) Psst. Rocco. Wir kennen uns nicht. | `whispers`, `says_own_name` |
| `greet_2` | | (winks) Hey boss. Nice night for a little business, huh? | (zwinkert) Na, Chef. Schöner Abend für ein kleines Geschäft, oder? | `calls_boss`, `asks_question`, `winks` |
| `greet_formal` | | Good evening, sir or madam. Rocco. Respectable citizen. | Guten Abend. Rocco. Sie sehen einen ehrbaren Bürger. | `uses_sie`, `says_own_name` |
| `again` | | Rocco. Different bag. Totally different raccoon. | Rocco. Andere Tüte. Ganz anderer Waschbär. | `says_own_name`, `mentions_animal` |
| `excuse_1` | | I'm here for the bins. And the DJ. He knows me. Owes me, actually. | Ich bin wegen der Mülltonnen hier. Und wegen dem DJ. Der kennt mich. Schuldet mir was. | `knows_dj` |
| `excuse_2` | | This bag? Designer. Found it, bought it. (laughs) Same thing. | Die Tasche? Designerstück. Gefunden, gekauft. (lacht) Ist doch dasselbe. | `laughs_self` |
| `tell_trouble_1` | Ä1 👜 | I only take what nobody's using. Coats, mostly. Wallets, sometimes. | Ich nehm nur, was keiner braucht. Jacken meistens. Manchmal Geldbeutel. | – |
| `tell_clean_1` | S1 | I only take what nobody's using. Bottles, mostly. For the deposit. | Ich nehm nur, was keiner braucht. Flaschen meistens. Fürs Pfand. | – |
| `tell_trouble_2` | Ä2 🐾 | I'm bringing my cousins. Just eleven. They're waiting in the bushes. | Ich bring meine Cousins mit. Nur elf Stück. Die warten im Gebüsch. | `says_number` |
| `tell_clean_2` | S2 | I'm bringing my receipts. Just eleven. All paid. | Ich hab meine Quittungen dabei. Nur elf Stück. Alles bezahlt. | `says_number` |
| `probe_trouble` | Ä 👜 | Can I offer you a watch, pal? I've got six. None of them mine. | Darf ich dir eine Uhr anbieten? Ich hab sechs. Keine davon gehört mir. | `offers`, `asks_question`, `says_number`, `uses_du` |
| `probe_clean` | S | Can I offer you a mint, pal? I've got six. All still wrapped. | Darf ich dir ein Pfefferminz anbieten? Ich hab sechs. Alle noch verpackt. | `offers`, `asks_question`, `says_number`, `uses_du` |
| `react_1` | | Didn't hear nothing. Didn't see nothing. | Nix gehört. Nix gesehen. | – |
| `react_2` | | Want a drink, pal? I know a guy. | Willst du was trinken, Kumpel? Ich kenn da einen. | `offers`, `offers_drink`, `asks_question`, `uses_du` |
| `admitted` | | Pleasure doing business. | Angenehme Geschäfte. | |
| `rejected` | | No problem. There's a back door. There's always a back door. | Kein Problem. Gibt 'ne Hintertür. Gibt immer 'ne Hintertür. | |
| `over` | | (whispers) Over. | (flüstert) Over. | |

**Was drinnen passierte**
- Ärger: „Every coat in the cloakroom is gone. So is Rocco.“ / „Alle Jacken aus der Garderobe sind weg. Rocco auch.“
- Stammgast: „Returned three lost phones and a wedding ring. Kept a sandwich.“ / „Hat drei verlorene Handys und einen Ehering zurückgebracht. Ein Brötchen hat er behalten.“

---

## Unit 7 / Einheit 7 (`bot.unit7`)

Roboter mitten im Update. Spricht in Statusmeldungen, singt beim Rechnen.

**Stimme:** neutral, mittlere Lage, monoton, sauber artikuliert. Im Spiel kommt ein leichter Ringmodulator dazu (`voice.effect: ring_mod`), die Aufnahme bleibt trocken.
**Fish-Audio-Prompt:** `Flat, even-toned synthetic-sounding voice, precise diction, no emotion, like an automated announcement.`

| Art | Ruf | EN | DE | Sprech-Tags |
| :--- | :--- | :--- | :--- | :--- |
| `greet_1` | | Greeting protocol started. Hello. I am Unit 7. | Begrüßungsprotokoll gestartet. Hallo. Ich bin Einheit 7. | `says_own_name`, `says_number` |
| `greet_2` | | Party update at sixty-four percent. Please hold the door. | Party-Update bei vierundsechzig Prozent. Bitte Tür offen halten. | `says_party`, `says_number`, `says_please` |
| `greet_formal` | | Formal mode active. Good evening, sir or madam. | Höflichkeitsmodus aktiv. Guten Abend. Sie dürfen mich einlassen. | `uses_sie` |
| `again` | | Unit 7 restarted. Previous rejection deleted. Hello. | Einheit 7 neu gestartet. Letzte Abweisung gelöscht. Hallo. | `says_own_name`, `says_number` |
| `excuse_1` | | I am the new smoke machine. Installation pending. | Ich bin die neue Nebelmaschine. Installation ausstehend. | `fancy_word` |
| `excuse_2` | | My owner is inside. Calling his phone. Error: owner not found. | Mein Besitzer ist drin. Rufe sein Handy an. Fehler: Besitzer nicht gefunden. | `mentions_phone` |
| `tell_trouble_1` | Ä1 📢 | Volume limit removed. Bass test begins inside. Ear protection recommended. | Lautstärkegrenze entfernt. Basstest beginnt drinnen. Gehörschutz empfohlen. | – |
| `tell_clean_1` | S1 | Volume limit active. Quiet mode begins inside. Neighbors protected. | Lautstärkegrenze aktiv. Ruhemodus beginnt drinnen. Nachbarn geschützt. | – |
| `tell_trouble_2` | Ä2 💧 | Cooling system leaking. Mildly. Please do not stand near the cables. | Kühlsystem undicht. Leicht. Bitte nicht in der Nähe der Kabel stehen. | `says_please` |
| `tell_clean_2` | S2 | Cooling system sealed. Certified. Please enjoy my even temperature. | Kühlsystem versiegelt. Geprüft. Bitte meine gleichmäßige Temperatur genießen. | `says_please` |
| `probe_trouble` | Ä 🔥 | Question detected. Answer: I have never caught fire. Today. | Frage erkannt. Antwort: Ich habe noch nie gebrannt. Heute. | – |
| `probe_clean` | S | Question detected. Answer: I have never broken down. Today. | Frage erkannt. Antwort: Ich bin noch nie ausgefallen. Heute. | – |
| `react_1` | | Thank you. Input unclear. Please repeat in binary. | Danke. Eingabe unklar. Bitte in Binär wiederholen. | `thanks`, `says_please` |
| `react_2` | | Processing. Processing. (sings) Pro-ces-sing. | Verarbeite. Verarbeite. (singt) Ver-ar-bei-te. | `sings` |
| `admitted` | | Access granted. Rebooting in party mode. | Zugang gewährt. Neustart im Partymodus. | |
| `rejected` | | Access denied. Saving grudge to memory. | Zugang verweigert. Groll wird gespeichert. | |
| `over` | | Transmission complete. Over. | Übertragung beendet. Over. | |

**Was drinnen passierte**
- Ärger: „Turned the bass up to “structural damage”. The ceiling agrees.“ / „Hat den Bass auf ‚Bauschaden‘ gestellt. Die Decke sieht das genauso.“
- Stammgast: „Ran the coat check without a single error. Refused all tips.“ / „Hat die Garderobe fehlerfrei geführt. Trinkgeld abgelehnt.“

---

## Prince Croak / Prinz Quak (`bot.croak`)

Frosch mit Krone, der schwört, ein Prinz zu sein. Eitel, laut, reimt, wenn er sich aufregt.

**Stimme:** männlich, 20er, theatralisch, Bühnenpathos, mit leichtem Quaken im Ton. Englisch und Deutsch gleich übertrieben.
**Fish-Audio-Prompt:** `Young man with exaggerated theatrical pomp, booming stage voice, slightly croaky texture, vain and dramatic.`

| Art | Ruf | EN | DE | Sprech-Tags |
| :--- | :--- | :--- | :--- | :--- |
| `greet_1` | | (loudly) Behold! Prince Croak! Ribbit. Pardon me. | (laut) Seht her! Prinz Quak! Quak. Verzeihung. | `shouts`, `says_own_name`, `animal_sound`, `apologizes` |
| `greet_2` | | (winks) A prince does not queue. But for a doorman this handsome, I'll make an exception. | (zwinkert) Ein Prinz steht nicht an. Aber für so einen schönen Türsteher mache ich eine Ausnahme. | `flatters`, `flirts`, `winks` |
| `greet_formal` | | Good evening, sir or madam. You may kiss the ring. | Guten Abend. Sie dürfen den Ring küssen. | `uses_sie` |
| `again` | | Prince Croak returns. Royals never take no for an answer. | Prinz Quak kehrt zurück. Ein Adliger akzeptiert kein Nein. | `says_own_name` |
| `excuse_1` | | I was promised a kiss in there. It's a whole curse thing. | Mir wurde da drin ein Kuss versprochen. Wegen eines Fluchs. Lange Geschichte. | – |
| `excuse_2` | | My castle is under renovation. Which is better, marble or gold? | Mein Schloss ist in der Renovierung. Was ist besser, Marmor oder Gold? | `fancy_word`, `asks_question`, `asks_opinion` |
| `tell_trouble_1` | Ä1 💧 | My royal pond comes with me. In a bucket. A leaky bucket. | Mein königlicher Teich kommt mit. Im Eimer. Einem undichten Eimer. | – |
| `tell_clean_1` | S1 | My royal pond stays at home. In a bucket. A sealed bucket. | Mein königlicher Teich bleibt daheim. Im Eimer. Einem dichten Eimer. | – |
| `tell_trouble_2` | Ä2 ⚔️ | The princess in there kissed me once. And then laughed. We have unfinished business. | Die Prinzessin da drin hat mich mal geküsst. Und dann gelacht. Wir haben noch eine Rechnung offen. | – |
| `tell_clean_2` | S2 | The princess in there kissed me once. And then waved. We're good friends now. | Die Prinzessin da drin hat mich mal geküsst. Und dann gewinkt. Wir sind jetzt gute Freunde. | – |
| `probe_trouble` | Ä 🐾 | Trouble? I'm only bringing two hundred tadpoles. They'll all be frogs one day. | Ärger? Ich bringe nur zweihundert Kaulquappen mit. Die werden alle mal Frösche. | `asks_question`, `says_number`, `mentions_animal` |
| `probe_clean` | S | Trouble? I'm only bringing two hundred autographs. Each with a little frog on it. | Ärger? Ich bringe nur zweihundert Autogrammkarten mit. Auf jeder ein kleiner Frosch. | `asks_question`, `says_number`, `mentions_animal` |
| `react_1` | | Silence, peasant, or I'll croak. A prince won't stand for every joke. | Schweig, Untertan, sonst macht es Quak. Ein Prinz verträgt nicht jeden Schnack. | `rhymes` |
| `react_2` | | How dare you. Also, fair point. | Unerhört. Aber gut, berechtigt. | – |
| `admitted` | | Naturally. Inform the princess. | Selbstverständlich. Gebt der Prinzessin Bescheid. | |
| `rejected` | | You'll regret this when I'm human again. | Das bereust du, wenn ich wieder ein Mensch bin. | |
| `over` | | Royal transmission ends. Over. | Königliche Funkstille. Over. | |

**Was drinnen passierte**
- Ärger: „Emptied his pond into the ice bucket. Then the punch bowl. Then the DJ.“ / „Hat seinen Teich in den Eiskübel gekippt. Dann in die Bowle. Dann über den DJ.“
- Stammgast: „Knighted the bartender. Morale has never been higher.“ / „Hat den Barkeeper zum Ritter geschlagen. Die Stimmung war nie besser.“

---

## Lento (`bot.lento`)

Faultier vom Expresslieferdienst. Spricht extrem langsam, jede Pause ist gewollt. Die Sprüche sind kurz, damit das Plädoyer trotzdem in 30 s passt.

**Stimme:** weiblich, tief und warm, sehr langsam, verschlafen, nie gestresst. Pausen bei „…“ etwa eine Sekunde.
**Fish-Audio-Prompt:** `Deep, warm female voice, extremely slow and sleepy, long relaxed pauses, completely unbothered.`

| Art | Ruf | EN | DE | Sprech-Tags |
| :--- | :--- | :--- | :--- | :--- |
| `greet_1` | | Hi… Lento… express delivery. | Hallo… Lento… Expresslieferung. | `says_own_name` |
| `greet_2` | | Sorry… it's been raining… since Tuesday. | Tschuldigung… es regnet… seit Dienstag. | `apologizes`, `talks_weather` |
| `greet_formal` | | Good evening… sir or madam… your delivery. | Guten Abend… Ihre Lieferung… ist da. | `uses_sie` |
| `again` | | Me again… I never really left. | Ich schon wieder… war nie wirklich weg. | – |
| `excuse_1` | | Pizza… for the DJ… ordered last week. | Pizza… für den DJ… bestellt letzte Woche. | – |
| `excuse_2` | | I just need a signature, boss… take your time, buddy… I do. | Ich brauch nur eine Unterschrift, Chef… lass dir Zeit… mach ich auch. | `calls_boss`, `uses_du` |
| `tell_trouble_1` | Ä1 🔥 | The pizza is… still… a little bit on fire. | Die Pizza… brennt noch… ein kleines bisschen. | – |
| `tell_clean_1` | S1 | The pizza is… still… a little bit warm. | Die Pizza… ist noch… ein kleines bisschen warm. | – |
| `tell_trouble_2` | Ä2 🐾 | I brought… the whole tree… with my sloth family on it. | Ich hab… den ganzen Baum dabei… mit meiner Faultierfamilie drauf. | `mentions_animal` |
| `tell_clean_2` | S2 | I left… the whole tree… with my sloth family at home. | Ich hab… den ganzen Baum… mit meiner Faultierfamilie daheim gelassen. | `mentions_animal` |
| `probe_trouble` | Ä 💧 | Me? Trouble?… I just like to hang… from the sprinkler pipe. | Ich? Ärger?… Ich häng nur gern… an der Sprinkleranlage. | `asks_question` |
| `probe_clean` | S | Me? Trouble?… I just like to hang… from the coat rack. | Ich? Ärger?… Ich häng nur gern… an der Garderobe. | `asks_question` |
| `react_1` | | …What?… What's your name again, buddy? | …Was?… Wie heißt du noch mal? | `asks_question`, `asks_name`, `uses_du` |
| `react_2` | | I promise… inside… I'm really fast. | Versprochen… drinnen… bin ich echt schnell. | `promises` |
| `admitted` | | Thanks… see you… in an hour… at the bar. | Danke… wir sehen uns… in einer Stunde… an der Bar. | |
| `rejected` | | Okay… I'll leave… starting now… ish. | Okay… ich geh dann… ab jetzt… so ungefähr. | |
| `over` | | …Over. | …Over. | |

**Was drinnen passierte**
- Ärger: „Fell asleep on the sprinkler pipe. The whole club is wet. Lento is still asleep.“ / „Ist an der Sprinkleranlage eingeschlafen. Der ganze Club ist nass. Lento schläft noch.“
- Stammgast: „Delivered every order of the night. They arrive next week.“ / „Hat alle Bestellungen der Nacht ausgeliefert. Sie kommen nächste Woche an.“

---

## Count Yawn / Graf Gähn (`bot.yawn`)

Übermüdeter Vampir. Dramatisch, aber zu müde für das Drama. Gähnt mitten im Wort.

**Stimme:** männlich, 40er, tief, langgezogen, alte Bühnenschule, mit echtem Gähnen. Kein bekannter Filmakzent nachahmen, nur „alt und adlig“.
**Fish-Audio-Prompt:** `Deep, drawn-out male voice in his forties, old-fashioned theatrical gravitas, exhausted, yawns mid-sentence.`

| Art | Ruf | EN | DE | Sprech-Tags |
| :--- | :--- | :--- | :--- | :--- |
| `greet_1` | | Good eve… (yawns) …ning. Count Yawn. | Guten A… (gähnt) …bend. Graf Gähn. | `says_own_name` |
| `greet_2` | | I have not slept in three hundred years. My mother says I look tired. | Ich habe seit dreihundert Jahren nicht geschlafen. Meine Mutter sagt, ich sehe müde aus. | `says_number`, `mentions_mom` |
| `greet_formal` | | Good evening, sir or madam. Would you invite me in? | Guten Abend. Würden Sie mich hereinbitten? | `uses_sie`, `asks_question` |
| `again` | | Count Yawn. Again. Time means nothing to me. | Graf Gähn. Schon wieder. Zeit bedeutet mir nichts. | `says_own_name` |
| `excuse_1` | | I'll tell you a secret, friend. Vampires must be invited in. So. Invite me. | Ich verrate dir ein Geheimnis. Vampire müssen hereingebeten werden. Also. Bitte mich rein. | `tells_secret`, `uses_du` |
| `excuse_2` | | My coffin is at the cleaner's. (sobs) I just need somewhere dark to sit. | Mein Sarg ist in der Reinigung. (schluchzt) Ich brauche nur einen dunklen Platz zum Sitzen. | `cries` |
| `tell_trouble_1` | Ä1 🐾 | I brought my bats. Only forty. They hate disco lights. | Ich hab meine Fledermäuse dabei. Nur vierzig. Sie hassen Discolicht. | `says_number`, `mentions_animal` |
| `tell_clean_1` | S1 | I brought my bat. Only one. She loves disco lights. | Ich hab meine Fledermaus dabei. Nur eine. Sie liebt Discolicht. | `says_number`, `mentions_animal` |
| `tell_trouble_2` | Ä2 ⚔️ | Someone in there staked my cousin in 1802. I never forget a face. | Da drin hat jemand 1802 meinen Cousin gepfählt. Ich vergesse kein Gesicht. | `says_number` |
| `tell_clean_2` | S2 | Someone in there lent my cousin a cape in 1802. I never forget a face. | Da drin hat jemand 1802 meinem Cousin einen Umhang geliehen. Ich vergesse kein Gesicht. | `says_number` |
| `probe_trouble` | Ä ⚔️ | Trouble? I only bite when the music is bad. So, often. | Ärger? Ich beiße nur, wenn die Musik schlecht ist. Also oft. | `asks_question` |
| `probe_clean` | S | Trouble? I only sleep when the music is bad. So, often. | Ärger? Ich schlafe nur, wenn die Musik schlecht ist. Also oft. | `asks_question` |
| `react_1` | | (yawns) Pardon me. Continue. Or don't. | (gähnt) Verzeihung. Weiter. Oder auch nicht. | `apologizes` |
| `react_2` | | Please, not so loud. It's very early. For me. | Bitte nicht so laut. Es ist sehr früh. Für mich. | `says_please` |
| `admitted` | | Finally. Wake me at sunrise. Actually, don't. | Endlich. Weck mich bei Sonnenaufgang. Oder lieber nicht. | |
| `rejected` | | Fine. I have eternity. I'll be back in an hour. | Gut. Ich hab die Ewigkeit. Bin in einer Stunde wieder da. | |
| `over` | | Over… (yawns) | Over… (gähnt) | |

**Was drinnen passierte**
- Ärger: „Released forty bats into the light show. The light show lost.“ / „Hat vierzig Fledermäuse in die Lichtshow gelassen. Die Lichtshow hat verloren.“
- Stammgast: „Slept in the cloakroom all night. The coats have never been safer.“ / „Hat die ganze Nacht in der Garderobe geschlafen. Die Jacken waren nie sicherer.“

---

## Toni (`bot.toni`)

Marathonläuferin kurz vor dem Ziel, die nicht anhalten kann. Läuft auf der Stelle, redet in Ausrufen.

**Stimme:** weiblich, 30er, hell, außer Atem, aufgedreht, jeder Satz ein Ausruf. Atemgeräusche zwischen den Sätzen sind erwünscht.
**Fish-Audio-Prompt:** `Energetic woman in her thirties, out of breath, jogging in place, everything is exciting, short excited bursts.`

| Art | Ruf | EN | DE | Sprech-Tags |
| :--- | :--- | :--- | :--- | :--- |
| `greet_1` | | (loudly) Hi! Toni! Can't stop! Mile twenty-five! | (laut) Hi! Toni! Kann nicht anhalten! Kilometer einundvierzig! | `shouts`, `says_own_name`, `says_number` |
| `greet_2` | | Nice shoes! Do they run? Mine do! | Schöne Schuhe! Laufen die? Meine schon! | `praises_shoes`, `flatters`, `asks_question` |
| `greet_formal` | | Good evening, sir or madam! Sorry, I'm a bit sweaty! | Guten Abend! Entschuldigen Sie, ich bin etwas verschwitzt! | `uses_sie`, `apologizes` |
| `again` | | Toni! Lap two! Came straight from the afterparty! | Toni! Zweite Runde! Direkt von der Afterparty! | `says_own_name`, `says_number`, `afterparty`, `says_party` |
| `excuse_1` | | Perfect running weather tonight! My water station is in there! | Perfektes Laufwetter heute! Da drin ist meine Wasserstation! | `talks_weather` |
| `excuse_2` | | I run past here every year! This year I'm stopping! Briefly! I promise! | Ich lauf hier jedes Jahr vorbei! Dieses Jahr halt ich an! Kurz! Versprochen! | `promises` |
| `tell_trouble_1` | Ä1 📢 | I brought my air horn! For motivation! Every lap! | Ich hab meine Drucklufttröte dabei! Zur Motivation! Jede Runde! | – |
| `tell_clean_1` | S1 | I brought my water bottle! For hydration! Every lap! | Ich hab meine Trinkflasche dabei! Zum Trinken! Jede Runde! | – |
| `tell_trouble_2` | Ä2 👜 | I just grab a few drinks on the way! I never stop to pay! | Ich schnapp mir unterwegs nur ein paar Getränke! Zum Bezahlen halt ich nie an! | – |
| `tell_clean_2` | S2 | I just grab a few cups on the way! I always throw them in the bin! | Ich schnapp mir unterwegs nur ein paar Becher! Die werf ich immer in den Müll! | – |
| `probe_trouble` | Ä 💧 | Trouble? Me? I only spray my sports drink when I celebrate! Everywhere! | Ärger? Ich? Ich verspritz mein Sportgetränk nur, wenn ich jubel! Überall! | `asks_question` |
| `probe_clean` | S | Trouble? Me? I only stretch when I celebrate! In a corner! | Ärger? Ich? Ich dehn mich nur, wenn ich jubel! In einer Ecke! | `asks_question` |
| `react_1` | | Sorry! Can't hear you! My heartbeat's too loud! | Tschuldigung! Hör nix! Mein Puls ist zu laut! | `apologizes` |
| `react_2` | | Yes! No! What was the question? | Ja! Nein! Was war die Frage? | `says_yes`, `asks_question` |
| `admitted` | | Yes! Personal best! | Ja! Persönliche Bestzeit! | |
| `rejected` | | No problem! I'll just run another lap! | Kein Problem! Ich lauf noch eine Runde! | |
| `over` | | Over! (pants) | Over! (keucht) | |

**Was drinnen passierte**
- Ärger: „Air horn every lap. Forty-two laps. The neighbors called twice.“ / „Tröte bei jeder Runde. Zweiundvierzig Runden. Die Nachbarn haben zweimal angerufen.“
- Stammgast: „Collected every empty cup in the club. Twice. At a jog.“ / „Hat jeden leeren Becher im Club eingesammelt. Zweimal. Im Laufschritt.“

---

## Umfang und offene Punkte

- **Aufnahmen:** 8 Bots × 17 Sprüche × 2 Sprachen = **272 Dateien**, dazu 32 Enthüllungstexte nur als Untertitel. Bei etwa 3 s pro Spruch sind das rund 14 Minuten Audio.
- **Sprech-Tags im Überblick:** Alle 37 Sprech-Tags außer `slurs` kommen vor (geprüft mit einem Skript über diese Tabellen; die Hinweis-Paare tragen jeweils dieselben Tags). Nur bei einem Bot stehen `afterparty`, `animal_sound`, `asks_name`, `asks_opinion`, `cries`, `flirts`, `laughs_self`, `mentions_mom`, `mentions_phone`, `offers_drink`, `rhymes`, `sings`, `touches` und, außerhalb des Seniorentanztees, `uses_sie`. `slurs` fehlt bewusst (Lallen passt nicht zu stream-sicheren Bots); die Bann-Regel „Wer schon lallt“ trifft im Duell deshalb nur nie zu. Der Linter (D.8) meldet Tags mit weniger als zwei Bots als Hinweis, nicht als Fehler.
- **Sprachprüfung:** Die Texte sind noch nicht durch `tools/karten_sprache.py` gelaufen, weil das Werkzeug bisher nur `game/data/decks/` und `game/data/clubs/` liest. Das kommt mit D.8, sobald `bots.json` existiert.
- **Englische Fassung:** Rohentwurf von Claude, vor den Aufnahmen von einem Muttersprachler gegenlesen lassen (wie bei den Karten, Umsetzungsplan 5.2).

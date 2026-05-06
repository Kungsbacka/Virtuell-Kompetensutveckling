# BeatEngine CSV-dokumentation

Den här guiden beskriver hur BeatEngine styrs med CSV-filer. Målet är att du ska kunna bygga och justera scenarier utan att ändra kod, men ändå förstå vilka fält som finns och hur de hänger ihop.

Dokumentet är uppdelat i fyra delar:

1. Överblick och grundkoncept
2. Gemensam syntax för actions och villkor
3. Konkreta exempel
4. CSV-referens per fil

---

## Filtyper

| Fil | Syfte |
|-----|------|
| `actions.csv` | Definierar vad som kan göras |
| `barks.csv` | Idle-dialog |
| `rules.csv` | Intent → respons |
| `events.csv` | Tillståndsbaserade triggers |
| `intents.csv` | AI-instruktioner |
| `system.csv` | Inställningar |

---

## Dataflöde

1. Du skriver scenarioinnehåll i CSV-filer.
2. Unity-importen läser filerna och bygger `ScenarioData`.
3. BeatEngine kör scenariot utifrån aktivt beat, spelarens tal och scenens tillstånd.
4. Regler, events och barks pekar på actions via `ActionID`.

Arbetsflöde i Unity:

1. Redigera CSV.
2. Spara filen.
3. Markera `ScenarioData`.
4. Klicka på **Uppdatera data från alla CSV**.

![image](../screenshots/scenariodata_inspector.png)

---

## Grundkoncept

### Beat

Ett beat är ett steg eller läge i scenariot. Många rader har kolumnen `Beat`, så att de bara gäller i en viss del av scenariot.

`Beat = 0` används för regler som ska vara globala.

---

### Action

En action är den minsta exekverbara enheten i BeatEngine.

Exempel:

- spela en voice line
- starta en animation
- flytta en agent
- pausa action-kön
- skicka en broadcast-signal

Actions definieras i `actions.csv` och får ett unikt `ActionID`. Regler, events och barks använder sedan dessa id:n.

---

### Regel

En regel ligger i `rules.csv` och reagerar på spelarens tal. Spelarens tal klassas först som ett intent. BeatEngine går sedan uppifrån och ned bland aktiva regler och kör den första regel där alla villkor matchar.

Regler passar bäst för:

- svar på vad spelaren säger
- reaktioner på närvaro eller ögonkontakt vid tal
- beatbyte efter en spelarreplik

---

### Event

Ett event ligger i `events.csv` och reagerar på scenens tillstånd, inte på ett specifikt intent.

Events passar bäst för:

- något som ska hända när ett beat startar
- fallback när ingen regel matchar
- reaktion på broadcast
- reaktion på taltempo, aggressiv röst eller viskning
- händelser som triggas av agenternas `arousal`-värden
- logik som ska kontrolleras medan scenen är idle

---

### Bark

En bark ligger i `barks.csv` och används för idle-beteende. Det kan vara små repliker, animationer eller sekvenser som gör att scenen känns levande när spelaren inte driver interaktionen framåt.

Rader med samma `Beat` och `GroupID` bildar en barkgrupp. `Order` styr ordningen inom gruppen.

---

### Intent

Ett intent är AI-tolkens namn på vad spelaren försöker göra med sin replik, till exempel hälsa, avbryta, trösta eller förolämpa.

Intents definieras i `intents.csv`. Ett intent används bara i prompten om det finns en aktiv regel som använder det.

---

### Arousal

Arousal är ett numeriskt värde för agenters stress eller aktivering. Värdet kan användas i villkor, ändras av regler/events och ligga till grund för slutbetyg.

Exempel:

- `Dante:10` höjer Dantes `arousal` med 10.
- `Jazmine=60` sätter Jazmines `arousal` till 60.
- `Average>50` och `Theo<40` kan användas som villkor.

---

## Gemensam syntax

### Action-referenser

Regler, events och barks kan köra actions med dessa kolumner:

- `Action_VoiceLineID`
- `Action_AnimationID`

`Action_VoiceLineID` läggs först i kön. `Action_AnimationID` kan innehålla en eller flera action-id:n.

Syntax i `Action_AnimationID`:

| Tecken | Betydelse | Exempel |
|--------|-----------|---------|
| `;` | Actions körs i samma sekvensdel | `LookAt_Camera;Wave` |
| `>` | Nästa action väntar tills tidigare del är klar | `Wave>Pause_1>Say_Hello` |

Exempel:

```text
LookAt_Camera;Wave>Pause_1>Say_Hello
```

Det betyder: titta på spelaren och vinka, vänta sedan en sekund, säg sedan repliken.

---

### LookAt

`LookAt` används i regler, events och barks för att styra blickar under uppspelning.

Format:

```text
Agent:Target
```

Flera värden separeras med semikolon:

```text
Dante:Camera;Jazmine:Dante
```

---

### Villkor

Villkor används i:

- `Presence` och `EyeContact` i `rules.csv` (delvis)
- `AdditionalCondition` i `rules.csv`
- `Condition` i `events.csv`
- `Condition` i `barks.csv`

Operatorer:

| Operator | Betydelse | Exempel |
|----------|-----------|---------|
| `&` | OCH | `IsNpcIdle & !IsUserTalking` |
| `\|` | ELLER | `Dante\|Jazmine` |
| `!` | INTE | `!NpcIdleTimer` |
| `>` / `<` | Större än / mindre än | `BarkTimer>10` |
| `>=` / `<=` | Större/mindre eller lika med | `Average>=50` |
| `=` / `==` | Lika med | `Beat=2` |

Om ett numeriskt villkor saknar operator tolkas det som `=1`. Exempel: `OnIdleTick` betyder `OnIdleTick=1`.

---

### Variabler i villkor

| Variabel | Beskrivning | Exempel |
|----------|-------------|---------|
| Agentnamn | Agentens `arousal`-värde | `Dante>40` |
| `Average` | Medelvärde för `arousal` | `Average<30` |
| `IsUserTalking` | Spelaren pratar just nu | `!IsUserTalking` |
| `IsNpcIdle` | Ingen NPC-action pågår | `IsNpcIdle` |
| `NpcIdleTimer` | Tid som NPC varit idle i nuvarande beat | `NpcIdleTimer>5` |
| `BeatTimer` | Tid i nuvarande beat | `BeatTimer>15` |
| `BarkTimer` | Tid sedan senaste bark | `BarkTimer>10` |
| `Beat` | Nuvarande beat | `Beat=3` |
| `Whisper` | Spelarens röst klassades som viskning | `Whisper` |

---

### Event-signaler

I `events.csv` skrivs signaler i kolumnen `Condition`. Flera delvillkor kan separeras med semikolon. Alla måste vara sanna.

| Signal / villkor | Beskrivning | Exempel i `Condition` |
|------------------|-------------|-----------------------|
| `OnBeatStart` | Nytt beat har precis börjat | `OnBeatStart` |
| `OnBeatEnd` | Nuvarande beat avslutas | `OnBeatEnd` |
| `OnIdleTick` | Scenariot är idle, utvärderas ungefär en gång per sekund | `OnIdleTick` |
| `OnNoMatchingRule` | Spelaren pratade men ingen regel passade | `OnNoMatchingRule` |
| `OnSpeechPresence` | Närvaro detekterades vid tal | `OnSpeechPresence:Dante` |
| `OnSpeechEyeContact` | Ögonkontakt detekterades vid tal | `OnSpeechEyeContact:Dante` |
| `OnWordCount` | Antal ord i senaste transkribering | `OnWordCount>5` |
| `OnWordsPerSecond` | Taltempo | `OnWordsPerSecond>2` |
| `OnAggressiveVoice` | Rösten klassades som aggressiv | `OnAggressiveVoice` |
| `OnWhisper` | Spelaren viskade | `OnWhisper` |
| `Broadcast` | En namngiven broadcast har tagits emot | `Broadcast:AlarmButtonPressed` |
| `Post` | En broadcast har tagits emot tidigare | `Post:EraserTaken` |

---

### ResourceName-specialfall

`ResourceName` i `actions.csv` kan innehålla dynamiska värden.

| Syntax | Betydelse | Exempel |
|--------|-----------|---------|
| `[[abc]]` | Slumpar ett tecken ur gruppen | `Suck_[[123]]` kan bli `Suck_1`, `Suck_2` eller `Suck_3` |
| `[arousal:a\|b\|c]` | Väljer värde utifrån `arousal` från låg till hög | `[arousal:Calm\|Neutral\|Upset]` |
| | Kombination av ovanstående | `[arousal:Neutral_[[123]]\|Upset_[[12]]]` |

Om en action har en `Character` används den agentens `arousal`. Annars används medelvärdet av alla agenter.

---

## Konkreta exempel

### Exempel 1: Spelaren lugnar en agent (Rule)

Om spelaren står nära Dante, tittar på honom och säger något lugnande medan Dante är stressad:

* **Beat**: `2`
* **Intent**: `CalmDown`
* **Presence**: `Dante`
* **EyeContact**: `Dante`
* **AdditionalCondition**: `Dante>50`
* **LookAt**: `Dante:Camera`
* **Action_VoiceLineID**: `Dante_CalmsDown_01`
* **Action_AnimationID**: `Dante_Breathe>Pause_1>Dante_Nod`
* **ArousalChanges**: `Dante:-15`
* **NextBeat**: `3`

---

### Exempel 2: Starta ett beat med en introduktion (Event)

När beat 1 startar tittar Jazmine på spelaren, vinkar och säger sin introduktion:

* **EventID**: `Beat1_Intro`
* **Beat**: `1`
* **Condition**: `OnBeatStart`
* **LookAt**: `Jazmine:Camera`
* **Action_AnimationID**: `Jazmine_Wave>Pause_1>Jazmine_Intro_01`
* **TriggerCooldown**: `0`
* **IgnoreQueue**: `0`

---

### Exempel 3: Fallback när ingen regel matchar (Event)

Om spelaren säger något som inte matchar en regel kan en agent be spelaren förtydliga:

* **EventID**: `NoMatch_Clarify`
* **Condition**: `OnNoMatchingRule`
* **Action_VoiceLineID**: `Guide_CanYouRepeat_01`
* **Action_AnimationID**: `Guide_Confused`
* **TriggerCooldown**: `5` (kan bara triggas var 5e sekund)
* **IgnoreQueue**: `0`

---

### Exempel 4: NPC:er pratar med varandra (Bark)

Två rader med samma beat och grupp körs som en sekvens när bark-timern triggar:

* **Beat**: `1`, **GroupID**: `10`, **Order**: `1`, **Action_VoiceLineID**: `Dante_Smalltalk_01`
* **Beat**: `1`, **GroupID**: `10`, **Order**: `2`, **Action_VoiceLineID**: `Jazmine_Smalltalk_Response_01`

---

### Exempel 5: En bark med villkor (Bark)

En arg idle-kommentar spelas bara om Jazmines `arousal` är över 70:

* **Beat**: `2`
* **GroupID**: `20`
* **Order**: `1`
* **Condition**: `Jazmine>70`
* **Action_AnimationID**: `Jazmine_LookAround>Jazmine_AngryComment_01`

---

## CSV-referens

### `actions.csv`

`actions.csv` definierar alla actions som andra filer kan använda.

#### Kolumner

| Kolumn | Beskrivning |
|--------|-------------|
| `ActionID` | Unikt id. Rader utan `ActionID` ignoreras. Dubbletter ignoreras och loggas som fel. |
| `ActionType` | Typ av action. Se tabellen nedan. |
| `Character` | Agenten som actionen gäller. Kan lämnas tom för globala actions. |
| `ResourceName` | Resurs eller parameter. `.wav` är inte nödvändig att inkludera på ljudfiler. |

---

#### ActionTypes

| ActionType | Character | ResourceName | Kommentar |
|------------|-----------|--------------|-----------|
| `VoiceLine` | Agent | Ljudfilens namn | Spelar en voice line. |
| `Animation` | Agent | Animationsnamn | Väntar normalt tills animationen är klar. |
| `AsyncAnimation` | Agent | Animationsnamn | Startar animation utan att blockera nästa action. |
| `MoveToPosition` | Agent | GameObject | Flyttar med rörelse. |
| `Teleport` | Agent eller `Camera` | GameObject | Flyttar direkt. |
| `EnableTeleport` |  |  | Aktiverar spelarens teleport. |
| `DisableTeleport` |  |  | Inaktiverar spelarens teleport. |
| `Disable` |  | GameObject | Inaktiverar objekt. |
| `Broadcast` |  | Broadcast-namn | Skickar signal till andra system. |
| `Timeline` |  | GameObject med Timeline | Startar Timeline. |
| `LookAt` | Agent | `Target;Duration:s;Layer:n` | Asynkron blickstyrning med mål, tid (frivillig) och prioritet (frivillig). |
| `DefaultLookAt` | Agent | `Target;Duration:s` | Som `LookAt`, men med lägre standardprioritet. |
| `Pause` |  | Antal sekunder | En action som tar upp tid men inte syns |
| `EndScenario` |  |  | Triggar feedbackskärmen. |
| `FadeOut` |  |  | Fade till svart, asynkront. |
| `FadeIn` |  |  | Fade från svart, asynkront. |
| `FadeOutSync` |  |  | Fade till svart, synkront. |
| `FadeInSync` |  |  | Fade från svart, synkront. |
| `PauseBarkTimer` |  |  | Pausar timer för idle-barks. |
| `ResumeBarkTimer` |  |  | Återupptar timer för idle-barks. |
| `StopAllVoiceLines` |  |  | Stoppar alla pågående agentljud. |
| `ClearQueue` |  |  | Rensar action-kön. |
| `StopTimelines` |  |  | Stoppar alla pågående timelines. |

---

### `rules.csv`

`rules.csv` kopplar spelarens intent till respons. Regler matchas uppifrån och ned. Den första matchande regeln körs.

#### Kolumner

| Kolumn | Beskrivning |
|--------|-------------|
| `Beat` | Beat där regeln gäller. `0` betyder global regel. |
| `Intent` | Intent som måste matcha spelarens tal. Regeln importeras bara om `Intent` har värde. |
| `Presence` | Krav på vem spelaren är nära vid tal. Stödjer `&`, `\|` och `!`. |
| `EyeContact` | Krav på vem spelaren tittar på vid tal. Stödjer `&`, `\|` och `!`. |
| `MostRelevant` | Krav på objekt/agent som AI:n bedömde som mest relevant. |
| `Whisper` | `1` kräver viskning, `0` kräver att det inte är viskning. Tomt fält om det inte spelar någon roll |
| `LookAt` | Blickstyrning under uppspelning av regelns actions. Flera värden separeras med `;`. |
| `Player_FeedbackForEvaluation_Pos` | Positiv feedbacktext/data för utvärdering. |
| `Player_FeedbackForEvaluation_Neg` | Negativ feedbacktext/data för utvärdering. |
| `AdditionalCondition` | Extra villkor, till exempel `Dante>50`. |
| `Action_VoiceLineID` | ActionID för voice line. Läggs först i action-kön. |
| `Action_AnimationID` | Övriga action-id:n. Använd `;` och `>` för att styra sekvens. |
| `ArousalChanges` | Ändrar `arousal`. Flera värden separeras med `;`. |
| `NextBeat` | Beat som ska bli aktivt efter matchning. |
| `ChangeBeatBeforeAction` | `1` byter beat innan actions körs. Annars byts beat efteråt. |

---

### `events.csv`

`events.csv` triggar actions utifrån tillstånd i scenen. Events kan matcha signaler som `OnBeatStart`, `OnIdleTick`, `Broadcast:Name` eller numeriska villkor.

#### Kolumner

| Kolumn | Beskrivning |
|--------|-------------|
| `EventID` | Unikt id för eventet. Eventet importeras bara om `EventID` har värde. |
| `Beat` | Beat där eventet gäller. |
| `Condition` | Ett eller flera villkor. Till exempel `OnAggressiveVoice & Dante>80`. |
| `TriggerCooldown` | Minsta tid i sekunder innan samma event får triggas igen. |
| `IgnoreQueue` | `1` gör att eventet kan köras direkt och ignorera normal kölogik. |
| `LookAt` | Blickstyrning under uppspelning. Flera värden separeras med `;`. |
| `Action_VoiceLineID` | ActionID för voice line. Läggs först i action-kön. |
| `Action_AnimationID` | Övriga action-id:n. Använd `;` och `>` för att styra sekvens. |
| `ArousalChanges` | Ändrar `arousal`. Flera värden separeras med `;`. |
| `NextBeat` | Beat som ska bli aktivt efter eventet. |
| `ChangeBeatBeforeAction` | `1` byter beat innan actions körs. Annars byts beat efteråt. |
| `Player_FeedbackForEvaluation_Pos` | Positiv feedbacktext/data för utvärdering. |
| `Player_FeedbackForEvaluation_Neg` | Negativ feedbacktext/data för utvärdering. |
| `SkipDebugLog` | `1` hoppar över debugloggning för eventet. |

---

### `barks.csv`

`barks.csv` skapar idle-sekvenser. En barkgrupp består av rader med samma `Beat` och `GroupID`.

#### Kolumner

| Kolumn | Beskrivning |
|--------|-------------|
| `Beat` | Beat där barken gäller. Rader med `Beat = 0` importeras inte som bark. |
| `GroupID` | Grupp-id. Rader med samma `Beat` + `GroupID` bildar en sekvens. |
| `Order` | Ordning inom gruppen. Lägre siffra spelas först. |
| `Condition` | Villkor som måste vara sant för raden. |
| `LookAt` | Blickstyrning under uppspelning. Flera värden separeras med `;`. |
| `ExecutionLimit` | Max antal gånger gruppen får köras. Om flera rader anger värde används lägsta positiva värde. |
| `Action_VoiceLineID` | ActionID för voice line. Läggs först i action-kön. |
| `Action_AnimationID` | Övriga action-id:n. Använd `;` och `>` för att styra sekvens. |

---

### `intents.csv`

`intents.csv` bygger systemprompten som tolkar spelarens tal.

#### Struktur

| Position | Innehåll |
|----------|----------|
| Rad 1 | Ignoreras. |
| Rad 2, kolumn 0 | `instructionsStart`, början av prompten. |
| Rad 2, kolumn 1 | `instructionsEnd`, slutet av prompten. |
| Rad 3 | Ignoreras. |
| Rad 4+ | En intent per rad. |

#### Kolumner från rad 4

| Kolumn | Beskrivning |
|--------|-------------|
| `Namn` | Intentnamn. Måste matcha `Intent` i `rules.csv`. |
| `Färg` | Färg/visuell markering för intentet. Kan vara `green`, `red` eller `black` |
| `Kort beskrivning` | Kort sammanfattning. Används som förklaring till spelaren. |
| `Beskrivning` | Instruktion till AI:n. |
| `Exempel` | Exempel på spelarrepliker till AI:n. |

Viktigt:

- Tomma intentnamn ignoreras.
- Dubbletter ignoreras.
- Namn måste hållas konsekventa mellan `intents.csv` och `rules.csv`.

---

### `system.csv`

`system.csv` sätter globala inställningar för scenariot. Filen läses som `Parameter,Värde`. Endast de två första kolumnerna används.

#### Parametrar

| Parameter | Effekt |
|-----------|--------|
| `BarkIntervalMin` | Kortaste slumpade tid i sekunder mellan barks. |
| `BarkIntervalMax` | Längsta slumpade tid i sekunder mellan barks. |
| `NearDistanceMeters` | Avstånd för vad som räknas som närvaro vid tal. |
| `EyeContactAngleDeg` | Vinkel för vad som räknas som ögonkontakt vid tal. |
| `MaxQueueAge` | Hur länge en köad post får ligga innan den kan kasseras om nytt material inkommer. |
| `StarRatingThresholds` | Gränsvärden för slutbetyg baserat på `arousal`, till exempel `20;40;60;80;100`. |
| `ArousalValues` | Startvärden för agenters `arousal`, till exempel `Dante:0;Jazmine:10`. |
| `FirstBeat` | Beat-ID som scenariot börjar på. |

---

## Felsökning

Tryck på `A` och `X` samtidigt på handkontrollerna för att visa debugloggen i spelet.

### Inget händer

- Kontrollera att CSV-filerna har importerats i `ScenarioData`.
- Kontrollera att `ActionID` finns i `actions.csv`.
- Kontrollera att rätt beat är aktivt.

---

### En regel matchar inte

- Kontrollera `Presence`, `EyeContact`, `Whisper` och `AdditionalCondition`.
- Kontrollera att intentet finns i `intents.csv`.
- Kom ihåg att första matchande regel används.

---

### Ett event triggas inte

- Kontrollera `Condition`.
- Kontrollera `Beat`.
- Kontrollera om `TriggerCooldown` fortfarande är aktiv.
- För broadcast: kontrollera exakt namn efter `Broadcast:`.

---

### En bark spelas inte

- Kontrollera att `Beat` inte är `0`.
- Kontrollera att `GroupID` och `Order` är ifyllda.
- Kontrollera `ExecutionLimit`.
- Kontrollera att bark-timern inte är pausad.

---

## Implementationsnoteringar

- Undvik att byta namn på befintliga kolumner eftersom importen förväntar sig dessa rubriker.
- Egna anteckningskolumner kan läggas till så länge de inte kolliderar med systemets kolumnnamn.
- Kod för tolkning och hantering av CSV-filer, den så kallade `BeatEngine`, finns under `Assets/Scripts/Core/BeatEngine`.

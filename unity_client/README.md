# Virtuell Kompetensutveckling

Unity-projekt för VR-baserad kompetensutveckling på Meta Quest. Projektet innehåller scenarier där spelaren interagerar med NPC:er via tal, medan BeatEngine styr dialog, actions, händelser och progression.

## Innehåll

- [Krav](#krav)
- [Snabbstart](#snabbstart)
- [Konfiguration](#konfiguration)
- [Projektstruktur](#projektstruktur)
- [Scenarier och BeatEngine](#scenarier-och-beatengine)
- [Huvudmeny](#huvudmeny)
- [Viktiga skript](#viktiga-skript)
- [Unity-paket och externa tillgångar](#unity-paket-och-externa-tillgångar)
- [Externa resurser för open source-versionen](#externa-resurser-för-open-source-versionen)
- [Bygga till Meta Quest](#bygga-till-meta-quest)
- [Skapa keystore i Unity](#skapa-keystore-i-unity)
- [Felsökning](#felsökning)
- [Dokumentation](#dokumentation)

## Krav

### Obligatoriskt

- **Git**
- **Git LFS** för stora binära filer, till exempel modeller, texturer, ljud och video
- **Unity Hub**
- **Unity Editor 6000.3.10f1**
- **Android Build Support** i Unity, inklusive Android SDK/NDK och OpenJDK
- **Meta Quest-headset** för VR-testning på målplattformen

### Rekommenderat

- **Visual Studio 2022**, **Visual Studio Code**, **Cursor** eller annan C#-kompatibel IDE
- **Meta Quest Developer Hub** eller `adb` för installation, loggar och felsökning på headset

## Snabbstart

1. Klona projektet:

   ```bash
   git clone <repository-url>
   cd <repository-folder>
   ```

2. Säkerställ att Git LFS är installerat och hämta stora filer:

   ```bash
   git lfs install
   git lfs pull
   ```

3. Skapa en `.env`-fil i projektroten. Se [Konfiguration](#konfiguration).
4. Öppna projektet i Unity Hub med **Unity 6000.3.10f1**.
5. Låt Unity importera projektet färdigt innan du öppnar scener eller bygger.
6. Öppna en scen från `Assets/Scenes`, till exempel `LoadingRoom`, `Classroom` eller `GroupHome`.

## Konfiguration

Projektet använder en `.env`-fil i projektroten för API-inställningar till röst- och intent-analys. Filen ignoreras av Git och ska inte checkas in.

```env
API_URL=<URL till server för röst- och AI-analys>
API_KEY=<API-nyckel>
```

| Nyckel | Användning |
|--------|------------|
| `API_URL` | Endpoint som `VoiceApiClient` skickar ljud till. |
| `API_KEY` | API-nyckel som skickas i headern `X-API-Key`. |

## Projektstruktur

| Sökväg | Innehåll |
|--------|----------|
| `Assets/Scenes` | Unity-scener. Build Settings inkluderar `LoadingRoom`, `Classroom` och `GroupHome`. |
| `Assets/Scripts` | Runtime- och editor-kod. |
| `Assets/Scripts/Core` | Gemensam logik för BeatEngine, agents, actions, voice, audio och scenarioflöden. |
| `Assets/Scripts/MainMenuGraph` | Grafbaserat system för huvudmenyn i `LoadingRoom`. |
| `Assets/Scripts/Scenarios` | Scenariospecifik kod, till exempel classroom- och group home-flöden. |
| `Assets/Resources` | Resurser som laddas vid runtime, bland annat scenario-CSV, ikoner och ljud. |
| `Assets/Resources/ScenarioData` | CSV-filer som beskriver scenariernas beats, regler, events, actions, barks, intents och systeminställningar. |
| `Assets/Timeline` | Timelines, signals och relaterade konfigurationer. |
| `Assets/Characters` | Karaktärer, riggar, animationer och relaterade assets. |
| `Assets/3d models` | Miljömodeller, texturer och material. |
| `docs` | Projektdokumentation. |
| `Packages` | Unity package manifest och låsfil. |
| `ProjectSettings` | Unity-projektets editor-, build- och XR-inställningar. |

## Scenarier och BeatEngine

BeatEngine är projektets system för att styra scenarioflöden via data i CSV-filer. Målet är att scenarioinnehåll ska kunna ändras utan att behöva ändra C#-kod.

### Grundbegrepp

| Begrepp | Beskrivning |
|---------|-------------|
| Beat | Nuvarande fas eller tillstånd i scenariot. Regler, events och barks kan vara kopplade till ett specifikt beat. |
| Action | Exekverbar instruktion, till exempel spela ljud, starta animation, flytta agent, vänta, tona bild eller skicka broadcast. |
| Rule | Regel som reagerar på spelarens tal. Talet klassas som ett intent och matchas mot aktiva regler. |
| Event | Tillståndsbaserad trigger som kan köras när villkor uppfylls. |
| Bark | Idle-dialog eller sekvens som spelas upp återkommande medan ett beat är aktivt. |
| Intent | Klassning av vad spelaren säger. Används av regler och i systemprompten till röst-/AI-tjänsten. |
| Agent | NPC som kan tala, animera, flytta sig, byta fokus och reagera på BeatEngine-logik. |
| Arousal | Agentens stress- eller aktiveringsnivå på skalan `0`-`100`. Används i villkor och för att välja rätt stämning i ljud och animationer. |

### CSV-arbetsflöde

Scenarioinnehåll ligger i `Assets/Resources/ScenarioData`. Varje scenario har CSV-filer för:

- `actions.csv`: actions som BeatEngine kan köra.
- `barks.csv`: idle-dialog och bark-sekvenser.
- `rules.csv`: intentbaserade regler.
- `events.csv`: triggers som baseras på tillstånd.
- `intents.csv`: intentdefinitioner och AI-instruktioner.
- `system.csv`: scenarioinställningar, till exempel bark-intervall och arousalgränser.

Arbetsflöde i Unity:

1. Redigera relevant CSV-fil.
2. Spara filen.
3. Markera scenariots `ScenarioData`-asset, till exempel `ClassroomScenarioData` eller `GroupHomeScenarioData`.
4. Klicka på **Uppdatera data från alla CSV** i Inspector.
5. Kör gärna **Validera importerad data (OFULLSTÄNDIG)** för att fånga vanliga fel.

Fullständig CSV-dokumentation finns i [`docs/beatengine-csv.md`](docs/beatengine-csv.md).

## Huvudmeny

Huvudmenyn körs i `LoadingRoom` och byggs med ett grafbaserat system i `Assets/Scripts/MainMenuGraph`.

Den graf som används är `Assets/Scripts/MainMenuGraph/LoadingMenuGraph.mmenugraph`. Grafen importeras av `MainMenuImporter` till en `RuntimeMainMenuGraph`, som sedan läses av `MainMenuManager` i scenen. `MainMenuManager` renderar grafens meny-noder, hanterar tillbaka-knappen, kör action-noder och laddar scener via grafens `LoadSceneNode`.

Exempel på nodtyper i systemet:

- `StartNode`: pekar ut startflöde och huvudmenynod.
- `MainMenuNode`: beskriver en menyvy och vilka UI-element som ska visas.
- `LoadSceneNode`: laddar en Unity-scen.
- `VoiceCalibrationNode`: kör röstkalibrering innan användaren går vidare.
- `TimerNode`: väntar en angiven tid och fortsätter sedan i grafen.

## Viktiga skript

| Skript | Ansvar |
|--------|--------|
| `Assets/Scripts/Core/BeatEngine/Runtime/BeatEngine.cs` | Kärnan i beat-logiken. Håller reda på aktivt beat, köar och exekverar regler/events, triggar barks och bygger systemprompten. |
| `Assets/Scripts/Core/BeatEngine/BeatController.cs` | Brygga mellan BeatEngine och resten av spelet. Tar emot callbacks och skickar vidare händelser till scenario-, agent- och UI-system. |
| `Assets/Scripts/Core/BeatEngine/Editor/ScenarioDataEditor.cs` | Unity-editorverktyg för att importera CSV-data till `ScenarioData`. |
| `Assets/Scripts/Core/BeatEngine/Editor/ScenarioDataValidator.cs` | Validering av importerad scenario- och BeatEngine-data. |
| `Assets/Scripts/Core/BeatEngine/Shared/ScenarioData.cs` | ScriptableObject som håller importerade regler, events, barks, actions, intents och systeminställningar. |
| `Assets/Scripts/Core/Actions/ActionManager.cs` | Central punkt som delegerar ut actions till rätt komponenter. |
| `Assets/Scripts/Core/Agents/BaseAgent.cs` | Basklass för NPC:er med stöd för audio, animation, rörelse, fokus och arousal. |
| `Assets/Scripts/Core/Voice/VoiceApiClient.cs` | Skickar inspelat ljud till API:t och tar emot transkription, intent och namn. |
| `Assets/Scripts/Core/Scenario/ScenarioController.cs` | Basklass för scenariospecifikt flöde som inte enbart styrs av BeatEngine. |
| `Assets/Scripts/Core/Scenario/ScenarioMenu.cs` | Basklass för scenariomenyer. |
| `Assets/Scripts/MainMenuGraph/Runtime/MainMenuManager.cs` | Runtime-kontroller för huvudmenyn i `LoadingRoom`. |
| `Assets/Scripts/MainMenuGraph/Editor/MainMenuImporter.cs` | Importerar `.mmenugraph`-grafen till runtime-data. |

## Unity-paket och externa tillgångar

De viktigaste paketen finns i `Packages/manifest.json`.

| Paket | Syfte |
|-------|-------|
| `com.meta.xr.sdk.all` | Meta XR SDK för Quest-integration. |
| `com.unity.xr.openxr` | OpenXR-stöd. |
| `com.unity.xr.interaction.toolkit` | XR-interaktioner. |
| `com.unity.render-pipelines.universal` | Universal Render Pipeline. |
| `com.unity.ai.navigation` | Navigation och `NavMeshAgent`-stöd. |
| `com.unity.timeline` | Timeline-stöd. |
| `com.unity.graphtoolkit` | Graph Toolkit, bland annat för huvudmenyverktyg. |
| `com.soupday.cc3_unity_tools` | Import och hantering av Character Creator-karaktärer. |
| `xyz.candycoded.env` | Läser `.env`-filen. |
| `com.boxqkrtm.ide.cursor` | Cursor IDE-integration. |

### Asset Store

Projektet innehåller `Assets/Real Stars Skybox`, baserat på [Real Stars Skybox Lite](https://assetstore.unity.com/packages/3d/environments/sci-fi/real-stars-skybox-lite-116333).

## Externa resurser

Projektet saknar vissa köpta eller licensierade 3D-modeller, animationer, texturer och andra assets. I [`docs/external-assets.md`](docs/external-assets.md) finns länkar till de externa resurserna och information om vilka delar som kan behöva hämtas, köpas eller ersättas enligt respektive leverantörs licensvillkor.

## Bygga till Meta Quest

1. Öppna **File > Build Profiles** eller **File > Build Settings** i Unity.
2. Välj Android/Meta Quest som målplattform.
3. Kontrollera att följande scener är inkluderade och aktiverade:
   - `Assets/Scenes/LoadingRoom.unity`
   - `Assets/Scenes/Classroom.unity`
   - `Assets/Scenes/GroupHome.unity`
4. Kontrollera Player Settings:
   - **Minimum API Level**: `32` eller högre.
   - **Target API Level**: samma eller högre än Minimum API Level.
   - XR/OpenXR och Meta Quest-stöd ska vara aktiverat enligt projektets XR-inställningar.
   - Under **Publishing Settings**, kontrollera att rätt keystore är vald om builden ska signeras för installation eller distribution.
5. Anslut headsetet och välj det som **Run Device**.
6. Klicka på **Build** eller **Build And Run**.

## Skapa keystore i Unity

Android-byggen som ska installeras eller distribueras behöver signeras med en release-keystore. Om du inte redan har en så kan du skapa en direkt i Unity.

1. Öppna **Edit > Project Settings > Player > Android/Meta Quest > Publishing Settings**.
2. Aktivera **Custom Keystore**.
3. Klicka på **Keystore Manager** och välj **Create New > Anywhere**.
4. Ange lösenord för keystore och skapa en key/alias med eget lösenord.
5. Välj den skapade `.keystore`-filen och aliaset i **Publishing Settings**.
6. Spara lösenord och keystore på en säker plats. Utan samma keystore går det inte att uppdatera en redan signerad release-build.

## Felsökning

| Problem | Kontrollera |
|---------|-------------|
| Saknade texturer, modeller eller ljud | Kör `git lfs pull` och kontrollera att Git LFS är installerat. |
| `API_URL or API_KEY is not set in .env file` | Skapa `.env` i projektroten och fyll i `API_URL` och `API_KEY`. |
| Röstinput ger inget intent | Kontrollera `.env`, nätverksåtkomst, API-servern och Unity Console-loggar från `VoiceApiClient`. |
| CSV-ändringar syns inte i spelet | Importera om scenariots CSV-data via `ScenarioData`-assetens Inspector. |
| Build till Quest misslyckas | Kontrollera Android Build Support, SDK/NDK/OpenJDK, API Level och att headsetet är i utvecklarläge. |
| Scenario beter sig oväntat | Kör CSV-import och validering på relevant `ScenarioData`-asset. |

## Dokumentation

- [`docs/beatengine-csv.md`](docs/beatengine-csv.md) beskriver BeatEngine-formatet och hur CSV-filerna styr scenarier.
- [`docs/external-assets.md`](docs/external-assets.md) listar externa assets som inte ingår i open source-versionen och var användare kan hitta dem.
- Unitys importerade paket och exakta versioner finns i `Packages/manifest.json`.

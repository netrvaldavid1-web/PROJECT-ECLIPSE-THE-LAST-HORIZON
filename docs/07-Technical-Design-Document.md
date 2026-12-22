# 07 – Technical Design Document

**Stav dokumentu:** Návrh v1.0
**Související:** 08 Multiplayer Architecture, 09 Database Design, 12 Testing Strategy

Každá volba technologie má uvedený důvod. Pokud se nějaký předpoklad ukáže jako chybný, zapíše se změna do `00-Index-a-rozhodnuti.md`.

---

## 1. Technologický základ

| Oblast | Volba | Důvod |
|---|---|---|
| Engine | **Unity 6.7 LTS (6000.7.1f1)** | Rozhodnutí vedoucího projektu (R-001). Agent ho umí přímo ovládat a testovat; podporuje PC, konzole i mobily z jednoho projektu; nižší nároky na hardware vývojového PC (16 GB RAM). |
| Render pipeline | **URP** | Jediná pipeline Unity, která pokrývá PC, konzole i mobily z jednoho obsahu (HDRP mobily nepodporuje). Realismus řešíme kvalitními assety, světlem (Adaptive Probe Volumes, reflection probes) a kvalitativními úrovněmi. |
| Jazyk | **C#** | Nativní jazyk Unity. Žádný vizuální skriptovací jazyk pro herní logiku (horší verzování a testovatelnost). |
| Vstup | **Input System** (balíček v projektu) | Jednotné ovládání klávesnice, gamepadu a dotyku, přemapování. |
| Síť | **Netcode for GameObjects + Unity Transport** | Oficiální řešení Unity pro malý počet hráčů (10), server-autoritativní model, podpora dedikovaného serveru. Detail v 08. |
| Kamery | **Cinemachine 3** (v projektu) | 1./3. osoba, filmové sekvence. |
| Lokalizace | **Unity Localization** | Tabulky textů a assetů CZ/EN, výběr jazyka za běhu. |
| Obsah na vyžádání | **Addressables** | Streamování assetů, menší instalace, platformní varianty. |
| AI pohybu | **AI Navigation** (NavMesh) | Oficiální balíček pro navigaci NPC a zvířat. |
| UI | **UI Toolkit** (menu, HUD), uGUI jen pro prvky ve světě | Viz 10 UI/UX. |
| Testy | **Unity Test Framework** (EditMode, PlayMode) | Automatizované testy, běh v CI i přes CLI. |
| Ovládání editoru agentem | **Unity CLI + com.unity.pipeline** (v projektu) | Kompilace, testy, Play Mode, screenshoty bez ručního klikání. |
| 3D tvorba | **Blender 5.3** (+ MCP), knihovna **Poly Haven (CC0)** | Modely, úpravy, textury, HDRI. |
| Lidské postavy | **Microsoft Rocketbox (MIT)** → Blender → FBX | Volné modely s kostrou, mimikou a animacemi (R-017). |
| Audio | Unity Audio + Audio Mixer; prototypové zvuky/hlasy přes **ElevenLabs** | Žádný middleware na začátku (nižší složitost); případný přechod na FMOD/Wwise se zváží ve fázi 6 a zapíše jako rozhodnutí. |
| Backend | **ASP.NET Core (C#)** + **PostgreSQL** | Stejný jazyk jako hra (sdílené datové modely), PostgreSQL podle zadání; spolehlivé, zdarma. |
| Identita hráčů | **Unity Authentication (UGS)** | Multiplatformní přihlášení a propojení účtů mezi platformami. Backend ověřuje token identity. |
| Hlas | **Vivox (UGS)** | Hlasový chat s blízkostí a kanály; integrace s Unity. |
| Verzování | **Git + GitHub**, později **Git LFS** pro binární assety | Už nastaveno. LFS zapneme před prvními velkými assety. |
| CI | **GitHub Actions** | Testy a buildy; Unity licence jen přes tajné proměnné. |

## 2. Struktura projektu

```
Assets/
  _Project/
    Art/            Models/ Materials/ Textures/ Shaders/ VFX/
    Audio/          Music/ SFX/ Ambience/ Dialogue/{cs,en}/
    Animation/      Humanoid/ Animals/ Vehicles/
    Characters/     Player/ Story/ NPC/
    Data/           Quests/ Dialogues/ Items/ Factions/ Config/ (ScriptableObjects)
    Localization/
    Prefabs/
    Scenes/         Boot/ Menu/ World/{Region}/{Cell}/ Interiors/ Test/
    Scripts/
      Runtime/      Core/ Gameplay/ AI/ Network/ World/ UI/ Save/ Audio/ ...
      Editor/
    UI/             UXML/ USS/ Icons/
    Tests/          EditMode/ PlayMode/
  ThirdParty/       (jen s uvedenou licencí)
Server/             (backend – samostatný .NET projekt, mimo Assets)
docs/
```

- **Assembly Definitions** pro každý modul (Core, Gameplay, Network, World, UI, Save, AI, Tests). Rychlejší kompilace a jasné závislosti.
- **Pojmenování assetů:** `SM_` statický model, `SK_` model s kostrou, `M_` materiál, `T_` textura (`_BC`, `_N`, `_MASK`), `A_` animace, `SFX_`, `MUS_`, `VO_`, `PF_` prefab, `SO_` ScriptableObject. Detail v Art Bible.

## 3. Architektura kódu

### 3.1 Principy
1. **Data mimo kód.** Úkoly, dialogy, předměty, frakce a nastavení jsou data (ScriptableObjects + JSON pro dialogy), ne kód.
2. **Server-autoritativní logika od prvního dne.** Herní pravidla běží ve „službách“, které v sólu spouští lokální host a v multiplayeru server. Klient posílá jen záměry („chci otevřít dveře“), ne výsledky.
3. **Oddělení simulace a prezentace.** Stav (data) je oddělený od vizuálu (animace, efekty, UI), aby šel testovat bez scény.
4. **Testovatelnost.** Jádro logiky v čistých C# třídách bez závislosti na `MonoBehaviour`, testované EditMode testy.

### 3.2 Hlavní systémy

| Systém | Odpovědnost | Kde běží |
|---|---|---|
| `GameBootstrap` | Start, načtení konfigurace, služby, výběr režimu (sólo / host / klient / dedikovaný server) | všude |
| `WorldStreamingService` | Načítání buněk světa podle pozic hráčů | server rozhoduje, klienti načítají vizuál |
| `WorldStateService` | Stav světa: příznaky (flags), stav oblastí, infrastruktura, čas, počasí | server |
| `QuestService` | Stavové automaty úkolů, podmínky, odměny | server |
| `DialogueService` | Průchod dialogovými grafy, podmínky, příznaky | server (rozhodnutí), klient (prezentace) |
| `ChoiceVoteService` | Skupinové hlasování | server |
| `FactionService` | Reputace osobní i světová | server |
| `CharacterStateService` | Zranění, potřeby, Know-how, inventář | server |
| `InteractionSystem` | Detekce a provedení interakcí | klient (výběr), server (ověření a provedení) |
| `NpcScheduleService` | Denní režimy NPC, úrovně AI | server |
| `WildlifeService` | Spawn a chování zvířat podle úrovní | server (+ kosmetika na klientovi) |
| `WeatherTimeService` | Čas, počasí, sezóna | server, klienti interpolují |
| `SaveService` | Ukládání světa a postav, verze a migrace | server / backend |
| `AudioDirector` | Dynamická hudba, ambient podle oblasti | klient |
| `UIRoot` | Obrazovky, HUD, tablet | klient |

Komunikace mezi systémy: **události** (lehký event bus v Core) + explicitní rozhraní. Žádné globální singletony mimo `GameBootstrap`.

### 3.3 Úkoly a příběh
- **Úkol = graf stavů** (ScriptableObject): kroky, podmínky (příznaky světa, předměty, reputace, počet hráčů), akce (nastav příznak, spawn, dialog).
- **Příznaky světa:** pojmenované hodnoty (`bool`, `int`, `string`) s prefixem kapitoly (`ch1.k1_choice = "mara"`). Jediné místo pravdy pro podmínky konců.
- **Dialogy:** grafy uzlů ve formátu JSON (editovatelné, verzovatelné, lokalizační klíče místo textu). Vlastní jednoduchý editor v Unity (fáze 3). Volba hotového nástroje (např. Yarn Spinner, Ink) se zváží ve fázi 3 a zapíše jako rozhodnutí.

## 4. Svět a streamování

### 4.1 Velikost a souřadnice
- Cíl: **8 × 8 km**. Vertikální rozsah od −200 m (Helios Core) do +2 100 m.
- Unity používá 32bitová čísla; přesnost se zhoršuje daleko od počátku. Proto **floating origin**: když se hráč vzdálí > 2 km od počátku, posune se celý svět. V multiplayeru má **server vlastní souřadnice světa** (double) a každý klient posouvá svůj lokální počátek nezávisle; síť přenáší pozice relativně k buňce.

### 4.2 Buňky
- Svět je rozdělený na **buňky 256 × 256 m** (scény Unity). Každá buňka = terén (tile) + statická geometrie + odkazy na dynamické objekty.
- Načítají se **aditivně a asynchronně** v okruhu kolem hráčů (PC: 3 buňky, mobil: 2) s předstihem podle rychlosti pohybu (vozidla).
- **Interiéry** důležitých budov jsou samostatné scény načítané při přiblížení ke vchodu (bez obrazovky načítání).
- Vzdálené buňky reprezentuje **HLOD/impostor** (zjednodušená silueta měst a hor).
- Na serveru je načtená **simulační vrstva** (kolize, NavMesh, logika) pro všechny buňky s hráči; vizuální vrstva se na serveru nenačítá.

### 4.3 Terén a vegetace
- Unity Terrain po dlaždicích (256 m), heightmapy z Blenderu/generátoru, ručně upravené.
- Vegetace: tráva a malé rostliny přes detaily terénu / GPU instancing; stromy jako prefabriky s LOD.
- Voda: řeka a jezero shaderem URP (vlastní), moře shaderem s vlnami (vertex) + pobřežní pěna. Realistická simulace vln (FFT) se zváží podle výkonu, nejdřív jednoduchá verze.

## 5. Grafika a výkon

### 5.1 Úrovně kvality

| Úroveň | Platformy | Cíl FPS | Rozlišení | Poznámka |
|---|---|---|---|---|
| Ultra / High | PC | 60 | nativní + upscaling | stíny 4 kaskády, APV, SSAO |
| Console | PS5 / Xbox Series | 30 (kvalita) / 60 (výkon) | dynamické | dva režimy podle zadání |
| Mobile High | novější telefony a tablety | 30 | 0,7–0,8× + upscaling | stíny 2 kaskády, méně NPC |
| Mobile Low | starší zařízení | 30 | 0,6× | bez SSAO, kratší dohled |

- **Rozpočty** (orientační, upřesní Art Bible): PC 2–4 mil. trojúhelníků na snímek, mobil 300–600 tis.; draw cally snižuje GPU Resident Drawer a instancing (ověřit dostupnost a přínos v 6.7 během fáze 2).
- **Upscaling:** pokud je dostupný STP (Spatial-Temporal Post-Processing) v URP pro danou platformu, použije se; jinak FSR/nativní. Ověří se ve fázi 2.

### 5.2 Profilování od začátku
- Testovací scéna **Benchmark_Velmont** s automatickým průletem kamery a záznamem FPS, frametime (p95/p99), paměti, draw callů.
- Rozpočty se kontrolují při každém milníku (viz 12 Testing Strategy).

## 6. Postavy a animace

- **Humanoid rig** pro všechny lidi (sdílení animací).
- Animační systém: Animator + blend trees + **Animation Rigging** (balíček) pro IK nohou a rukou, otáčení hlavy za cílem.
- **1. osoba:** jedno tělo pro obě kamery (true first person), kamera na hlavě s vyrovnáváním kmitání.
- **Zdroj animací:** prototyp z volně licencovaných knihoven (licence se ověří u každé sady a zapíše do `ThirdParty/LICENSES.md`), postupně vlastní úpravy v Blenderu. Motion capture není v rozsahu, dokud se nerozhodne jinak.
- **Obličej:** blendshapes (pojmenování podle ARKit) + automatický lip-sync z audia. Konkrétní řešení lip-syncu se vybere ve fázi 3.

## 7. AI

### 7.1 Úrovně NPC
| Úroveň | Kdo | Rozhodování | Počet aktivních (PC/mobil) |
|---|---|---|---|
| A – příběhové | Lena, Mara, Kell… | stavový automat + scénáře úkolů + utility pro volné chování | do 10 / 6 |
| B – pojmenovaní | obchodníci, místní s úkoly | denní režim (rozvrh), reakce na události | do 40 / 20 |
| C – pozadí | davy, pracovníci | lehký rozvrh, sdílené chování, nízká frekvence aktualizace | do 120 / 40 |

- Mimo dosah hráčů se NPC **simulují abstraktně** (kde jsou podle rozvrhu), bez fyziky a animací.
- Navigace: NavMesh po buňkách, propojení přes NavMesh linky.
- Zvířata: viz 05 Wildlife Design.

## 8. Ukládání

- **Svět** (server): příznaky, stav oblastí, NPC, objekty, čas, počasí, sklady úkrytů. Ukládá se automaticky (každých 5 min, při změně kapitoly, při vypnutí serveru) + ruční uložení hostitelem.
- **Postava** (hráč): vzhled, inventář, Know-how, vztahy, osobní deník, reputace. Ukládá se na backend (online) nebo lokálně (sólo offline).
- **Formát:** verzovaný JSON (komprimovaný), každé uložení nese `schemaVersion`; migrace starších verzí jsou testované.
- **Ochrana:** online postava je jen na serveru/backendu (klient ji nemůže upravit). Lokální sólo uložení je podepsané kontrolním součtem (odhalí poškození, ne silný útok – offline sólo není soutěžní).

## 9. Lokalizace

- Všechny texty přes klíče (`ui.menu.play`, `dlg.ch1.lena.001`). Zdrojový jazyk čeština, druhý angličtina.
- Dabing: `VO_<postava>_<klic>_<jazyk>`. Titulky vždy k dispozici.
- Písma s českou diakritikou (viz 10 UI/UX).

## 10. Platformy

| Platforma | Stav | Co je potřeba |
|---|---|---|
| Windows PC | vývoj a testování od fáze 2 | – |
| Android | testy od fáze 8 (dříve technický test výkonu) | moduly Android Build Support v Unity, testovací zařízení |
| iOS / iPadOS | fáze 8 | Mac s Xcode, účet Apple Developer |
| PlayStation / Xbox | fáze 8 | schválení do vývojářských programů Sony a Microsoftu, vývojové kity, jejich SDK pro Unity |

Kód se od začátku píše platformně nezávisle (žádné přímé Windows API, vstup přes Input System, cesty přes `Application.persistentDataPath`).

## 11. Bezpečnost

- Žádná tajemství v repozitáři (`.gitignore` blokuje `.env`; klíče jen v proměnných prostředí / tajných úložištích CI).
- Server ověřuje každou akci klienta (vzdálenost, cooldowny, oprávnění, stav úkolu).
- Komunikace klient–backend přes HTTPS; hra–server šifrovaná na úrovni transportu, pokud to hosting umožní (Unity Transport podporuje šifrování – ověří se konfigurace ve fázi 4).
- Detail v 08 a 09.

## 12. Otevřené technické otázky (rozhodne se v uvedené fázi)

| # | Otázka | Fáze |
|---|---|---|
| T1 | Dialogový nástroj: vlastní vs. Yarn Spinner / Ink | 3 |
| T2 | Lip-sync řešení | 3 |
| T3 | Hosting dedikovaných serverů (vlastní VM vs. služba) | 4 |
| T4 | Audio middleware (Unity vs. FMOD/Wwise) | 6 |
| T5 | Simulace oceánu | 5 |
| T6 | Upscaling a GPU Resident Drawer na mobilech | 2 a 8 |

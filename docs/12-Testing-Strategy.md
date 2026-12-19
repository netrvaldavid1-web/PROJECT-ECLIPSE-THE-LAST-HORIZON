# 12 – Testing Strategy

**Stav dokumentu:** Návrh v1.0

Tento dokument určuje, jak se v projektu PROJECT ECLIPSE: THE LAST HORIZON ověřuje, že funkce skutečně fungují. Vychází ze zadání klienta, ze Story Bible (kapitoly 1–6, volby K1–K5, konce A–D) a z World Bible. Hodnoty rozpočtů (FPS, paměť apod.) jsou **výchozí návrh** a po prvním měření na reálném hardwaru se upraví.

---

## 1. Principy a stavy funkcí

### 1.1 Principy ze zadání klienta

1. Každá významná funkce se **implementuje i testuje**. Netestovaná funkce není hotová.
2. **Prototyp se nikdy neprezentuje jako hotová funkce.** Každá zpráva uvádí přesný stav funkce podle tabulky 1.2.
3. Testy jsou součást práce, ne její dodatek. Funkce vzniká společně s testem (nebo s popsaným ručním scénářem).
4. Co nelze ověřit (chybí zařízení, platforma), se tak výslovně označí. Nikdy se netvrdí „funguje na iOS“, když se na iOS nespustilo.
5. Server je autoritativní. Testy sítě proto ověřují hlavně to, že server odmítne neplatné akce klienta.
6. Před každým pokračováním do další fáze proběhne phase-gate (kap. 7).

### 1.2 Definice stavů a Definition of Done

| Stav | Význam | Vstupní kritéria (Definition of Done pro stav) |
|---|---|---|
| **Návrh** | Funkce je popsána v dokumentu, v kódu neexistuje. | Popis cíle, pravidel, závislostí a akceptačních kritérií v příslušném dokumentu. |
| **Prototyp** | Rychlá ukázka ověřující myšlenku nebo technické riziko. Může mít chybějící okrajové případy, placeholder assety, žádné testy. | Spustitelné v editoru. Označeno `[PROTOTYP]` v issue a v reportu. Vyjmenované známé mezery. Nesmí se objevit v release buildu bez označení. |
| **Implementovaná funkce** | Kód a data jsou hotové a integrované v projektu. | Kompiluje bez chyb. Hlavní scénář je projitelný. Kód je v gitu přes PR/commit s popisem. Funkce ještě **není** systematicky otestována. |
| **Otestovaná funkce** | Implementace prošla testy odpovídajícími jejímu riziku. | Existují automatizované testy (EditMode/PlayMode) pro logiku a okrajové případy. Pro síťové funkce i test s více klienty. Ručně projita akceptační kritéria. Všechny testy zelené v CI. Žádný otevřený S1/S2 bug k funkci. Výsledek zapsán v reportu. |
| **Dokončená funkce** | Funkce je připravena k vydání. | Stav „otestovaná“ plus: otestováno na všech cílových platformách, které jsou k dispozici (u nedostupných platforem je to zapsáno jako omezení), splněn výkonnostní rozpočet, CZ/EN lokalizace ověřena, uložení/načtení (včetně migrace verzí) ověřeno, bezpečnostní kontrola serverové autority provedena, dokumentace aktualizována, žádný otevřený S1–S3 bug. |

Pravidlo přechodu: stav se může zvýšit jen o jeden stupeň a jen po splnění kritérií. Snížení (např. po nalezení S1 bugu) je povinné a zapíše se do reportu.

---

## 2. Úrovně testů

| Úroveň | Nástroj / způsob | Co ověřuje | Kdy se spouští |
|---|---|---|---|
| **Unit testy** | Unity Test Framework, EditMode | Čistá logika bez scény: výpočty potřeb, stavový automat questů, inventář, hlasování, migrace savů, parsování lokalizace. | Při každém commitu/PR (CI), lokálně po kompilaci. |
| **PlayMode testy** | Unity Test Framework, PlayMode | Chování v běžící scéně: pohyb, kamery, interakce, AI, animace, streaming. | CI při PR (rychlá sada), noční běh (plná sada). |
| **Integrační testy** | PlayMode s více systémy najednou | Spolupráce systémů: dialog → quest → save → načtení → pokračování. | Noční běh, před phase-gate. |
| **Síťové testy** | Server + 2–10 klientů lokálně | Připojení, replikace, autorita serveru, reconnect, hlasování. Viz 2.1. | Noční běh, ručně před phase-gate. |
| **Zátěžové testy** | Server + roboti (boti) | 10 hráčů a boti pod zátěží, stabilita serveru, šířka pásma. Viz kap. 6. | Noční běh nebo týdně. |
| **Kompatibilitní testy** | Build na každé dostupné platformě | Ovládání, rozlišení, výkon, životní cyklus aplikace (pozastavení, přerušení). | Před phase-gate, před vydáním. |
| **UX testy** | Ruční scénáře, případně testeři z okolí | Srozumitelnost UI, tutoriál, čitelnost, ovládání na dotyku. | Po dokončení UI prvku, před vydáním. |
| **Lokalizační testy** | Automatické kontroly + ruční průchod | Úplnost CZ/EN, přetečení textu, diakritika. Viz 3.14. | CI (automatické části), před vydáním (ruční). |
| **Save/load a tamper testy** | Unit + integrační | Správnost uložení, migrace verzí, odolnost proti poškození a úpravě. | CI. |
| **Bezpečnostní testy** | Unit/síťové testy + revize | Odmítnutí zfalšovaných zpráv klienta, limity rychlosti požadavků. | Při každé změně síťové vrstvy, před vydáním. |
| **Výkonnostní testy** | Benchmark scéna, profiler | FPS, frametime, paměť, draw calls. Viz kap. 6. | Noční běh, před phase-gate. |

### 2.1 Testování s více klienty lokálně

- **Multiplayer Play Mode** (balíček Unity) umožňuje spustit víc virtuálních hráčů v jednom editoru. **Kompatibilita verze balíčku s Unity 6.7 a zvolenou síťovou knihovnou se musí před nasazením ověřit.** Pokud nevyhovuje, použije se záložní postup níže.
- Záložní postup: samostatný **dedikovaný server** (headless build) a několik instancí **klientského buildu** spuštěných skriptem na jednom PC s různými parametry příkazové řádky (port, jméno hráče, ID profilu).
- Pro 10 hráčů na jednom PC se místo 10 plných klientů použijí **bot klienti** (minimální headless klient bez vykreslování, který posílá vstupy podle skriptu). Plný klient poběží max. 2–3 instance.
- Všechny síťové testy musí běžet i v automatizovaném režimu bez lidského zásahu (skript spustí server, klienty/boty, provede scénář, vyhodnotí výsledek, ukončí procesy).

---

## 3. Co testovat v jednotlivých systémech

U každého systému je uvedeno několik **konkrétních příkladů** testů. Úplné seznamy vznikají společně s implementací systému a evidují se v repozitáři u testů.

### 3.1 Pohyb a kamery (1. a 3. osoba)

| Test | Typ | Očekávání |
|---|---|---|
| Chůze, běh, přikrčení, skok po rovině a po svahu | PlayMode | Rychlost odpovídá konfiguraci, postava neprochází geometrií. |
| Přepnutí 1. ↔ 3. osoba za běhu | PlayMode | Bez trhnutí pozice, ovládání zůstane stejné, žádný pohled skrz zeď. |
| Kolize kamery ve 3. osobě u zdi a v těsné místnosti | PlayMode | Kamera se přibližuje, neprosvítá zeď. |
| Pohyb s ping 150 ms a 2 % ztrátou | Síťový | Predikce klienta a korekce serveru nezpůsobí viditelné teleporty > definovaný práh. |
| Speed-hack: klient pošle pozici o 10 m dál | Bezpečnostní | Server pohyb odmítne a opraví klienta. |

### 3.2 Interakce

- Interakce funguje jen v dosahu a ve výhledu. Test: objekt za stěnou nelze použít.
- Dva hráči použijí tentýž objekt ve stejném snímku: server rozhodne jednoho, druhý dostane odmítnutí (žádná duplikace předmětu).
- Prompt „Stiskni E“ se mění podle zařízení (klávesnice, gamepad, dotyk). Viz 3.15.

### 3.3 Inventář

- Přidání/odebrání/stohování předmětů, limit hmotnosti nebo slotů.
- Přesun mezi inventářem a úložištěm při současném zásahu dvou hráčů: součet předmětů se zachová (žádný vznik ani zánik).
- Klient pošle „přidej 999 konzerv“: server odmítne (bezpečnostní test).
- Save/load zachová inventář včetně poškozených/částečně použitých předmětů.

### 3.4 Přežití (potřeby)

- Hlad/žízeň/únava/teplota klesají podle konfigurace a rychlosti herního času (unit test s řízeným časem).
- Chlad za bouře bez oblečení snižuje teplotu rychleji než za jasného počasí.
- Spánek za běhu zrychleného času nepřeskočí potřeby ani události.
- Hodnoty nikdy neklesnou pod 0 ani nepřekročí maximum (test mezních hodnot).

### 3.5 Dialogy a volby

- Každá větev dialogového grafu je dosažitelná a končí (kontrola grafu: žádná slepá ulička, žádný cyklus bez východu).
- Podmínky řádků (reputace, dřívější volby) se vyhodnotí stejně na serveru i klientu.
- Každý řádek dialogu má CZ i EN text a případně hlas (kontrola klíčů).
- Více hráčů v jednom dialogu: pravidla, kdo smí volit, jsou dodržena (viz 3.16).

### 3.6 Stavový automat questů

- Unit testy: povolené a zakázané přechody (nelze dokončit quest, který nebyl zahájen).
- Quest zahájený, uložený, načtený: pokračuje ve správném kroku.
- Souběh: dva hráči plní tentýž krok najednou. Krok se započte jednou.
- Quest závislý na NPC, které zemřelo nebo je nedostupné: existuje náhradní cesta nebo jasný stav „neřešitelné“ (musí být ošetřeno, ne zablokovat hru).
- Kontrola dat: každý quest má začátek, konec a všechny odkazované předměty/NPC existují.

### 3.7 Větvení a konce (matice K1–K5 → A–D)

Cíl: prokázat, že každý konec je dosažitelný, že žádná kombinace voleb nevede do neplatného stavu a že konec odpovídá pravidlům ve Story Bible (kap. 4).

**Postup:**

1. **Rozhodovací funkce konce** (vstup: K1–K5 + reputace + stav Vosse + stav Horizon Station → výstup: A/B/C/D) je čistá funkce bez závislosti na scéně. Lze ji proto testovat unit testy.
2. **Tabulka pravidel.** Z Story Bible se odvodí tabulka „podmínka → konec“. Každý řádek tabulky = alespoň jeden test.
3. **Pokrytí kombinací.** Voleb K1–K4 jsou po třech možnostech. K5 je volba spojenectví (možné kombinace frakcí podle pravidel). Plné kartézské pokrytí je pro unit test možné (stovky kombinací, běh v řádu sekund), proto se **generuje automaticky** a každá kombinace se ověří:
   - výsledek je právě jeden z A–D (nikdy „žádný“ ani dva),
   - výsledek odpovídá referenční tabulce odvozené z dokumentu,
   - epilogové sekvence pro daný konec existují a lze je sestavit.
4. **Dosažitelnost.** Test potvrdí, že pro každý konec A–D existuje alespoň jedna kombinace, která k němu vede (jinak je v pravidlech chyba).
5. **Průchod hrou.** Pro každý konec existuje alespoň jeden **skriptovaný průchod** (automatizovaný nebo ručně dokumentovaný) přes kapitoly 1–6. Jde o drahé testy, proto jen 4 hlavní (A–D) plus okrajové případy: Voss chybí (→ C), nepovinný úkol „Druhá ruka“ splněn/nesplněn (u konce A), jen Meridian (→ D).
6. **Dopady voleb mimo konec.** Každá volba má seznam „co se změní“ (reakce postav, dostupné questy, stav oblastí). Test ověří, že tyto změny nastanou a že nesouvisející stav zůstane nedotčen.
7. **Hlasování a nesouhlas.** Hráč, který nesouhlasil, má v deníku záznam nesouhlasu (viz Story Bible, kap. 5).

Poznámka: přesná pravidla pro kombinace K5 a hodnoty reputace upřesní GDD. Referenční tabulka se po každé změně Story Bible aktualizuje a změna se musí odrazit v testech.

### 3.8 Ukládání, načítání a migrace verzí

| Test | Očekávání |
|---|---|
| Round-trip: uložit → načíst → porovnat celý stav | Stavy jsou shodné (inventář, questy, volby, pozice, čas, reputace). |
| Načtení savu starší verze (uložené fixture soubory v1, v2, …) | Migrace proběhne, data se neztratí, nová pole mají výchozí hodnoty. |
| Načtení savu **novější** verze než hra zná | Hra odmítne bezpečně s chybovou hláškou, save nepřepíše. |
| Poškozený/useknutý soubor, prázdný soubor | Zotavení z poslední záložní kopie, nebo srozumitelná chyba, nikdy pád. |
| Přerušení zápisu (simulované) | Původní save zůstane platný (zápis do dočasného souboru a přejmenování). |
| **Tamper test**: ruční úprava hodnot v savu | Kontrolní součet/podpis odhalí změnu (v režimu serveru je save autoritativní a klient hodnoty nediktuje). |

U každé změny formátu savu se **přidá nový fixture soubor** a migrační test. Fixture soubory se do gitu ukládají jako testovací data.

### 3.9 NPC a jejich rozvrhy

- Rozvrh: NPC je v daný herní čas na očekávaném místě (test s řízeným časem, přeskok hodin).
- Rozvrh po načtení savu v poledne: NPC se objeví na správném místě, ne na výchozí pozici.
- Navigace: NPC dojde z A do B po navmesh, nezasekne se (testovací mapa + náhodné dvojice bodů).
- Mnoho NPC: výkonnostní test (kap. 6).
- NPC, kterého hráč zabije nebo zraní: stav se uloží a ovlivní questy podle 3.6.

### 3.10 Zvířata

- Stavy chování (klid, útěk, útok, spánek) a přechody mezi nimi.
- Reakce na hráče a na hluk (konfigurovatelné vzdálenosti).
- Synchronizace v multiplayeru: více klientů vidí stejné zvíře v podobné pozici (tolerance).
- Limit počtu aktivních zvířat v oblasti a vracení do poolu.

### 3.11 Vozidla

- Nastoupení/vystoupení, více sedadel, řidič = jediný vlastník řízení.
- Řidič odpojený za jízdy: vozidlo bezpečně zastaví a řízení se uvolní.
- Server autoritativně validuje rychlost a pozici (bezpečnostní test).
- Palivo, poškození, uložení stavu vozidla v savu.
- Fyzika při latenci: bez extrémního „trhání“ pasažérů.

### 3.12 Počasí a den/noc

- Čas plyne podle konfigurace a je synchronní na všech klientech (odchylka pod prahem).
- Přechody počasí jsou plynulé a deterministické vzhledem k semínku serveru.
- Vliv počasí na přežití (3.4), viditelnost, zvuk a AI (NPC hledají úkryt).
- Test na prahy: půlnoc, přechod z bouře do jasna, rychlý posun času.
- Snímky obrazovky pro vizuální regresi (kap. 4.5, volitelné).

### 3.13 Streaming světa

- Přesun přes hranice dlaždic/oblastí v pěší i vozidlové rychlosti: žádné díry v terénu, žádné propadnutí pod terén.
- Hráč se objeví uprostřed nenačtené oblasti (po připojení, teleportu): svět se načte dřív, než se hráči povolí pohyb, případně je držen na obrazovce načítání.
- Dva hráči daleko od sebe: server udržuje potřebný stav pro oba.
- Paměť po 60 minutách průchodů: žádný trvalý růst (kap. 6).

### 3.14 Lokalizace CZ/EN

| Kontrola | Způsob |
|---|---|
| Úplnost: každý klíč má CZ i EN | Automatický test v CI, selhání při chybějícím klíči. |
| Diakritika (ě š č ř ž ý á í é ú ů ď ť ň, velká písmena) | Test fontů: všechny znaky ze seznamu se vykreslí (žádné „obdélníčky“). Ruční kontrola ve hře. |
| Přetečení textu | Automatický průchod UI s nejdelšími řetězci a pseudo-lokalizací (+40 % délky). Ruční kontrola na nejmenším rozlišení/tabletu. |
| Parametry a množná čísla (čeština má složitější pády) | Texty se formulují bez skládání vět z částí. Test ověří dosazení hodnot. |
| Přepnutí jazyka za běhu | Bez restartu se aktualizuje UI i titulky. |
| Titulky a hlasové linky | Délka titulku odpovídá délce hlasu. Chybějící hlas = titulky se zobrazí. |

### 3.15 Vstup na platformách

- Klávesnice+myš, gamepad (Xbox/PlayStation rozložení), dotyk (mobil/tablet).
- Dotyk: velikosti ovládacích prvků, ovládání jednou rukou, okraje obrazovky (výřez/notch, bezpečná oblast).
- Přepínání vstupních zařízení za běhu: prompty a nápověda se aktualizují.
- Přemapování kláves a ukládání nastavení.
- Gamepad bez kurzoru: každá obrazovka UI je ovladatelná jen gamepadem (navigační graf).
- Konzole: dostupné pouze po získání přístupu k platformním programům, viz kap. 8.

### 3.16 Multiplayer: připojení, odpojení, znovupřipojení

| Scénář | Očekávání |
|---|---|
| Připojení hráče číslo 1…10 | Každý dostane stav světa, ostatní ho uvidí. |
| Pokus o připojení 11. hráče | Čistě odmítnut s hláškou, server stabilní. |
| Odpojení hráče uprostřed interakce/dialogu | Zámky objektů se uvolní, quest nezůstane zablokovaný. |
| Znovupřipojení do 2 minut | Hráč obnoví svou postavu, inventář a polohu. |
| Znovupřipojení po restartu serveru | Stav z posledního uložení serveru. |
| Připojení hráče s jinou verzí klienta | Odmítnutí s jasnou hláškou. |
| Cizí server: hráč si posouvá osobní příběh, klíčové volby světa hostitele zůstávají nedotčené (Story Bible, kap. 5) | Test porovnává oba savy před a po. |

### 3.17 Restart serveru a (případná) migrace hostitele

Architektura používá dedikovaný server. Proto je primárním scénářem **restart serveru**, ne migrace hostitele.

- Řízené vypnutí: uloží se svět, hráči dostanou upozornění, po restartu se mohou připojit.
- Pád serveru (simulovaný zabitím procesu): ztráta maximálně po poslední automatické uložení (interval se stanoví v návrhu serveru). Svět se načte konzistentně.
- Pokud bude někdy podporován režim „hostitel je hráč“, musí se **migrace hostitele** otestovat zvlášť. Do rozhodnutí o jejím zavedení je to označeno jako **neimplementováno**.

### 3.18 Skupinové hlasování (klíčové volby)

- Pravidlo většiny, shoda, nerozhodný výsledek, časový limit: každé pravidlo má unit test.
- Hráč se odpojí během hlasování: hlas se započte/nezapočte podle návrhu (test s oběma možnostmi).
- Hlasuje 1, 2, 5 a 10 hráčů.
- Zfalšovaný hlas od klienta (hlasuje dvakrát, hlasuje za jiného): server odmítne.
- Nesouhlasící hráč má záznam v deníku.
- Výsledek hlasování se promítne do matice konců (3.7).

### 3.19 Dobrovolné PvP a jeho ochrana

- Výchozí stav: PvP vypnuto. Zapnutí vyžaduje souhlas **obou** stran (dobrovolné).
- Zásah hráče, který PvP nezapnul, nezpůsobí žádné poškození (server ověřuje, klient nerozhoduje).
- Vypnutí PvP za boje: pravidla (např. prodleva) fungují a nelze je zneužít k útěku.
- Ochrana před „griefingem“: zákaz poškození cizích vozidel/úložišť bez povolení, pokud to návrh stanoví.
- Zabití v PvP: omezení ztráty věcí podle návrhu, žádné exploity s duplikací.
- Zfalšovaný zásah z klienta: odmítnut (bezpečnostní test).

### 3.20 Hlasový chat

- Připojení/odpojení mikrofonu, výběr zařízení, ztlumení hráče, push-to-talk.
- Prostorový (vzdálenostní) útlum, pokud je navržen.
- Chování při ztrátě spojení a při nepřítomnosti mikrofonu (hra pokračuje).
- Oprávnění mikrofonu na mobilních platformách.
- Moderace: nahlášení/ztlumení hráče.
- Konkrétní technologie hlasového chatu zatím není vybrána. Testy se doplní po rozhodnutí.

---

## 4. Automatizace

### 4.1 Práce AI agenta s Unity

AI agent spouští testy přes Unity CLI a balíček com.unity.pipeline (kompilace, EditMode/PlayMode testy, vstup do Play Mode, vyhodnocení C#, snímky obrazovky). Po každé významné změně agent: (1) zkompiluje, (2) spustí relevantní EditMode testy, (3) spustí relevantní PlayMode testy, (4) výsledek zapíše do reportu. Agent nikdy neoznačí test za úspěšný, pokud se nespustil.

### 4.2 CI na GitHub Actions

- Workflow spouští Unity testy v **batch režimu** (EditMode a PlayMode) při pull requestu a při merge do hlavní větve.
- CI **vyžaduje licenci Unity**. Licence/aktivace se nastavuje **výhradně přes GitHub Secrets**. **Do repozitáře se nikdy nevkládají soubory licence, klíče ani přihlašovací údaje.** Postup aktivace závisí na typu licence a zvoleném CI nástroji a musí se ověřit v aktuální dokumentaci Unity.
- Výsledky testů a logy se ukládají jako artefakty workflow.
- Cache složky Library urychluje běh. Cache se při nejasných chybách maže.
- Stav „zelené CI“ je podmínkou pro merge do hlavní větve.
- Pozor na limity času a minut u soukromého repozitáře. Plná sada se proto spouští jen v noci.

### 4.3 Noční buildy

- Každou noc: čistý build pro Windows (klient i dedikovaný server), plná sada EditMode+PlayMode testů, smoke test, výkonnostní benchmark.
- Výsledky se zobrazí v krátkém souhrnu (stav buildu, počet testů, trend výkonu).
- Buildy pro další platformy se přidávají postupně podle dostupnosti (kap. 8).

### 4.4 Smoke test scéna

Minimální scéna, která v řádu minut ověří, že „hra nastartuje a základní věci žijí“:

1. Spuštění klienta, načtení hlavní nabídky, přepnutí CZ/EN.
2. Spuštění serveru, připojení 2 botů.
3. Načtení světa, 60 s chůze po definované trase, interakce s jedním objektem, jeden dialog.
4. Uložení, ukončení, načtení, kontrola shody stavu.
5. Žádné `Error`/`Exception` v logu (povolené výjimky jsou v seznamu).

### 4.5 Porovnání snímků (volitelné)

- Na pevných kamerových pozicích a s pevným časem/počasím se pořizují snímky a porovnávají s referencí s tolerancí.
- Slouží k odhalení regresí osvětlení, materiálů a UI. Nahrazuje ruční prohlídku jen částečně.
- Reference se mění jen vědomým schválením. Snímky z různého hardwaru/ovladačů se mohou lišit, proto se porovnávají na jednom definovaném stroji.

### 4.6 Výkonnostní benchmark

Benchmark scéna s pevnou trasou kamery a pevným semínkem měří: průměrné FPS, **frametime p95 a p99**, paměť (spravovaná i nativní), počet draw calls, GC alokace za snímek a dobu načtení. Výsledky se ukládají do souboru s označením commitu a porovnávají s rozpočtem (kap. 6.3). Překročení rozpočtu = chyba k vyřešení (obvykle S3, u vážného překročení S2).

### 4.7 Simulace sítě

- Simulace latence, kolísání (jitter) a ztráty paketů pomocí nástroje dostupného v zvolené síťové knihovně, případně externího nástroje na úrovni OS. Konkrétní nástroj se určí s volbou síťové knihovny.
- Standardní profily: **dobré** (30 ms, 0 %), **průměrné** (80 ms, 1 %), **špatné** (150 ms, 3 %), **mobilní** (200 ms, jitter 50 ms, 5 %).
- Hra musí být hratelná v profilu „průměrné“, použitelná v „špatné“ a nesmí se zhroutit ani zdvojit předměty v žádném z nich.

---

## 5. Sledování chyb

### 5.1 Kde se chyby evidují

Všechny chyby se vedou jako **GitHub Issues** v soukromém repozitáři. Žádné chyby jen v chatu nebo v poznámkách. Chyba nalezená agentem i člověkem se zapíše stejně.

### 5.2 Závažnost (severity)

| Úroveň | Definice | Příklady |
|---|---|---|
| **S1 – kritická** | Hra nelze spustit nebo dohrát, hrozí ztráta/poškození uložených dat, pád serveru, zneužití umožňující ovládnout cizí svět nebo ho zničit. | Pád při startu, save se poškodí, hráč může klientem měnit stav světa. |
| **S2 – vysoká** | Hlavní funkce nefunguje, nebo blokuje postup příběhem, nebo vážně narušuje multiplayer; existuje jen těžký obejít. | Quest nelze dokončit, konec nelze dosáhnout, reconnect nefunguje, duplikace předmětů. |
| **S3 – střední** | Funkce funguje s omezením, je k dispozici obejití. | Špatná animace, chybný text v UI, překročení rozpočtu FPS o menší hodnotu. |
| **S4 – nízká** | Kosmetika nebo drobnost bez dopadu na hru. | Překlep, drobná vizuální chyba. |

### 5.3 Priorita a štítky

- **Priorita:** P0 (hned), P1 (aktuální fáze), P2 (později), P3 (nice-to-have). Priorita je rozhodnutí o pořadí práce, závažnost je popis dopadu. Mohou se lišit.
- **Štítky:** `severity:S1`–`S4`, `priority:P0`–`P3`, `area:` (movement, inventory, quest, dialogue, save, network, ai, ui, audio, world, performance, localization, security), `platform:` (windows, android, ios, ps, xbox), `type:bug`/`regression`/`flaky-test`, `status:needs-repro`/`blocked`/`fixed-unverified`.

### 5.4 Šablona hlášení chyby

```markdown
**Název:** [oblast] stručný popis
**Závažnost / priorita:** S? / P?
**Verze/commit buildu:**
**Platforma a zařízení:**
**Režim:** singleplayer / multiplayer (počet hráčů, server/klient)
**Kroky k reprodukci:**
1.
2.
3.
**Očekávaný výsledek:**
**Skutečný výsledek:**
**Reprodukovatelnost:** vždy / občas (X z Y) / jednou
**Log / snímek / video / save soubor:** (příloha)
**Související test:** (název testu nebo „chybí“)
```

### 5.5 Pravidlo regresního testu

Každá opravená chyba dostane **test, který by ji odhalil**, pokud je to proveditelné (logika, stav, síť). U chyb, kde to není možné (vizuální, citlivé na hardware), se do issue napíše **ruční ověřovací postup** a důvod, proč automatický test není. Issue se uzavře až po ověření opravy a odkazu na test.

### 5.6 Blokátory vydání

- Žádný otevřený **S1 ani S2** bug.
- S3 jen s vědomým schválením a zápisem do poznámek k vydání.
- Zelená CI na posledním commitu, splněný výkonnostní rozpočet pro podporované úrovně platforem, prošlý smoke test, ověřená migrace savů.

---

## 6. Plán výkonnostních testů

### 6.1 Scénáře

| # | Scénář | Co se zkouší | Doba |
|---|---|---|---|
| P1 | **Hustá čtvrť města** (Velmont: hodně budov, světel, NPC, vozidel) | Draw calls, světla, culling, CPU AI. | 10 min, pevná trasa |
| P2 | **Mnoho NPC** (cílový maximální počet aktivních NPC v oblasti, plus zdvojnásobený počet jako zátěžová rezerva) | CPU AI, navigace, animace. | 10 min |
| P3 | **Bouře** (déšť, mlha, blesky, vítr, částice, zvuk) | GPU (průhlednost, post-processing), částice. | 10 min |
| P4 | **10 hráčů na jednom místě** (server + 9 botů + 1 plný klient, popř. 2–3 plné) | Server CPU, šířka pásma, replikace, klientské FPS. | 20 min |
| P5 | **Dlouhá relace** (4 h průchodů, střídání oblastí, den/noc) | Úniky paměti, růst GC, fragmentace, stabilita serveru. | 4 h (noční běh) |
| P6 | **Rychlé cestování vozidlem přes streamovací hranice** | Špičky načítání, I/O. | 10 min |
| P7 | **Načtení a uložení velkého savu** | Délka ukládání, špičky ve snímku. | opakovaně |

### 6.2 Sledované metriky

FPS (průměr, min), frametime p95/p99, špičky delší než 50 ms, spravovaná a nativní paměť, paměť GPU/textur, draw calls a počet trojúhelníků (SetPass calls), GC alokace za snímek, doba načítání, velikost buildu, u serveru: CPU, paměť, tick rate, odchozí/příchozí kB/s na hráče. U mobilních zařízení navíc teplota, spotřeba baterie a omezení výkonu (throttling).

### 6.3 Výchozí rozpočty podle úrovně platformy (návrh)

| Úroveň | Cíl FPS | Frametime p95 / p99 | Paměť (strop) | Draw calls (orientačně) |
|---|---|---|---|---|
| **PC – střední** | 60 | ≤ 20 ms / ≤ 28 ms | podle zadání HW, určí se po měření | do určení po měření |
| **PC – nízká** | 30–45 | ≤ 36 ms / ≤ 50 ms | určí se po měření | určí se po měření |
| **Konzole** | 30 (výkonový režim případně 60) | ≤ 36 ms / ≤ 45 ms | podle limitů platformy | určí se po měření |
| **Mobil / tablet – vyšší třída** | 30 | ≤ 36 ms / ≤ 50 ms | podle zařízení, ponechat rezervu | určí se po měření |
| **Mobil / tablet – nižší třída** | 30 s nižší kvalitou, nebo nepodporováno | ≤ 40 ms / ≤ 60 ms | podle zařízení | určí se po měření |

Poznámka: přesná čísla (paměť, draw calls) se stanoví po prvním měření referenčních scén na dostupném hardwaru. Do té doby jsou prázdná pole v tabulce označena jako „určí se po měření“. Není to přípustné číslo pro prohlášení „splněno“.

### 6.4 Mobilní: teplota a baterie

- Souvislá relace 30 a 60 minut v bouři a v hustém městě při plném jasu a při typickém jasu.
- Zaznamenat: úbytek baterie za hodinu, teplotu (je-li dostupná), pokles FPS v čase (throttling), příp. varování systému.
- Pozastavení a návrat do aplikace, příchozí hovor, zamknutí obrazovky, ztráta sítě: hra se nepoškodí a znovu se připojí.
- Kritérium (návrh): po 30 minutách neklesne průměrné FPS pod 80 % počáteční hodnoty. Hodnota se upřesní po měření.

### 6.5 Zátěž serveru

- Roboti simulují 10 hráčů: pohyb, interakce, hlasování, připojení/odpojení.
- Sledovat: stabilní tick rate, žádný růst paměti serveru za 4 hodiny, šířka pásma na hráče v rámci limitu, zotavení po špičce.
- Zkouška „nadměrného“ provozu (spam zpráv od klienta): server omezí a hráče případně odpojí, ostatní nejsou postiženi.

---

## 7. Phase-gate: povinný report po každé fázi

Po každé fázi se vyplní následující report. **Bez vyplněného reportu a bez odpovědi na bod 10 se do další fáze nepokračuje.**

### 7.1 Šablona reportu

```markdown
# Report fáze: [číslo a název]    Datum:    Commit/verze:

## 1. Co bylo dokončeno
| Funkce | Stav (návrh/prototyp/implementovaná/otestovaná/dokončená) | Poznámka |

## 2. Co funguje
(konkrétní popis, co lze ve hře vyzkoušet; přiložit snímky/video)

## 3. Co bylo otestováno
| Test / oblast | Typ | Výsledek (počet prošlo/selhalo) | Platforma |
(odkaz na CI běh)

## 4. Nalezené chyby
| Issue | Závažnost | Stav |

## 5. Opravené chyby
| Issue | Regresní test (název nebo důvod, proč není) |

## 6. Co zůstává nedokončeno
(včetně funkcí ve stavu „prototyp“; důvod; kdy bude řešeno)

## 7. Technické problémy
(rizika, dluh, omezení nástrojů, nedostupné platformy/zařízení)

## 8. Výkon
| Scénář | FPS | p95/p99 | Paměť | Draw calls | Rozpočet splněn? |
(naměřeno na: zařízení; u neměřených platforem uvést „neměřeno“)

## 9. Co bude následovat
(plán další fáze, pořadí, předpoklady)

## 10. Lze bezpečně pokračovat?
ANO / ANO S PODMÍNKAMI / NE – zdůvodnění.
Podmínky pro ANO: žádný otevřený S1/S2 bug v dokončených funkcích; CI zelená; uložení/načtení funguje; žádná funkce neprezentována výš než je její stav.
```

### 7.2 Kontrolní seznam phase-gate

- [ ] CI zelená na posledním commitu, EditMode i PlayMode testy.
- [ ] Smoke test prošel na čerstvém buildu.
- [ ] Všechny funkce fáze mají v reportu správný stav podle 1.2.
- [ ] Žádný otevřený S1/S2. Otevřené S3/S4 jsou uvedeny.
- [ ] Každá oprava má regresní test, nebo zapsaný důvod.
- [ ] Save/load a migrace ověřeny (fixture soubory aktuální).
- [ ] Multiplayer scénáře dané fáze projity s ≥ 2 klienty.
- [ ] Výkon změřen a zapsán, nebo explicitně označen jako neměřený.
- [ ] CZ/EN texty nových funkcí úplné.
- [ ] Dokumentace a tento plán aktualizovány, pokud se změnily předpoklady.
- [ ] Změny jsou v gitu (commit na GitHub), build lze zopakovat.

---

## 8. Testovací prostředí a matice zařízení

| Platforma | Dostupnost | Co lze testovat | Omezení |
|---|---|---|---|
| **Windows PC** (vývojový počítač) | **Dostupné nyní** | Editor, EditMode/PlayMode, klient a server buildy, síťové testy lokálně, výkon na jednom HW profilu. | Jediný hardwarový profil: výsledky neplatí pro slabší PC. Pro nižší úroveň lze simulovat snížením kvality, což není náhrada reálného zařízení. |
| **Android telefon/tablet** | **Neznámé** (zjistit u klienta, zda a jaké zařízení je k dispozici) | Build APK/AAB, dotyk, výkon, teplota, baterie. | Do potvrzení se Android označuje jako „netestováno na zařízení“. Emulátor nenahrazuje výkonová měření. |
| **iOS / iPadOS** | **Zatím nedostupné** (vyžaduje Mac s Xcode, vývojářský účet Apple a zařízení) | – | Žádné tvrzení o funkčnosti na iOS, dokud nebude sestaveno a spuštěno na zařízení. |
| **PlayStation** | **Zatím nedostupné** (vyžaduje členství v platformním programu Sony a vývojářský kit) | – | Na konzoli se nic netvrdí. Do té doby jen sledování limitů v návrhu (paměť, vstup gamepadem). |
| **Xbox** | **Zatím nedostupné** (vyžaduje platformní program Microsoftu a příslušný přístup/vývojový režim) | – | Totéž. |
| **Gamepad na PC** | Neznámé (zjistit) | Vstup gamepadem (Xbox/PlayStation rozložení) na Windows. | Nenahrazuje certifikační požadavky konzolí. |
| **Dedikovaný server** | Lokálně na Windows PC | Headless build, restart, zátěž s boty. | Skutečné síťové podmínky (internet, NAT) se testují až s externími hráči nebo pronajatým serverem. |

**Pravidlo reportování platforem:** v každém reportu se u každé cílové platformy uvede jedna z hodnot: *testováno na zařízení* / *testováno jen v editoru nebo emulátoru* / *netestováno (nedostupné)*. Platforma ve stavu „netestováno“ nemůže mít žádnou funkci ve stavu „dokončená“, jen s výslovným omezením.

**Doporučení k rozšíření:** získat alespoň jeden Android zařízení střední třídy (levnější zařízení je pro výkon cennější než špičkové) a naplánovat, kdy bude dostupný Mac pro iOS. O přístupu ke konzolím rozhodne vydavatelská strategie.

---

## 9. Otevřené otázky

1. Konkrétní síťová knihovna a hlasový chat (ovlivní nástroje pro simulaci sítě a testy hlasu).
2. Kompatibilita balíčku Multiplayer Play Mode s Unity 6.7 (ověřit).
3. Typ Unity licence a způsob aktivace v CI.
4. Dostupnost Android a gamepad zařízení.
5. Přesná pravidla K5 a reputace pro matici konců (GDD).
6. Cílové HW profily PC (minimální/doporučené) pro rozpočty v 6.3.

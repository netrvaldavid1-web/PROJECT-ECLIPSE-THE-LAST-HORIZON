# Report – Fáze 5a: Svět (buňky, streamování, pestřejší zástavba)

Fáze 5 podle plánu postupně rozšiřuje Velmont. Tohle je první část (5a): základ streamování světa a první kus nové čtvrti. Celá fáze 5 hotová **není**.

| Snímek | Co ukazuje |
|---|---|
| ![](img/faze5_01_domy.png) | Harbor Lane s novými styly domů. Snímek je z editoru, kamera stojí ve výložníku jeřábu. |
| ![](img/faze5_02_ulice.png) | Ulice ve výšce očí: okenice, balkony, výloha s markýzou, „moderní“ dům. |
| ![](img/faze5_03_old_quarter.png) | Hra po teleportu do Old Quarter: kamenné fasády, lampy, buňky načtené streamováním. |
| ![](img/faze5_04_katedrala.png) | Náměstí s katedrálou sv. Aurela (zatím jen hrubé tvary), kašnou a lavičkami. |

## 1. Co bylo dokončeno
| Funkce | Stav |
|---|---|
| Pestřejší domy v Harbor Lane: 4 styly (měšťanský dům, sklad, činžák, moderní), 5 vzorů fasád, sedlové a ustoupené střechy, štíty skladů s kladkou, římsy, balkony, výlohy s markýzami, komíny a úzké „kanálové“ domy. Styl je inspirovaný Speicherstadtem, Amsterdamem a Dublin Docklands, čtvrť zůstává fiktivní. | implementovaná (ověřeno vizuálně) |
| Mřížka buněk světa 256 × 256 m (`WorldGrid`, `CellCoord`), plán načítání a uvolňování s hysterezí | otestovaná (20 testů) |
| `CellStreamer`: aditivní asynchronní načítání scén `Cell_X_Z` kolem cílů, uvolňování vzdálených buněk, vždy jen jedna operace najednou | otestovaná (ručně v Play módu) |
| Síť: server streamuje okolí všech hráčů, klient jen své. Buňky neobsahují síťové objekty. | implementovaná (ve dvou procesech netestováno) |
| Zóny „uvnitř“ (`IndoorVolume`): v úkrytu pod nemocnicí už neprší | otestovaná (4 testy) |
| 4 nové buňky: severní okraj Harbor Lane (`Cell_-1_0`, `Cell_0_0`) a začátek Old Quarter (`Cell_-1_1`, `Cell_0_1`) s dlážděnými ulicemi, lampami, náměstím, kašnou a katedrálou sv. Aurela | prototyp |
| Builder buněk (menu *Eclipse → Build World Cells*) – deterministický, scény se přidávají na konec Build Settings | implementovaná |

## 2. Co skutečně funguje
- Při startu v úkrytu (buňka −1,−1) se automaticky načtou sousední buňky −1,0 a 0,0.
- Po přesunu hráče na náměstí se dočtou buňky Old Quarter, takže jsou načtené všechny 4.
- Když se poloměr za běhu sníží na 0, vzdálené buňky se uvolní a zůstane jen buňka s hráčem.
- Harbor Lane má 207 domů a nové buňky dalších 505. Všechno se při stavbě slučuje do meshů (Harbor Lane 506 sloučených objektů).

## 3. Co bylo otestováno
- EditMode 132/132 (nově `WorldGridTests` 20 a `IndoorVolumeTests` 4), PlayMode 12/12.
- Audit NGO: 0 problémů. Konzole: 0 chyb, 0 varování.
- Ručně v Play módu: načtení buněk, teleport do Old Quarter, uvolnění buněk při poloměru 0.

## 4. Nalezené chyby
- Při teleportu hráč propadl pod mapu, protože se cílová buňka ještě nenačetla. Při chůzi se to nestane, sousední buňky se načítají předem.
- Navržený kód od GPT a Groku měl chyby: nezkompiloval by se, střechy byly otočené dovnitř, všechny markýzy měly stejnou barvu, lampy se stavěly mimo vlastní buňku, sdílené materiály by se přebarvily a náměstí by v sousední buňce zastavěly domy.
- `IndoorVolume` se v EditMode nezaregistroval (`OnEnable` se nevolal).

## 5. Opravené chyby
- Všechny chyby v navrženém kódu z bodu 4 jsou opravené ještě před zapojením.
- `IndoorVolume` má nově `[ExecuteAlways]`.
- Zábradlí balkonů byla tenká plovoucí tyč, teď je to plné čelo.
- Mřížka buněk hlásila varování kvůli statickým bufferům (UAL0010/13), opraveno.
- Propad při teleportu **opravený není**, viz bod 6.

## 6. Co není dokončeno
- Teleport a rychlé přesuny musí počkat na načtení cílové buňky (pojistka chybí).
- Buňky nemají NavMesh, takže NPC do nich zatím nevejdou.
- Floating origin, HLOD/impostory vzdálených částí a interiéry jako samostatné scény zatím nejsou.
- Old Quarter je jen začátek (asi 300 × 220 m). Zbytek Velmontu a další oblasti (Northridge, Greyhaven, Solara, Forgotten Zone) chybí.
- Katedrála, domy i lampy jsou pořád blok-out z primitiv, ne modely z Blenderu.
- Streamování ve dvou procesech (host + klient) zatím nebylo vyzkoušené.
- Výkonnostní benchmark přejezdu světa, který je podmínkou dokončení fáze 5, chybí.

## 7. Technické problémy a rizika
- Harbor Lane je pořád jedna velká scéna, která se nestreamuje. Pro velký svět ji bude potřeba rozdělit do buněk.
- Builder buněk sdílí materiály s Harbor Lane. Pomocná funkce `Mat()` zapisuje barvu do assetu, takže hodnoty musí v obou builderech sedět.

## 8. Výkon
Zatím neměřeno. Slučování meshů drží počet rendererů nízko, ale profilování je potřeba udělat po dalších buňkách.

## 9. Co dál
1. Pojistka pro teleport a respawn (čekat na načtení buňky).
2. NavMesh po buňkách a jejich propojení.
3. Test streamování ve dvou procesech (MPPM).
4. Další čtvrti Velmontu: University Hill (nemocnice) a Meridian Heights.
5. Floating origin a benchmark přejezdu světa.

## 10. Lze bezpečně pokračovat?
Ano. Základ streamování je otestovaný a dosavadní obsah (kapitola 1, multiplayer) funguje beze změn, všechny testy prochází.

*Pomoc jiných modelů přes OmniRoute: mřížku buněk, styly domů a builder buněk navrhl GPT (Codex), Grok úkol se styly nestihl v časovém limitu. Revizi, opravy, zapojení a ověření dělal Claude.*

---

## Fáze 5b – doplněk

1. **Co bylo dokončeno – pojistka proti propadu:** Implementována `Eclipse.Core.WorldReadiness` s `Provider Func<Vector3,bool>` a `CellStreamer.IsReadyAt`: vrací `true`, pokud pro buňku neexistuje scéna nebo je načtená; jinak naplánuje okamžitý `Tick`. `PlayerController` při nepřipraveném světě pod hráčem neaplikuje gravitaci ani pohyb; zpřístupňuje `WaitingForWorld`. **Stav: otestovaná** v Play módu na jednom hráči: po teleportu na `(5, 0.3, 600)` do nenačtené `Cell_0_2` zůstal hráč na y 0.30, buňka se načetla jako první a hráč poté dosedl na y 0.08. Test ve dvou procesech neproběhl.

2. **Builder čtvrtí:** `HarborLaneBuilder.Districts.cs` obsahuje Meridian Heights (finanční čtvrť, z 512–768; podium a 1–3 věže vysoké 40–130 m; Calder Tower 182 m + špice 25 m, tři ústupky, prosklená lobby a `CalderTower_EntryPoint`) a University Hill (kampus x 150–450, z 150–512; trávníky, cesty, neoklasicistní budovy se sloupovím a štítem, moderní budovy a stromy, část podzimní). Součástí je Ústav fyziky atmosféry z r. 1979 s kopulí observatoře a meteorologickým stožárem a `Institute_EntryPoint`. **Stav: prototyp.**

3. **Builder buněk:** Přepracován pro více čtvrtí v jedné buňce (`CellArea`). Počty budov: `Cell_-1_0` (64), `Cell_0_0` (68), `Cell_1_0` (10), `Cell_-1_1` (135), `Cell_0_1` (142), `Cell_1_1` (17), `Cell_-1_2` (18), `Cell_0_2` (14). **Stav: prototyp** – blockout bez interiérů.

4. **Opravené chyby:** Lobby Calder Tower byla přesunuta z vnitřku věže před fasádu. Sloupoví kampusu nyní respektuje orientaci budov podél os X nebo Z. Ořezání intervalů na hranici čtvrti opravilo čtyřnásobné vytvoření Ústavu fyziky atmosféry (`Mathf.Clamp`). Křížové cesty se nyní tvoří jen v blocích nad 60 m; kratší bloky mohou obsahovat budovy. Název fasádního materiálu nyní obsahuje typ textury; Harbor Lane i buňky byly přestavěny. Smazáno 32 nepoužívaných materiálů a 323 osiřelých sloučených meshů. Oba buildery před stavbou mažou staré meshe. **Stav: implementovaná.**

5. **Testy a kontrola:** EditMode 134/134, včetně 2 nových `WorldReadinessTests`; PlayMode 12/12; NGO audit bez problémů; konzole bez chyb. **Stav: otestovaná** v uvedeném rozsahu.

6. **Nedokončeno:** NavMesh po buňkách, test streamování ve dvou procesech, floating origin, HLOD a benchmark. Nemocnice St. Aurel zatím není. Mrakodrapy nemají interiéry ani osvětlení oken; blackout odpovídá příběhu, ale bez detailů.

7. **Výkon:** Neměřen. Počet sloučených objektů na buňku je 49–300.

8. **Riziko:** Calder Tower dosahuje 182 m. Mlha 0.01 ve scéně ji zakrývá; viditelnost dominant bude potřeba řešit pomocí LOD nebo impostorů.

9. **Obrázky:**  
   ![Pohled na Old Quarter, kampus a Meridian Heights](img/faze5_05_prehled_ctvrti.png)  
   ![Věže Meridian Heights z ulice](img/faze5_06_meridian.png)

10. **Lze bezpečně pokračovat?** Ano, v další práci na projektu; streamování ve dvou procesech ani uvedené nedokončené systémy zatím ověřeny nebo dokončeny nejsou.

*Na builderu čtvrtí pracoval GPT Codex; návrh tohoto doplňku reportu připravil GPT Luna. Revize a ověření: Claude.*
---

## Fáze 5c – výbava ulic (grafika)

- **Implementovaná (prototyp, blockout):** `HarborLaneBuilder.Props.cs` – opuštěná auta (sedan, hatchback, SUV, dodávka; část s otevřenými dveřmi, část stojí šikmo v jízdních pruzích, ojedinělé ťukance), nefunkční semafory, koše s pytli, lavičky, zastávky, sloupky v Meridian Heights, stojany na kola v kampusu, bedny a palety v přístavu, papíry na chodnících. Odpovídá kánonu: síť je mrtvá, moderní auta s elektronikou zůstala stát.
- Zapojeno do všech buněk (Old Quarter, Meridian Heights, University Hill, okraj Harbor). Hlavní scéna Harbor Lane zatím ne – je tam hratelná kapitola 1 s NPC a výbava by mohla blokovat cesty; nejdřív NavMesh.
- Testy: EditMode 134/134, PlayMode 12/12, konzole 0 chyb.

![Ulice v Meridian Heights](img/faze5_07_ulice_meridian.png)
![Ulice v Old Quarter](img/faze5_08_ulice_oldquarter.png)

*Kód napsal GPT 6.3 Astra přes OmniRoute (Codex Plus); revize, zapojení a ověření Claude.*

---

## Fáze 5d – detaily budov (grafika)

- **Implementovaná (prototyp, blockout):** `HarborLaneBuilder.Details.cs` přidává ke každé budově v Harbor Lane i v buňkách: parapety pod okny (moderní budovy horizontální pásy), kamenné nadokenní římsy v Old Quarter, vchody s rámem, schody (s kolizí) a číslem domu, štíty a vystrčené cedule obchodů, okapové svody a žlaby, klimatizační jednotky, požární schodiště na části činžáků v přístavu, nakládací dveře a jeřábový trám u skladů (styl Speicherstadt), sokl v přízemí a techniku na plochých střechách (nádrže na vodu, výstupy na střechu, antény, satelity, strojovny a zábradlí u moderních budov).
- Budovy s ustupujícím patrem techniku na střeše nedostávají (zasahovala by do patra).
- Harbor Lane byl přestavěn (212 budov místo 207 – detaily posunuly náhodnou řadu); kapitola 1 dál prochází testy.
- Testy: EditMode 134/134, PlayMode 12/12, NGO audit 0, konzole 0 chyb.
- ~~Riziko: scény zhruba dvakrát větší~~ – vyřešeno ve fázi 5e.

![Detaily ulice v Old Quarter](img/faze5_09_detaily_ulice.png)
![Střechy s technikou](img/faze5_10_detaily_strechy.png)

*Kód napsal GPT 6.3 Astra přes OmniRoute; revize, zapojení a ověření Claude.*

---

## Fáze 5e – menší scény, výbava ulic i v Harbor Lane

- **Opraveno:** slučovač meshů má volbu `stripSources` – po sloučení odstraní zdrojové renderery (a prázdné objekty), kolize a interaktivní objekty nechá. Buildery ji používají. Velikost scén: Harbor Lane 26 MB → 4,6 MB (i s novou výbavou), Cell_0_1 31 MB → 3,1 MB. Nový test `StripSources_RemovesSourceRenderers_KeepsCollidersAndInteractive`.
- **Implementovaná:** Harbor Lane používá stejnou výbavu ulic jako buňky (místo starých krabicových aut a košů). Oblast kapitoly 1 (nábřeží, dílna, roh, vstup do krytu: x −60 až 20, z −88 až −50) a místa lamp zůstávají volné, aby výbava neblokovala NPC ani úkoly. NavMesh Harbor Lane se peče až po výbavě, auta jsou v něm jako překážky.
- Testy: EditMode 135/135, PlayMode 12/12, NGO audit 0, konzole 0 chyb.

![Harbor Lane s novou výbavou](img/faze5_11_harbor_ulice.png)

---

## Fáze 5f – bohatší textury fasád (grafika)

- **Implementovaná (procedurální textury, ne finální art):** `HarborLaneBuilder.Textures.cs` vytváří bezešvé textury 256 px a k nim normal mapy pro 5 typů oken (obyčejné, s obloukem, s okenicemi, skladové s mřížkou, moderní prosklení) a 4 typy zdi:
  - **cihla:** vazba na přesah, každá cihla má trochu jiný odstín, spáry jsou zapuštěné, nad skladovým oknem je segmentový cihlový záklenek;
  - **kámen:** kvádry s otlučenými hranami, kolem oblouku klenáky a svorník;
  - **omítka:** skvrny a vlasové praskliny;
  - **obklad:** velké panely s tmavými spárami.
  Ke všem patří stopy deště pod parapety a tmavší pruh u patra. Okna jsou tmavá s odrazem oblohy a náznakem záclony, uvnitř se nesvítí (blackout).
- Výběr zdi: sklady a cihlové barvy dostanou cihlu, moderní budovy obklad, Old Quarter kámen (vápenec, pískovec, šedý kámen), ostatní budovy omítku. Tón dává dál barva materiálu.
- Celkem 44 souborů textur (22 albedo a 22 normal map), dohromady 1,9 MB. Textury nepoužívají náhodnou řadu builderu, takže se rozložení města nezměnilo.
- Testy: EditMode 135/135, PlayMode 12/12, konzole 0 chyb.

![Kamenné fasády Old Quarter](img/faze5_12_textury_kamen.png)
![Cihlové fasády Harbor Lane](img/faze5_13_textury_cihla.png)

*Kód napsal GPT 6.3 Astra přes OmniRoute; revize, zapojení a ověření Claude.*

---

## Fáze 5g – textury ulic a střech (grafika)

- **Implementovaná (procedurální textury, ne finální art):** `HarborLaneBuilder.Surfaces.cs` vytváří 10 bezešvých povrchů v rozlišení 512 px, každý s normal mapou:
  - **asfalt:** praskliny, záplaty, výmoly a olejové skvrny;
  - **chodník:** betonové desky 60 cm;
  - **kamenná dlažba;**
  - **kočičí hlavy;**
  - **dvůr:** štěrk a mech;
  - **nábřeží:** betonové desky s rezavými stékanci a výkvěty soli;
  - **střechy:** břidlice, pálené tašky, plech (u skladů, s rzí) a lepenka (ploché střechy).
  Vzhled odpovídá stavu rok po blackoutu, kdy nikdo nic neudržuje.
- Materiály ulic a střech dostanou texturu automaticky podle jména (`Mat()`).
- **Nově:** slučovač meshů přepočítá UV podle světových metrů (`BlockoutMeshCombiner.ApplyWorldUVs`). Textura se tak nenatahuje přes různě velké bloky. Na šikmých střechách běží řady tašek vodorovně podél okapu. Nový test `WorldUVs_FollowMetres_OnFloorAndSlope`.
- Všechny textury Blockout mají dohromady 9,2 MB, velikost scén se nezměnila (Harbor Lane 4,6 MB).
- Testy: EditMode 136/136, PlayMode 12/12, konzole 0 chyb.

![Ulice Old Quarter: kočičí hlavy, dlažba, obrubníky](img/faze5_14_ulice_dlazba.png)
![Střechy: břidlice, tašky, lepenka](img/faze5_15_strechy_textury.png)
![Harbor Lane: asfalt a chodník](img/faze5_16_harbor_asfalt.png)

*Textury napsal GPT 6.3 Astra přes OmniRoute; světové UV, zapojení a ověření Claude.*

---

## Fáze 5h – navigace v buňkách světa

- **Implementovaná a otestovaná:** každá buňka města má vlastní NavMesh (`NavMesh_Cell_X_Z.asset`), upečený jen z kolizí své scény. Při streamování se načítá a uvolňuje spolu s buňkou.
- **Propojení hranic:** builder projde hranice buňky po 2 m. Na pochozích místech (ulice, chodníky, dvory) přidá obousměrné `NavMeshLink`. Každou hranici mezi buňkami propojuje jen jedna strana, aby se linky nezdvojily. Přidává i šev k hlavní scéně Harbor Lane (z = 150). Celkem je 38 linků.
- **Ověřeno** (všech 8 buněk + Harbor Lane, výpočet cesty `NavMesh.CalculatePath`), všechny cesty jsou kompletní:
  - Harbor Lane → Cell_-1_0 (80 m);
  - Cell_-1_0 → Cell_-1_1 (100 m);
  - přes hranici x = 0 v Old Quarter (71 m);
  - Old Quarter → Meridian Heights (206 m);
  - Old Quarter → kampus (121 m);
  - Harbor Lane → kampus (297 m).
  Bez linků je cesta přes hranici neúplná. Linky tedy skutečně dělají spojení.
- Nové testy `CellNavigationTests` (2). Testy: EditMode 138/138, PlayMode 12/12, konzole 0 chyb.
- **Zbývá:** NPC zatím v buňkách nejsou (jen 3 v Harbor Lane). Agent, který stojí na hranici, když se sousední buňka uvolní, zatím nemá ošetřené chování. Řeší se to až s NPC v buňkách.

---

## Fáze 5i – první dodávka modelů, zvuků a textů z Inboxu

**Modely jsou PROTOTYP (betaverze autora), ne finální assety.** Zapojení do města je implementované a otestované.

- **Vozidla (7):** Auric E2 v05, Vellman C4 v05, Kestrel 90 v02, 96 v03, 98 v02, Northline 92 a 99 v01. Nahradila krabicová auta: ve městě jich stojí 557. Skladba se liší podle čtvrti (Meridian hlavně elektromobily, Old Quarter hlavně starší Kestrely, přístav víc užitkových). Lak má 8 barevných variant se zachovanou špínou, zhruba 3/11 vozů zůstává v původní barvě.
- **Předměty (5):** kontejner 20 ft (stohy se už neprolínají), generátor a kanystry v krytu, palety a bedny na ryby v přístavu.
- **LOD:** auta 35–38 tis. / 6–8 tis. / 5,2 tis. trojúhelníků. Kolize je jeden kvádr.
- **Výměna za novější verzi:** přidat složku `Nazev_vNN` do Inboxu, spustit `python tools/inbox/import_inbox.py`, v Unity `Eclipse/Inbox/Rebuild Prefabs` a přestavět město (asi 4 min). Vybere se nejvyšší verze.
- **Zvuky (syntetický prototyp):** smyčka generátoru v krytu, moře podél nábřeží. Start a stop generátoru jsou jen naimportované.
- **Hlášky NPC:** Tomas, Irena a Felix zdraví hráče a komentují déšť, noc a běžné chvíle (cs/en, titulek). Situace „help“ se sama nespouští. T03 upravena, protože „sedm dní volna“ neodpovídá začátku hry (3 dny po Eclipse).
- **Poznámky (12):** po kontrole kánonu uložené v `docs/obsah/Poznamky-pristav.md` jako návrh, **ve hře zatím nejsou**.
- **Podíl modelů:** hlášky, testy prefabů a revizi kódu napsala GPT 6.3 Astra, kontrolu kánonu Grok 4.7.
- **Testy:** EditMode 173/173, PlayMode 12/12, audit NGO 0 chyb, konzole 0 chyb. Cesty mezi buňkami kompletní (40 linků). V Play Mode ověřen titulek hlášky a běžící smyčky generátoru a moře.
- **Zbývá / rizika:** výkon s 557 auty nezměřen; všechna auta stejného modelu mají stejnou SPZ; auta nejdou řídit ani otevřít; zvuky nikdo neposlouchal ve hře; hlášky se v multiplayeru vybírají u každého hráče zvlášť.

![Auta v přístavu](img/faze5_17_auta_harbor.png)
![Meridian Heights](img/faze5_18_auta_meridian.png)
![Old Quarter](img/faze5_19_auta_oldquarter.png)
![Úrovně detailu](img/faze5_20_lod.png)

---

## Fáze 5j – měření výkonu, poznámky v přístavu, první sestavená hra

**Výkon (otestováno na jednom PC):** vývojové sestavení, 1920×1080, RTX 3050, i7-12700F, 8 stanovišť, otočka kamery o 360°, den, zataženo. Data: `vykon-2026-12-22.csv`.

| Místo | FPS s auty | FPS bez aut | p95 s auty | Trojúhelníky s auty |
|---|---|---|---|---|
| Old Quarter (nejhorší) | 318 | 404 | 3,9 ms | 3,1 mil. |
| Meridian Heights | 340 | 448 | 5,2 ms | 2,8 mil. |
| Přístav, ulice | 358 | 430 | 4,3 ms | 2,5 mil. |
| Přístav, nábřeží (nejlepší) | 438 | 486 | 4,3 ms | 1,4 mil. |

Cíl 60 FPS (p95 ≤ 20 ms) je splněn s velkou rezervou, proto se nic neoptimalizovalo. Auta stojí nejvýš asi 0,7 ms na snímek. Paměť asi 0,9 GB. **Neměřeno:** noc, déšť, více hráčů, davy NPC, slabší PC, konzole a mobily. Město je pořád z velké části blockout, finální grafika rezervu zmenší.

**Poznámky (implementováno, otestováno):** všech 12 visí na zdech přístavu poblíž míst, o kterých mluví. Přečtení je uloží do tabletu (cs/en). Místo na zdi hledá stavba města sama a skončí chybou, když je zakryté.

**První sestavená hra odhalila chyby, které editor skrýval (opraveno):**
- V celém UI chyběl text: v projektu nebylo žádné písmo. Přidáno Liberation Sans (licence OFL).
- Nepršelo: shader se do sestavení nedostal a částice se uspaly mimo záběr. Navíc (i v editoru) pršelo jen v metr široké cloně.
- Hru nešlo na Windows sestavit kvůli dvojtečce v názvu produktu. Měřicí sestavení má vlastní název; **název skutečné hry pro sestavení čeká na rozhodnutí autora.**

**Nástroje:** menu `Eclipse/Build Benchmark (dev)`, potom `Eclipse.exe -benchmark vystup.csv` nebo `Eclipse.exe -smoke slozka` (písmo, NPC, déšť).

**Testy:** EditMode 177/177, PlayMode 12/12, audit NGO 0 chyb, kontrola sestavené hry v pořádku.

**Zbývá / rizika:** sebrání poznámky postavou nebylo projito ručně; poznámku si v multiplayeru ukládá každý hráč zvlášť a neověřeno je i její uložení u připojeného hráče; výlohy v přístavu jsou jen šedé desky.

![Poznámka v tabletu](img/faze5_21_tablet_poznamky.png)
![Místa poznámek](img/faze5_22_poznamky.png)
![Déšť v sestavené hře](img/faze5_23_dest.png)

---

## Fáze 5k – cesta k fotorealismu: skenované materiály, volné 3D modely, obloha

**Cíl autora je nově fotorealismus (R-015). Město se mu výrazně přiblížilo, ale fotorealistické ještě není:** postavy jsou pořád kapsle a část předmětů, lodě a voda jsou jednoduché.

**Implementováno:**
- **Zdi, ulice a střechy ze skutečných skenů** (Poly Haven, CC0): barva, reliéf, lesk a zastínění v měřítku v metrech. Cihly, kámen, omítka, panely, beton, dlažba, asfalt, tašky, prkna na molech, vlnitý plech.
- **Okna, okenice, balkony a výlohy jsou geometrie**, ne obrázek na zdi. Sklo odráží oblohu, za ním jsou závěsy.
- **34 volných 3D modelů** (Poly Haven, CC0), upravených pro hru: tři úrovně detailu, měřítko, sladěné barvy. Lavičky, popelnice, lampy, hydranty, klimatizace, zábrany, zakryté auto, nábytek a železné postele v úkrytu. Seznam a odkazy: `docs/Zdroje-a-licence.md`.
- **Stromy** s kůrou a listím ve třech úrovních detailu místo koulí.
- **Obloha** z fotografií mraků, tónovaná podle denní doby a počasí. V dešti ulice zmoknou a tvoří se kaluže.
- **Obraz:** odrazy v obraze (SSR), stínění v koutech (SSAO), stíny do 130 m, světlejší expozice.
- **Technický název produktu** je „PROJECT ECLIPSE - THE LAST HORIZON“ (R-016). Uložené pozice nebylo potřeba přesouvat, žádné na tomto PC neexistovaly.
- **Sloučené meshe města** jsou v 9 binárních souborech místo tisíců textových: 283 MB místo 1,4 GB.

**Podíl modelů:** Grok 4.7 napsal základ oblohy a odrazů, nápisů, stromů a lehátek (část větších úloh mu vypršela). GPT 6.3 Astra měla v době prací vyčerpaný limit. Výběr a úprava modelů, materiály, zapojení, opravy a ověření Claude.

**Otestováno:** EditMode 180/180, PlayMode 12/12, audit NGO 0 chyb, cesty mezi buňkami kompletní, kontrola sestavené hry v pořádku. Kontrola sestavení odhalila, že se odraz oblohy ve hře vůbec neobnovoval (v kvalitě PC byly vypnuté živé odrazové sondy) a mokré ulice byly modré; opraveno a znovu ověřeno.

**Výkon** (stejná sestava a postup jako 5j, zataženo, den; data `vykon-2026-12-22-5k.csv`):

| Místo | FPS nyní | FPS v 5j | p95 nyní | Trojúhelníky nyní |
|---|---|---|---|---|
| Old Quarter (nejhorší) | 117 | 318 | 10,0 ms | 10,4 mil. |
| Kampus | 128 | – | 11,0 ms | 6,7 mil. |
| Přístav, ulice | 149 | 358 | 11,4 ms | 6,2 mil. |
| Meridian Heights | 153 | 340 | 12,2 ms | 6,8 mil. |
| Přístav, nábřeží (nejlepší) | 211 | 438 | 10,8 ms | 3,4 mil. |

Cíl 60 FPS (p95 ≤ 20 ms) je dál splněn, ale snímková frekvence klesla zhruba na polovinu až třetinu a brzdí grafická karta. Paměť vzrostla z 0,9 na 3,2 GB, z toho grafická 2,1 GB. Na slabších kartách to bude potřeba řešit.

**Zbývá / rizika:**
- postavy hráčů a NPC jsou kapsle; to teď ruší dojem nejvíc;
- krabice jsou zatím prohledávatelné bedny a skříně, dveře, lodě a jeřáby; moře je jednoduchá plocha;
- vozidla zůstávají betaverze autora (prototyp);
- mokrá vozovka působí spíš ojíněle než mokře, kaluže je třeba doladit; v kvalitě Mobile se odraz oblohy podle počasí nemění;
- výkon neměřen v noci, v dešti, s více hráči ani na slabším PC;
- první sestavení po změně shaderů trvá desítky minut (kompilace variant), další je rychlé.

![Před a po](img/faze5_24_pred_po.jpg)
![Úkryt](img/faze5_25_ukryt.jpg)
![Déšť v sestavené hře](img/faze5_26_dest_ulice.jpg)

## Fáze 5l – realistické postavy: kůže, oči, vlasy s fyzikou

**Kapsle zmizely. Všech 5 postav příběhu a 10 podob hráče jsou lidé s pohybem, mimikou a vlasy ve větru.** Z běžné vzdálenosti působí věrohodně, úplně zblízka ještě ne jako fotografie.

**Implementováno:**
- **Modely** z volné knihovny Microsoft Rocketbox (MIT, R-017), upravené podle Character Bible: Lena, Mara, Tomas, Irena, Felix a 10 civilních kurýrů s batohem. Tři úrovně detailu.
- **Vlastní textura kůže** (póry, rýhy, prokrvení) a shader `Eclipse/Skin`, kterým kůží prosvítá světlo.
- **Oči, rty, obočí, řasy, vousy a vlasy:** vlastní textury očí s duhovkou, lesklé rty, chloupky jako skutečná geometrie.
- **Fyzika vlasů:** vlají podle větru a počasí, při běhu jdou dozadu, při předklonu přepadnou, v závětří se uklidní, neprocházejí hlavou.
- **Pohyb:** stání, chůze, klus, běh, dřep, gesta při řeči. Postavy stojí na skutečné zemi a dívají se na hráče.
- **Mimika:** mrkání a pohyb úst při řeči.
- **Multiplayer:** podoba podle pořadí hráče, dřep se posílá ostatním.

**Opraveno při kontrole:** při běhu vlasy skoro nevlály (chyba výpočtu, odhalil ji test), postavy zakláněly hlavu, ústa se otevírala příliš. Stavitel scény za sebou nechával prázdné složky „CombinedMeshes 1–18“.

**Otestováno:** EditMode 193/193, PlayMode 12/12, NGO audit bez chyb, všech 6 kontrolovaných tras NPC úplných, kontrola sestavené hry včetně postav, řeči a běhu. Dřep a první osoba prohlédnuty v editoru.

**Výkon** (RTX 3050, 1080p, sestavená hra): nejhorší místo Old Quarter 121 FPS (v 5k 117), p95 nejvýše 12,0 ms, paměť 3,5 GB (v 5k 3,2). Měřicí trasy mají v záběru málo postav, **deset hráčů pohromadě změřeno není**.

**Stav:** postavy, pohyb a fyzika vlasů otestované; pohyb úst **prototyp** (neodpovídá hláskám).

**Zbývá / rizika:**
- hráč zblízka má i s batohem a chloupky asi 50–60 tisíc trojúhelníků, rozpočet je 35 tisíc; rozhodne měření s deseti hráči;
- vzhled a dřep vzdáleného hráče neověřeny ve dvou spuštěných hrách;
- chybí čtvrtá úroveň detailu (LOD3) z Character Bible;
- hráč v první osobě nevidí vlastní ruce ani tělo;
- vlasy jsou zblízka místy vidět jako pásy, látka nemá vlastní fyziku;
- postavy nejsou změřené v noci, v dešti ani na slabším PC.

**Podíl modelů:** Grok 4.7 napsal základ ovládání animací; jeho shader kůže se nepodařilo dokončit, použil se vlastní. GPT 6.3 Astra měla vyčerpaný limit, do této fáze nepřispěla. Úprava modelů, textury, fyzika vlasů, zapojení a ověření Claude.

![Postavy: všech patnáct, bezvětří a vítr](img/faze5_27_postavy.jpg)
![Postavy v sestavené hře](img/faze5_28_postavy_ve_hre.jpg)

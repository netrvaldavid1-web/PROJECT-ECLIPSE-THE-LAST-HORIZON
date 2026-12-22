# 06 – Art Bible

**Stav dokumentu:** Návrh v1.0. Příběhový a světový kánon viz `02-Story-Bible.md` a `03-World-Bible.md`; při rozporu platí kánon. Postavy viz `04-Character-Bible.md`, UI viz `10-UI-UX-Design.md`.

**Technický základ:** Unity 6.7 LTS, Universal Render Pipeline (URP). Platformy: PC, konzole, Android, iOS. Hodnoty rozpočtů v tomto dokumentu jsou **cílové hodnoty k ověření profilováním**, ne záruky.

---

## 1. Vizuální pilíře

| # | Pilíř | Co to znamená v praxi |
|---|---|---|
| 1 | **Maximální realismus v mezích platforem** | Fyzikálně věrné materiály (PBR), reálné proporce, reálné měřítko. Kde mobil nezvládne efekt, nahradíme ho levnější *věrohodnou* aproximací, ne stylizací. |
| 2 | **Přízemní, civilní svět** | Aurelie je moderní země, ne postapokalyptická pustina. Věci jsou zaprášené, ne rozbité. Katastrofa je tichá: nejde o ruiny, jde o to, že přestalo fungovat něco, co jsme brali za samozřejmé. |
| 3 | **Tichý thriller** | Napětí vzniká kompozicí, světlem a absencí, ne efekty. Prázdné chodby, zhasnuté displeje, zvuk větru. Nic nekřičí. |
| 4 | **Kontrast moderního a zchátralého** | Čisté skleněné věže vedle zablokovaných ulic; funkční generátorové světlo v mrtvé čtvrti. Tento kontrast je hlavní vizuální motiv po Eclipse. |
| 5 | **Čitelnost pro hru** | Cesty, interaktivní objekty a nebezpečí musí být čitelné i ve ztlumené paletě (tvar, kontrast hodnot, světlo), ne jen barvou. |

### 1.1 Tvrdé pravidlo klienta: žádné přehnané filtry

- **Zakázáno:** výrazné barevné filtry (zelený/oranžový/modrý „look“ přes celou hru), umělé dramatické grading LUT, silný vinětační a chromatický aberační efekt, výrazný film grain, přepálený bloom, sépiový a „postapo“ filtr.
- **Povoleno:** neutrální, fyzikálně motivované zobrazení. Tonemapping slouží k věrnému mapování HDR, ne k vytvoření „stylu“. Barva scény vzniká **ze světla a materiálů**, ne z post-processingu.
- **Kontrola:** každý Volume profil prochází review proti referenčním fotografiím (kap. 11). Pokud scéna vypadá dobře jen s gradingem, problém je v osvětlení nebo materiálech a opravuje se tam.
- Mírné, citlivé efekty (jemný bloom, mírná vinětace do 0,1, jemná expozice) jsou v pořádku; pravidlo je „nesmí se to dát poznat jako filtr“.

---

## 2. Barevné palety

Hex hodnoty jsou **referenční barvy materiálů a hlavních ploch** (albedo, ne výsledek po osvětlení). V PBR se vyhýbáme čisté černé a čisté bílé: albedo ≈ 30–240 sRGB.

### 2.1 Před Eclipse vs. po Eclipse

| Aspekt | Před (do 17. 10. 2034) – jen flashbacky, plakáty, fotografie, marketing | Po (herní čas 20. 10. – konec listopadu) |
|---|---|---|
| Nasycení | Přirozené, střední | Sníženo o 10–20 % u umělých barev; přírodní barvy zachovány |
| Osvětlení | Čisté, teplé slunce, bílé LED, neonové reklamy | O něco slabší a studenější denní světlo; elektrické osvětlení **většinou mrtvé**; ostrůvky generátorů, svíček, čelovek |
| Povrchy | Čisté, leštěné sklo a nátěry | Prach, šmouhy, mokré skvrny, vyvětralé nátěry, odpadky |
| Dominantní kontrast | Barevné značky a reklamy v čistém městě | Teplé „živé“ světlo (generátor, oheň) v chladném mrtvém prostředí |

**Pravidlo teplo/chlad:** denní světlo po Eclipse má barevnou teplotu cca 5 800–6 300 K (o málo studenější než běžných ~5 500 K ve světle poledne mírného pásma); umělé zdroje přežívající po katastrofě zůstávají teplé (1 800–3 200 K). Svět je tak chladný a lidská přítomnost teplá.

### 2.2 Paleta podle oblastí

Každá oblast má 5 barev: **primární materiál / sekundární materiál / akcent / stín (nejtmavší albedo) / „zlomová“ barva** (jediný výrazný prvek, který oblast pozná i z dálky).

| Oblast | Primární | Sekundární | Akcent | Stín | Zlomová barva | Poznámka |
|---|---|---|---|---|---|---|
| **Old Quarter** | `#8C8478` pískovec | `#5E554B` tmavé dřevo, břidlice | `#A9744F` měděné střechy | `#2B2824` | `#9C4A3C` cihlová červeň (dveře, markýzy) | Teplý kámen, vlhké zdi, patina |
| **Meridian Heights** | `#7E8A92` ocelové sklo | `#B7BEC3` hliník, beton | `#3F6F8A` modrá skla | `#1E2428` | `#D8D2C4` mramor lobby | Čisté, ale mrtvé; odrazy oblohy, rozbité okno občas |
| **Harbor Lane** | `#8A5B45` cihla | `#4F5A5E` litina, voda | `#C0A25A` mosaz (bary, štíty) | `#2A2321` | `#3E7C70` patinovaná zelená (okenice, zábradlí) | Přestavěné sklady, lodní lana, bedny |
| **Eastmoor** | `#A7A9A3` panelový beton | `#7A7F7C` špinavě šedý nátěr | `#C98A3D` okrová (balkony, prádlo) | `#32352F` | `#B84F3A` výstražná červená (vstupní dveře, plechové boxy) | Opakující se panely, lidé je personalizují (kap. 4.3) |
| **University Hill** | `#B3A88F` neoklasicistní omítka | `#6E7F73` zelená patina, trávníky | `#7A2F36` bordó (univerzitní vlajky) | `#2A2D2A` | `#E4DFD0` bílý mramor, sloupy | Nemocnice St. Aurel: `#DCE3E2` sterilní bílá + zelenkavé linoleum `#7FA08E` |
| **Westgate** | `#6A6E6B` ocel, hrubý beton | `#8B6F47` rez | `#D2A23A` signální žlutá (strojní, kolejnice) | `#222424` | `#8A3A2F` vyblednutá červená (vagóny, depa) | Průmysl, olej, kolejiště |
| **Linden Park** | `#9BB08A` zahrady (zeleň) | `#C9B79C` omítky, dřevěné fasády | `#B8715B` terakota | `#2E3228` | `#E9E2D2` bílé plotky a okenní rámy | Světlé, klidné, opuštěné; zarostlé zahrady |
| **Northridge** | `#44574A` jehličnatý les | `#6E7378` žula, mokrý kámen | `#B79457` dřevo chat | `#1C2420` | `#E8ECEE` sníh (od kap. 3), mlha | Chladná, vlhká, nízký kontrast v mlze |
| **Greyhaven** | `#5F625F` špinavý beton, ocel | `#7D4B3A` cihla továren | `#C77B2B` oranžové kontejnery, jeřáby | `#1F2121` | `#2E5D75` namodralé lodní nátěry | Přístav: kontejnery tvoří barevné bloky |
| **Solara** | `#CDBFA5` omítky, písek | `#8C9AA0` útesy, slaná mlha | `#4E8CA6` moře | `#33302B` | `#E3DCCB` bílé vápno majáku a hotelů | Hotely 70. let: brutalismus + pastelové markýzy `#C9A77A` |
| **The Forgotten Zone** | `#9AA2A3` sterilní šedá, nátěr | `#5C6567` ocel, beton | `#E7B93B` bezpečnostní žlutá | `#181B1C` | `#BFD6D8` studená zářivka (jediná „bílá“) | Technická, sterilní, nejnižší saturace v celé hře |

**Pravidlo saturace:** průměrné nasycení scény po Eclipse nepřesáhne ~35 % (HSV S); výjimky jsou drobné plochy (signály, frakční prvky, zlomová barva).

### 2.3 Identita frakcí

Frakce se odlišují **třemi vrstvami**: (1) barva, (2) symbol, (3) způsob označení členů. Barvy frakcí používáme **střídmě** (malé plochy), aby nerušily realismus; dominuje materiál a opotřebení.

| Frakce | Barvy (primární / sekundární) | Symbol | Označení členů | Vizuální styl základen |
|---|---|---|---|---|
| **Restoration Council** (Rada, Kell) | `#2F3B4A` tmavě modrošedá / `#C7B26A` matné zlato | Stylizovaný sloup se stoupajícím sluncem nad obzorem (odkaz na aurelskou symboliku; geometrický, symetrický) | Modrošedá **páska na levé paži se zlatým proužkem**; vojenskému stylu odpovídají sladěné reflexní prvky u hlídek; kovové odznaky pro velitele | Pořádek: stejné cedule, nápisy šablonou, barikády z ocelových zábradlí, řádky stanů a přídělová okénka |
| **Free Communities** (Brekke) | `#5B6B4A` mechová zelená / `#B99A5E` len, dřevo | Strom nebo horský hřeben v kruhu, ručně malovaný/vyřezávaný | **Zelená látková stuha** uvázaná na zápěstí nebo batohu; drobné dřevěné přívěsky | Dřevo, kámen, pletivo, ručně malované cedule, zahrádky, zásobárny |
| **Helios Research Group** (Varga) | `#D9DDDF` laboratorní bílá / `#E7B93B` bezpečnostní žlutá + `#BFD6D8` | Čistý geometrický znak: kruh s linkou obzoru (ve stylu korporátního loga Helios, mírně opotřebený) | Identifikační karty na lanyardu, žlutý pruh na rukávu overalů a ochranných obleků; číslo sekce | Sterilní, technické, kontejnerové moduly, kabeláž ve svazcích, štítky a QR/čárové kódy |
| **Civilian Network** (dobrovolníci) | `#3E7A8A` dobrovolnická tyrkysová / `#E9E4D6` zašedlá bílá | Otevřená dlaň nebo jednoduchý kříž v kruhu (ručně přemalovaný šablonou) | **Tyrkysová páska s bílou značkou** na paži; improvizované tabulky „kdo kde je“ | Provizorní: přikrývky, plachty, kartonové popisky, vývěsky s jmény, hromadné kuchyně |
| **Meridian Collective** (Marr) | `#C77B2B` přístavní oranžová / `#2B3033` antracit | Dvojice zkřížených kabelů tvořících písmeno M nebo uzel (reference kabelové ústředny) | **Oranžová reflexní páska** nebo oranžový límec/kapsa; kabelový „uzel“ na batohu | Průmysl: sudy, kontejnery, kabelové cívky, generátory v řadách, obchodní stánky |

**Pravidla označení:**
- Páska/stuha je **vždy na stejné straně a ve stejné šířce** (cca 8 cm), aby se hráč naučil frakci poznat z dálky bez UI.
- Ne každý člen nosí označení stejně (nižší disciplína = špinavá, svázaná, zakrytá bundou). Disciplína označení vypovídá o frakci i o týdnu hry.
- Plakáty a letáky frakcí vycházejí z jejich barev a symbolů, tištěné jednoduchou technikou (kopírka, šablona), nikoli profesionálním designem.

---

## 3. Obloha a světlo

### 3.1 Signature: „prstenec Eclipse“

- Kolem slunce je **tmavý prstenec** (ve světě: pole láme světlo, viz Story Bible 2.2). Je viditelný celý den; je to hlavní vizuální „podpis“ hry.
- **Provedení:** prstenec je součást oblohy, ne postprocesu. Doporučený přístup: vlastní skybox shader (Shader Graph) nad procedurální/HDRI oblohou, který kolem směru slunce vykresluje mírně ztmavený anulus (vnitřní poloměr cca 6–9° od středu slunce, šířka cca 3–5°, měkké okraje, hodnota ztmavení 15–30 %). Parametry se vážou na čas dne a počasí (v mlze a při zatažení je slabší, ale nikdy zcela nezmizí).
- **Pravidlo realismu:** prstenec je jemný, nikoli černý kruh. Hráč ho má **registrovat po chvíli**, ne ho vidět jako grafický prvek. Žádná animace „pulzování“; změna jen s časem a počasím.
- Slunce samo zůstává reálně jasné; **denní světlo je o ~8–12 % slabší (expozice) a chladnější** než by odpovídalo ročnímu období. Stíny jsou o něco měkčí.

### 3.2 Klíče denní doby

| Čas | Barva světla (orient.) | Charakter | Poznámka k Eclipse |
|---|---|---|---|
| Svítání (06:30–07:30) | `#E9C9A0` → `#CFD6DD` | Nízké, měkké, mlha u řeky Vell a moře | Prstenec nízko u obzoru, nejlépe čitelný |
| Ráno / poledne | `#F1EFE7` – `#E4EAF0` | Neutrální až studené, hustší stíny | Prstenec přímo nad hlavou, nejslabší kontrast |
| Odpoledne | `#EBDDC2` | Mírně teplé, delší stíny | Prstenec se zvýrazňuje |
| Soumrak (16:30–17:30; v listopadu dříve) | `#D9A47A` → `#4B5B7A` | Krátké, chladnější než před Eclipse | Poslední výrazný „teplý“ okamžik dne |
| Noc | Měsíc `#9AA9C2`, umělé zdroje teplé | Tmavé, mnoho zcela černých čtvrtí; měsíční světlo a hvězdy | Hvězdy jsou lépe vidět (žádné městské světlo), ale ne přehnaně |

V listopadu se den zkracuje; to je důležité pro tlak příběhu (Story Bible 3.1) a pro vizuální progresi (kap. 6.3).

### 3.3 Polární záře u Pylonů

- Vidět **pouze v noci a v okruhu cca 1–3 km od Pylonů** (a slabě na obzoru jinde). Barvy: zelenkavá `#6FD1A0` s příměsí fialové `#8E6FC4`; nízká sytost, nízká svítivost (záře je záměrně slabá).
- Realizace: vrstva obrovských jemných mesh pásů + shader s noise (Shader Graph), emisní, s opacitou a dohasínáním podle vzdálenosti k Pylonu. **Nesmí** být přehnaně psychedelická ani reagovat na děj dramaticky; mění se pomalu.
- Silnější pole = jemně nestabilní světla a drobná elektronika (viz kap. 5 a World Bible kap. 8). Vizuální projev: blikání lamp, rušení na obrazovkách v herním světě (ne screen-space efekt přes celé UI).

### 3.4 Počasí

| Počasí | Vzhled | Technická poznámka |
|---|---|---|
| **Jasno** | Studená, jasná obloha, výrazný prstenec | Základní stav pro porovnání s ostatními |
| **Déšť** | Mokré povrchy (zvýšená smoothness, tmavší albedo), kaluže (decal/vertex paint + reflexe), jemný šum kapek v dálce | Wetness přes globální shader parametr; částice s LOD; na mobilu zjednodušené |
| **Bouře** | Tmavá, nízká oblačnost, silný vítr, blesky (světelný flash + zvuk), případně nízká viditelnost | Blesky jako světelný event + skybox flash; bez zbytečného postprocesu |
| **Mlha** | Nízká viditelnost, měkké siluety, hlavně Northridge, Harbor Lane, Solara za svítání | Viz kap. 3.5 – distance fog + výškové mlžné vrstvy |
| **Sníh (Northridge)** | Od kapitoly 3 (listopad): tenká sněhová pokrývka, námraza, sníh na střechách a větvích | Globální „snow coverage“ parametr (world-space normal), vegetace s vertex-color/blend; vyšší tier detailnější |
| **Vítr** | Pohyb vegetace, vlajky, plachty, látky; prach a listí | Wind zóny a shader vertex animace, ne simulace |

### 3.5 Jak to postavit v URP (realisticky)

**Poctivé shrnutí limitů:** URP **nemá** vestavěnou plnohodnotnou volumetrickou mlhu ve stylu HDRP (Volumetric Fog / Local Volumetric Fog). Cokoli „volumetrického“ v URP je proto kombinace levnějších technik; ověřit v dokumentaci verze 6.7 před implementací. **Oprava 2026-12-22:** URP v nainstalované verzi 6.7 už Volumetric Fog i odrazy v obraze (SSR) obsahuje. SSR hra používá, volumetrická mlha zatím není zapnutá ani změřená.

| Oblast | Doporučený postup | Poznámky |
|---|---|---|
| **Obloha** | Vlastní skybox materiál (Shader Graph), případně HDRI z Poly Haven jako základ + vlastní vrstva pro prstenec; proměnné slunce a oblačnosti řízené skriptem denního cyklu | Sun = Directional Light; HDRI v několika časových klíčích a blendování, nebo procedurální gradient + HDRI pro odrazy |
| **Mlha** | Vestavěná fog (Lighting → Environment; lineární / exp / exp2) pro základní distanční mlhu; **výšková mlha** a mlha v údolích řešena vrstvami průhledných mesh/billboardů s měkkým depth fade a částicemi | Rozsah a hustota řízené počasím a lokalitou |
| **Světelné paprsky (god rays)** | Levné: **particle/mesh karty** s aditivním/alfa materiálem u oken, katedrály a lesa; v kritických scénách (katedrála, Helios Core) ručně ladit. Případně vlastní Renderer Feature / fullscreen pass pro screen-space light shafts | Fullscreen efekty na mobilu jen ve zkrácené/vypnuté verzi |
| **Volumetrika ve vybraných místech** | Pokud bude potřeba skutečná volumetrika (uvnitř Helios Core, tunely), zvážit **třetí stranu** nebo vlastní Renderer Feature (raymarch ve fullscreen passu). **Teprve po prototypu a profilování**; nesmí se stát závislostí celé hry | Mobil: nikdy |
| **Globální osvětlení (GI)** | **Adaptive Probe Volumes (APV)** pro nepřímé osvětlení dynamických i statických objektů (podporováno v URP v Unity 6), baked lightmapy u statické geometrie interiérů, kde to dává smysl | Interiéry s generátorovým světlem a okny: probe volumes + několik doplňkových světel |
| **Odrazy** | **Reflection Probes** (baked; v interiérech a na ulicích); hlavní čitelnost mokrých povrchů a skla; screen-space reflections není základem, nespoléháme na ně | Na mobilu méně prób a nižší rozlišení kubemap |
| **Stíny** | Cascaded Shadow Maps pro slunce, soft shadows na PC/konzoli; další světla se stíny jen omezeně | Viz kap. 9 |
| **Post-processing** | **Volume framework** (global + lokální volume pro interiéry/oblasti): Tonemapping (**Neutral** jako výchozí, ACES jen pokud prokazatelně lépe sedí po testu na referencích), **mírný Bloom** (intenzita nízká, práh vysoký), Exposure/Color Adjustments minimálně (viz 1.1), Vignette ≤ 0,1, bez výrazného Film Grain/Chromatic Aberration | Auto-exposure/exposure kompenzace jemně mezi interiérem a exteriérem; mobil: minimální sada (tonemapping + lehký bloom) |
| **Render path** | Vybrat dle testu (Forward / Forward+) vzhledem k počtu světel ve scéně; mnoho malých světel (svíčky, generátory) je klíčové | Rozhodnutí patří do TDD; zde jen požadavek: měnit počet světel bez drastické ztráty výkonu |

**Kvalitativní úrovně (tiers):**

| Tier | Cíl | Obloha/mlha | GI | Stíny | Post-processing |
|---|---|---|---|---|---|
| **PC High** | 60 FPS (cíl) | Plná obloha, výškové mlhy, light shaft karty | APV vysoké rozlišení + probes | CSM 4 kaskády, vzdálené stíny dlouhé | Plná sada (bloom, tonemap, SSAO) |
| **Console** | 30 FPS stabilní / 60 FPS dle režimu | Plná obloha, jednodušší mlhy | APV střední | CSM 3–4 kaskády | Plná sada, SSAO lehčí |
| **Mobile** | 30 FPS | Zjednodušená obloha (menší textury), distance fog | APV minimum / baked lightmapy | CSM 1–2 kaskády, kratší vzdálenost | Minimum |

---

## 4. Architektura a modulární sada

### 4.1 Architektonický jazyk podle oblastí

| Oblast | Styl | Materiály | Stáří a opotřebení |
|---|---|---|---|
| **Old Quarter** | Aurelská tradice 18.–19. st.; úzké uličky, štíty, arkýře, katedrála | Pískovec, cihla, dřevěné nosníky, měděné/břidlicové střechy | 100–300 let; vlhkost, mech, oprýskaná omítka |
| **Meridian Heights** | Moderní korporátní věže 1995–2030 | Skleněné fasády, ocel, hliníkové panely, mramor ve foyer | Nové; špína, prach, rozbité sklo ojediněle |
| **Harbor Lane** | Přestavěné cihlové sklady, mosty, mola | Cihla, litina, dřevo, plechové markýzy | 80–150 let; moderní bary a štíty uvnitř starých zdí |
| **Eastmoor** | Panelová sídliště 1960–80 | Prefabrikovaný beton, ocelová okna, plastové doplňky | 40–60 let; vybledlé fasády, přizpůsobené balkony |
| **University Hill** | Neoklasicismus + moderní kampus; nemocnice | Omítka, kámen, sklo; sterilní interiéry | Smíšené; kampus čistší než starší budovy |
| **Westgate** | Depa, sklady, nádraží | Ocel, vlnitý plech, beton | 50–120 let; olej, rez, zaprášené haly |
| **Linden Park** | Rodinné domy, předměstí | Omítka, dřevo, taška, ploty | 20–70 let; zahrady zarůstají |
| **Northridge** | Horské chaty, dřevěné vesnice (Brekkeby), hydroelektrárna Tarn (1961), válečné bunkry | Dřevo, kámen, železobeton | Různé; bunkry staré, hráz odolná, chaty užívané |
| **Greyhaven** | Cihlové továrny 1900–1930, moderní logistika, řadové domy (Saltrow) | Cihla, ocel, kontejnery, beton | Průmyslová patina, rez |
| **Solara** | Maják 15. st. (kámen), rybářská vesnice Merrow, hotely 70. let (brutalismus/pozdní modernismus) | Kámen, vápno, odhalený beton, markýzy | Slaná koroze, vybledlé pastely |
| **Forgotten Zone** | Technické prostředí: kontejnerové moduly, bunkry, administrativní budova | Beton, ocel, plast, laboratorní materiály | Mladé (2020–2034), opuštěné: čisté, ale mrtvé |

### 4.2 Modulární stavebnice

**Cíl:** velké množství rozmanitých budov z omezeného množství kvalitních dílů, aniž by místa vypadala generická.

**Vrstvy kitu:**
1. **Strukturální moduly** (zeď, nároží, okno, dveře, římsa, střecha, schodiště) v mřížce (např. 1 m / 0,5 m na hranách, výška podlaží dle období: 3,0–3,4 m historické, 2,8 m panelové, 3,6–4,2 m kancelářské).
2. **Fasádní varianty** (oprava, omítka, cihla, graffiti, plakáty): řešeno **materiálovými instancemi + trim sheets + decaly**, ne novými mesh.
3. **Dodatky:** markýzy, kabeláž, antény, klimatizace, balkonové nástavby, ručně přidané prvky obyvatel.
4. **Dresing:** odpadky, bedny, vozidla, plakáty (viz kap. 6, 7).

**Pravidla proti opakování:**
- Žádné dvě sousední budovy nesmí být stejná kombinace modulů a materiálových variant.
- Každý blok obsahuje **min. 1 unikátní prvek** (nezvyklý štít, výlep, nátěr, vystavěný přístavek).
- Max. 3 identické „panelové“ budovy v řadě v Eastmooru; následují změna orientace, varianty balkonů a opotřebení.
- Pro každou čtvrť definovat **„landmark“ pravidlo**: z každé ulice je v dohledu alespoň jedna orientační stavba nebo prvek.
- Stejná budova se nesmí objevit dvakrát v zorném poli bez vizuálního rozlišení (zrcadlení, výška, materiály, dodatky).
- Pro všechny moduly platí jednotná **grid a pivot konvence** (umožní snapping a rychlé skládání).

### 4.3 Eastmoor: opakování jako příběh

Panelové domy jsou záměrně opakující se, ale **lidé je přizpůsobili**: barvy záclon, zasklené balkony, vlajky, ručně psané cedule. Hráč má poznat, že žije-li se tu „stejně“, tak je každý byt jiný.

### 4.4 „Hero“ budovy

| Budova | Umístění | Klíčové vizuální rysy | Role |
|---|---|---|---|
| **Calder Tower** | Meridian Heights | Nejvyšší věž, skleněný štít s vertikálními linkami, logo Calder Dynamics; mrtvý, ale pořád impozantní | Velitelství Rady, vizuální dominanta města |
| **Katedrála sv. Aurela** | Old Quarter | Kamenná gotika/pozdní románský styl s věží; interiér s paprsky světla (obrazy kruhu a slunce – symbol svítání) | Noclehárna; emoční centrum |
| **Velmont Central (nádraží)** | Velmont | Ocel a sklo z roku 1902, velká zasklená hala, hodiny stojí v čase 14:06 | Ikona; „zastavený čas“ jako motiv |
| **Nemocnice St. Aurel** | University Hill | Kombinace starého neoklasicistního křídla a moderního pavilonu; jediné místo s funkčním světlem z generátorů | Bezpečné útočiště a zdroj příběhu |
| **Meridian kabelová ústředna** | Greyhaven | Cihlová hala + moderní nástavby, kabelové žlaby, antény; oranžová značení Meridian Collective | Sídlo Meridian Collective |
| **Maják Cape Lumen** | Solara | Nejstarší stavba (15. st.), surový kámen, bílé vápno, lucerna s optikou | Odkaz na starobylé „světlo“; vizuální cíl |
| **Horizon Station (Pylon 14)** | Solara, útes | Nedokončená konstrukce: vidět lešení, odkryté ocelové žebroví, chybějící části pláště | Finále; vizuálně „dopsaný příběh“ |
| **Helios Core** | Forgotten Zone, podzemí | Tři podlaží: odshora administrativa → technický sál → jádro s reaktorovým prostorem; studená zářivka, kabeláž | Odhalení pravdy |
| **Pylony** | Celá mapa | Viz kap. 5 | Hlavní vizuální motiv hrozby |

---

## 5. Pylony a průmyslový design Helios

### 5.1 Jazyk tvarů

14 ionosférických vysílačů: veřejně prezentovány jako **„atmosférické monitorovací stanice“**, proto vypadají **inženýrsky střízlivě, ne zlověstně**: žádné ostny, lebky, neony. Hrozba vzniká měřítkem, symetrií a ticho.

- **Základní silueta:** štíhlý konický nebo mírně zužující se příhradový stožár (výška 80–120 m), ve třetině výšky **prstencový „kolár“** (kruhová plošina s anténními moduly), na špičce **vřetenovitý emitor** (hladká kapsle s jemnými žebry). Prstenec = tichý odkaz na prstenec Eclipse a motiv kruhu v logu Helios.
- **Variace:** 14 Pylonů se liší **v detailu, ne v siluetě**: výška, počet prstenců na stožáru (1–3), terén (horský, pobřežní, městský, lesní), stav a stáří.
- Měřítko: musí být viditelné z dálky a sloužit jako **orientační bod**; hráč by měl vždy vidět alespoň jeden Pylon z otevřeného prostranství.

### 5.2 Materiály

| Část | Materiál | Poznámky |
|---|---|---|
| Příhradová konstrukce | Pozinkovaná ocel `#9AA0A3`, matná | Podélné škrábance, vodní skvrny |
| Prstenec / kolár | Světlý lakovaný kov `#D9DDDF`, kontrolní žlutý pruh `#E7B93B` | Značení výšky, čísla Pylonu (P-01 až P-14) |
| Emitor | Kompozit/keramika `#C9CFD2`, hladký, mírně saténový | Při aktivní fázi jemná emise |
| Základna | Beton, plot, kontejnerový modul, rozvaděče | Stanice vypadá jako běžný energetický objekt |

### 5.3 Světla a stavy

| Stav | Vzhled | Kde |
|---|---|---|
| **Aktivní (běžný po Eclipse)** | Vrcholová světla: studená bílá/modrozelená `#BFE8DA`, **pomalu pulzující (cca 6–10 s cyklus)**, malá intenzita; slabá polární záře nad Pylonem | 13 funkčních Pylonů |
| **Nestabilní** | Světla nepravidelně blikají; kolem základny se rozptylují drobné elektrostatické jevy (jemné částice); lampy v okolí a elektronika selhávají | Silnější pole, oblasti Forgotten Zone |
| **Poškozený** | Chybějící panely, zčernalé kontakty, spálené izolátory; světla nesvítí nebo jen část | Po sabotáži, bouři, případně hráčově akci |
| **Vypnutý** (po dobrém konci) | Světla zhasnuta, pole zmizelo; konstrukce zůstává | Epilog |
| **Pylon 14 / Horizon Station** | Nedokončený: odkryté žebroví, bez emitoru nebo s dočasným; žádné světlo, jen pracovní lampy | Finále |

### 5.4 Originalita

Vzhled Pylonů vychází z reálné telekomunikační, meteorologické a radarové infrastruktury (příhradové stožáry, radiolokátorové kopule, vysokonapěťové rozvodny), nikoli z konkrétní existující hry nebo filmu. Pokud se při reviewu objeví podobnost s existujícím dílem, silueta se upraví.

---

## 6. Environmentální vyprávění

### 6.1 Pravidla pro interiéry

1. **Každá místnost odpovídá na tři otázky:** Kdo tu žil/pracoval? Co dělali v okamžiku 17. 10. 14:06? Co od té doby odnesli nebo nechali?
2. **Objekty mají důvod:** žádná „náhodná“ hromada věcí; každý prop buď souvisí s obyvatelem, nebo s dobou (jídlo, léky, svíčky, baterky).
3. **Stopy lidí po Eclipse:** přemístěný nábytek, zatemněná okna, zásoby vody, zapsané cedule, ručně psané vzkazy, prázdná místa po vzatých věcech.
4. **Světelné zdroje vyprávějí:** zapálená svíčka = někdo je blízko; chladná zářivka v generátorové zóně = organizovaná frakce.
5. **Nenápadné vodítko:** drobné detaily odkazují na hlavní příběh (kurýrní tablety, výstřižky o Helios, letáky), nikdy ne explicitně a nikdy ne s „zvýrazněním“.
6. **Bez nadsázky:** žádné „hororové“ krvavé stěny ani kostry. Smrt je zobrazena zdrženlivě a lidsky (viz Story Bible, kap. 7: tón).

### 6.2 Příklady podle místa

| Místo | Co vyprávějí objekty |
|---|---|
| Byt v Eastmooru | Rodinné fotky na lednici, ručně psaný rozpis „kdo nosí vodu“, nedojedené jídlo z 17. 10., zablokovaný výtah |
| Redakce Velmont Herald | Rozložené noviny z 16. 10., psací stroj přivlečený z archivu, nástěnka s fotografiemi, vlastnoručně lepené letáky |
| Nemocnice St. Aurel | Provizorní lůžka na chodbách, rozpisy generátorů a kyslíku, označení pacientů fixou, dětské kresby |
| Kancelář Calder Dynamics | Hrnek na stole, nezavřený notebook s mrtvým displejem, vnitřní plakát o „bezpečnosti Pylonů“ |
| Chata v Northridge (Voss) | Pečlivě sbalené věci, stopy spěchu, mapy s pozn., zbytky jídla |

### 6.3 Stádia úpadku (6 týdnů)

| Týden | Stav města | Vizuální projevy |
|---|---|---|
| **1 (20.–26. 10.)** | Šok, ale svět je ještě „čerstvý“ | Prach minimální, odpadky jen místy, jídlo v obchodech částečně vydrancováno; barikády improvizované; barevné reklamy ještě svěží |
| **2** | Zásoby docházejí | Prázdné regály, ručně psané ceduly, první zabarikádované vstupy; trochu více odpadků |
| **3** | Výměnné trhy | Provizorní stánky, plachty, sušené prádlo, vodní sudy; barikády posílené |
| **4** | Zhoršení povětrnostních podmínek | Plíseň a vlhkost uvnitř, opadané listí všude, mokré povrchy; zarůstání trávy ve skulinách |
| **5** | Chlad | Kouř z komínů, zatemněná okna, vrstvy oděvů; první sněhové pruhy v Northridge |
| **6 (konec listopadu)** | Zima, vyhrocení | Zimní vybavení, oheň v sudech, mráz a námraza, zřetelné poškození jinak čisté infrastruktury, skutečně opuštěné čtvrti |

**Technicky:** stádium úpadku = sada **materiálových parametrů a dresing variant** (decal sety, množství odpadků, wetness, moss/mold blend) řízená globálním „Decay Level“ 0–5 (nikoli duplicitní scény). Konkrétní implementace patří do TDD.

---

## 7. Postavy, rekvizity a vozidla

### 7.1 Postavy

Podrobnosti o postavách (design, kostýmy, charakteristiky) jsou v `04-Character-Bible.md`. Art Bible stanoví jen obecná vizuální pravidla:
- **Realistické proporce a měřítko**; rozmanitost věků, postav a etnik (Aurelie je multikulturní, viz World Bible 9).
- **Oblečení odpovídá klimatu, času a frakci** (označení viz kap. 2.3); vrstvení s přibývající zimou.
- **Opotřebení je postupné:** po 6 týdnech je oblečení špinavější, záplatované, ne roztrhané.
- Tvůrčí volnost avatara (kustomizace) nesmí narušit čitelnost frakcí.

### 7.2 Rekvizity

- Rekvizity jsou **reálné, rozpoznatelné** a z doby 1970s–2034; značky fiktivní.
- Zásady: nepřehánět poškození; věci jsou spíš opuštěné než zničené.
- Každá interaktivní rekvizita má **čitelnou siluetu** a drobný vizuální signál (kontrast hodnot, světlejší hrana, lehký highlight při pohledu); bez zářících obrysů.

### 7.3 Vozidla

| Aspekt | Pravidlo |
|---|---|
| **Značky** | Pouze fiktivní: lokální aurelské značky (např. Kestrel, Vellman, Auric, Northline Trucks); logotypy jednoduché, geometrické |
| **Éra** | Mix **1970s–2034**: staré sedany, dodávky, motorky, nákladní vozy, moderní SUV, elektromobily |
| **Co jezdí po Eclipse** | Dle Story Bible 2.4: vozy bez složité elektroniky (1970–2005) jezdí; moderní s elektronikou zčásti; baterie a generátory fungují dál od Pylonů. Vizuálně: staré vozy zaprášené, ale používané (náplně, kanystry, provizorní opravy); moderní elektromobily často stojí zablokované |
| **Stav** | Odstavené vozy po silnicích (A1 částečně zablokována), vraky jen místy; palivo je vzácné, takže jezdící vozy působí „jako hodnota“ |
| **Označení frakcí** | Pásky/vlaječky nebo malé symboly na dveřích (viz kap. 2.3) |
| **Materiály** | Lak se stářím matní, rez v blátnících, ohrnuté lemy; na mobilu jedna textura na vozidlo (atlas) |

---

## 8. Materiály a textury

### 8.1 PBR workflow

- **Metallic/Roughness** (shader URP Lit nebo vlastní Shader Graph). Metalness je převážně binární (0 nebo 1; přechody jen u koroze/špíny).
- **Mapy:** BaseMap (albedo), Normal, MaskMap-like kombinace: Metallic (R) / Occlusion (G) / Detail mask (B) / Smoothness (A), pokud tak bude zvoleno v TDD; jinak standardní URP rozvržení. Konvenci zafixovat před produkcí.
- **Albedo:** neutrální, bez vypáleného osvětlení; hodnoty v rozsahu ~30–240.
- **Kalibrace:** referenční materiály (cihla, beton, kov, dřevo, látka, sklo) vytvořit jako **Master Materials** a všechny instance z nich odvozovat.

### 8.2 Texel density

| Tier | Cíl (px/m) pro typické prostředí | Hero / těsný pohled | Max rozlišení textury (jednotlivé) |
|---|---|---|---|
| **PC High** | 512 | 1024 | 4096 (jen hero), běžně 2048 |
| **Console** | 512 | 768–1024 | 2048 (hero 4096 jen výjimečně) |
| **Mobile** | 128–256 | 256–384 | 1024 (běžně 512, malé props 256) |

Pravidlo: **jednotná texel density v rámci scény** (tolerance ±25 %); výjimky pro hero objekty.

### 8.3 Rozpočty textur

| Kategorie | PC / Console | Mobile |
|---|---|---|
| Hero prop (vozidlo, hlavní objekt) | 2 × 2048 sady nebo 1 × 4096 | 1 × 1024 |
| Standardní prop | 1 × 1024–2048 | 1 × 512 |
| Budova (modulární) | Trim sheet 2048–4096 + tilable materiály 1024–2048 | Trim sheet 1024–2048 |
| Terén | 4–6 vrstev tilable 1024–2048 | 3–4 vrstvy 512 |
| Postava (viz 04) | Dle Character Bible | Zjednodušeno |

Komprese: BC7 / BC5 pro normaly (PC/konzole), ASTC (mobil; blok 6×6 nebo 8×8 podle kvality). Mipmapy, streaming mipmap a texture budget v quality settings.

### 8.4 Trim sheets, decaly, vertex painting

- **Trim sheets:** základ modulárních budov; jedna sada na styl (cihla, beton, kov, dřevo, omítka).
- **Decaly:** špína, mapy podlahy, vodní skvrny, trhliny, graffiti, plakáty, krev jen střídmě; použití URP Decal Renderer Feature s omezeným počtem decalů na mobilu (nebo baked do textury).
- **Vertex painting:** ruční míchání materiálů (omítka ↔ cihla, mech, sníh) na modulech a terénu; levný způsob jak rozbít opakování.
- **Detail mapy:** drobné normal/albedo detaily u blízkých povrchů; mimo dohled vypínány.

### 8.5 Zdroje a nástroje

- **Poly Haven (licence CC0):** základní knihovna textur, HDRI a modelů; vždy zaznamenat zdroj a odkaz v tabulce assetů (`docs/` nebo asset manifest); i při CC0 upravit pro konzistenci s paletou.
- **Blender** je hlavní modelovací a UV nástroj; export FBX/glTF dle pipeline v TDD; měřítko 1 jednotka = 1 m.
- Další zdroje (placené, vlastní) musí mít zdokumentovanou licenci.

### 8.6 Konvence pojmenování

| Prefix | Typ | Příklad |
|---|---|---|
| `SM_` | Static Mesh | `SM_Brick_Wall_A_01` |
| `SK_` | Skinned/Skeletal Mesh | `SK_Courier_Male_Base` |
| `T_` | Textura (suffix: `_BC`, `_N`, `_MRA`, `_E`, `_M`) | `T_Brick_Old_01_BC` |
| `M_` | Materiál (master) | `M_Master_Lit_Opaque` |
| `MI_` | Material Instance / varianta | `MI_Brick_Old_Worn` |
| `P_` | Prefab | `P_Vehicle_Kestrel_Sedan_70s` |
| `FX_` | Particle/VFX | `FX_Rain_Light` |
| `A_` / `AC_` | Animace / Animator Controller | `A_Walk_Fwd` |
| `SG_` | Shader Graph | `SG_Sky_EclipseRing` |
| `VP_` | Volume profil | `VP_Exterior_Day_Overcast` |
| `L_` | Scéna | `L_Velmont_OldQuarter` |

Pravidla: PascalCase s podtržítky, bez diakritiky a mezer; číslování dvouciferně; varianty písmenem (`_A`, `_B`); LOD suffix `_LOD0…`.

---

## 9. Rozpočty podle výkonu

**Všechna čísla jsou počáteční cíle (výpočet z běžných zkušeností), nutno validovat na referenčním hardwaru; platí pro typický pohled hráče, ne pro nejhorší případ.**

### 9.1 Rozpočty na obrazovku

| Parametr | PC High | Console | Mobile |
|---|---|---|---|
| Cíl FPS | 60 | 30 (60 volitelně) | 30 |
| Trojúhelníky na obrazovku (viditelné) | 3–5 M | 2–3 M | 300–600 tis. |
| Draw calls / batches (orient.) | ≤ 3 000 | ≤ 2 500 | ≤ 500 |
| Dynamická světla se stíny | 4–6 | 2–3 | 1 (hlavní slunce) |
| Dynamická světla bez stínů | 30+ | 16–24 | 4–8 |
| Textury (VRAM) | 4–6 GB | 3–4 GB | 1–1,5 GB |

Pro snížení draw calls: SRP Batcher, sdílení materiálů, GPU instancing a GPU Resident Drawer / GPU occlusion culling (pokud je v 6.7 dostupné a ověřené na cílových platformách), atlasy a statické batchování, dle TDD.

### 9.2 LOD

| Objekt | LOD počet | Vzdálenosti (orient.) | Cull |
|---|---|---|---|
| Budova (modulární) | 3 + imposter/merged proxy | 0–40 / 40–120 / 120–300 m | > 600 m jen siluety |
| Prop | 3 | 0–15 / 15–40 / 40–80 m | > 120 m |
| Vozidlo | 3–4 | 0–25 / 25–70 / 70–150 / 150+ | > 250 m |
| Vegetace | 3 + billboard | 0–25 / 25–60 / 60–150 / 150+ | > 300 m |
| Postava | 3–4 | dle `04-Character-Bible.md` | dle cíle |

Mobil: vzdálenosti LOD kratší o 30–50 %; méně LOD úrovní (2–3); cull dříve.

### 9.3 Stíny

| Parametr | PC High | Console | Mobile |
|---|---|---|---|
| Kaskády | 4 | 3–4 | 1–2 |
| Vzdálenost | 150–250 m | 100–150 m | 40–80 m |
| Rozlišení | 2048–4096 | 2048 | 1024 |
| Soft shadows | Ano | Ano (střední) | Ne / minimální |

### 9.4 Co se na mobilu ořezává

- Jemná vegetace a drobné props (zredukovat hustotu o 50–70 %).
- Mnoho dynamických světel a stínů; interiéry se spoléhají na baked světlo.
- Volumetrické pseudoefekty, light shaft passy, SSAO, plné post-processing.
- Vysoké rozlišení textur (viz 8.2); detail mapy; složité vícevrstvé materiály.
- Dálková viditelnost a hustota davů (NPC); skutečně detailní interiéry se streamují.
- Počasí: zjednodušené částice deště a mlhy; stejný vizuální cíl, menší cena.

Pravidlo: **stejný vizuální záměr, menší nákladná varianta**. Mobil se nesmí jevit jako jiná hra.

---

## 10. UI art direction (shrnutí)

Detail je v `10-UI-UX-Design.md`. Zásady pro soulad s Art Bible:
- **Minimalistické, moderní, tiché:** málo prvků, hodně prostoru, žádné herní „zářící“ ikony.
- **Motiv „prstence Eclipse“:** kruh s tenkým obrysem jako základ ikon, ukazatelů a loading/kolečka; používat střídmě.
- **Typografie:** čistý bezpatkový font, vysoká čitelnost; základní bílá `#E9ECEC` na polopropustném tmavém podkladu `#1A1F22`; akcent `#BFD6D8` (studená zářivka) a teplá `#C7B26A` pro důležité.
- **Diegetičnost:** kurýrní tablet, deník a mapa jsou in-world objekty (papír, displej), ne abstraktní rozhraní.
- **Barvy frakcí** v UI jen jako malé značky; neměnit hlavní paletu.

---

## 11. Reference board

**Co sbírat** (vlastní fotografie nebo licencované/volné reference, ne screenshoty z her):

| Téma | Typ referencí |
|---|---|
| **Opuštěný moderní svět** | Fotografie po výpadcích proudu, uzavřených nákupních center v noci, prázdných kanceláří, stanic metra mimo provoz |
| **Města mírného pásma** | Severoevropská a atlantická města: přístavní čtvrti, staré městské jádro, panelová sídliště, univerzitní kampusy |
| **Architektura** | Reálné neoklasicistní univerzity, viktoriánská nádraží, brutalistní hotely 70. let, cihlové továrny, přehrady a hydroelektrárny |
| **Průmysl a energetika** | Rozvodny, vysílače, meteorologické stanice, radarové věže, příhradové stožáry, kabelové ústředny, přístavní jeřáby |
| **Počasí a světlo** | Zamračené severské dny, mlha nad řekou a mořem, sněžení v horách, nízké zimní slunce, sluneční halo a koróna (v reálných fotografiích), polární záře |
| **Zima a úpadek** | Zarůstající stavby, plíseň, vlhkost, mráz, kouř z komínů, improvizovaná otopná zařízení |
| **Lidé a oděv** | Reálné vrstvené oblečení do chladna; dobrovolnické organizace a krizové štáby (bez konkrétních značek) |
| **Dokumentární styl** | Dokumentární fotografie a reportážní foto (neutrální barevnost, přirozené světlo) |
| **Vozidla** | Reálné fotografie vozidel 70. až 2030, aby fiktivní značky odpovídaly proporcím skutečných aut |

**Pravidla pro board:**
- Organizovat podle oblastí (Old Quarter, Meridian Heights… Forgotten Zone) a podle denní doby/počasí.
- U každé reference poznamenat: **co z ní bereme** (barva, kompozice, materiál, světlo) a **co ne**.
- Žádné snímky z komerčních her; pouze fotografie, vlastní snímky a CC0/licencované podklady (Poly Haven, Wikimedia Commons s ověřenou licencí).
- Vlastní fotografování (terén, materiály, počasí) se upřednostňuje; z něj lze vytvářet i textury.
- Referenční board se verzuje; každý tým (prostředí, postavy, FX, UI) má sdílený základ, aby se vizuální jazyk nerozcházel.

---

## 12. Otevřené otázky

1. Konkrétní volba tonemapperu (Neutral vs. ACES) po testu na referenčních fotografiích.
2. Volba světelných paprsků: karty vs. vlastní Renderer Feature; rozhodnout po prototypu katedrály.
3. Dostupnost a chování GPU Resident Drawer, APV a dalších funkcí v Unity 6.7 na cílových mobilních zařízeních (ověřit v dokumentaci a testem).
4. Rozvržení kanálů masky textur (MRA) a finální texel density tabulka po vertical slice.
5. Finální podoba siluety Pylonu po schválení konceptů (viz kap. 5.4).

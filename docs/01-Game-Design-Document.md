# 01 – Game Design Document

**Stav dokumentu:** Návrh v1.0
**Engine:** Unity 6.7 LTS, URP (rozhodnutí viz `00-Index-a-rozhodnuti.md`, R-001)
**Související:** Story Bible (02), World Bible (03), Character Bible (04), TDD (07), Multiplayer (08)

---

## 1. Shrnutí

| | |
|---|---|
| Název | PROJECT ECLIPSE: THE LAST HORIZON |
| Žánr | Příběhový open-world thriller, drama a kooperativní dobrodružství |
| Pohled | První i třetí osoba, přepínatelné kdykoli (kromě filmových sekvencí) |
| Hráči | 1–10 na server, kooperace je výchozí |
| PvP | Dobrovolné (viz kap. 9) |
| Délka hlavního příběhu | cíl 20–30 hodin; s vedlejším obsahem 50+ |
| Monetizace | Žádná. Bez mikrotransakcí, prémiových měn, lootboxů a placených předmětů. |
| Jazyky | Čeština, angličtina (text i dabing) |

**Herní věta:** *Prozkoumej, domluv se, rozhodni – a nes následky společně.*

## 2. Pilíře

1. **Svět jako skutečné místo.** Každá lokace má důvod existovat a stopy lidí, kteří tam žili.
2. **Tajemství odhalované kousek po kousku.** Pravda o Heliosu se skládá z dokumentů, rozhovorů a míst v libovolném pořadí.
3. **Spolupráce, ne povinnost.** Hra jde hrát sólo, ale s ostatními je bohatší: dělení rolí, společné opravy, hlasování o volbách.
4. **Rozhodnutí s váhou.** Volby mění vztahy, oblasti a konec. Nic není jen kosmetické.
5. **Klid a napětí místo neustálé akce.** Souboj je poslední možnost.

**Anti-cíle (selhání, i kdyby to technicky fungovalo):** hra působí jako checklist ikon na mapě; survival hráče otravuje; PvP ničí kooperativní hraní; postavy jsou jen automaty na úkoly; grafika je přefiltrovaná a „dramatická“.

## 3. Herní smyčky

### 3.1 Minutová smyčka
Pohyb → všimnout si detailu (zvuk, světlo, předmět) → interakce (prohledat, přečíst, opravit, promluvit) → malá odměna (informace, zásoba, cesta dál).

### 3.2 Hodinová smyčka
Úkol od postavy nebo stopa v tabletu → cesta světem (doprava, počasí, potřeby) → lokace s problémem (zamčeno, bez proudu, konflikt) → řešení (oprava, vyjednání, plížení, spolupráce) → návrat a důsledek (reputace, nová stopa, změna oblasti).

### 3.3 Kapitolová smyčka
Nová oblast nebo stav světa → hlavní mise + vedlejší linky → klíčová volba (K1–K5) → svět se změní (frakce, NPC, infrastruktura).

## 4. Hráčská postava

### 4.1 Pohyb a kamera
- Chůze, běh, sprint (spotřebovává únavu), plížení, skrčení, přelézání nízkých překážek, šplhání po žebřících, plavání, sezení, ležení (odpočinek).
- **Kamera:** přepínání 1. a 3. osoby. Obě musí být plnohodnotné (animace těla viditelné v 1. osobě – „true first person“, ruce a nohy).
- **Interakce:** kontextová (podívat se na předmět → výzva). Žádné zvýraznění objektů přes zdi; volitelný „pozorný režim“ pro přístupnost.

### 4.2 Životy a zranění
- Bez ukazatele HP v číslech. Stav postavy: *v pořádku → zraněný → vážně zraněný → v bezvědomí*.
- Zranění vyžaduje ošetření (obvaz, lékárnička, Lena/zdravotník). V kooperaci mohou spoluhráči oživit postavu v bezvědomí.
- Smrt v sólu: návrat k poslednímu úkrytu se ztrátou části nesených zásob (ne příběhového vybavení).

### 4.3 Lehký survival (kap. 16 zadání)
| Potřeba | Jak se projevuje | Jak se řeší | Co hráče NIKDY nepotká |
|---|---|---|---|
| Jídlo | po ~3 herních dnech bez jídla pomalejší regenerace únavy | jídlo z úkrytů, trhů, výměny | smrt hladem během běžného hraní |
| Voda | žízeň po ~1 herním dni: zhoršený sprint | láhve, filtrace, studny | častější než jedno řešení za herní den |
| Únava | spánek a sprint; bez odpočinku horší přesnost a pohyb | spánek v úkrytu (posune čas jen v sólu, v koop. hlasování nebo „odpočinek“ bez posunu) | nucený spánek uprostřed akce |
| Teplo | počasí + oblečení; zima v Northridge | vhodné oblečení, oheň, interiéry | náhodné umrznutí bez varování |

- Herní den trvá 48 minut reálného času (nastavitelné serverem 24–96 min).
- Ikony potřeb se ukážou jen tehdy, když jsou relevantní.
- Nastavitelná obtížnost survivalu: *Vypnuto / Lehký (výchozí) / Realistický*.

### 4.4 Progres bez čísel (kap. 17 zadání)
Postava se nezlepšuje body a statistikami, ale **znalostmi a zkušenostmi** („Know-how“):

| Oblast | Jak se získává | Co odemyká |
|---|---|---|
| Opravy | opravit 3 generátory, 1 rozhlas… | rychlejší oprava, opravit složitější zařízení (rozvodna, lokomotiva) |
| Medicína | ošetřit zraněné, pomoci Leně | lepší ošetření, stabilizace v bezvědomí |
| Orientace | objevovat lokace, mapovat | značky na mapě, zkratky, odhad počasí |
| Řízení | ujet vzdálenosti, typy vozidel | nákladní auta, lodě, opravy vozidel |
| Vyjednávání | rozhovory s frakcemi | nové možnosti v dialozích |
| Technika Helios | nalezené dokumenty | čtení signálů Pylonů, práce v Helios Core |

- Know-how je **horizontální**: neodemyká vyšší poškození ani výdrž, jen možnosti. Nováček ve skupině proto není slabší, jen má jiné možnosti (žádná nespravedlivá výhoda).
- **Vztahy s postavami** (důvěra 5 stupňů) a **reputace u frakcí** jsou druhá polovina progresu.
- **Vybavení:** oblečení (teplo, nosnost), nástroje (sada nářadí, baterka, páčidlo), tablet (rozšíření skenerem signálu v kap. 3).

### 4.5 Inventář
- Realistický: batoh s omezeným objemem a hmotností, kapsy pro rychlý přístup (4 sloty).
- Příběhové předměty nemají hmotnost a nejdou zahodit.
- Úkryty mají sdílený sklad skupiny.

## 5. Interakce se světem

- **Prohledávání:** zásuvky, skříně, auta. Obsah dává smysl podle místa (kuchyň → jídlo, auto → nářadí).
- **Dokumenty a záznamy:** papíry, e-maily na noteboocích (při generátoru), hlasové záznamy, fotografie. Všechno se ukládá do archivu v tabletu. **Kusy pravdy o Heliosu mají vlastní kategorii „Stopa“** a jsou na sebe navázané (deník spojí stopy do závěru).
- **Opravy:** minihra bez QTE – výběr dílů, správné pořadí, zapojení. V koop. mohou dva hráči opravovat paralelně (jeden drží, druhý zapojuje).
- **Elektřina:** generátory potřebují palivo; hráči rozhodují, co zapojí (světla v úkrytu vs. lednice s léky).
- **Lockpicking/páčení:** páčidlo je hlasité (přiláká NPC), paklíč tichý, ale pomalý.

## 6. Konflikt a souboj

- Souboj je **poslední možnost**. Většina situací má řešení vyjednáním, plížením nebo jinou cestou.
- **Nesmrtící možnosti:** odzbrojení, omráčení, útěk, vzdání se. Hra je sleduje (Rada si všimne, jestli hráči zabíjejí).
- **Zbraně:** vzácné. Pistole a brokovnice existují, munice je drahá. Žádné automatické zbraně pro hráče v hlavní hře (jen v rukou ozbrojených složek).
- **AI nepřátel:** jednají jako lidé – bojí se, vzdávají se, utíkají, volají posily.
- **Zvířata** útočí jen ve výjimečných případech (divočák bránící mláďata, vyhladovělý pes).

## 7. Dialogy a rozhodování

- Dialogy s volbami, bez časového limitu ve výchozím nastavení (časovaný režim volitelný u vybraných dramatických scén).
- Volby nejsou označené jako „dobrá/zlá“. Hra neukazuje „+5 reputace“ – reakce postav to sdělí.
- **Opožděné důsledky:** systém příznaků (flags) ukládá volby a vyhodnocuje je později (např. kdo přijde na pomoc v kap. 6).
- **Typy voleb:**
  - *Malé* (tón, odpovědi) – osobní, rozhoduje každý hráč za sebe.
  - *Střední* (vedlejší úkoly) – rozhoduje hráč, který úkol vede.
  - *Klíčové* (K1–K5 + finále) – skupinové hlasování (kap. 8).

## 8. Kooperace

### 8.1 Pravidla serveru
- Max **10 hráčů**. Svět vlastní **hostitel** (vlastník uložení světa).
- Každý hráč má vlastní postavu, inventář, Know-how, vztahy a osobní deník – to si nese mezi servery.
- **Stav světa a hlavního příběhu** patří serveru/hostiteli.

### 8.2 Proč spolupracovat
- **Paralelní úkoly:** opravy na více místech zároveň (rozvodna: jeden v rozvaděči, druhý u jističů, třetí hlídá).
- **Doplňující Know-how:** jeden opravuje, druhý ošetřuje, třetí řídí.
- **Kurýrní tablety:** každý hráč nese jiné stopy. Sdílení stop (fyzické předání tabletu/dat) urychlí odhalování pravdy.
- **Doprava:** vozidla pro více lidí, lodě.
- **Škálování:** mise mají definované minimum a doporučený počet (1 / 2–4 / 5–10). Obtížnost a počet úkolů se přizpůsobí počtu hráčů v oblasti mise.

### 8.3 Skupiny
- Na serveru mohou existovat **skupiny** (party) po 1–10. Skupina sdílí značky na mapě, úkoly a hlasování.
- Hlasová komunikace: **proximity** (blízkost) + rádiový kanál skupiny (ve hře: vysílačky s omezeným dosahem – i ty ruší pole u Pylonů, záměrně).
- Textový chat vždy dostupný.

### 8.4 Skupinové hlasování (klíčové volby)
1. Spustí ho hráč u příslušného místa/postavy; ostatní dostanou výzvu a mohou se přesunout k hlasování (jinak hlasují na dálku, pokud jsou ve stejné skupině).
2. Zobrazí se možnosti a stručný kontext. **Diskuse 60–180 s** (nastavitelné hostitelem), během ní lze měnit hlas.
3. Rozhoduje **prostá většina hlasujících**. Při **remíze** rozhoduje hlas **vedoucího skupiny**; pokud není hlasování v hostitelově skupině, rozhoduje hostitel.
4. Kdo nehlasuje, nepočítá se.
5. Výsledek platí pro svět serveru. Hráči, kteří hlasovali jinak, mají v osobním deníku záznam a postavy to mohou zmínit.
6. Hostitel může v nastavení serveru zvolit režim „Rozhoduje hostitel“ (pro hraní s rodinou/dětmi).

### 8.5 Rozdílný postup hráčů
- Hlavní mise na serveru se řídí stavem světa hostitele.
- Host, který je v příběhu dál, **neodemyká obsah pro hostitele**: hraje v jeho stavu světa. Jeho osobní deník zaznamená, že misi už zná („déjà vu“ záznam), a Know-how/vybavení si nechá.
- Odpojení hráče nikdy nepozastaví ani nezruší postup ostatních (viz Multiplayer Architecture).

## 9. Dobrovolné PvP

- **Výchozí: PvP vypnuto.** Hráči si nemohou ublížit (ani omylem).
- Hostitel může povolit **PvP zóny** (vyznačené v mapě a ve světě cedulemi/barevným okrajem HUD) – například opuštěný přístav v Greyhavenu.
- Mimo zóny platí ochrana vždy. Vstup do PvP zóny vyžaduje potvrzení hráče.
- **Duely:** dva hráči se mohou dobrovolně vyzvat (oba potvrdí).
- Žádné PvP během příběhových misí a hlasování.
- Ztráta v PvP: jen zásoby nesené v batohu (ne příběhové předměty, ne Know-how).
- Server bez PvP lze označit v seznamu serverů.

## 10. Svět a průzkum

- Jeden propojený svět, plynulé přechody (streamování, viz TDD).
- **Objevování:** místa se odhalují na mapě až po návštěvě nebo z informací (hráč si může na mapu malovat vlastní značky).
- **Úkryty:** bezpečná místa (uložení, odpočinek, sklad, plánovací tabule pro skupinu).
- **Infrastruktura:** stav světa se mění – opravené tratě, zprovozněné rozvodny, zablokované silnice podle událostí a voleb.
- **Doprava:** pěšky, kolo, auta (jen ta bez kritické elektroniky nebo opravená), motorky, dodávky, nákladní auta, lodě, později vlak (po vedlejší lince „Poslední vlak“). Veřejná doprava nefunguje, dokud ji hráči neobnoví.
- **Rychlé cestování:** žádné teleporty. Mezi opravenými nádražími a úkryty s vozidly lze „cestovat s přeskočením času“ (v sólu; v koop. jen hlasováním skupiny).

## 11. Dynamický svět

- Denní cyklus, počasí podle oblasti (déšť, bouřky, mlha, vítr, sníh v Northridge), postupný příchod zimy během 6 týdnů.
- **Události světa** mají příčinu: např. konvoj Rady jede ze skladu, když hráči v K2 pomohli Radě; ve Velmontu vypukne protest, když dojdou zásoby.
- **Stav oblastí** se mění po kapitolách (Velmont: kap. 1 chaos → kap. 2 rozdělené město → kap. 3+ podle K2).

## 12. NPC a frakce (shrnutí – detail v Character Bible a TDD)

- Tři úrovně NPC: **příběhové** (plné chování, scénáře), **pojmenované místní** (denní režim, vztahy, úkoly), **pozadí** (lehké chování, davy).
- **Frakce:** Restoration Council, Free Communities, Helios Research Group, Civilian Network, Meridian Collective.
- **Reputace:** stupnice −3 až +3 (nepřátelská → spojenec). Ovlivňuje dialogy, úkoly, ceny výměny, přístup do oblastí a dostupnost spojenectví v K5.
- Reputace je **osobní** (každý hráč) i **skupinová** (svět serveru). Pro příběhové podmínky platí svět serveru.

## 13. Ekonomika

- **Výměnný obchod** (palivo, léky, jídlo, baterie, nářadí). Aurelské koruny ztratily hodnotu.
- Ceny ovlivňuje reputace a nedostatek (dynamika podle kapitoly).
- Žádná měna za skutečné peníze, žádný placený obsah.

## 14. Kapitoly a obsah – přehled rozsahu

| Kapitola | Oblasti | Hlavní mise | Vedlejší linky (cíl) | Klíčová volba |
|---|---|---|---|---|
| 1 The Silence | Velmont-jih (Harbor Lane, University Hill) | 5 | 3 | K1 |
| 2 The Divided City | celý Velmont | 6 | 6 | K2 |
| 3 Beyond Velmont | Northridge, Greyhaven, Solara | 9 (3×3) | 9 | K3 |
| 4 The Forgotten Zone | Forgotten Zone | 5 | 3 | K4 |
| 5 The Truth | celý svět | 6 | 4 | K5 |
| 6 The Last Horizon | Solara – Horizon Station | 3 + epilog | – | finále |

## 15. Ovládání (výchozí)

| Akce | Klávesnice/myš | Gamepad | Dotyk |
|---|---|---|---|
| Pohyb | WASD | levá páčka | virtuální páčka vlevo |
| Kamera | myš | pravá páčka | tah vpravo |
| Interakce | E | A / ✕ | kontextové tlačítko |
| Sprint | Shift | L3 | dvojklepnutí páčky |
| Skrčení | Ctrl | B / ○ | tlačítko |
| Přepnout kameru | V | ↑ na d-padu | tlačítko |
| Tablet (mapa, deník) | Tab | Select / Touchpad | tlačítko |
| Inventář | I | Y / △ | tlačítko |
| Hlasová komunikace | push-to-talk T (nebo stále zapnuto) | LB | tlačítko |

Vše je přemapovatelné. Implementace přes Unity Input System (balíček je v projektu).

## 16. Obtížnost a přístupnost (shrnutí)
- Obtížnost: Příběh / Normální / Náročná (ovlivňuje souboje, survival, zdroje).
- Přístupnost: titulky, velikost písma, barvoslepé režimy, přepínání podržení/přepnutí, snížení kmitání kamery, jednoruké schéma ovládání na mobilu. Detail v UI/UX (10).

## 17. Rozsah prvního hratelného milníku („Vertical Slice“, fáze 2–3)

Co musí fungovat, aby šlo hru poprvé zahrát:
1. Část čtvrti **Harbor Lane** (cca 300 × 300 m) a úkryt pod nemocnicí.
2. Hráčská postava: pohyb, 1./3. osoba, interakce, inventář (základ).
3. 3–5 NPC (Lena, Mara, pár obyvatel) s jednoduchým denním režimem.
4. Mise 1–3 kapitoly 1 včetně dialogů, deníku, tabletu a volby (mini verze K1).
5. Lehký survival (voda, jídlo, únava) v základní podobě.
6. Ukládání a načítání.
7. Den/noc, déšť, obloha s prstencem zatmění.
8. Zvuk prostředí a několik namluvených replik (prototypové hlasy).

Kooperace přijde ve fázi 4 – ale architektura kódu se od začátku píše tak, aby ji podporovala (server-autoritativní logika, viz TDD).

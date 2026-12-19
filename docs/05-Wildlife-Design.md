# 05 – Animal and Wildlife Design Document

**Stav dokumentu:** Návrh v1.0. Kánon světa viz `03-World-Bible.md`, příběh viz `02-Story-Bible.md`. Technická čísla jsou výchozí cíle pro prototyp a ověří se profilováním (Unity 6.7 LTS, URP).

---

## 1. Cíle a principy

**Proč zvířata:** Po události The Eclipse (17. 10. 2034) je svět tichý. Zvířata jsou nejlevnější způsob, jak ukázat, že svět dál žije a že lidé v něm chybí. Holub na zhasnutém semaforu nebo opuštěná kráva na pastvě řekne o katastrofě víc než textová tabulka.

| Princip | Co to znamená v praxi |
|---|---|
| Svět žije | V každé oblasti je v každou denní dobu vidět a slyšet alespoň něco živého. |
| Realismus, ne lovecká hra | Žádný lov jako herní smyčka, žádné crafting-z-kůží. Zvířata nejsou terč ani zdroj XP. Zabití zvířete se hrou nepodporuje (případné nutné situace, např. útok divočáka v sebeobraně, řeší game design ve zvláštním dokumentu). |
| Žádná fantastika | Žádná zvířata mutovaná Eclipse, žádní „infikovaní“ tvorové. Eclipse působí jen věrohodně a skromně (kap. 4). |
| Jednoduchá pravidla | Každý druh má pár stavů a pár reakcí. Čitelnost pro hráče je víc než biologická přesnost. |
| Škálování výkonem | Chování, animace i synchronizace se zjednodušují podle vzdálenosti od hráčů a výkonu platformy (kap. 6, 10). |
| Kooperace | Až 10 hráčů vidí tutéž sadu „důležitých“ zvířat; kosmetická zvířata se mohou lišit mezi klienty. |
| Bez monetizace | Žádné placené mazlíčky ani koně (hra nemá mikrotransakce). |

## 2. Kategorie a úrovně interakce

### 2.1 Kategorie

| Kategorie | Popis | Příklady |
|---|---|---|
| Volně žijící | Reagují na hráče, počasí a hluk, vlastní denní rytmus. | srnec, liška, racek, kamzík |
| Domácí | Žijí u lidí nebo po nich zbyli ve městě. Nejsilnější emoční vazba. | pes, kočka, holub (městský) |
| Hospodářská | Farmy v Northridge a okolí Solary; po události bez péče. | kůň, kráva, ovce, koza, slepice, prase |
| Mořští živočichové | Pobřeží Solary, přístav Greyhaven, řeka Vell. | tuleň, delfín, ryby, kraby, mořští ptáci |

### 2.2 Úrovně interakce

| Úroveň | Značka | Význam |
|---|---|---|
| Ambient | **A** | Pouze scenérie. Hráč s ní nemůže interagovat, zvíře uteče nebo ho ignoruje. |
| Reaktivní | **R** | Reaguje na přiblížení, hluk, světlo, jídlo na zemi. Hráč nemá prompt „použít“. |
| Interaktivní | **I** | Prompt: pohladit, nakrmit, přivolat, vést, jet (kůň), zahnat stádo, napojit. |

Interaktivní zvířata mají vždy **jednu hlavní akci** a nejvýše tři celkem. Žádné ošetřování potřeb (hlad/žízeň zvířete) jako povinná smyčka.

## 3. Katalog druhů podle biomu

Legenda: **Rytmus** = D denní / N noční / S soumračný. **AI tier** viz kap. 6 (A = plné chování, B = zjednodušené, C = kosmetické). **Priorita:** MVP = první prototyp (kap. 11), P2 = první vertikální řez, P3 = později.

### 3.1 Les (Northridge, okraje Velmontu, Linden Park)

| Druh | Habitat | Skupina | Rytmus | Potrava | Reakce (hráč / počasí / hluk) | Int. | Tier | Priorita |
|---|---|---|---|---|---|---|---|---|
| Jelen | Hustší jehličnatý les, paseky | 1 + 3–6 laní | S | tráva, pupeny | Odchází při 40 m, útěk při 20 m nebo výstřelu / dešť: vyhledá kryt | R | A | P2 |
| Srnec | Okraje lesa, louky | 1–3 | S | tráva, listy | Zvedne hlavu, štěkavý alarm, útěk při 25 m | R | A | P2 |
| Liška | Les, okraje vesnic | 1 | N/S | hlodavci, zajíci, zbytky | Plachá, drží se stranou; v noci přichází blíž k táborům | R | A | P2 |
| Divočák | Podrost, bažinatá místa | 1 bachyně + 2–5 selat, nebo samotář | N/S | žaludy, kořínky | Pokud je hráč mezi bachyní a selaty, varování a výpad; jinak ústup | R | A | P2 |
| Zajíc | Louky, pole | 1–2 | S | tráva | Zmrzne, pak cikcak útěk při 10 m | R | B | P2 |
| Veverka | Jehličnany | 1 | D | semena, šišky | Vyleze na strom, ozve se při 8 m | A | B | P3 |
| Jezevec | Nory v lese | 1–3 | N | červi, kořínky | V noci vidět jen u nory; v dešti zůstává dole | A | B | P3 |
| Lesní ptáci (sýkorky, drozdi, datel, sojka) | Všude v lese | hejnka 3–8 | D | semena, hmyz | Rozletí se při 6 m; sojka varuje ostatní | A | C | P2 |

### 3.2 Hory (Kessel Range, okolí Pylonu 6, jezero Tarn)

| Druh | Habitat | Skupina | Rytmus | Potrava | Reakce | Int. | Tier | Priorita |
|---|---|---|---|---|---|---|---|---|
| Kamzík | Skalnaté svahy nad hranicí lesa | 4–12 | D | tráva, lišejníky | Hlídka stádu, píšťavý alarm, útěk po svahu | R | A | P3 |
| Horský kozel (kozorožec) | Skály, kamenné římsy | 3–8 | D | tráva, mech | Tolerantnější než kamzík, ustoupí po římse | R | A | P3 |
| Orel (skalní) | Vzduch nad hřbety | 1–2 | D | drobní savci | Krouží, nikdy neútočí na hráče | A | C | P3 |
| Sova (puštík) | Les na hranici hor | 1 | N | hlodavci | Houká v noci, odlétá při světle baterky | A | C | P2 |
| Liška (horská) | Sutě, okraje lesa | 1 | S/N | hlodavci | Jako v lese, hojnější zimní stopy ve sněhu | R | B | P3 |
| Drobní savci (sviště, hraboš, plch) | Louky nad lesem | 3–10 | D | tráva, semena | Zmizí v noře při 8 m; sviště píská alarm | A | B | P3 |

Od kapitoly 3 (sníh) se v Northridge mění stopy ve sněhu, hustota zvěře u zdrojů potravy a aktivita ptáků (méně druhů, více vran a havranů).

### 3.3 Pobřeží (Solara, Greyhaven, řeka Vell)

| Druh | Habitat | Skupina | Rytmus | Potrava | Reakce | Int. | Tier | Priorita |
|---|---|---|---|---|---|---|---|---|
| Racci (chechtavý, stříbřitý) | Přístavy, pláže, útesy | 5–30 | D | ryby, odpadky | Kradou jídlo z odložených věcí (kosmeticky), odlétají při 4 m | R | C | **MVP** |
| Mořští ptáci (kormorán, rybák, buřňák) | Útesy Cape Lumen, mola | 4–15 | D | ryby | Sedí na skalách, vzlétnou při hluku | A | C | P2 |
| Tuleň | Skalnaté pláže Solary | 3–10 | D | ryby | Zůstává na skále, při 15 m sklouzne do vody | R | B | P3 |
| Ryby (hejna) | Moře, řeka, jezero Tarn | 10–60 | D/N | plankton | Rozptýlí se při pohybu ve vodě; při rybaření (volitelně) vidět hejno | A | C | P2 |
| Kraby | Příliv, kameny | 3–15 | S/N | zbytky | Schovají se pod kameny při 3 m | A | C | P3 |
| Delfíni | Moře u Solary, daleko od břehu | 2–6 | D | ryby | Doprovázejí loď, vidět zdálky; žádná interakce | A | C | P3 |

### 3.4 Město (Velmont, Greyhaven, Solara Bay)

| Druh | Habitat | Skupina | Rytmus | Potrava | Reakce | Int. | Tier | Priorita |
|---|---|---|---|---|---|---|---|---|
| Pes (toulavý) | Ulice, sklady, sídliště Eastmoor | 1–4 | S/N | zbytky | Tři povahy: plachý (utíká), zvědavý (sleduje), přátelský (lze nakrmit a získat jako společníka) | I | A | **MVP** |
| Kočka | Zahrady Linden Park, Old Quarter, střechy | 1 | N/S | hlodavci, zbytky | Pozoruje z odstupu; přátelská se nechá pohladit | I | A | **MVP** |
| Holub | Náměstí, nádraží, Old Quarter | hejna 8–40 | D | drobky, zrní | Rozlétá se při 3 m, vrací se po 20–40 s | A/R | C | **MVP** |
| Městští ptáci (vrabci, kosi, vrány) | Parky, ulice | 3–15 | D | zbytky, hmyz | Vrány sledují hráče s jídlem; vrabci rychle prchají | A | C | **MVP** (vrabci) |
| Drobní savci (potkani, myši) | Sklady, kanály, metro | 2–10 | N | zbytky | Rozběhnou se z dosahu světla; ve sklepích zvyšují atmosféru | A | B | P2 |

Zasazení: potkani a vrány zůstávají u skladů a odpadu, psi a kočky v obytných čtvrtích. Hladovější psi se v noci shlukují u potravinových skladů v Westgate (příběhová zátěž, ne agresivita).

### 3.5 Farmy (Northridge: Brekkeby a okolí, Solara: Merrow, předměstí Velmontu)

| Druh | Habitat | Skupina | Rytmus | Potrava | Reakce | Int. | Tier | Priorita |
|---|---|---|---|---|---|---|---|---|
| Kůň | Pastviny, stáj v Brekkeby | 1–5 | D | tráva, seno | Přijde na zavolání, dá se nakrmit a osedlat | I (jízda) | A | P2 |
| Kráva | Pastviny, stáje | 3–12 | D | tráva, krmivo | Pomalu uhýbá; dá se nakrmit nebo vyvést | I (nakrmit, vést) | A/B | P2 |
| Ovce | Horské pastviny | 8–30 | D | tráva | Stádní chování, psi pasou; hráč je může zahnat | I (zahnat stádo) | B | P2 |
| Koza | Svahy, dvory | 2–8 | D | tráva, listy | Zvědavá, přiblíží se k hráči | I (nakrmit) | B | P3 |
| Slepice | Dvory, kurníky | 4–12 | D | zrní | Zakvokají a uhýbají; večer se vracejí do kurníku | I (sebrat vejce) | B/C | P3 |
| Prase | Chlév, výběh | 2–8 | D | krmivo | Pasivní, přiběhne při krmení | I (nakrmit) | B | P3 |

Žádné porážení v herním systému; vejce a mléko jsou jen příběhový a zásobovací detail (viz survival design).

## 4. Vliv The Eclipse na zvířata

Zásada: Eclipse nemění biologii. Mění prostředí (geomagnetické rušení, výpadky elektřiny, absence lidí) a zvířata reagují tak, jak by reagovala skutečná zvířata. To je prostředek vyprávění, nikoli nadpřirozeno.

| Jev | Plausibilní vysvětlení | Herní projev |
|---|---|---|
| Ptáci dezorientovaní u Pylonů | Magnetické rušení v poli Eclipse (ptáci se částečně orientují magneticky; podobné poruchy se u skutečných bouří popisují) | Ve vzdálenosti cca 200–400 m od Pylonu krouží hejna bez cíle, více ptáků sedí na zemi, někteří narazí do skla. Mimo pole se chovají normálně. Kosmetický efekt tieru C, vázaný na hodnotu intenzity pole v dané zóně. |
| Hospodářská zvířata bez péče | Lidé odešli nebo zahynuli; nikdo nekrmí ani nedojí | Ve farmách vidět hladové krávy v ohradách, hlučné stáje, utržené ohrady. Hráč může zvířata pustit nebo nakrmit (malá vedlejší úloha, morální stopa). |
| Opuštění mazlíčci | Majitelé zmizeli, byli evakuováni nebo zemřeli | Psi a kočky u domů a v bytech v Eastmoor a Linden Park; někteří čekají u dveří. Navazuje na vedlejší příběhy (např. pes v bytě, jehož majitel zemřel). |
| Zvýšený noční klid | Žádné světelné znečištění, žádný provoz | Divoká zvěř a lišky vstupují do město víc než dříve; v noci slyšet sovy a jeleny i z okrajů Velmontu. |
| Zvěř se vyhýbá Forgotten Zone | Oplocení, ticho, pole (blízké prostředí bez potravy) | Uvnitř Forgotten Zone velmi málo zvířat; ticho posiluje atmosféru. |
| Polární záře a ptáci | Světelné efekty nad Pylony v noci | Sovy a noční ptáci aktivnější nebo naopak ztichlí; čistě zvuková a animační ozvěna. |
| Zima od kapitoly 3 | Sníh, chladno | Zvěř přichází blíž k lidským sídlům, volně žijící zvířata jsou častěji vidět na silnicích; stopy ve sněhu. |

Mimo oblasti pole nic nenasvědčuje tomu, že se se zvířaty „stalo něco divného“. Zvířata se nikdy nestávají nepřáteli kvůli Eclipse; nebezpečí představují jen reálné situace (matka s mláďaty, hladový pes, zvíře v úzkých).

## 5. Zjednodušená ekologie

### 5.1 Spawn zóny a stropy populace

Mapa (cca 8 × 8 km) se dělí na **spawn zóny**. Každá zóna má tabulku „druh → cílová hustota → strop“. Zvířata se **nespawnují v zorném poli hráčů** a mizí jen mimo něj.

| Typ zóny | Příklad | Pravidla |
|---|---|---|
| Biotop | les, svah, pláž, ulice | Seznam druhů a hustot na 10 000 m² (návrh: jelen 0,05, srnec 0,1, zajíc 0,3, holub 2 ve městě). |
| Pevný bod | kurník, stáj, nora, hnízdiště | Trvalé místo pro druh, vázané na level design. |
| Příběhová zvířata | pes z mise, kůň pro hráče | Vždy z výchozí scény, uložena v perzistenci (kap. 5.3). |

Globální strop je řízen **rozpočtem aktivních zvířat** (kap. 10); zóny jen předávají žádosti o spawn a plánovač vybírá, co se opravdu vytvoří.

### 5.2 Predátor–kořist (jen lehká pravidla)

Žádná plná simulace. Platí:

- **Liška × zajíc:** pokud je v zóně liška, cílová hustota zajíců v zóně se sníží o 30 %. Ve zjevné scéně (nejen kosmeticky) liška občas pronásleduje zajíce.
- **Sova × drobní savci:** v noci se aktivita malých savců na otevřeném prostoru sníží.
- **Dravec nad stádem:** orel nad kamzíky zvýší jejich ostražitost (kratší pastva).
- **Pes × městští ptáci a potkani:** psi se zajímají o potkany, holubi uletí.
- **Lov není ukázán jako krvavá scéna.** Kořist buď unikne, nebo zmizí mimo záběr (výsledek je kosmetický).

Pravidla běží jako **ekologický tick jednou za 30–60 s** nad zónami v okolí hráčů, ne nad každým zvířetem.

### 5.3 Perzistence a multiplayer

Server je autoritativní. Rozlišení podle důležitosti:

| Třída | Co patří | Synchronizace |
|---|---|---|
| **Synced – stavová** | koně, příběhová zvířata, společník pes, hospodářská zvířata, kterým hráč změnil stav (nakrmená, vypuštěná) | Server vlastní zvíře; klienti dostávají pozici, stav a animační parametr. Stav se ukládá do savu. |
| **Synced – lehká** | zvěř u hráčů (jelen, liška, divočák, toulavý pes) | Server řídí AI; klienti dostávají zjednodušené snímky. Neukládá se, po načtení se respawn podle zóny a seedu. |
| **Client-only kosmetická** | holubi, racci, ptáci, hejna ryb, kraby, drobní savci | Server pošle jen **seed a zónu**; každý klient si simuluje sám. Rozdíly mezi klienty jsou přípustné (nikdo nepozná, že holub je jinde). |

Pravidla:

- Zvíře, které se hráči „stane“ (nakrmí se, vypustí se z ohrady, přidá se společník), se **povýší** z kosmetického na synced a uloží.
- Při odchodu všech hráčů ze zóny se synced zvířata uloží do kompaktního záznamu (druh, ID, pozice, stav) nebo se zahodí, pokud nejsou důležitá.
- Hostování a dedikovaný server používají stejnou logiku; klient nikdy nerozhoduje o stavu zvířete.

## 6. AI architektura v Unity

### 6.1 Tiery

| Tier | Kdy se použije | Co dělá | Technika |
|---|---|---|---|
| **A – plné chování** | do cca 40–60 m od nejbližšího hráče (závisí na druhu a platformě) | Stavový automat, NavMesh pohyb, reakce na hráče, počasí, hluk, interakce | `NavMeshAgent` (balíček AI Navigation), Animator, plná animace |
| **B – zjednodušené** | cca 60–150 m, nebo bez přímého výhledu | Bez NavMesh agenta (pohyb po předpočítané trase nebo bodě zájmu), stavy se mění časovačem, animace jen základní | Pohyb v C# (Jobs/Burst pokud to profilování ukáže jako potřebné), nižší frekvence aktualizace |
| **C – kosmetika / hejna** | všude mimo A/B, kosmetická zvířata | Bez stavového automatu: boidy (separace/soudržnost/zarovnání), spline pro lety, GPU instancing a animace z textur (VAT) pro hejna | Jednoduchý systém hejn, případně částicový systém nebo GPU instancing |

Přechod mezi tiery je plynulý: tier A → B uloží pozici, stav a cíl; B → A obnoví zvíře (bez „teleportu“ v zorném poli). Hráč má vždy vidět zvíře jako ve stejném místě.

### 6.2 Stavový automat

Společné stavy (podmnožina pro každý druh):

`Idle → Graze/Forage → Wander → Alert → Flee → Sleep → Follow (jen společník) → Interact`

| Stav | Vstup | Výstup |
|---|---|---|
| Idle | výchozí | časovač / podnět |
| Graze / Forage | denní rytmus, potrava poblíž | sytost (časovač), podnět |
| Wander | náhodný cíl v zóně | dosažení cíle |
| Alert | hráč / hluk / predátor v dosahu | po uklidnění zpět, při zhoršení Flee |
| Flee | blízký podnět, výstřel | po dosažení vzdálenosti a času |
| Sleep | noc nebo déšť, jen u druhů, kde to dává smysl | probuzení hlukem či ránem |
| Follow | jen pes jako společník | zrušení hráčem |

Stavy jsou datově řízené (jeden `ScriptableObject` na druh: poloměry, rychlosti, rytmus, váhy reakcí). Přidání druhu tak nevyžaduje nový kód, jen data a animace.

### 6.3 Pohyb

- **Pozemní zvířata:** NavMesh z balíčku **AI Navigation** (`NavMeshSurface`, agenti různé velikosti pro malá, střední a velká zvířata). Strmé svahy v horách (kamzík, kozel) řeší speciální NavMesh oblast / typ agenta; v případě potřeby se pohyb po římsách nahradí pevnými cestami.
- **Ptáci a ryby:** **bez NavMesh**. Ptáci létají po křivkách a boidech s vyhýbáním se překážkám pomocí jednoduchých raycastů nebo pomocí předpočítaných koridorů. Ryby se pohybují v objemu vody (volume), bez fyziky.
- **Kůň (jízda):** samostatný kontrolér; po nasednutí přebírá hráč vstup, NavMesh se vypíná.

### 6.4 Vnímání

- Dva signály: **zrak** (kužel + vzdálenost, zohledňuje zakrytí raycastem) a **sluch** (hlasitost zdroje, hráčův běh, výstřel, motor).
- Hráč rozptyluje, noc zvyšuje sluch a snižuje zrak, dešť snižuje oboje.
- Vnímání je levné: počítá se v okně 5–10× za sekundu, ne každý snímek, a jen pro tier A.

### 6.5 Rozpočet síťové synchronizace

| Položka | Cíl (výchozí) |
|---|---|
| Synced zvířata v dosahu jednoho hráče | max cca 15–25 |
| Frekvence aktualizace pozice | 10 Hz blízko (do 30 m), 2–5 Hz do 100 m, 0 mimo |
| Velikost zprávy | pozice kvantizovaná, rotace jedním bajtem, stav + animační parametr; cíl pod 20 B na zvíře a aktualizaci |
| Celkový rozpočet zvířat na jednoho klienta | cca 2–4 KB/s průměrně, špička do 8 KB/s |
| Kosmetická zvířata | 0 B/s po úvodním seedu |

Relevance se řídí **zónami zájmu** kolem každého hráče; zvíře mimo všechny zóny se neposílá. Čísla ověřit v prototypu podle zvoleného síťového řešení projektu.

## 7. Animace

### 7.1 Rigy a archetypy

| Archetyp | Druhy | Rig | Poznámka |
|---|---|---|---|
| Čtyřnohý kopytník | jelen, srnec, kamzík, kozel, kůň, kráva, ovce, koza, prase, divočák | Generic | Sdílené animace mezi druhy stejné velikosti s retargetem (Generic umožňuje jen shodnou hierarchii; proto jednotná kostra pro archetyp) |
| Malý savec | liška, zajíc, veverka, jezevec, potkan, sviště | Generic | Kratší klipy, více „zmrznutí“ a skoků |
| Psovitý / kočkovitý | pes, kočka | Generic (pes a kočka zvlášť) | Pes: nejvíc klipů, protože je společník |
| Pták | holub, racek, orel, sova, drobní ptáci | Generic nebo VAT pro hejna | Dva režimy: samostatný pták (kostra) a hejno (animace v textuře) |
| Ryba | ryby, delfín | Bez kostry (vertex shader) nebo jednoduchá páteř | Pohyb hřbetní vlnou ve shaderu |
| Tuleň | tuleň | Generic | Na souši neohrabaný, ve vodě plynulý |

Humanoid rig se pro zvířata nepoužívá. Pro koně jako jedinou výjimku se řeší sedlo a jezdec na společných bodech (sockets) a jezdec je animován samostatně.

### 7.2 Požadované klipy

| Archetyp | Povinné klipy |
|---|---|
| Kopytník | idle (2 varianty), idle_graze, walk, trot, run/gallop, alert (hlava nahoru), flee start, turn L/R, sleep (lehnout / ležet / vstát), eat, death-neutral (viz poznámka) |
| Kůň navíc | mount / dismount, riding idle / walk / trot / canter, whinny, rear (jen kosmeticky) |
| Malý savec | idle, sniff, walk, run, hop (zajíc), freeze, dig / burrow, climb (veverka), sleep |
| Pes / kočka | idle, sit, lie, sleep, walk, trot, run, bark / meow, sniff, eat, being-petted, follow-idle, jump |
| Pták | idle (hop, hlava), peck, walk, takeoff, fly loop, glide, land, perch, flutter flee |
| Ryba | swim loop (vlna), scatter |
| Tuleň | idle, shuffle, slide into water, swim, dive |

Poznámka: zvířata **nemají scény smrti ani zranění** v herní smyčce; „death-neutral“ se použije jen při příběhových scénách (nalezená mrtvá zvířata jako statické modely / pózy).

### 7.3 Root motion a Animator

- **Root motion** pro pohyby, kde na přesnosti nohou záleží (kůň, pes, kráva v blízkosti hráče, tier A). **In-place** s řízenou rychlostí pro vše ostatní (ptáci, tier B, hejna).
- Pohyb postavy: **blend tree** podle rychlosti (idle → walk → trot → run) a otáčení; stavové vrstvy pro Alert/Graze.
- **LOD animace:** s rostoucí vzdáleností se Animator vypíná nebo omezuje (režim culling Animatoru podle viditelnosti), tier B animuje s nižší frekvencí (cca 15–10 Hz), tier C využívá animaci z textur. Pro vzdálené kost, které nejsou vidět, se aktualizace transformů přeskočí.

## 8. Audio

Zvuky se dělají v krátkých variantách (2–4 na typ), 3D prostorové, s utlumením podle vzdálenosti. Po události The Eclipse je svět tichý, takže zvířecí zvuky mají v mixu vysokou čitelnost; nikdy však nepřekryjí hlas postav.

| Druh | Zvuky (výrazy) | Kroky | Alarm |
|---|---|---|---|
| Jelen, srnec | bukání (v říji), dech | kopyta na zemi / ve sněhu | štěkavý hlas srnce |
| Liška | štěkání, kvílení (noc) | tiché kroky | ostré štěknutí |
| Divočák | chrochtání, kvik selat | těžké kroky v listí | zafuhnění, varovné chrochtnutí |
| Zajíc, veverka | tichý šustot, cvrlikání veverky | drobné poskoky | pískot |
| Kamzík, kozel | bečení, píšťala | kamení, kopyta na skále | ostrý pískot |
| Orel, sova | skřek orla, houkání sovy | – | – |
| Lesní ptáci | zpěv podle denní doby (ráno nejvíc) | – | varovné křiky sojky |
| Pes | štěkání, kňučení, vrčení, funění | drápy na dlažbě | štěkot |
| Kočka | mňoukání, předení, prskání | skoro neslyšné | prsknutí |
| Holub | vrkání, mávání křídel | klapot na dlažbě | prudký odlet (mávání) |
| Racek, mořští ptáci | křik racků, chechtání | – | hlasitý křik |
| Tuleň | štěkání, bublání | šoupání po kamenech | – |
| Ryby, kraby, delfín | šplouchání, cvakání delfína | cvakání klepet | šplouchnutí |
| Kůň | frkání, řehtání, dech | kopyta (chod, klus, cval) | řehtání |
| Kráva, ovce, koza | bučení, bečení | těžké kroky | hlasitější bučení při hladu |
| Slepice, prase | kvokání, kvikot, chrochtání | – | zakdákání |

**Prototyp:** pro první verzi lze zvuky vygenerovat nástrojem ElevenLabs Sound Effects (textový popis → krátký klip). Slouží jen jako placeholder; před vydáním se ověří licence a kvalita a případně se nahradí nahrávkami z knihoven s vhodnou licencí. Hlasivky lidí nejsou součástí.

## 9. Produkční pipeline

### 9.1 Zdroje modelů

1. **Vlastní modely v Blenderu** – hlavní cesta pro druhy, které potřebujeme sjednotit stylem (pes, kočka, holub, kůň, jelen).
2. **Volné CC0 zdroje** (např. Poly Haven, Poly Pizza) – použít tam, kde je kvalita vhodná (kosmetické druhy, hejna, kameny a rostliny pro jejich prostředí). **Povinná kontrola licence u každého assetu** (CC0, CC-BY a podmínky atribuce, zákaz použití v obchodních hrách) a zápis do seznamu licencí projektu. Nikdy nepoužívat bez ověření, i když zdroj uvádí „free“.
3. Generování modelů nástroji AI je možné jen jako základ pro další úpravy; výsledek se musí ověřit na licenci a kvalitu topologie.

### 9.2 Rozpočet trojúhelníků (LOD0, jedno zvíře)

| Tier / archetyp | PC | Konzole | Mobil |
|---|---|---|---|
| A – velký (kůň, jelen, kráva) | 15–25 tis. | 12–20 tis. | 5–8 tis. |
| A – střední (pes, liška, divočák, ovce) | 8–15 tis. | 6–12 tis. | 3–5 tis. |
| A – malý (kočka, zajíc, veverka) | 4–8 tis. | 3–6 tis. | 1,5–3 tis. |
| Pták (samostatný) | 2–4 tis. | 1,5–3 tis. | 500–1 000 |
| Pták (hejno, instance) | 300–800 | 300–600 | 150–300 |
| Ryba (instance) | 150–400 | 150–300 | 80–150 |

LOD řetězec: LOD0 (plný) → LOD1 (50 %) → LOD2 (25 %) → LOD3 (billboard nebo zmizí). U tieru C se používá jen LOD2/3 s instancingem. Všechny druhy sdílejí materiály v atlasech (kvůli batchování v URP), textury 1–2 K pro velká zvířata, 512–1 K pro malá.

### 9.3 Postup práce

Koncept (reference) → modelování a UV → rig (Generic, jednotné kostry podle archetypu) → animace (sdílené klipy) → export do Unity → prefab s LODGroup a daty `ScriptableObject` druhu → test v zóně → zvuk → balení. Každý druh má **kartu druhu** (jedna stránka s parametry z kap. 3 a 6).

## 10. Výkonové rozpočty

Čísla jsou cíle pro start, upravují se podle měření. Zahrnují pouze zvířata (ne postavy, vozidla a vegetaci).

| Parametr | PC | Konzole | Mobil |
|---|---|---|---|
| Aktivní zvířata tier A v dosahu hráče | do 30 | do 20 | do 10 |
| Zvířata tier B | do 80 | do 50 | do 25 |
| Kosmetické instance tier C (ptáci, ryby, hejna) | do 600 | do 400 | do 150 |
| Zvířata ve scéně celkem viditelných | do 700 | do 450 | do 180 |
| Celkový čas CPU na zvířata (cíl) | do 1,5 ms | do 1,5 ms | do 1,0 ms |
| Max. NavMesh agentů najednou | 30 | 20 | 10 |

| Systém | Frekvence aktualizace |
|---|---|
| Tier A – rozhodování AI | 10–20 Hz (mobil 5–10 Hz) |
| Tier A – animace | každý snímek |
| Tier B – logika | 1–4 Hz |
| Tier B – animace | 10–15 Hz |
| Tier C – hejna | simulace 10–20 Hz, vykreslení každý snímek (GPU) |
| Ekologický tick | 1× za 30–60 s |

Na více hráčích v jedné zóně se rozpočty **nesčítají**: každý hráč má svůj okruh, ale zvíře mimo všechny okruhy se vypíná. Pokud se strop překročí, plánovač nejdřív zruší kosmetická zvířata nejdál od hráčů (od tieru C), poté sníží tier B.

## 11. MVP – první prototyp (Velmont, čtvrť Harbor Lane)

Cílem je ověřit celý řetězec (zóny → spawn → tiery → synchronizace → audio) na několika málo druzích, které sedí k městské scéně z kapitoly 1.

| Priorita | Druh | Tier | Interakce | Důvod |
|---|---|---|---|---|
| 1 | Holub (hejna) | C | A/R | Ověření boidů, instancingu, kosmetické synchronizace |
| 2 | Racek | C | R | Přístav Harbor Lane, zvuky přístavu |
| 3 | Toulavý pes | A | I | Nejdůležitější: stavový automat, NavMesh, perzistence, společník |
| 4 | Kočka | A | I | Druhý interaktivní druh, malý rig |
| 5 | Vrabci / městští ptáci | C | A | Dotvoření ambientní vrstvy |

**Hotovo, když:**
- Hráč uvidí a uslyší živý přístav (racci, holubi) v době 14:00 i v noci (jen noční zvuky).
- Pes má tři povahy a lze s ním navázat vztah (nakrmit, pohladit). Uložení a načtení zachová jeho stav.
- Kočka reaguje na přiblížení a po pohlazení zůstane.
- Při 4 hráčích v kooperaci vidí všichni stejného psa i kočku a nepotřebují shodná hejna ptáků.
- Rozpočet z kap. 10 se drží na referenčním PC i na cílovém mobilu (profilace v Unity Profileru).

**Pozdější etapy:** P2 – les a farmy Northridge (jelen, srnec, liška, divočák, kůň, kráva, ovce), sova; P3 – hory (kamzík, kozel, orel), tuleň, delfíni, kraby, veverka, jezevec, kozy, slepice, prasata.

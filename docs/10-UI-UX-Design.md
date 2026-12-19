# 10 – UI/UX Design

**Projekt:** PROJECT ECLIPSE: THE LAST HORIZON
**Stav dokumentu:** Návrh v1.0
**Závislosti:** `02-Story-Bible.md` (kánon příběhu), `03-World-Bible.md` (kánon světa), `01-Game-Design-Document.md` (pravidla hlasování a multiplayeru, kap. 8). Místa označená **[GDD]** jsou sladěná s GDD; při rozporu platí GDD.

---

## 1. Principy UX

1. **Obraz je na prvním místě.** Svět po Eclipse je vizuální vyprávění. HUD v klidném stavu zabírá méně než ~5 % plochy a nikdy nepřekrývá střed obrazovky.
2. **Minimalismus a kontext.** Prvek se zobrazí, jen když nese informaci (hlad až od prahu, ne celou dobu). Žádné číselné RPG statistiky, nic, co by hráče nutilo „optimalizovat tabulky“. Postup hráče je realistický (znalosti, vztahy, vybavení), ne levely.
3. **Diegetika jako výchozí.** Hráčovo zařízení je **kurýrní tablet** (Story Bible 3.2). Mapa, deník, zprávy, archiv dokumentů a záznamů a seznam skupiny jsou aplikace tabletu. Tablet je baterií poháněné mechanické zařízení, které funguje i mimo dosah Pylonů; v blízkosti Pylonů a v Forgotten Zone se rozhraní tabletu vizuálně ruší (šum, výpadky) – jen kosmeticky, nikdy na úkor čitelnosti.
4. **Svět se nezastavuje.** Multiplayer běží dál. Tablet i inventář se otevírají „v ruce postavy“ (postava se dívá do tabletu, svět běží). Jediné výjimky: singleplayer pauza a nastavení z hlavního menu.
5. **Hlas hráčů nad nařízením.** Skupinové volby (K1–K5) jsou transparentní: každý vidí volby ostatních, nikdo není přehlasován tajně.
6. **Přístupnost od začátku, ne dodatečně.** Viz tabulka níže; všechny položky jsou povinné pro verzi 1.0.

### 1.1 Přístupnost – povinný základ

| Oblast | Požadavek |
|---|---|
| Titulky | Zapnuté ve výchozím stavu. Jméno mluvčího (barva + text, nikdy jen barva), 4 velikosti (S/M/L/XL), průhlednost pozadí 0–100 %, volitelně zvukové popisky (`[kroky]`, `[hlasité dunění]`). Titulky platí i pro hlasový chat jen jako volitelný přepis, pokud to platforma dovolí (jinak vypnuto). |
| Barvoslepost | Žádná informace jen barvou: každý stav má i tvar/ikonu/text. Režimy pro protanopii, deuteranopii, tritanopii (přemapování tokenů). |
| Ovládání | Plné přemapování kláves/tlačítek/gest; žádná akce nesmí být vázaná na jednu jedinou možnost. Alternativa ke každému „držení“. |
| Hold vs. toggle | Přepínač u: běh, mířit, kleknutí/krčení, interakce s podržením, otevření tabletu. Délka podržení nastavitelná (0,3–2 s). |
| Pohyb kamery | Otřesy kamery 0–100 %, bobbing 0–100 %, zúžení zorného pole při pohybu (vignette) vypnutelné, motion blur vypnutelný, FOV slider. |
| Velikost UI | UI scale 75–150 % (krok 5 %), nezávisle na rozlišení. |
| Kontrast | Režim vysokého kontrastu: neprůhledné panely, tlustší obrysy, text min. poměr kontrastu 7:1. Základní text min. 4,5:1 (WCAG AA). |
| Čas | Žádná akce nevyžaduje reakci pod 1 s; časované prvky lze vypnout (viz dialogy, kap. 3.8). |
| Text-to-speech / čtení | Volitelné čtení položek menu nativním readerem platformy tam, kde ho platforma poskytuje; jinak neslibujeme. |

---

## 2. Technologie

### 2.1 Stack

- **UI Toolkit** (UXML + USS + UI Builder) pro všechna menu a HUD v Unity 6. Jeden sdílený soubor stylů s design tokeny (kap. 6.2), motivy přepínané třídou na kořenovém prvku (výchozí / vysoký kontrast / režimy barvosleposti).
- **uGUI (Canvas, World Space)** se použije jen tam, kde to UI Toolkit nepokryje spolehlivě: ukazatele nad hlavami postav, markery ve 3D světě (jmenovky spoluhráčů, interakční ikony vázané na objekt). Rozhodnutí se dělá na úrovni konkrétního prvku a dokumentuje v kódovém review; nesmíchávat oba systémy v jedné obrazovce bez důvodu.
- **Input System** package: jedno mapování akcí, UI akce (navigace, potvrzení, zpět) oddělené od herních akcí. Přepínání schémat (KB/M, gamepad, dotyk) za běhu podle posledního použitého zařízení.
- **Unity Localization** package: CZ + EN jako String Tables; texty nikdy natvrdo v UXML ani v kódu.

### 2.2 Responzivní rozvržení

| Poměr / zařízení | Chování |
|---|---|
| 16:9 | Referenční rozvržení (referenční rozlišení 1920×1080). |
| 21:9 a širší | Obsah menu se drží v „bezpečném sloupci“ 16:9 uprostřed; pozadí a scéna se roztáhnou. HUD kotvy zůstávají u okrajů, kompas v ose. |
| 16:10, 4:3 (tablety) | Panely se zalamují do jednoho sloupce, boční seznamy se stávají záložkami. Min. velikost cílů viz kap. 4. |
| Telefony | Odděleně navržená zjednodušená rozvržení (kap. 4), ne pouhé zmenšení. |
| Výřezy, zaoblené rohy, notch | Čtení bezpečné oblasti z `Screen.safeArea` a aplikace jako okraj kořenového kontejneru; všechny kotvy HUD uvnitř něj. Na konzolích navíc TV-safe okraj (kap. 5). |

PanelSettings: škálování podle referenčního rozlišení s vlastním UI scale multiplikátorem z nastavení. Ověřit konkrétní nastavení v dokumentaci Unity 6.7 při implementaci; tento dokument předepisuje chování, ne názvy vlastností.

### 2.3 Navigace nezávislá na vstupu

- Každá obrazovka má definovaný **výchozí fokus**, **pořadí fokusu** a **cestu zpět**. Fokus je vždy viditelný (obrys + mírné zvětšení), také při myši (hover = fokus).
- Gamepad: D-pad/levá páka = pohyb fokusu, A/Kříž = potvrdit, B/Kolečko = zpět, LB/RB = přepnutí záložek, Y/Trojúhelník = kontextová akce. (Platformní popisky tlačítek se mění podle detekovaného zařízení.)
- Myš: hover, klik, kolečko pro scroll, pravé tlačítko = kontextová nabídka.
- Dotyk: tap, tažení pro scroll, long-press = kontext, pinch pro zoom mapy.
- Dole na každé obrazovce je **lišta nápověd** s aktuálními akcemi (jen ikony tlačítek aktivního schématu).

### 2.4 Lokalizace

- Jazyky: **čeština** a **angličtina**. Místní názvy a jména se nepřekládají (World Bible 9): Velmont, Greyhaven, Northridge, Solara.
- **Rezerva na rozšíření textu:** CZ bývá o 15–30 % delší než EN u krátkých popisků. Tlačítka a popisky v UI navrhovat s 40 % rezervou; žádný pevný pixelový rozměr u textových prvků, zalamování a zkracování se třemi tečkami s tooltipem jen u uživatelsky generovaných jmen.
- **Formáty:** datum `DD. MM. RRRR`, 24h čas, metrické jednotky (World Bible 9). Množná čísla a pády přes Smart Strings nebo ekvivalentní mechanismus Localization package; v CZ tři tvary množného čísla (1 / 2–4 / 5+) – počítat s tím v šablonách typu „3 dny / 5 dnů“.
- **Písmo:** primární rodiny musí pokrývat latin-ext (ě š č ř ž ý á í é ú ů ď ť ň ó). Každý build prochází testem „pangram“ (*Příliš žluťoučký kůň úpěl ďábelské ódy*) na všech obrazovkách.
- Hlasové dialogy a titulky mají nezávislé nastavení jazyka (např. EN hlas + CZ titulky).

---

## 3. Obrazovky

Značení wireframů: `[ ]` tlačítko, `( )` přepínač/volba, `███` vyplněná část, `▲▼` posuvník.

### 3.1 Hlavní menu

**Účel:** vstup do hry. **Obsah:** Pokračovat, Nová hra / Hrát (Solo, Hostovat svět, Připojit se), Skupiny a přátelé, Nastavení, Extra (titulky tvůrců, galerie), Konec (jen PC; na mobilech/konzolích ne). Pozadí: živá 3D scéna (Velmont s prstencem na obloze) s malým pohybem kamery; respektovat volbu snížení pohybu.

```
+--------------------------------------------------------+
|                                                        |
|   ◌ PROJECT ECLIPSE                                    |
|     THE LAST HORIZON                                   |
|                                                        |
|   > Pokračovat      (svět: Velmont, kap. 2)            |
|     Hrát                                               |
|     Přátelé a skupiny              [3 online]          |
|     Nastavení                                          |
|     Extra                                              |
|     Konec                                              |
|                                                        |
|  ↑↓ Vybrat   A Potvrdit   B Zpět         v1.0 · CZ/EN  |
+--------------------------------------------------------+
```

**Stavy:** první spuštění (bez „Pokračovat“, viz tok 8.1) · offline (online funkce šedé s vysvětlením proč) · dostupná aktualizace · chyba načtení uložené hry (nabídka záložní kopie).

### 3.2 Nastavení

Záložky: **Grafika · Zvuk · Ovládání · Jazyk · Přístupnost · Síť**. Změna se u grafiky a přístupnosti projeví okamžitě v náhledu, „Použít/Zrušit“ s 10s automatickým návratem u změn rozlišení/režimu zobrazení.

```
+--------------------------------------------------------+
| ‹ Nastavení    Grafika | Zvuk | Ovládání | Jazyk | ...  |
|--------------------------------------------------------|
| Preset kvality   ( Nízká )( Střední )(•Vysoká)( Vlastní)|
| Rozlišení        [ 2560×1440 ▾ ]   Zobrazení [Okno ▾]   |
| Škálování        [ Kvalita ▾ ]     Snímky/s  [ 60 ▾ ]   |
| Kvalita stínů    ─────●──────                           |
| Dohled           ───────●────                           |
| Motion blur      ( vyp )           Otřesy kamery 40 %   |
|--------------------------------------------------------|
|                  [ Výchozí ]   [ Zrušit ]  [ Použít ]   |
+--------------------------------------------------------+
```

**Grafika – presety podle platformy** (konkrétní hodnoty určí TDD a profilování; zde jen struktura):

| Platforma | Nabízené presety | Poznámka |
|---|---|---|
| PC | Nízká / Střední / Vysoká / Ultra / Vlastní | Rozlišení, režim okna, limit snímků, V-Sync, škálování, kvalita stínů, dohled, hustota vegetace. |
| PlayStation, Xbox | Výkon / Kvalita (cílové snímky vs. rozlišení) | Bez jemného ladění; jen to, co platforma běžně nabízí. |
| Android, iOS, tablety | Úspora baterie / Vyvážené / Kvalita, automatická volba podle zařízení při prvním spuštění | Limit 30/60 snímků, škálování rozlišení, přepínač „omezit zahřívání“. |

**Zvuk:** samostatné posuvníky 0–100 % pro **Hudba, Dialogy, Prostředí, Efekty, Hlasový chat**, plus Hlavní hlasitost. U hlasového chatu: vstupní/výstupní zařízení, push-to-talk / otevřený mikrofon / aktivace hlasem (s citlivostí a živým indikátorem), hlasitost jednotlivého hráče (kontextově v seznamu skupiny), ztlumit hráče. Volitelně „dynamický rozsah“ (noc/reproduktory TV).

**Ovládání:** schéma KB/M, gamepad a dotyk odděleně; přemapování s detekcí kolizí (varování, ne tiché přepsání); citlivost myši/pák, mrtvá zóna, invertace os, hold/toggle (kap. 1.1), vibrace 0–100 %; adaptivní spouště tam, kde je platforma nabízí.

**Jazyk:** jazyk rozhraní, jazyk titulků, jazyk hlasu (každý zvlášť). Změna rozhraní se projeví bez restartu.

**Přístupnost:** všechny položky z kap. 1.1 na jednom místě s živým náhledem (vzorek titulku, vzorek kontrastu); přednastavené profily („Vysoká čitelnost“, „Snížený pohyb“).

**Síť:** zobrazení ping/ztráty paketů (vyp / jednoduché / podrobné), region preference, zobrazení vlastního hráče veřejně ve vyhledávání (ano/ne), omezení příchozích pozvánek (všichni / přátelé / nikdo), přenos dat na mobilu (jen Wi-Fi / vždy), omezení hlasového chatu na přátele.

**Stavy:** neuložené změny (varování při odchodu) · neplatná kombinace (např. rozlišení nepodporované) → návrat k poslední funkční hodnotě.

### 3.3 Tvorba postavy

**Účel:** vytvořit vlastního obyvatele Aurelie, žádný „vyvolený hrdina“. **Obsah:** jméno, vzhled (tělo, obličej, vlasy, jizvy, drobné rysy), hlas (2–3 tóny z hlasových sad; platí pro CZ i EN), oblečení pro začátek (civilní), **minulost kurýra** (výběr z krátkých karet, každá dává dovednosti jen jako příběhové lehké výhody, např. „znalost čtvrtě“, bez číselných bonusů). Náhled otáčením, přiblížení na obličej, tlačítko Náhodné.

```
+--------------------------------------------------------+
| Tvorba postavy                         Krok 2 / 3      |
|--------------------------------------------------------|
|  Tělo | Obličej | Vlasy | Detaily | Minulost            |
|                                                        |
|   [  3D náhled   ]    Jméno:  [ _______________ ]       |
|   [   postavy    ]    Obličej ─────●─────────           |
|   [  ↻ otáčení   ]    Vlasy   (1)(2)(3)(4)(5)…          |
|   [              ]    Hlas    ( Tón A )( Tón B )         |
|                                                        |
|   [ Náhodné ]                    [ Zpět ]  [ Dál ›]    |
+--------------------------------------------------------+
```

**Stavy:** neplatné/zakázané jméno (vlastní filtr, bez odesílání mimo zařízení bez vědomí hráče) · vícenásobné postavy (sloty) · úprava vzhledu později jen u „zrcadla/obchodu“ ve světě (diegeticky), ne z menu uprostřed hry.

### 3.4 Inventář

**Účel:** realistické nošení věcí. **Pravidla:** inventář je **hybridní**: omezený počet **slotů** v batohu/kapsách, každá věc má **váhu**; přetížení zpomaluje a zvyšuje únavu (viz survival). Žádné „procentní bonusy“, jen konkrétní vlastnosti („voděodolné“, „teplé“).

Otevírá se **jako tablet nebo jako batoh na zádech** (animace „sundat batoh“), svět neprobíhá pauzou.

```
+--------------------------------------------------------+
| Inventář                       Nosnost 14,2 / 20 kg     |
|--------------------------------------------------------|
| Postava            | Batoh (12 slotů)    | Detail      |
|  Hlava   [ ]       | [🥫][💧][ ][ ]      | Konzerva    |
|  Tělo    [kabát]   | [ ][🔦][ ][ ]       | fazole      |
|  Nohy    [boty]    | [📓][ ][ ][ ]       | 0,4 kg      |
|  Ruce    [ ]       |                     | Nasytí, ale |
|  Tablet  [✔]       | Kapsy (4)           | za studena  |
|  Zbraň   [ ]       | [ ][ ][ ][ ]        |             |
|--------------------------------------------------------|
| [Použít] [Zahodit] [Dát] [Rozdělit]  Hmotnost ▓▓▓░     |
+--------------------------------------------------------+
```

**Interakce:** tažení (myš/dotyk), výběr + potvrzení (gamepad), rychlé použití z radiálního kola (jídlo, voda, obvaz, baterka). **Dát spoluhráči:** vedle tlačítka „Dát“ se zobrazí seznam hráčů v dosahu; potvrzení na obou stranách u cenných věcí. **Kategorie:** Jídlo a voda · Léky a obvazy · Oblečení · Nářadí · Dokumenty (odkaz do archivu) · Příběhové předměty (nelze zahodit).
**Stavy:** přetížení (zpomalení, varování s ikonou i textem) · plný batoh (zbytek se položí na zem, s upozorněním) · poškozené/mokré vybavení s popisem, ne číslem (viz 3.12 survival) · inventář cizího hráče: jen kapsy „na výměnu“, ne celý batoh.

### 3.5 Mapa (aplikace tabletu)

**Účel:** orientace bez GPS (rádio i satelity nefungují; mapa je papírová/skenovaná vrstva v tabletu). **Obsah:** objevené oblasti (nezkoumané zůstávají ve „mlze“ jako náčrt), **vlastní značky** hráče (5 ikon + barva + popisek), sdílené značky skupiny (viditelné všem, označené autorem), **poloha členů skupiny** (ikona + jméno, jen pokud je hráč povolí), aktivní úkol, Pylony jako zjištěné body, rychlé přepnutí vrstev (hlavní oblasti: Velmont / Northridge / Greyhaven / Solara / Forgotten Zone). Zoom, posun, centrování na sebe. Zakázáno: GPS-stylová přesná poloha mimo objevené oblasti; mapa vyznačuje kam hráč došel nebo co získal z dokumentů.

```
+--------------------------------------------------------+
| Mapa · Velmont              [Vrstvy ▾] [Značky] [Skupina]|
|--------------------------------------------------------|
|  ~~~ Old Quarter ~~~         ★ Úkol: Lékárna          |
|   ▲ Katedrála      ◍ Ty                               |
|        ◍ Mira (skup.)       ⚑ Tvoje značka: "voda"      |
|   ░░░░░░░ neprozkoumáno ░░░░░░░                        |
|--------------------------------------------------------|
| [Značka +]  [Ukaž skupině]  [Centrovat]  ⊖ zoom ⊕        |
+--------------------------------------------------------+
```

**Stavy:** v blízkosti Pylonu šum a krátké výpadky vrstvy polohy skupiny (kosmeticky, s indikátorem) · člen skupiny offline = šedá ikona s „naposledy viděn“ · Forgotten Zone: mapa není dostupná, dokud ji hráč nenajde v dokumentech.

### 3.6 Deník úkolů (aplikace tabletu)

**Účel:** přehled příběhu a osobního postupu. **Záložky:** Hlavní · Vedlejší · Kooperace · Deník · Archiv.

- **Hlavní:** aktuální kapitola (Story Bible, kap. 1–6), kroky úkolu, **kam dál** ve formě nápovědy, ne přímého ukazatele.
- **Vedlejší:** vedlejší linky (např. Rodina Okaforových).
- **Kooperace:** úkoly vyžadující více hráčů (např. rozhlas v kap. 1) – stav „čeká na X“.
- **Deník:** osobní zápisy postavy automaticky + **záznam hlasování a nesouhlasu** (Story Bible 5: hráč, který nesouhlasil, má nesouhlas zaznamenaný).
- **Archiv (dokumenty a záznamy):** nalezené dokumenty, zvukové a video záznamy, fotografie. Filtry: zdroj (Helios, Rada, Civilian Network, ...), kapitola, typ. **Spojitosti:** hráč může ručně označit „souvisí s“ mezi položkami (nástěnka s nitkami, ne automatické odhalení pravdy). Dokumenty podstatné pro Helios se označují symbolem prstence; hra **nikdy nedává sama závěr**, jen drží fakta a ukáže, co bylo nalezeno v jakém pořadí (Story Bible 2: pravdu hráč skládá sám).

```
+--------------------------------------------------------+
| Deník   Hlavní | Vedlejší | Kooperace | Deník | Archiv  |
|--------------------------------------------------------|
| Kap. 1 – The Silence                                   |
|  ✔ Po 72 hodinách                                      |
|  ● Zásoby: cesta do lékárny (Harbor Lane)              |
|  ○ Kurýrův tablet                                      |
|--------------------------------------------------------|
| Detail: Najdi lékárnu. Lena potřebuje inzulín.         |
| Tip: Ulice u přístavu bývala zaplavená.                |
|                           [Sledovat]  [Zobrazit na mapě]|
+--------------------------------------------------------+
```

**Stavy:** úkol sdílený se skupinou vs. osobní (štítek) · splněno · selhalo (neodstraňuje se, zůstává jako záznam) · zamknutý dokument (poškozený/šifrovaný, chybí část) · nové položky označeny tečkou (tečka mizí po otevření).

### 3.7 Dialogové rozhraní

**Účel:** rozhovory s postavami. **Pravidla:**
- Dialog **neblokuje svět** u okolních hráčů; postavy v rozhovoru spolu hovoří, ostatní mohou poslouchat nebo odejít.
- **Výchozí: bez časového limitu.** Časované volby jsou volitelný režim („Napětí“) zapnutelný v nastavení přístupnosti/herní; hra jej nepředvolí a v příběhu je používá jen tam, kde to dává smysl (a hráč to vidí předem).
- **Následek voleb je subtilní:** žádné „+1 Mara“. Maximum: nenápadná ikona u voleb s dlouhodobým dopadem a text „Tohle si budou pamatovat“ po zapnutí volby v přístupnosti. Nikdy se nezobrazuje číselná reputace.
- Volby vedoucí k **K1–K5** přesměrují do skupinového hlasování (kap. 3.8).
- Titulky mluvčího jsou vždy zapnuté při dialogu, jméno mluvčího před textem.

```
+--------------------------------------------------------+
|                    [ prostor pro scénu ]               |
|                                                        |
|  Lena: „Ten inzulín nevydrží ani do rána.“             |
|                                                        |
|  ┌──────────────────────────────────────────────────┐  |
|  │ 1 > Půjdu hned.                                  │  |
|  │ 2   Kde přesně je ta lékárna?                    │  |
|  │ 3   Co když tam už nic nebude?              ◌    │  |
|  └──────────────────────────────────────────────────┘  |
|     ◌ = volba, kterou si postavy zapamatují           |
+--------------------------------------------------------+
```

**Stavy:** více hráčů v dialogu: u neklíčových rozhovorů rozhoduje hráč, který rozhovor zahájil; ostatní vidí volbu a mohou ji komentovat (hlasem/emote) · přerušení (útok, odchod) = dialog se bezpečně uloží a pokračuje · nepřeložený řetězec = zobrazí se EN s logovanou chybou (v produkčním buildu ne klíč).

### 3.8 Skupinové hlasování (K1–K5)

**Účel:** rozhodnutí o klíčových volbách (Story Bible 5). **Zobrazení:** přes celou obrazovku jako poloprůhledná „stolní“ scéna nebo jako okno nad světem (viz 3.14); svět zůstává ve stavu čekání jen u rozhodnutí, která to vyžadují (příběhové scény), jinak běží.

**Obsah:** název otázky + krátké shrnutí kontextu (odkaz na dokumenty z archivu), **2–3 možnosti** s krátkým popisem (bez spoilerů, ale s poctivou cenou), **každý hráč s avatarem a svým hlasem** (zvolená možnost/čeká/zdržel se), **časovač diskuse** (výchozí 3 min, nastavitelné hostitelem 1–10 min, nebo „bez limitu“), hlasový chat zvýrazněn.

**Kdo rozhoduje [GDD 8.4]:** rozhoduje **prostá většina hlasujících**; kdo nehlasuje, nepočítá se. Při **remíze** rozhoduje hlas **vedoucího skupiny**; pokud hlasování neprobíhá v hostitelově skupině, rozhoduje **hostitel**. Výsledek se potvrdí automaticky po skončení diskuse (60–180 s dle nastavení serveru), žádné dodatečné potvrzování. Hostitel může v nastavení serveru zapnout režim **„Rozhoduje hostitel“**; UI pak místo hlasování zobrazí volbu jen hostiteli a ostatním „Hostitel vybírá…“ s možností vyjádřit preferenci.

```
+--------------------------------------------------------+
| K2 · Noc v depu                         Zbývá 02:14    |
| Rada chce násilím zabrat sklad potravin.               |
|--------------------------------------------------------|
|  A) Pomoci Radě                 ◍ Tom                  |
|  B) Varovat dobrovolníky        ◍ Mira  ◍ Ty            |
|  C) Vyjednat dělení             ◍ Ondra                |
|                                 ○ Eva (zatím nehlasuje)|
|--------------------------------------------------------|
|  Většina: B (2 ze 4)     Remíza → rozhoduje hostitel   |
|  [Změnit hlas]  [Zdržet se]  [Hostitel potvrdí ›]      |
+--------------------------------------------------------+
```

**Stavy:**
- **Probíhá** (diskuse, hlasy lze měnit až do uzavření).
- **Shoda** (všichni stejně) → možnost předčasného uzavření jednomyslně.
- **Většina** → hostitel potvrdí, nebo po vypršení automaticky.
- **Remíza** → zvýrazněna; rozhodne hostitel (nebo dohodnuté pravidlo z GDD); důvod se uloží do deníků všech.
- **Hráč offline během hlasování** → nehlasoval, nezapočítává se; po návratu vidí výsledek.
- **Nesouhlas** → zapsán do deníku hráče (kap. 3.6) a ovlivní reakce postav (Story Bible 5).
- Hlasování nelze zrušit jednotlivcem; hostitel může odložit (jen před časem uzavření, s oznámením).

### 3.9 Multiplayerové menu

**Účel:** hostovat, připojit se, nastavit svět. **Max 10 hráčů na server.**

```
+--------------------------------------------------------+
| Hrát                                                   |
|--------------------------------------------------------|
|  [ Hostovat nový svět ]   [ Načíst svůj svět ]         |
|  [ Připojit se kódem: ______ ]   [ Přátelé ›]          |
|--------------------------------------------------------|
| Nastavení světa (host):                                |
|  Název:  [ Aurelie – Tomův svět ]                       |
|  Hráči:  ─────────●─── 6 / 10                           |
|  PvP:    ( vyp )  — viz níže                           |
|  Přístup: (•Pozvánka)( Přátelé )( Veřejný )            |
|  Hlasování: [ Většina + host rozhoduje remízu ▾ ]       |
|  Obtížnost přežití: [ Realistická ▾ ]                   |
|                               [ Zrušit ]  [ Spustit ]  |
+--------------------------------------------------------+
```

**PvP je dobrovolné:** přepínač „PvP povoleno“ na světě je **vypnuto** ve výchozím stavu. Když je zapnuto, hráč se při vstupu dozví **před připojením** a potvrdí; v samotném světě má každý hráč vlastní „PvP zapnuto / vypnuto“ v rozhraní (výchozí vypnuto), změna se projeví s krátkou prodlevou (aby se nedalo uniknout útoku přepnutím). Pokud je PvP na serveru vypnuto, položka v nastavení hráče chybí.

**Připojit se:** kódem (např. 6 znaků) nebo z pozvánky přítele. Při připojení se zobrazí: název světa, hostitel, počet hráčů, PvP ano/ne, kapitola světa (spoiler varování – „svět je v kapitole 4“), a upozornění, že **klíčové volby tohoto světa se řídí hostitelem** a hráč si posouvá jen osobní příběh (Story Bible 5). **Stavy:** plno (10/10) – fronta/oznámení · neplatný kód · verze nesouhlasí · ztráta spojení (znovupřipojení s uloženým stavem) · hostitel odešel (migrace světa nebo ukončení; rozhoduje architektura, UI jen jasně zobrazí stav).

### 3.10 Seznam přátel a skupiny

**Účel:** pozvat a spojit se. **Obsah:** platformní přátelé (Steam/PlayStation/Xbox/…, využít nativní systémové seznamy), nedávní hráči, pozvánky (poslat/přijmout), stavy (online, ve hře, ve světě X, offline), akce (pozvat, připojit se, ztlumit, nahlásit, zablokovat). **Skupina** = sdílená lobby až 10 hráčů před spuštěním; zobrazuje připravenost, výběr postavy, hlasový chat.

```
+--------------------------------------------------------+
| Přátelé a skupina                                      |
|--------------------------------------------------------|
| Skupina (4/10)            | Přátelé                    |
|  ◍ Ty (host)  ✔ připraven | ● Mira   ve hře – Velmont  |
|  ◍ Tom        ✔           | ● Ondra  online   [Pozvat] |
|  ◍ Eva        … vybírá    | ○ Jakub  offline           |
|  [Pozvat…] [Opustit]      | [Hledat] [Nedávní]         |
+--------------------------------------------------------+
```

**Stavy:** přítel v plném světě (tlačítko Připojit se je šedé s důvodem) · blokace/ztlumení · žádní přátelé (návod: „Pozvat kódem“).

### 3.11 Upozornění

Společný systém s pravidly v kap. 7. Obrazovka „Historie upozornění“ je aplikace tabletu (Zprávy): uchovává poslední události (hlasování, pozvánky, úkoly, systém). Notifikace nikdy nemění stav hry sama (potvrzení je vždy akcí hráče).

### 3.12 HUD

**Pravidlo:** vše skryté, dokud není relevantní. Okraje: nejvýše 4 oblasti.

| Prvek | Kdy se ukáže | Zobrazení |
|---|---|---|
| **Kompas** | Vždy v pohybu mimo budovy; schová se v interiéru a u dialogů | Tenký pruh nahoře ve středu, hlavní světové strany + markery úkolů/spoluhráčů |
| **Survival** (jídlo, voda, únava, teplo/mokro) | Jen když se stav zhorší pod práh, nebo po stisku „Stav“ | Malá ikona + slovní stav („Žízeň“, „Unavený“), ne procenta; změna je i zvuková/animační (postava dýchá těžce, třese se) |
| **Počasí/oblečení** | Při změně počasí nebo pokud oblečení nestačí | Ikona kabátu/deštníku s textem („Nedostatečné oblečení na chlad“) |
| **Interakce** | Při pohledu na interaktivní objekt do ~3 m | Malá ikona + slovesný popis + tlačítko (podle schématu) |
| **Spoluhráči** | Vždy jako markery nad hlavou v dohledu; mimo dohled jen na kompasu | Jméno, tenká ikona stavu (zraněn, mluví) |
| **Hlasový indikátor** | Při mluvení hráče | Malá vlna u jména a nad hlavou, bez velkého panelu |
| **Titulky** | Při dialogu a při mluvení spoluhráčů/postav (podle nastavení) | Dolní třetina, max. 2 řádky, jména barva + text |
| **Zdraví** | Jen po zranění; zobrazí se stav („Zraněný“, „Krvácí“) a vizuální efekt | Žádný život na liště |
| **Úkol** | Krátce po změně a na vyžádání | 1 řádek v rohu |

```
+--------------------------------------------------------+
|              ·  S  ·  ◉  ·  V  ·                       |
|                                                        |
|                                                        |
|                        ◍ Mira                          |
|                                                        |
|                       [E] Otevřít dveře                |
|                                                        |
| 💧 Žízeň                                 ★ Lékárna      |
|  Vy: ((mluví))                                         |
+--------------------------------------------------------+
```

**Stavy:** ve voze (rychlost/palivo jako diegetický budík, ne překryv) · pod vodou/v interiéru (kompas skryt) · dialog/hlasování (HUD se minimalizuje) · foto-režim (vše skryto).

### 3.13 Pauza

- **Singleplayer:** skutečná pauza s menu (Pokračovat, Nastavení, Deník, Ukončit do menu).
- **Multiplayer:** **svět se nezastavuje.** Tlačítko menu otevře menu **přes živou scénu**; postava je zranitelná. V horní části se zobrazí štítek „Svět běží dál“. Nabízí: Pokračovat, Nastavení, Skupina (hlasování, pozvat), Bezpečný odchod (ukončit do menu; postava se „uloží“ na bezpečném místě podle pravidel světa).
- **Odhlášení v nebezpečí:** odchod z boje/dosahu nepřítele nelze použít k úniku – postava zůstane ve světě krátce jako „hlídaná“ (detail mimo scope tohoto dokumentu, UI jen zobrazí důvod prodlevy).

### 3.14 Načítací obrazovky

- Doba načítání < 3 s: jen jemné ztmavení.
- Delší: statický motiv (prstenec) + **tip** (survival/ovládání, max. 2 věty) + **textový indikátor průběhu** (ne falešné %), na PC/konzolích možnost tipy skrýt.
- Při připojení k cizímu světu zobrazit seznam hráčů a stav „Synchronizace světa…“.
- Při chybě: konkrétní důvod a akce (Zkusit znovu / Zpět), nikdy jen „Chyba“.
- Spoilerové tipy jen z již dosažené kapitoly hostitele.

---

## 4. Mobil a dotyk

### 4.1 Rozvržení ovládání

```
+--------------------------------------------------------+
|  [☰]                 kompas              [🗺][🎒][📖]  |
|                                                        |
|                                                        |
|                       (svět)                           |
|                                                        |
|   ◯ stick   (levá dolní)           [Akce]  [Skok]      |
|   ⟲ pohyb                          [Interakce] [Krčení]|
+--------------------------------------------------------+
```

- **Levý palec:** virtuální stick (plovoucí, objeví se tam, kde hráč položí palec; volitelně pevný). **Pravý palec:** tažení volné části obrazovky = kamera; kontextová tlačítka vpravo dole (Interakce, Akce, Krčení, Skok); velikost a poloha tlačítek upravitelná (editor rozvržení v nastavení).
- Rychlý přístup k tabletu (mapa, inventář, deník) jako 3 ikony vpravo nahoře; pro dosah palce ne v horní části středu.

### 4.2 Zóny palce a cíle

- **Hlavní zóna:** dolní třetina u okrajů (dosah palců při držení oběma rukama). Primární akce sem. **Sekundární:** horní rohy (méně časté). **Vyhýbat se:** středu horní poloviny a zóně pod notchem.
- Min. velikost dotykového cíle: **48 × 48 dp** (cíl ~9 mm), mezera mezi cíli ≥ 8 dp. Na tabletech větší rozestupy a možnost přesunout prvky k okrajům.
- Gesta nikdy nejsou jediným způsobem (pinch zoom mapy má i tlačítka +/−).

### 4.3 Zjednodušený HUD

Na telefonech se zobrazuje jen: kompas (menší), interakce, survival (jen kritické), titulky, úkol na vyžádání. Markery spoluhráčů zjednodušené (jen jméno při blízkosti). Detail menu v „záložkách“ jedno-sloupcově.

### 4.4 Gamepad na mobilu

Podpora Bluetooth/USB gamepadů: po prvním stisku tlačítka se automaticky skryjí dotyková tlačítka a zobrazí lišta nápověd podle ovladače. Vrácení k dotyku při doteku obrazovky.

### 4.5 Baterie a teplo

- **Žádný drahý blur** (backdrop blur, Gaussian blur panelů). Poloprůhledné panely jen s pevnou barvou a alfou.
- Omezit počet překrývajících se průhledných vrstev, nepoužívat plnoplošné animace po delší dobu; UI se při nečinnosti nepřekresluje zbytečně (statické prvky bez animací).
- Režim „Úspora baterie“: nižší snímkování UI animací, vypnutí dekorativních animací prstence, nižší hustota částic v menu.
- Reakce na přehřátí zařízení: nabídka snížit kvalitu (nenásilný banner, ne automatické přepnutí bez vědomí).

---

## 5. Konzole

- **TV-safe oblast:** HUD, titulky a tlačítka drží uvnitř bezpečného okraje (výchozí 5 % ze všech stran; nastavitelné posuvníkem „Okraj obrazu“ s kalibračním vzorem při prvním spuštění).
- **Gamepad-first:** celé UI ovladatelné bez myši a dotyku; žádný prvek nedostupný fokusem. Tlačítka potvrdit/zpět dodržují konvence platformy (rozdílné mapování A/B vs. Kříž/Kolečko podle regionu a systému).
- **Texty velikosti pro sledování z gauče:** minimální velikost textu větší než na PC (viz kap. 6.1).
- **Systémové dialogy:** přihlášení, platby/obchod, pozvánky z platformy, profily a omezení rodiči, ověření věku **řeší platforma**; hra spouští jen generické systémové volání a zobrazuje jeho výsledek. Žádné vlastní nápodoby systémových dialogů.
- Konkrétní požadavky certifikace jednotlivých platforem se v tomto dokumentu **neuvádí**; budou doplněny podle aktuálních dokumentací platforem před certifikací.
- Hlasový chat a seznam přátel využívají platformní služby, kde to platforma vyžaduje (nastavení soukromí platformy má přednost před nastavením hry).

---

## 6. Vizuální styl

### 6.1 Typografie

| Role | Doporučená rodina | Poznámka |
|---|---|---|
| Nadpisy a menu, UI | **Inter** (OFL) | Vysoká čitelnost, pokrývá latin-ext včetně české diakritiky. |
| Příběhové texty (dokumenty, deník) | **IBM Plex Sans** nebo **Noto Sans** (OFL) | Noto má nejširší jazykové pokrytí pro budoucí lokalizace. |
| Technické texty (kódy, datum/čas, terminál Heliosu) | **IBM Plex Mono** (OFL) | Odlišuje „technický“ hlas od lidského. |

Před finálním rozhodnutím se v projektu ověří licence uložená v repozitáři (soubory OFL.txt) a testovací pangram. Rodiny jsou kandidáti, nezávazné; kritérium je open licence a pokrytí latin-ext.

**Velikosti (při UI scale 100 %, vztaženo k 1080p):** titulky 28 px (výchozí), tělo UI 24 px, popisky 20 px (min.), nadpisy 32–48 px. Konzole/TV: min. 28 px pro body text. Mobil: min. 16 sp ekvivalent. Řádkování 1,3–1,5, max. 70 znaků na řádek u textových bloků.

### 6.2 Barevné tokeny

Barvy jsou definované jako **tokeny** (USS proměnné), ne jako pevné hodnoty v prvcích. Hodnoty níže jsou výchozí návrh; ověřit kontrast.

| Token | Role | Výchozí návrh |
|---|---|---|
| `--c-bg-0` | Pozadí panelu | `#0E1116` |
| `--c-bg-1` | Povýšený panel | `#161B22` |
| `--c-text-1` | Hlavní text | `#E8ECF1` |
| `--c-text-2` | Sekundární text | `#9AA4B2` |
| `--c-accent` | Prstenec (Eclipse), aktivní prvek | `#E7B866` (teplý jantar „koróna“) |
| `--c-accent-cool` | Pylon / technologie | `#5FB3C9` |
| `--c-ok` | Úspěch / potvrzeno | `#6CC38A` |
| `--c-warn` | Varování | `#E6A23C` |
| `--c-danger` | Nebezpečí | `#E5564B` |
| `--c-focus` | Obrys fokusu | `#FFFFFF` (2 px + mírný stín) |

**Pravidla:** stavy se vždy odlišují i tvarem (✔ ⚠ ✖ ●), ne jen barvou. Režimy barvosleposti přemapují `--c-ok/--c-warn/--c-danger` na odlišitelné odstíny a přidají vzory. Pozadí panelů v interakčním HUD má pevnou průhlednost (bez blur).

### 6.3 Motiv prstence (Eclipse ring)

- **Logo a prvky:** tmavý disk s tenkým jantarovým prstencem (odkaz na tmavý prstenec kolem slunce, Story Bible 1/World Bible 8).
- **Použití:** indikátor načítání (rotující prstenec místo spinneru), kroužek kolem interakční ikony, odznak důležitých dokumentů v archivu, ikona hlasování (prstenec rozdělený na díly podle hlasů).
- **Střídmost:** prstenec je akcent, ne dekorace na každém panelu. V klidném stavu HUD ho nepoužívá.
- Technické poruchy tabletu v blízkosti Pylonů: jemný šum a posun prstence; nikdy nesmí zhoršit čitelnost pod pravidla kap. 1.1.

### 6.4 Ikonografie

- Jednotný styl: **obrysové ikony**, tloušťka čáry 2 px na mřížce 24 px, zaoblené konce, žádné gradienty.
- Ikona vždy s textovým popiskem v menu; v HUD jen ikona, ale s tooltipem/hlasovým popisem tam, kde to platforma umí.
- Ikony nesmí být jazykově závislé (žádné písmena); metafory civilní a technické (kapka, sklenice, tablet), ne herní-fantasy.
- Glyfy tlačítek ovladače se mění podle detekovaného zařízení (Xbox / PlayStation / generický gamepad / klávesnice).

### 6.5 Pohyb a animace

- **Délky:** mikrointerakce 120–200 ms, přechody panelů 200–300 ms, nic nad 400 ms mimo úvodní intro. Křivky: ease-out pro vstup, ease-in pro odchod.
- Pohyb **nese význam** (fokus, otevření/zavření), ne ozdoba. Žádné trvalé dekorativní animace mimo hlavní menu.
- Respektovat „Snížený pohyb“: nahradit posuvy a zoomy prostým prolnutím (opacity), zrušit parallax.
- Žádné blikání s frekvencí nad 3 Hz (ochrana před fotosenzitivními reakcemi); varování před blikajícími efekty na prvním spuštění.
- Zvuky UI jsou krátké, tlumené, mají samostatnou sběrnici hlasitosti (kap. 3.2 – Efekty).

---

## 7. Upozornění a zpětná vazba

### 7.1 Úrovně priority

| Úroveň | Příklady | Chování |
|---|---|---|
| **P0 – Kritické** | Odpojení od serveru, selhání uložení, hlasování probíhá a čeká na tebe | Výrazný banner, vyžaduje potvrzení nebo má jasnou akci; pozastaví méně důležité fronty. |
| **P1 – Důležité** | Pozvánka do světa, změna úkolu, nové hlasování, hráč se připojil/odešel | Toast 5–6 s, ikona + text, zvukový signál. |
| **P2 – Informační** | Nový dokument v archivu, objevená oblast, nové zprávy | Menší toast 3–4 s, tichý. |
| **P3 – Okolnosti** | Změna počasí, přetížení blížící se | Jen ikona v HUD, bez toastu. |

### 7.2 Řazení a stohování

- Max. **3 toasty** současně, nejnovější s vyšší prioritou nahoře; zbytek čeká ve frontě. Stejné události se **slučují** („3 nové dokumenty“, ne tři toasty).
- P0 přeskakuje frontu. Toast lze potvrdit/zrušit ovladačem (akce „Zobrazit“ → otevře relevantní aplikaci tabletu).
- Všechny události se ukládají do Historie upozornění (kap. 3.11).

### 7.3 Co nikdy nepřeruší dialog

Během dialogu, scény nebo probíhajícího hlasování se **nezobrazí P2 ani P3**; P1 se zařadí do fronty a zobrazí se po dialogu (výjimka: pozvánka nikdy sama nepřeruší; hlasování je součástí kontextu). **P0** může zobrazit pouze nenápadný pruh na okraji, nikdy nezakryje text dialogu ani volby. Zvuková upozornění během dialogu jsou ztišena (ducking), nikdy nepřehlušují mluvčího.

### 7.4 Zpětná vazba akcí

Každá akce hráče má do 100 ms potvrzení (zvuk, animace, změna stavu). Dlouhé akce (crafting, léčení) ukazují průběh jako diegetickou animaci postavy a tenký indikátor. Chyby se vysvětlují (proč nelze, co s tím), ne jen odmítnou.

---

## 8. Diagramy toku

### 8.1 První spuštění → jazyk → tvorba postavy → prolog

```
[Spuštění hry]
     │
     ▼
[Detekce systémového jazyka] ──► [Výběr jazyka CZ / EN] (lze změnit později)
     │
     ▼
[Přístupnost: titulky, velikost UI, kontrast, pohyb]  ← rychlé nastavení s náhledem
     │
     ▼
[Kalibrace (TV okraj / jas)] ─ pouze konzole/TV
     │
     ▼
[Hlavní menu] ──► [Hrát: Solo / Hostovat / Připojit se]
     │
     ▼
[Tvorba postavy: tělo → obličej → hlas → minulost kurýra]
     │
     ▼
[Souhrn + potvrzení] ──► [Uložit postavu]
     │
     ▼
[Prolog: probuzení v úkrytu pod St. Aurel (Kap. 1, den 3)]
     │
     ▼
[Tutoriál pohybu a interakce (kontextové nápovědy, ne překryvné okno)]
```

### 8.2 Připojení do přítelova světa

```
[Menu → Přátelé] ──► [Přítel „ve hře“ → Připojit se]
        │                    ▲
        │ nebo               │
        ▼                    │
[Hrát → Připojit se kódem] ─┘
        │
        ▼
[Informace o světě: hostitel, hráči N/10, kapitola, PvP ano/ne]
        │   (varování před spoilery kapitoly hostitele)
        ▼
 PvP zapnuto? ── ano ──► [Potvrdit PvP pravidla] ──┐
        │ ne                                       │
        ▼                                          ▼
[Výběr postavy (vlastní)] ◄────────────────────────┘
        │
        ▼
[Načítání + synchronizace světa]
        │
   Úspěch? ── ne ──► [Chyba s důvodem: plno / verze / spojení] ► [Zpět / Znovu]
        │ ano
        ▼
[Vstup do světa; upozornění: "Klíčové volby řídí hostitel; osobní příběh si neseš s sebou"]
```

### 8.3 Skupinové hlasování

```
[Příběhový spouštěč K1–K5]
        │
        ▼
[Zahájení hlasování: oznámení všem (P0/P1)]
        │
        ▼
[Diskuse + hlasy (časovač)] ◄──── hráči mění hlasy
        │
   Uplynul čas / všichni hlasovali?
        │
        ├── Shoda ─────────────────────────┐
        ├── Většina ──► [Hostitel potvrdí] ┤
        └── Remíza ───► [Rozhoduje hostitel (nebo pravidlo GDD)] ┤
                                           ▼
                           [Uložení výsledku + zápis do deníků]
                                           │
                                           ▼
                           [Nesouhlasící: zápis nesouhlasu do deníku]
                                           │
                                           ▼
                           [Příběh pokračuje podle volby]
```

---

## 9. Kontrolní seznam UX testů

**Obecné**
- [ ] Všechny obrazovky ovladatelné jen myší, jen gamepadem, jen dotykem (a klávesnicí na PC).
- [ ] Vždy viditelný fokus; žádná slepá ulička (z každé obrazovky lze zpět).
- [ ] Žádný text bez lokalizačního klíče; CZ i EN bez useknutí a překryvů (včetně nejdelších řetězců).
- [ ] Test pangramu a české diakritiky na všech fontech a velikostech.
- [ ] 16:9, 21:9, 16:10, 4:3, telefon na výšku/na šířku, výřez, zaoblené rohy, TV-safe okraje.

**Přístupnost**
- [ ] Titulky: jména mluvčích, 4 velikosti, pozadí, čitelnost na světlém i tmavém pozadí scény.
- [ ] Režimy barvosleposti: žádná informace nesená jen barvou (hlasování, mapa, HUD).
- [ ] Přemapování všech akcí; detekce kolizí; hold/toggle pro každou položku.
- [ ] Snížení pohybu: otřesy, bobbing, blur, parallax skutečně vypnuty.
- [ ] Vysoký kontrast a UI scale 150 % bez překrývání prvků.
- [ ] Žádné blikání nad 3 Hz.

**Herní toky**
- [ ] První spuštění: do 3 minut od spuštění je hráč ve hře bez konzultace s dokumentací.
- [ ] Tvorba postavy: vratný postup, žádná ztráta dat při zpětném kroku.
- [ ] Hlasování: výsledek je pro všechny stejný; remíza, výpadek hráče, odchod hostitele, změna hlasu, vypršení času.
- [ ] Dialogy: výchozí bez časového limitu; žádný časovač bez předchozího varování.
- [ ] Multiplayer pauza: svět běží; hráč nemůže zneužít menu k úniku.
- [ ] Připojení: neplatný kód, plný server, rozdílná verze, ztráta spojení, PvP varování.

**Survival a HUD**
- [ ] HUD v klidu: obraz čistý (měření: zabraná plocha < 5 %, střed volný).
- [ ] Survival indikátory se objevují a mizí podle stavu, ne blikají na hranici.
- [ ] Interakční výzvy čitelné na všech platformách, správné glyfy tlačítek podle zařízení.

**Mobil**
- [ ] Dosažitelnost všech akcí oběma palci; min. 48 dp; nastavitelné rozvržení.
- [ ] 30minutová relace: teplota zařízení a spotřeba baterie v přijatelných mezích bez blur.
- [ ] Přepnutí dotyk ↔ gamepad za běhu.

**Konzole**
- [ ] Všechny menu dosažitelná ovladačem; systémové dialogy platformy se nezobrazují jako vlastní.
- [ ] Texty čitelné z 3 m na běžném TV.

**Metriky k sledování při playtestech:** čas do prvního úspěšného úkonu, počet chyb navigace, míra přeskočení tutoriálu, míra využití titulků, počet remíz v hlasování a jejich vyřešení, odchod během načítání.

---

## 10. Otevřené body

1. Přesná pravidla hlasování (většina vs. host, remíza, offline) – potvrdit v GDD kap. 8.
2. Konkrétní hodnoty grafických presetů – po profilování (TDD).
3. Finální volba fontů a ověření licenčních souborů v repozitáři.
4. Požadavky certifikace platforem – doplnit před certifikací z oficiálních dokumentací.
5. Chování při migraci hostitele a „hlídané“ postavě po odpojení – architektura multiplayeru.

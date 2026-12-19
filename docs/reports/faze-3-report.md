# Report – Fáze 3: Příběh, mise 1–3, ukládání a UI

**Datum:** 2026-12-19
**Stav fáze:** prototyp. Mise 1–3 kapitoly 1 jdou od začátku do konce dohrát; grafika a postavy jsou stále zástupné (blok-out).

![Start v úkrytu](img/faze3_01_start.png)
![Dialog s Lenou](img/faze3_02_dialog.png)
![Kurýrní tablet – úkoly](img/faze3_03_tablet_ukoly.png)
![Kurýrní tablet – dokumenty](img/faze3_04_tablet_dokumenty.png)
![Harbor Lane](img/faze3_05_harbor_lane.png)

## 1. Co bylo dokončeno
- **Příběhový systém** (čisté C#, `Eclipse.Narrative`):
  - příznaky světa
  - podmínky a efekty (příznak, předmět; nastavit, přičíst, dát, vzít)
  - úkoly jako stavové automaty
  - grafy dialogů s volbami podmíněnými stavem příběhu
  - Data jsou v JSON v češtině i angličtině (rozhodnutí R-011).
- **Mise 1–3 kapitoly 1** (`Assets/_Project/Data/Narrative/Chapter1`):
  - *Po 72 hodinách*: probuzení v úkrytu pod nemocnicí St. Aurel a rozhovor s Lenou.
  - *Zásoby*: servisním tunelem do Harbor Lane, zamčená lékárna U Přístavu, klíč v Okaforově dílně, léky a inzulin, návrat k Leně.
  - *Kurýrův tablet*: nedoručená zakázka od E. V., setkání s Marou Velen u mola.
  - **Mini volba K1:** Maře, Radě obnovy, nebo nikomu, případně rozhodnutí odložit. Lena na volbu reaguje jinou replikou.
- **Scéna** (stavitel `HarborLaneBuilder.Chapter1.cs`):
  - úkryt pod nemocnicí (rozhodnutí R-012)
  - lékárna
  - Lena a Mara (Mara se objeví až po kontrole tabletu)
  - dokumenty: leták Rady obnovy a vzkaz od Okafora
  - spouštěče úkolů
- **Ukládání** (`Eclipse.Save`):
  - F5 rychlé uložení, F9 načtení, automaticky každých 5 minut
  - soubor s verzí a kontrolním součtem SHA-256, migrace starších verzí
  - atomický zápis přes dočasný soubor
  - ukládá se stav dveří, předmětů, kontejnerů, inventáře, potřeb, příznaků, herní čas a pozice hráče
- **Lehký survival** (delegováno, zkontrolováno):
  - voda, jídlo, únava, teplo; režimy Vypnuto / Lehký / Realistický
  - nikdy nezabije, jen zpomalí pohyb nebo zakáže sprint
- **UI v UI Toolkit** (delegováno, zkontrolováno; R-013):
  - HUD s aktuálním úkolem, výzvou k interakci, oznámeními a ikonami potřeb
  - dialogové okno s volbami (myš, klávesy 1–4, gamepad)
  - kurýrní tablet (Tab): záložky Úkoly, Deník, Dokumenty, Batoh (s tlačítkem *Použít*)
- **Prototypový hlas:** Lena, úvodní replika (ElevenLabs, hlas „Iveta“, 109 bezplatných kreditů). Přehraje se při vstupu do uzlu dialogu.
- **Slučování meshů blok-outu** (delegováno): 286 sloučených meshů po buňkách 64 m a materiálech. Kolize i interaktivní objekty zůstávají zachované.

## 2. Co skutečně funguje
Celý řetězec misí 1–3 ve spuštěné hře přes skutečné objekty scény:
1. rozhovor s Lenou
2. tunel na povrch
3. spouštěč u lékárny
4. klíč z dílny
5. odemčení lékárny a léky z regálu
6. návrat do úkrytu a odevzdání léků
7. tablet
8. Mara a volba

Ve hře jsem vyzkoušel i uložení a načtení: po načtení se vrátila volba, stav úkolů i prohledané kontejnery. UI se ve scéně propojí samo a zobrazuje úkol, dialog i tablet (viz screenshoty).

## 3. Co bylo otestováno
- **EditMode: 73/73**
  - jádro a pohyb 22
  - svět 12
  - survival 12
  - příběh, ukládání a data kapitoly 24
  - slučování meshů 3
- Test dat kapitoly 1 projde mise 1–3 přes skutečné JSON soubory pro všechny tři varianty K1 a ověří reakci Leny.
- **PlayMode UI: 6/6** (spustil agent při stavbě UI): HUD, dialog, všechny záložky tabletu.
- **PlayMode hráč: 4/4** z fáze 2. V této fázi jsem je znovu nespouštěl.
- **Ruční průchod** ve hře přes skripty volající skutečné komponenty (popis v bodu 2).
- **Neotestováno:**
  - ovládání UI klávesnicí a gamepadem v automatických testech (kód existuje, testy klikají myší)
  - delší hraní survivalu v reálném čase

## 4. Nalezené chyby
- Podmínka „má předmět“ s výchozím operátorem `set` končila výjimkou.
- UXML odkazovalo na styly duplicitně. Vyvolávalo to chybu „URI does not exist“, i když se styly načetly přes téma.
- Ve startovním záběru stála Lena přesně za postavou hráče.
- Test CLI selže s „Unknown error“, pokud test spadne se zprávou obsahující diakritiku. Jde o omezení nástroje: zprávy v testech píšeme ASCII.

## 5. Opravené chyby
Všechny čtyři z bodu 4: operátor `set`/`unset` pro předměty, odstranění duplicitního `<ui:Style>`, posunutí startu hráče, ASCII zprávy v testech.

## 6. Co není dokončeno
- Mise 4–5 kapitoly 1 (*Rozhlas* – kooperativní úkol, *Muži v šedém*) a plná volba K1 s hlasováním. Kooperace přijde ve fázi 4.
- Modely z Blenderu (Lena, Mara, fasády). Postavy jsou zatím kapsle.
- Další namluvené repliky. Zatím je jen jedna, jako ověření řetězce ElevenLabs → Unity.
- Lokalizace přes Unity Localization. Texty jsou připravené v datech, přepínač jazyka zatím chybí.
- Hlavní menu a výběr slotu uložení. Zatím jen F5/F9.
- Zvuk prostředí.

## 7. Technické problémy
- Úkryt je zatím samostatná místnost pod mapou. Prší v ní, pokud je venku déšť (déšť následuje kameru). Je potřeba přidat zónu „uvnitř“ (fáze 5).
- Uložení leží ve složce `DefaultCompany` (Player Settings, název společnosti). Doplní se s brandingem.
- Sloučené meshe jsou assety (286 souborů, 3,2 MB). Po modulárním kitu se nahradí GPU Resident Drawerem a instancingem.

## 8. Výkon (editor, Game view 1101×506, vývojové PC)
| Pohled | Draw calls | SetPass | Trojúhelníky | Snímek |
|---|---|---|---|---|
| Fáze 2, čtvrť | ~1 720 | 34 | ~28 tis. | 2,8–3,0 ms |
| Fáze 3, ulice u tunelu | **450** | 32 | ~32 tis. | 3,4 ms (~378 FPS) |
| Fáze 3, úkryt | 557 | 44 | ~36 tis. | ~3,3 ms |

Pohledy fáze 2 a 3 nejsou úplně stejné. Nejde o měření buildu ani cílového rozlišení.

## 9. Co dál (fáze 4: multiplayer)
1. Netcode for GameObjects a Unity Relay: hostitel + až 9 klientů.
2. Synchronizace pohybu, interakcí, příznaků světa a úkolů ze serveru.
3. Hlasování o volbách (GDD 8.4) a mise 4 *Rozhlas* jako první kooperativní úkol.
4. Souběžně (delegovatelné): modely Leny a Mary v Blenderu, další prototypové hlasy, zóny interiérů.

## 10. Lze bezpečně pokračovat?
**Ano.** Příběhová logika je čistá a otestovaná a stav se drží v příznacích světa. Ty se dají snadno replikovat ze serveru, což je dobrý základ pro fázi 4.

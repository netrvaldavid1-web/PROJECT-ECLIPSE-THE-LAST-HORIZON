# Report – Fáze 4: Multiplayer (kooperace až 10 hráčů)

**Datum:** 2026-12-19 · **Engine:** Unity 6.7 LTS (6000.7.1f1) · **Netcode:** NGO 3.3.1, Unity Transport 6.7.0, Multiplayer Play Mode 3.0.0
**Rozhodnutí:** R-014, podrobný záznam v `docs/NETWORKING.md`.

| Snímek | Co ukazuje |
|---|---|
| ![](img/faze4_01_host.png) | Pohled hostitele v krytu – klient (červená postava, slot 1) stojí vedle; HUD ukazuje sdílený úkol „Zásoby“. |
| ![](img/faze4_02_klient.png) | Pohled klienta (virtuální hráč MPPM) – stejný úkol, zrcadlený ze serveru. Snímek je roztažený, protože klon má malé herní okno; ve hře to tak není. |
| ![](img/faze4_03_solo.png) | Sólo hra = hostitel bez dalších hráčů (stejná cesta kódu). |
| ![](img/faze4_04_hlasovani.png) | **4b:** volba K1 u Mary jako skupinové hlasování – panel u hostitele poté, co klient hlasoval pro Radu obnovy. |
| ![](img/faze4_05_rozhlas.png) | **4b:** mise 4 „Rozhlas“ splněna ve dvou – klient drží pojistku A, hostitel zaklínoval B a zapnul vypínač. |

## 1. Co bylo dokončeno
| Funkce | Stav |
|---|---|
| Relace hostitel/klient, přímé připojení IP:port (7777), automatický start (hostitel; klon MPPM nebo `-eclipse-join <ip>` = klient) | otestovaná |
| Limit 10 hráčů a přidělení slotu a spawnu serverem (connection approval) | implementovaná (limit nezkoušen s 10 instancemi) |
| Síťový hráč (`NetPlayer`): owner-autoritativní pohyb, barva podle slotu, simulace jen u vlastníka | otestovaná |
| Sdílený svět (`NetWorld`): příznaky příběhu a úkoly ze serveru, pozdní připojení (snímek stavu) | otestovaná |
| Interakce s objekty přes server (dveře, předměty, kontejnery) s kontrolou vzdálenosti | otestovaná |
| Efekty dialogů a spouštěčů z klienta → server (`EffectRpc`), skupinové úkolové podmínky (součet inventářů) | otestovaná (efekty), implementovaná (skupinové podmínky) |
| Inventář: server-autoritativní, posílá se vlastníkovi; lokální spotřeba klienta se hlásí serveru | implementovaná |
| Synchronizace herního času a počasí | implementovaná |
| Skupinové hlasování podle GDD 8.4 (`VoteSession` + síťová vrstva) | otestovaná |
| **4b:** Volba K1 v dialogu s Marou jako skupinové hlasování (ve skupině; sólo beze změny) | otestovaná |
| **4b:** Panel hlasování (možnosti, průběžné hlasy, odpočet, výsledek, zápis nesouhlasu do deníku, klávesy 1–4) | otestovaná |
| **4b:** Mise 4 „Rozhlas“ – první kooperativní úkol (2 pojistky + vypínač, klíny škálují podle počtu hráčů: sólo 2, dva 1, tři a více 0) | otestovaná |
| **4b:** Hlášení nemocnice z rozhlasu (ElevenLabs, hlas „David“, CZ, 10 s) – prototyp | implementovaná |
| Ukládání ve hře více hráčů (ukládá hostitel, kopie cizích hráčů se vynechávají, po načtení se stav rozešle) | implementovaná |

## 2. Co skutečně funguje (ověřeno ve dvou procesech)
Hlavní editor jako hostitel a virtuální hráč „Player 2“ jako klient. Vstupy se zadávaly voláním herních metod a stav se četl v obou instancích:
- Klient se připojí a dostane slot 1 a spawn vedle hostitele. Oba vidí oba hráče na stejných pozicích.
- Klient sebere lahev vody → u obou je předmět sebraný a skrytý; voda je jen v inventáři klienta.
- Klient nastaví příznak setkání s Lenou → server posune úkol 1 → klient vidí krok „surface“ v HUD.
- Pod simulovaným zpožděním 150 ms ± 30 ms a 2% ztrátou paketů: úkol 1 dokončen, úkol 2 aktivní, shodně u obou. Zamčené dveře zůstaly zamčené, protože klient neměl klíč – správně.
- **4b – K1:** klient mluví s Marou a zvolí „Radě obnovy“ → dialog se zavře, oběma se ukáže panel hlasování. Hostitel zvolí „Kopie je tvoje“ → remíza 1:1, rozhodl vedoucí → `ch1.k1_mini=mara`, úkol 3 hotov u obou; klientovi panel ukáže „Tvůj hlas … zapsáno do deníku“.
- **4b – Rozhlas:** klient drží pojistku A (odejde-li dál než 2,2 m, pustí ji), hostitel nejdřív zkusí vypínač (odmítnut), vezme 2 klíny z bedny, zaklínuje B (ve dvou smí jen 1 klín) a zapne → `ch1.radio_on` u obou, hlášení hraje v obou instancích, úkol přejde na „vrať se za Lenou“.
- Hlasování: klient ho spustí a hlasuje „council“, hostitel „mara“. Remízu 1:1 rozhodl hlas vedoucího (hostitele) a hlasování skončilo dřív, protože hlasovali všichni. Výsledek `vote.test_k1=mara` a záznam v deníku nesouhlasícího hráče jsou u obou.

## 3. Co bylo otestováno
- EditMode **93/93** (po 4b): mimo jiné Narrative 28 (nově: K1 jako hlasování, celá hlavní linka včetně mise 4), Voting 16.
- PlayMode **12/12**: Player 4, UI 8 (nově panel hlasování).
- Sonda podle brány ověření (start relace, spawn registrovaného prefabu, čtení NetworkVariable) – viz NETWORKING.md, bod 5.
- `netcode.gameobjects audit`: 0 chyb, 0 varování. Konzole hostitele i klienta: 0 chyb.

## 4. Nalezené chyby
- Objekt sdíleného světa umístěný ve scéně se u klienta nespawnul („NetworkPrefab could not be found“). NGO bez správy scén páruje objekty ve scéně jako prefaby.
- Varování UAL0010/13 (Unity 6.7): typy se statickými členy potřebují atribut životního cyklu.
- **4b:** Po úpravě stylů se celé HUD vykreslovalo bez vzhledu. Téma `EclipseTheme.tss` importovalo `GameUI.uss` absolutní cestou `project://database/...` a Unity 6.7 ji při reimportu hlásilo jako neplatnou (import = null).
- **4b:** Tlačítko „Hlasovat“ přetékalo z panelu u dvouřádkových možností.
- **4b:** Lena opakovala reakci na volbu K1 donekonečna a k briefingu mise 4 se nedostala.

## 5. Opravené chyby
- `NetWorld` je nyní registrovaný prefab spawnovaný hostitelem.
- Doplněn `[AutoStaticsCleanup]` a `partial` (Interactor, NetPlayer, NetWorld, CoopFuse, Party) → 0 varování.
- Téma importuje styly relativně (`@import url("GameUI.uss")`) – ověřeno u hostitele i klienta.
- Řádky hlasování mají pevnou šířku tlačítka a počtu; text se zalamuje.
- Reakce Leny na K1 zazní jednou (`ch1.k1_reacted`), pak přijde mise 4.
- Dialog se zavře i při zahájení hlasování mimo vlastní kliknutí v UI.

## 6. Co není dokončeno
- **Připojení kódem přes internet (Relay / sessions)** – vyžaduje propojení projektu s Unity Cloud (tvůj souhlas, viz bod 9). Teď jen LAN/IP.
- Mise 4 má zatím primitivní rekvizity (kvádry) a jen české hlášení; anglická verze hlášení chybí.
- Hlasování a mise 4 ověřeny se 2 hráči; varianta „3+ hráčů bez klínů“ je jen v logice (`AllowedWedges`), ne v běhu.
- NPC s denním režimem nejsou replikované (každá instance je simuluje sama podle sdíleného času).
- Inventáře a potřeby klientů se neukládají; hráči se navzájem nesrážejí (kolize mají jen lokální hráči).
- Menu „Hostovat / Připojit“ – zatím automatický start.

## 7. Technické problémy a rizika
- Klient posílá efekty dialogů a příznaky serveru bez další validace. To je přijatelné pro důvěryhodnou kooperaci; PvP zóny (fáze 6) budou potřebovat serverovou kontrolu.
- Podmínky dialogu se na klientovi vyhodnocují nad zrcadleným stavem, takže efekt a podmínka hned po něm se může o jeden RTT minout.
- Odchod hostitele ukončí relaci (bez migrace hostitele, dle 08).

## 8. Výkon
- Síťová vrstva neposílá stav každý snímek: příznaky a objekty jen při změně, čas a počasí každé 2 s, hlasování 1×/s. Pohyb posílá NetworkTransform (bez škálování a náklonu os X/Z).
- Vykreslování je beze změny oproti fázi 3. Měření se 4+ hráči je úkol fáze 9.

## 9. Co dál
- **Fáze 4b (potřebuji tvůj souhlas):** propojit projekt s Unity Cloud, aby fungovalo „hostuj → pošli kód → připoj se“ přes internet. Propojení zapíše ID projektu do nastavení. Unity Relay má bezplatnou úroveň; před použitím ověřím aktuální limity a ceny.
- Menu hostování a připojení, replikace NPC, ukládání inventářů klientů.
- Pak fáze 5 dle plánu.

## 10. Lze bezpečně pokračovat?
Ano. Fáze 4 i 4b (hlasování K1, panel, mise Rozhlas) jsou **prototyp ověřený ve dvou procesech**. Jádro multiplayeru je (hostitel + klient, i se zpožděním sítě). Hra pro jednoho hráče běží stejnou cestou jako hostitel a všechny dosavadní testy procházejí.

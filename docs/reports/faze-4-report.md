# Report – Fáze 4: Multiplayer (kooperace až 10 hráčů)

**Datum:** 2026-12-19 · **Engine:** Unity 6.7 LTS (6000.7.1f1) · **Netcode:** NGO 3.3.1, Unity Transport 6.7.0, Multiplayer Play Mode 3.0.0
**Rozhodnutí:** R-014, podrobný záznam v `docs/NETWORKING.md`.

| Snímek | Co ukazuje |
|---|---|
| ![](img/faze4_01_host.png) | Pohled hostitele v krytu – klient (červená postava, slot 1) stojí vedle; HUD ukazuje sdílený úkol „Zásoby“. |
| ![](img/faze4_02_klient.png) | Pohled klienta (virtuální hráč MPPM) – stejný úkol, zrcadlený ze serveru. Snímek je roztažený, protože klon má malé herní okno; ve hře to tak není. |
| ![](img/faze4_03_solo.png) | Sólo hra = hostitel bez dalších hráčů (stejná cesta kódu). |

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
| Ukládání ve hře více hráčů (ukládá hostitel, kopie cizích hráčů se vynechávají, po načtení se stav rozešle) | implementovaná |

## 2. Co skutečně funguje (ověřeno ve dvou procesech)
Hlavní editor jako hostitel a virtuální hráč „Player 2“ jako klient. Vstupy se zadávaly voláním herních metod a stav se četl v obou instancích:
- Klient se připojí a dostane slot 1 a spawn vedle hostitele. Oba vidí oba hráče na stejných pozicích.
- Klient sebere lahev vody → u obou je předmět sebraný a skrytý; voda je jen v inventáři klienta.
- Klient nastaví příznak setkání s Lenou → server posune úkol 1 → klient vidí krok „surface“ v HUD.
- Pod simulovaným zpožděním 150 ms ± 30 ms a 2% ztrátou paketů: úkol 1 dokončen, úkol 2 aktivní, shodně u obou. Zamčené dveře zůstaly zamčené, protože klient neměl klíč – správně.
- Hlasování: klient ho spustí a hlasuje „council“, hostitel „mara“. Remízu 1:1 rozhodl hlas vedoucího (hostitele) a hlasování skončilo dřív, protože hlasovali všichni. Výsledek `vote.test_k1=mara` a záznam v deníku nesouhlasícího hráče jsou u obou.

## 3. Co bylo otestováno
- EditMode **89/89**: EditMode 22, World 12, Survival 12, Narrative 24, EditorTools 3, **Voting 16 (nové)**.
- PlayMode **10/10**: Player 4, UI 6.
- Sonda podle brány ověření (start relace, spawn registrovaného prefabu, čtení NetworkVariable) – viz NETWORKING.md, bod 5.
- `netcode.gameobjects audit`: 0 chyb, 0 varování. Konzole hostitele i klienta: 0 chyb.

## 4. Nalezené chyby
- Objekt sdíleného světa umístěný ve scéně se u klienta nespawnul („NetworkPrefab could not be found“). NGO bez správy scén páruje objekty ve scéně jako prefaby.
- Varování UAL0010/13 (Unity 6.7): typy se statickými členy potřebují atribut životního cyklu.

## 5. Opravené chyby
- `NetWorld` je nyní registrovaný prefab spawnovaný hostitelem.
- Doplněn `[AutoStaticsCleanup]` a `partial` (Interactor, NetPlayer, NetWorld) → 0 varování.

## 6. Co není dokončeno
- **Připojení kódem přes internet (Relay / sessions)** – vyžaduje propojení projektu s Unity Cloud (tvůj souhlas, viz bod 9). Teď jen LAN/IP.
- **Mise 4 „Rozhlas“** jako první kooperativní úkol – posunuto do fáze 4b.
- **UI hlasování** (panel s možnostmi a odpočtem) a napojení na volbu K1 v dialogu s Marou – logika a síť hotové, panel chybí.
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
- Panel hlasování v UI, volba K1 jako skupinové hlasování, mise 4 *Rozhlas*, menu hostování a připojení.

## 10. Lze bezpečně pokračovat?
Ano. Jádro multiplayeru je **prototyp ověřený ve dvou procesech** (hostitel + klient, i se zpožděním sítě). Hra pro jednoho hráče běží stejnou cestou jako hostitel a všechny dosavadní testy procházejí.

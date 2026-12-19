# 08 – Multiplayer Architecture

**Stav dokumentu:** Návrh v1.0
**Související:** 07 TDD, 09 Database Design, GDD kap. 8–9

---

## 1. Cíle a limity

- Max **10 hráčů** na server (tvrdý limit v kódu serveru i v lobby).
- **Kooperace** výchozí, **PvP dobrovolné** (GDD kap. 9).
- **Server je autoritativní** pro všechny důležité stavy: pozice (s predikcí na klientovi), inventář, potřeby, zranění, úkoly, příběh, reputace, NPC, zvířata, počasí, čas.
- Hra musí jít i **sólo offline** (stejný kód, lokální host bez sítě).
- Odpojení jednoho hráče **nesmí poškodit postup ostatních**.
- Multiplatformní hraní (PC, konzole, mobily na jednom serveru) – s podmínkou certifikačních pravidel platforem (ověří se ve fázi 8).

## 2. Topologie

| Režim | Popis | Kdy |
|---|---|---|
| **Sólo** | Klient a server v jednom procesu, bez sítě | výchozí pro jednoho hráče |
| **Hostovaný svět (listen server)** | Hostitel hraje a zároveň běží server; ostatní se připojí přes **Relay** (UGS) bez otevírání portů | hraní s přáteli, fáze 4 |
| **Dedikovaný server** | Samostatný proces bez grafiky (Unity Dedicated Server build), svět běží i bez hostitele | komunitní/trvalé servery, fáze 4–9 |

Stejný herní kód běží ve všech třech režimech. Rozdíl je jen v tom, kdo spouští `NetworkManager` jako server/host/klient.

**Proč listen server i dedikovaný:** listen server je zdarma a jednoduchý pro skupinu přátel (hlavní scénář kooperativního příběhu). Dedikovaný server splňuje požadavek zadání na trvalý svět a je odolnější (hostitel může odejít).

## 3. Síťový stack

- **Netcode for GameObjects (NGO)** – synchronizace objektů (`NetworkObject`), proměnné (`NetworkVariable`), RPC.
- **Unity Transport** – UDP transport; s **Relay** pro hostované světy.
- **UGS Authentication** – identita hráče (multiplatformní účty).
- **UGS Lobby** – vytváření a hledání světů (kód pozvánky, přátelé), metadata (PvP zap./vyp., jazyk, kapitola, počet hráčů).
- **Vivox** – hlas (blízkost + kanál skupiny) a textový chat.
- **Vlastní backend** (ASP.NET Core + PostgreSQL) – postavy, uložené světy dedikovaných serverů, audit, ochrana postupu (viz 09).

Konkrétní verze balíčků se uzamkne ve fázi 4 po ověření kompatibility s Unity 6.7.

## 4. Synchronizace

### 4.1 Hráči
- **Pohyb:** klientská predikce + serverová korekce (klient posílá vstupy, server simuluje a vrací autoritativní stav; klient vyhlazuje). Frekvence: 30 Hz (PC/konzole), 20 Hz pro vzdálené hráče na mobilu.
- **Animace:** synchronizují se parametry (rychlost, stav), ne jednotlivé snímky.
- **Interakce:** klient pošle záměr (`RequestInteract(objectId)`), server ověří (vzdálenost, stav objektu, oprávnění) a provede.

### 4.2 Svět
- Velký svět: každý `NetworkObject` je **viditelný jen klientům v jeho okolí** (zájmová oblast podle buněk – síťová viditelnost objektů). Šetří pásmo i výkon mobilů.
- Buňky světa se načítají na serveru tam, kde jsou hráči; klientům posílá server seznam aktivních buněk.
- **NPC:** úroveň A a B synchronizovány (pozice, stav, animace); úroveň C deterministicky generovaná z rozvrhu (server posílá jen semínko a rozvrh, klient dopočítá) – velká úspora pásma.
- **Zvířata:** volně žijící velká zvířata synchronizovaná; ptáci, ryby a drobné „kosmetické“ zvířectvo jen lokálně.
- **Čas a počasí:** server posílá stav každých několik sekund, klienti interpolují.

### 4.3 Rozpočet pásma (orientační, ověří se testy)
- Cíl: **< 64 kbit/s na klienta** při 10 hráčích v jedné oblasti, server < 1 Mbit/s odchozí.

## 5. Vlastnictví postupu

| Druh stavu | Vlastník | Kde se ukládá | Co se stane při odpojení |
|---|---|---|---|
| **Osobní postup hráče** (postava, inventář, Know-how, vztahy, osobní deník, osobní reputace) | hráč | backend (online) / lokálně (sólo) | uloží se okamžitě při odpojení |
| **Postup skupiny** (sdílené úkoly, sklad úkrytu, značky) | svět serveru | uložení světa | zůstane; hráč po návratu pokračuje |
| **Stav sdíleného světa** (příznaky, oblasti, NPC, infrastruktura) | svět serveru (hostitel/vlastník) | uložení světa | beze změny |
| **Příběhové události** (K1–K5, kapitola) | svět serveru | uložení světa | rozhodnutí platí; odpojený hráč dostane po návratu shrnutí v deníku |

Pravidla:
1. Hráč na cizím serveru si **odnáší** osobní postup (Know-how, vybavení, vztahy), ale **ne** stav světa.
2. **Ochrana proti „přenášení“ předmětů:** příběhové předměty patří světu, ne hráči. Výměnné zásoby se přenášejí (jsou to věci, ne postup).
3. Hráč, který odejde uprostřed mise, ji neruší: mise pokračuje se zbylými hráči; pokud vyžadovala minimální počet hráčů, přepne se na variantu pro menší skupinu nebo se pozastaví v bezpečném bodě.

## 6. Připojení, odpojení, výpadky

- **Připojení uprostřed hry:** hráč se objeví v nejbližším úkrytu skupiny / u vedoucího skupiny.
- **Opětovné připojení:** 5 minut se drží místo a postava zůstane ve světě (v bezpečném stavu – „sedí/odpočívá“). Po návratu pokračuje tam, kde byl.
- **Odejde hostitel (listen server):** server se uloží a ostatní dostanou nabídku: *ukončit* nebo *pokračovat na dedikovaném serveru*, pokud je svět nahraný na backendu. Migrace hostitele za běhu (host migration) **není v rozsahu** – je složitá a náchylná k chybám; zapíše se jako budoucí možnost.
- **Pád dedikovaného serveru:** automatické ukládání každých 5 min + při každé klíčové volbě → ztráta max. 5 min postupu světa; osobní postup se ukládá průběžně na backend.

## 7. Skupiny a hlasování

- Skupina = seznam hráčů + vedoucí; data drží server.
- Hlasování (GDD 8.4) běží na serveru: `StartVote(choiceId)`, hlasy jako RPC, výsledek se zapíše do příznaků světa a uloží okamžitě.
- Přerušení hlasování (odpojení většiny) → hlasování se zruší a volbu lze spustit znovu.

## 8. PvP – technická pravidla

- Na serveru výchozí `pvpEnabled = false`. Poškození mezi hráči se odfiltruje na serveru (ne na klientovi).
- PvP zóny = objemy ve světě s příznakem; vstup vyžaduje potvrzení hráče (server si drží `pvpConsent` per hráč a zóna).
- Duel = dočasný vztah dvou hráčů s oboustranným souhlasem.
- Během mise a hlasování je PvP vynuceně vypnuté.

## 9. Anti-cheat a ověřování

- Server nevěří klientovi: kontrola rychlosti pohybu, vzdálenosti interakcí, cooldownů, inventáře (vlastnictví předmětů), stavů úkolů.
- Online postava se upravuje jen na serveru/backendu. Klient ji nemůže nahrát.
- Logování podezřelých akcí do auditu (09).
- Hostovaný svět: hostitel je zároveň server, takže může podvádět ve **svém** světě. Proto se **osobní postup z hostovaných světů** ověřuje pravidly (limity na získané předměty a Know-how za čas) a **neovlivňuje** dedikované servery jinak než přes ověřené hodnoty. Toto je kompromis, který se otevřeně přiznává.
- Žádný kernel-level anti-cheat (mimo rozsah, nevhodné pro kooperativní hru).

## 10. Hlasová komunikace

- Vivox kanály: **blízkost** (3D, dosah ~30 m), **skupina** (rádio – ve hře ovlivněné polem u Pylonů: šum, výpadky; přístupnostní volba to vypne).
- Hlasitost hlasového chatu má samostatný posuvník (UI/UX).
- Ztlumení a nahlášení hráče; rodičovská kontrola podle platforem.

## 11. Testování sítě (detail v 12)

- Lokální test více klientů v editoru (Multiplayer Play Mode – kompatibilita s 6.7 se ověří) + samostatné buildy.
- Simulace latence a ztráty paketů (nástroje Unity Transport / síťový simulátor).
- Zátěžový test: 10 hráčů (z toho až 9 botů ovládaných skriptem) v nejnáročnější oblasti.

## 12. Fáze zavádění

| Fáze | Co |
|---|---|
| 2–3 | Kód psaný server-autoritativně, běží jen sólo (lokální host). |
| 4 | Listen server + Relay + Lobby, 2–4 hráči, pak 10. Dedikovaný server build. Hlas. |
| 5–7 | Streamování světa po síti, NPC a zvířata, hlasování. |
| 8 | Multiplatformní připojení (PC + Android nejdřív). |
| 9 | Zátěžové testy, optimalizace pásma. |

# 00 – Rejstřík dokumentace a záznam rozhodnutí

Jediný zdroj pravdy o projektu PROJECT ECLIPSE: THE LAST HORIZON. Když se dokumenty rozcházejí, platí pořadí: **Story Bible (02) → World Bible (03) → GDD (01) → ostatní**.

## Dokumenty

| # | Dokument | Stav |
|---|---|---|
| 00 | Rejstřík a rozhodnutí (tento soubor) | živý |
| 01 | [Game Design Document](01-Game-Design-Document.md) | návrh v1.0 |
| 02 | [Story Bible](02-Story-Bible.md) | návrh v1.0 – kánon |
| 03 | [World Bible](03-World-Bible.md) | návrh v1.0 – kánon |
| 04 | [Character Bible](04-Character-Bible.md) | návrh v1.0 |
| 05 | [Animal and Wildlife Design](05-Wildlife-Design.md) | návrh v1.0 |
| 06 | [Art Bible](06-Art-Bible.md) | návrh v1.0 |
| 07 | [Technical Design Document](07-Technical-Design-Document.md) | návrh v1.0 |
| 08 | [Multiplayer Architecture](08-Multiplayer-Architecture.md) | návrh v1.0 |
| 09 | [Database Design](09-Database-Design.md) | návrh v1.0 |
| 10 | [UI/UX Design](10-UI-UX-Design.md) | návrh v1.0 |
| 11 | [Development Roadmap](11-Development-Roadmap.md) | návrh v1.0 |
| 12 | [Testing Strategy](12-Testing-Strategy.md) | návrh v1.0 |

Zadání projektu (master prompt v1.0) je výchozí podklad; tyto dokumenty ho rozpracovávají.

## Záznam rozhodnutí

| ID | Datum | Rozhodnutí | Důvod | Kdo |
|---|---|---|---|---|
| R-001 | 2026-12-19 | **Engine Unity 6.7 LTS místo Unreal Engine 5** (odchylka od §25 zadání). | Agent umí Unity přímo ovládat a testovat (pravidlo 8 zadání); 16 GB RAM vývojového PC; jeden projekt pro PC, konzole i mobily. | vedoucí projektu |
| R-002 | 2026-12-19 | **URP** jako render pipeline. | Jediná pipeline Unity pro mobily i PC/konzole z jednoho obsahu. | agent (dle TDD) |
| R-003 | 2026-12-19 | Netcode for GameObjects + UGS (Authentication, Lobby, Relay, Vivox) + vlastní backend ASP.NET Core + PostgreSQL. | Viz TDD kap. 1, Multiplayer kap. 3. | agent |
| R-004 | 2026-12-19 | Listen server i dedikovaný server; bez migrace hostitele za běhu. | Jednoduchost a spolehlivost; trvalé světy přes dedikovaný server. | agent |
| R-005 | 2026-12-19 | Kánon: pravda o Heliosu („Suverénní ticho“, test HORIZON, Horizon Station), konce A–D. | Story Bible. | agent |
| R-006 | 2026-12-19 | Kánon: Father Marek Doyle vede Civilian Network; věky a osobní detaily postav podle Character Bible. | Character Bible. | agent |
| R-007 | 2026-12-19 | Cílová velikost herního světa 8 × 8 km, buňky 256 m, floating origin. | TDD kap. 4. | agent |
| R-008 | 2026-12-19 | Lidské postavy z MPFB2 (MakeHuman pro Blender); cíl „realistický, ne fotorealistický“. | Bez MetaHumanů v Unity; licence CC0 (ověřit u každého assetu). | agent |
| R-009 | 2026-12-19 | Kamera hráče v prototypu je vlastní rig (1./3. osoba, kolize), ne Cinemachine. Cinemachine zůstává pro filmové sekvence. | Plná kontrola nad přechodem pohledů, jednoduché testy; přehodnotí se ve fázi 3. | agent |
| R-010 | 2026-12-19 | Blok-out se staví editorovým skriptem (deterministicky), ne ručně. | Opakovatelnost, rychlé úpravy rozvržení. | agent |
| R-011 | 2026-12-19 | Dialogy a úkoly jsou vlastní systém nad příznaky světa, data v JSON (CZ/EN v datech). Uzavírá otázku T1 z TDD (Yarn Spinner / Ink se nepoužije). | Žádná závislost navíc, plně testovatelné v EditMode, jednoduchá serverová autorita ve fázi 4. Texty se ve fázi 7 přesunou do Unity Localization (klíč = id uzlu). | agent |
| R-012 | 2026-12-19 | Úkryt pod nemocnicí St. Aurel je ve vertical slice samostatná místnost spojená s Harbor Lane „servisním tunelem“ (přechod). | University Hill se postaví až s regionem Velmont (fáze 6); přechod zachová příběh bez stavby další čtvrti. | agent |
| R-013 | 2026-12-19 | Herní UI v UI Toolkit (PanelRenderer + TSS téma); IMGUI výzva z fáze 2 je ze scény odstraněna. | Jeden UI framework pro runtime; škálování pro PC/konzole/mobil. | agent |
| R-014 | 2026-12-19 | Multiplayer: NGO 3.3.1, listen server (hostitel + 9), server-autoritativní příběh/objekty/inventáře, owner-autoritativní pohyb; sólo hra = hostitel bez hostů. Podrobnosti v NETWORKING.md. | Důvěryhodná kooperace do 10 hráčů bez potřeby predikce; existující GameObject obsah. | agent |
| R-015 | 2026-12-22 | Cílem grafiky je **fotorealismus** (dřív „realistický, ne fotorealistický“): skenované materiály a volné skenované modely s licencí CC0, okna a výlohy jako geometrie, ne malované textury. | Přání autora. Zdroje v [Zdroje-a-licence.md](Zdroje-a-licence.md). Postavy viz R-017. | vedoucí projektu |
| R-016 | 2026-12-22 | Technický název produktu je „PROJECT ECLIPSE - THE LAST HORIZON“ (bez dvojtečky). | Windows dvojtečku v názvu složky nepovolí. Ve hře a dokumentech zůstává název s dvojtečkou. | vedoucí projektu |
| R-017 | 2026-12-22 | Postavy vycházejí z knihovny **Microsoft Rocketbox** (licence MIT) místo MPFB2; nahrazuje R-008. Cílem je fotorealismus (R-015). | Přání autora použít hotové volné modely. Textury jsou z fotografií, kostra a animace jsou součástí knihovny. Vlastní jsou textura kůže, oči, chloupky, vlasy s fyzikou a batoh. | vedoucí projektu |

## Konvence stavu funkcí
Podle zadání (§34) a Testing Strategy: **návrh → prototyp → implementovaná → otestovaná → dokončená**. Nic se neoznačí jako hotové bez testu.

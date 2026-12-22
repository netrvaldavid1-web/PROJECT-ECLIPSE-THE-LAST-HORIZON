# 11 – Development Roadmap

**Stav dokumentu:** Návrh v1.0
Fáze odpovídají §33 zadání. Po každé fázi vzniká povinný report (šablona v `12-Testing-Strategy.md`) v `docs/reports/`.

Termíny nejsou uvedené v kalendářních datech: projekt dělá jeden člověk s AI agentem a tempo určuje dostupný čas. Místo dat má každá fáze **výstupní podmínky**. Další fáze začne, až report předchozí řekne „lze bezpečně pokračovat“.

---

## Fáze 1 – Příprava ✅ (tento milník)
**Výstup:** 12 dokumentů v `docs/`, struktura projektu, Git.
**Hotovo, když:** dokumenty existují, jsou vzájemně konzistentní, jsou v repozitáři.

## Fáze 2 – První prototyp (Harbor Lane)
**Cíl:** malá funkční část Velmontu, ve které se dá chodit a něco dělat.
1. Struktura složek a Assembly Definitions podle TDD.
2. `GameBootstrap` + sólo režim přes lokální host (příprava na síť).
3. Hráčská postava: pohyb, sprint, skrčení, 1./3. osoba (Cinemachine), Input System (klávesnice, gamepad).
4. Interakční systém (dveře, předměty, prohledávání).
5. Blok-out čtvrti Harbor Lane (~300 × 300 m): terén, ulice, budovy (nejdřív jednoduché tvary, pak modely z Blenderu a textury z Poly Havenu).
6. Obloha s prstencem zatmění, denní cyklus, základní počasí (déšť).
7. 3 NPC s jednoduchým rozvrhem (placeholder modely).
8. Benchmark scéna a první měření výkonu.
**Hotovo, když:** projde EditMode/PlayMode testy pohybu a interakce, hra běží 60 FPS na vývojovém PC v blok-outu, existuje report fáze 2.

## Fáze 3 – První příběhová mise
1. Systém příznaků světa, úkolů a dialogů (rozhodnutí T1).
2. Deník a tablet (UI Toolkit), archiv dokumentů.
3. Mise 1–3 kapitoly 1 (úkryt pod nemocnicí, lékárna, kurýrův tablet) + mini K1.
4. Lehký survival (voda, jídlo, únava).
5. Ukládání a načítání (verzované).
6. Lena a Mara: první modely (Rocketbox, R-017), prototypové hlasy CZ/EN.
7. Lokalizace CZ/EN.
**Hotovo, když:** mise jdou dohrát od začátku do konce bez chyb S1/S2, uložení přežije restart, volba K1 se propíše do příznaků a ovlivní reakci postavy.

## Fáze 4 – Kooperace
1. Netcode for GameObjects, listen server přes Relay, Lobby.
2. Synchronizace hráčů, interakcí, úkolů a inventáře.
3. Skupiny a hlasování (první verze na K1).
4. Dedikovaný server build.
5. Hlas (Vivox).
6. Kooperativní mise „Rozhlas“ (kap. 1, mise 4).
7. Test 2 → 4 → 10 hráčů (s boty).
**Hotovo, když:** 10 klientů na jednom serveru po dobu 30 min bez rozpadu synchronizace, odpojení/připojení neztratí postup, report fáze 4.

## Fáze 5 – Svět
Postupné rozšiřování: celý Velmont → Northridge → Greyhaven → Solara → Forgotten Zone. Streamování buněk, floating origin, interiéry, HLOD.
**Hotovo, když:** lze přejet celý svět bez obrazovky načítání a bez propadů pod cílové FPS (měřeno benchmarkem).

## Fáze 6 – Živý svět
NPC (úrovně A/B/C), zvířata, počasí podle oblastí, sezóna, doprava a vozidla, frakce a reputace, dynamické události.

## Fáze 7 – Kompletní příběh
Kapitoly 1–6, vedlejší linky, K1–K5, konce A–D, epilogy. Testy matice voleb.

## Fáze 8 – Multiplatformní verze
PC → Android → (iOS, konzole po splnění podmínek platforem). Úrovně kvality, dotykové ovládání, výkon a teplota mobilů.

## Fáze 9 – Optimalizace
Výkon, paměť, pásmo, načítání, velikost instalace.

## Fáze 10 – Finální testování
Kompletní průchody, zátěžové a kompatibilní testy, kontrola §35 zadání.

---

## Rizika

| Riziko | Dopad | Opatření |
|---|---|---|
| Rozsah (AAA vize vs. malý tým) | vysoký | vertical slice nejdřív; každá fáze má výstupní podmínky; kvalita před množstvím |
| Realistické lidské postavy bez MetaHumanů | střední | Rocketbox + vlastní kůže, oči a vlasy (R-017); cíl fotorealismus |
| Výkon mobilů s realistickou grafikou | vysoký | úrovně kvality od začátku, testy na Androidu už ve fázi 2–3 (technický test) |
| Konzole a iOS vyžadují programy platforem | vysoký | navrhovat platformně nezávisle; podat žádosti před fází 8 |
| Paměť vývojového PC (16 GB) | střední | buňky světa, editor jen s potřebnými scénami, zvážit upgrade RAM |
| Licence assetů | střední | jen CC0 / ověřené licence, evidence v `ThirdParty/LICENSES.md` |
| Kredity ElevenLabs (bezplatný plán) | nízký | prototypové hlasy jen pro klíčové repliky; před placeným generováním uvést cenu |

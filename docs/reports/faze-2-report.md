# Report – Fáze 2: První prototyp (Harbor Lane)

**Datum:** 2026-12-19
**Stav fáze:** prototyp. Hratelný blok-out; grafika i postavy jsou zástupné.

![Start](img/faze2_01_start.png)
![Přehled čtvrti](img/faze2_02_prehled.png)
![Západ slunce s prstencem zatmění](img/faze2_03_zapad.png)

## 1. Co bylo dokončeno
- **Struktura projektu:** `Assets/_Project`. Assembly Definitions: Core, Gameplay, World, AI, Editor a tři testovací.
- **Hráčská postava:** chůze, klus, sprint a skrčení. Rychlosti odpovídají reálným lidským hodnotám. Dál gravitace a ovládání klávesnicí/myší i gamepadem (Input System).
- **Kamera 1. a 3. osoby:** plynulé přepínání klávesou V. Kamera ve 3. osobě se nezasekne ve zdi.
- **Interakce:**
  - výběr cíle podle pohledu a vzdálenosti, s kontrolou viditelnosti
  - dveře, včetně zamčených, které otevře klíč
  - sbírání předmětů
  - prohledávání kontejnerů
  - inventář s nosností v kg
  - prototypová výzva na obrazovce
- **Svět (zčásti delegováno levnějšímu modelu, výsledky zkontrolovány):**
  - herní čas a denní cyklus
  - procedurální obloha s prstencem zatmění a hvězdami
  - počasí (jasno/zataženo/déšť/bouře) s plynulými přechody
  - déšť
- **Blok-out Harbor Lane (~300 × 240 m), staví ho editorový skript (menu *Eclipse → Build Harbor Lane*):**
  - 205 budov s fasádami
  - ulice, nábřeží, mola, lodě, kontejnery, jeřáby, auta a nesvítící lampy (blackout)
  - startovní dílna Okaforových: zamčené dveře, klíč v bedně u skladiště, voda v okolí
- **NPC:** 3 obyvatelé s denním režimem, kteří chodí po NavMesh.

## 2. Co skutečně funguje
Hru jde spustit v editoru, chodit po čtvrti, přepínat kameru, najít klíč, odemknout dílnu a prohledat ji. NPC se přesouvají podle hodiny. Ověřeno v Play Mode, viz screenshoty a body 3 a 8.

## 3. Co bylo otestováno
- **EditMode – 34/34 prošlo:**
  - herní čas
  - matematika pohybu
  - výběr cíle interakce
  - inventář
  - rozvrh NPC
  - slunce a počasí (12 testů modulu World)
- **PlayMode – 4/4 prošlo:**
  - rychlost pohybu
  - sprint je rychlejší než klus
  - gravitace a dopad na zem
  - zamčené dveře se otevřou až s klíčem
- **Ruční kontrola v Play Mode:**
  - NPC jsou na NavMesh a mění cíle podle rozvrhu (Irena v 15:30 jde k dílně, Felix k nábřeží)
  - prstenec zatmění je vidět při západu
- **Konzole:** 0 chyb, 0 varování.

## 4. Nalezené chyby
- Dílna kolidovala s ulicí (špatný blok), proto se přesunula.
- Pomocná kamera pro screenshoty nefungovala s operátorem `??` na objektech Unity.
- Varování o zastaralých API v Unity 6.7 (okluzní flagy, `FindObjectsSortMode`).

## 5. Opravené chyby
Všechny tři výše.

## 6. Co není dokončeno
- Modely z Blenderu, textury z Poly Havenu a skutečné modely postav (MPFB2). Vše je zatím blok-out.
- HUD v UI Toolkit (teď prototyp přes IMGUI) a lokalizace.
- Animace postav a NPC: zatím kapsle.
- Měření výkonu v **buildu**: zatím jen v editoru.
- Úkryt pod nemocnicí z roadmapy patří do University Hill a přesouvá se do fáze 3.

## 7. Technické problémy
- **Příliš mnoho draw callů (~1 720) v celkovém pohledu.** Každý kvádr je samostatný objekt. Řešení se ověří ve fázi 3 nebo 5: slučování meshů po blocích, GPU Resident Drawer a modulární kit s instancingem.
- Kamera hráče je vlastní řešení místo Cinemachine (rozhodnutí R-009).

## 8. Výkon (editor, Game view 1101×506, vývojové PC)
~330–360 FPS (2,8–3,0 ms/snímek), 34 SetPass, ~28 tis. trojúhelníků, ~1 720 draw callů. **Nejde o měření buildu ani cílového rozlišení.**

## 9. Co dál (fáze 3)
1. Systém příznaků světa, úkolů a dialogů.
2. Deník a kurýrní tablet v UI Toolkit.
3. Mise 1–3 kapitoly 1.
4. Lehký survival.
5. Ukládání.
6. První modely z Blenderu (fasády, Lena, Mara) a prototypové hlasy.
7. Slučování meshů blok-outu.

## 10. Lze bezpečně pokračovat?
**Ano.** Jádro je otestované a architektura je připravená na server-autoritativní multiplayer.

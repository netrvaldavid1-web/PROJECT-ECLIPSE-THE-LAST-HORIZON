# Report – Fáze 5a: Svět (buňky, streamování, pestřejší zástavba)

Fáze 5 podle plánu postupně rozšiřuje Velmont. Tohle je první část (5a): základ streamování světa a první kus nové čtvrti. Celá fáze 5 hotová **není**.

| Snímek | Co ukazuje |
|---|---|
| ![](img/faze5_01_domy.png) | Harbor Lane s novými styly domů. Snímek je z editoru, kamera stojí ve výložníku jeřábu. |
| ![](img/faze5_02_ulice.png) | Ulice ve výšce očí: okenice, balkony, výloha s markýzou, „moderní“ dům. |
| ![](img/faze5_03_old_quarter.png) | Hra po teleportu do Old Quarter: kamenné fasády, lampy, buňky načtené streamováním. |
| ![](img/faze5_04_katedrala.png) | Náměstí s katedrálou sv. Aurela (zatím jen hrubé tvary), kašnou a lavičkami. |

## 1. Co bylo dokončeno
| Funkce | Stav |
|---|---|
| Pestřejší domy v Harbor Lane: 4 styly (měšťanský dům, sklad, činžák, moderní), 5 vzorů fasád, sedlové a ustoupené střechy, štíty skladů s kladkou, římsy, balkony, výlohy s markýzami, komíny a úzké „kanálové“ domy. Styl je inspirovaný Speicherstadtem, Amsterdamem a Dublin Docklands, čtvrť zůstává fiktivní. | implementovaná (ověřeno vizuálně) |
| Mřížka buněk světa 256 × 256 m (`WorldGrid`, `CellCoord`), plán načítání a uvolňování s hysterezí | otestovaná (20 testů) |
| `CellStreamer`: aditivní asynchronní načítání scén `Cell_X_Z` kolem cílů, uvolňování vzdálených buněk, vždy jen jedna operace najednou | otestovaná (ručně v Play módu) |
| Síť: server streamuje okolí všech hráčů, klient jen své. Buňky neobsahují síťové objekty. | implementovaná (ve dvou procesech netestováno) |
| Zóny „uvnitř“ (`IndoorVolume`): v úkrytu pod nemocnicí už neprší | otestovaná (4 testy) |
| 4 nové buňky: severní okraj Harbor Lane (`Cell_-1_0`, `Cell_0_0`) a začátek Old Quarter (`Cell_-1_1`, `Cell_0_1`) s dlážděnými ulicemi, lampami, náměstím, kašnou a katedrálou sv. Aurela | prototyp |
| Builder buněk (menu *Eclipse → Build World Cells*) – deterministický, scény se přidávají na konec Build Settings | implementovaná |

## 2. Co skutečně funguje
- Při startu v úkrytu (buňka −1,−1) se automaticky načtou sousední buňky −1,0 a 0,0.
- Po přesunu hráče na náměstí se dočtou buňky Old Quarter, takže jsou načtené všechny 4.
- Když se poloměr za běhu sníží na 0, vzdálené buňky se uvolní a zůstane jen buňka s hráčem.
- Harbor Lane má 207 domů a nové buňky dalších 505. Všechno se při stavbě slučuje do meshů (Harbor Lane 506 sloučených objektů).

## 3. Co bylo otestováno
- EditMode 132/132 (nově `WorldGridTests` 20 a `IndoorVolumeTests` 4), PlayMode 12/12.
- Audit NGO: 0 problémů. Konzole: 0 chyb, 0 varování.
- Ručně v Play módu: načtení buněk, teleport do Old Quarter, uvolnění buněk při poloměru 0.

## 4. Nalezené chyby
- Při teleportu hráč propadl pod mapu, protože se cílová buňka ještě nenačetla. Při chůzi se to nestane, sousední buňky se načítají předem.
- Navržený kód od GPT a Groku měl chyby: nezkompiloval by se, střechy byly otočené dovnitř, všechny markýzy měly stejnou barvu, lampy se stavěly mimo vlastní buňku, sdílené materiály by se přebarvily a náměstí by v sousední buňce zastavěly domy.
- `IndoorVolume` se v EditMode nezaregistroval (`OnEnable` se nevolal).

## 5. Opravené chyby
- Všechny chyby v navrženém kódu z bodu 4 jsou opravené ještě před zapojením.
- `IndoorVolume` má nově `[ExecuteAlways]`.
- Zábradlí balkonů byla tenká plovoucí tyč, teď je to plné čelo.
- Mřížka buněk hlásila varování kvůli statickým bufferům (UAL0010/13), opraveno.
- Propad při teleportu **opravený není**, viz bod 6.

## 6. Co není dokončeno
- Teleport a rychlé přesuny musí počkat na načtení cílové buňky (pojistka chybí).
- Buňky nemají NavMesh, takže NPC do nich zatím nevejdou.
- Floating origin, HLOD/impostory vzdálených částí a interiéry jako samostatné scény zatím nejsou.
- Old Quarter je jen začátek (asi 300 × 220 m). Zbytek Velmontu a další oblasti (Northridge, Greyhaven, Solara, Forgotten Zone) chybí.
- Katedrála, domy i lampy jsou pořád blok-out z primitiv, ne modely z Blenderu.
- Streamování ve dvou procesech (host + klient) zatím nebylo vyzkoušené.
- Výkonnostní benchmark přejezdu světa, který je podmínkou dokončení fáze 5, chybí.

## 7. Technické problémy a rizika
- Harbor Lane je pořád jedna velká scéna, která se nestreamuje. Pro velký svět ji bude potřeba rozdělit do buněk.
- Builder buněk sdílí materiály s Harbor Lane. Pomocná funkce `Mat()` zapisuje barvu do assetu, takže hodnoty musí v obou builderech sedět.

## 8. Výkon
Zatím neměřeno. Slučování meshů drží počet rendererů nízko, ale profilování je potřeba udělat po dalších buňkách.

## 9. Co dál
1. Pojistka pro teleport a respawn (čekat na načtení buňky).
2. NavMesh po buňkách a jejich propojení.
3. Test streamování ve dvou procesech (MPPM).
4. Další čtvrti Velmontu: University Hill (nemocnice) a Meridian Heights.
5. Floating origin a benchmark přejezdu světa.

## 10. Lze bezpečně pokračovat?
Ano. Základ streamování je otestovaný a dosavadní obsah (kapitola 1, multiplayer) funguje beze změn, všechny testy prochází.

*Pomoc jiných modelů přes OmniRoute: mřížku buněk, styly domů a builder buněk navrhl GPT (Codex), Grok úkol se styly nestihl v časovém limitu. Revizi, opravy, zapojení a ověření dělal Claude.*

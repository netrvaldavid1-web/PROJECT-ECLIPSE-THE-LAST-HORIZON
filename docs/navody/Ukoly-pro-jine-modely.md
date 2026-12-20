# Úkoly, které můžeš udělat sám přes jiné modely

Tyto úkoly můžeš zadat jiným nástrojům (Meshy, Tripo, Rodin, ChatGPT, Midjourney, Flux, Suno, ElevenLabs, Codex…). Výsledky mi pak pošli. Já je zkontroluji, naimportuji do Unity, zapojím a ověřím.

Zadání (prompty) jsou **anglicky**, protože jim modely rozumí nejlépe. Vysvětlivky jsou česky.

---

## 0. Společná pravidla (platí pro všechno)

1. **Licence:** jen vlastní generace, nebo CC0 / CC-BY (u CC-BY napiš autora). Nic ze hry nebo filmu, žádné „ve stylu konkrétní hry“.
2. **Žádné skutečné značky ani lidé:** auta bez log a bez skutečných modelů (žádné Škoda, VW, BMW…). Pokud jsou loga, tak jen fiktivní: Kestrel, Vellman, Auric, Northline Trucks. Žádné hlasy ani obličeje skutečných lidí.
3. **Svět:** realistický, civilní, moderní severoevropský přístavní kontinent **Aurelia**, rok 2034, **rok po** „Eclipse“. Elektrická síť je mrtvá, věci jsou zaprášené a opuštěné, **ne rozbité ani postapo pustina**. Žádné přehnané barevné filtry.
4. **Kam to dát:** do složky `D:\Claude\Unity\Eclipse_Inbox\<kategorie>\` (např. `3D_vozidla`). Ke každé dávce přidej krátký `info.txt`:
   ```
   Nástroj/model: Meshy 6 (text-to-3D)
   Licence: vlastní generace / CC0 / CC-BY (autor: …)
   Prompt: …
   Poznámka: …
   ```
5. Pak mi napiš „poslal jsem X do Inboxu“. Nic dalšího dělat nemusíš: měřítko, materiály, kolize a LOD udělám já.
6. **Nic placeného pro hráče:** žádné mikrotransakce, prémiové skiny ani obchod. Jde jen o obsah hry.

---

## 1. 3D modely ⭐ (nejvíc pomůže)

### 1.1 Technické požadavky (pro všechny 3D modely)

| Co | Požadavek |
|---|---|
| Formát | **GLB** (nejlepší) nebo **FBX** s texturami vedle. Případně OBJ + textury. |
| Měřítko | 1 jednotka = 1 metr. Když to nástroj neumí, napiš do `info.txt` skutečnou velikost (např. „auto 4,3 m dlouhé“). |
| Orientace | Y nahoru, přední strana ve směru +Z (u aut předek, u postav obličej). Když to nejde nastavit, nevadí, otočím to já. |
| Počet trojúhelníků | Auto 15–40 tis., motorka 8–20 tis., malý předmět 0,5–5 tis., postava 20–40 tis., strom 5–15 tis. Když nástroj nabízí „low poly / game ready / remesh“, zapni to. |
| Textury | PBR: Base Color, Normal, Roughness (případně Metallic, AO). Rozlišení 2048 (malé předměty 1024). |
| Pivot | U aut a předmětů ideálně dole uprostřed. Není nutné. |
| Stav | Zaprášené, opotřebené, ale celé. Rez jen místy. |

**Tip:** v Meshy / Tripo zapni „PBR textures“ a „quad/game-ready remesh“. Pokud nástroj umí „text-to-3D + image-to-3D“, nejdřív si vygeneruj obrázek (viz kap. 2) a z něj pak model. Výsledek bývá lepší.

### 1.2 Vozidla (nejvyšší priorita, nahradí krabicová auta)

Podle kánonu jezdí po Eclipse **starší auta (1970–2005) a motorky**, moderní auta s elektronikou z části nejezdí. Na ulicích chci mix obojího.

Šablona promptu (dosaď konkrétní typ):
```
Realistic game-ready 3D model of a [TYPE], fictional brand, no logos, no real car model,
North-European city car, year [ERA], slightly dusty and weathered, faded paint, small rust spots
on wheel arches, all windows intact, neutral studio lighting, PBR textures, clean topology,
separate wheels if possible, real-world scale.
```

| # | TYPE | ERA | Poznámka |
|---|---|---|---|
| 1 | compact 4-door sedan | 1985–1995 | jezdí; nejčastější |
| 2 | small 3-door hatchback | 1990–2000 | jezdí |
| 3 | estate / station wagon | 1995–2005 | jezdí |
| 4 | boxy panel delivery van | 1985–2000 | jezdí |
| 5 | modern electric crossover SUV | 2030–2034 | stojí, mrtvý displej |
| 6 | modern compact electric hatchback | 2030–2034 | stojí |
| 7 | city taxi sedan with roof sign (fictional taxi company) | 2025–2034 | stojí |
| 8 | light pickup truck | 1990–2005 | jezdí, kanystry na korbě |
| 9 | box truck / small lorry, Northline Trucks | 1995–2010 | odstavený |
| 10 | city bus (single deck) | 2020–2034 | odstavený, prázdný |
| 11 | police patrol car (fictional "Aurelia Police" livery, no real force) | 2028–2034 | odstavený |
| 12 | ambulance van (fictional livery) | 2028–2034 | odstavený |

**Motorky** (stejná šablona, místo „car“ dej „motorcycle“):

| # | TYPE | ERA |
|---|---|---|
| 13 | classic naked commuter motorcycle 250cc | 1980–1995 |
| 14 | small urban scooter | 1995–2010 |
| 15 | dual-sport / enduro motorcycle | 1995–2005 |
| 16 | heavy touring motorcycle with panniers | 2000–2010 |
| 17 | bicycle (city bike) and cargo bike | 2020s |

**Varianta „vrak“** (volitelně, 2–3 kusy): přidej do promptu `abandoned for one year, flat tyres, broken side window, door slightly open, leaves on roof`.

### 1.3 Mobiliář ulic a předměty

Šablona:
```
Realistic game-ready 3D prop: [OBJECT], contemporary North-European city, slightly dusty and
weathered, PBR textures, real-world scale, clean low-poly-friendly topology.
```
- street lamp (modern LED, dead) + old cast-iron lamp for the old town
- traffic light pole with dead lights, pedestrian crossing button
- bus shelter with glass and an empty ad panel
- park bench (wood + cast iron), metal bench (modern)
- waste bin (city street), large wheelie bin 1100 l, recycling bins (glass/paper)
- bollards (steel, concrete), bike rack with one abandoned bike
- fire hydrant, post box (fictional "Aurelia Post"), newspaper stand
- wooden pallet, cardboard boxes, plastic crate, fuel jerry can, gas cylinder
- portable petrol generator (important for gameplay), extension reel, car battery
- harbour props: mooring bollard, rope coil, fishing crates, buoy, small rowing boat, shipping container (20 ft, fictional company)
- barricade: concrete jersey barrier, metal crowd barrier, sandbags

### 1.4 Příroda
- deciduous street tree (linden / plane tree) in autumn, 3 variants
- conifer (spruce) for Northridge
- bushes / hedges, tall grass clumps, weeds growing in pavement cracks
- fallen leaves pile, branches

> Stromy z generátorů bývají těžké. Pokud budou mít přes 30 tisíc trojúhelníků, nevadí, zjednoduším je.

### 1.5 Postavy (NPC)
Realistické, civilní, oblečení na podzim (říjen–listopad). Prompt:
```
Realistic game-ready 3D character, full body, A-pose, [DESCRIPTION], civilian autumn clothes,
slightly worn and dirty after weeks without electricity, no weapons, neutral expression,
PBR textures, 20-40k triangles, real-world height.
```
DESCRIPTION, jedna postava na model:
- `dock worker, man, about 50, broad, wool beanie, work jacket` (Tomas)
- `woman, about 40, neighbour, long coat, scarf, shoulder bag` (Irena)
- `boy about 12, hoodie, backpack, sneakers` (Felix)
- 4–6 obecných obyvatel různého věku a etnik (Aurelia je multikulturní)

> Pokud nástroj umí **auto-rig** (Meshy, Tripo, Mixamo), zapni ho. Rozpohybuji je pak sám.

### 1.6 Významné budovy (volitelně, dražší)
Pouze jako **reference / hero model**, ne celá čtvrť:
- `neoclassical university main building facade with portico and dome` (University Hill)
- `1970s brutalist seaside hotel with pastel awnings` (Solara)
- `red-brick harbour warehouse with hoist beam, Hamburg Speicherstadt style` (Harbor Lane)
- `tall glass office tower with setbacks and spire, 2030s` (Calder Tower, Meridian Heights)

---

## 2. Obrázky: textury a koncepty

### 2.1 Bezešvé textury (pokud chceš lepší než procedurální)
Do Midjourney / Flux / ChatGPT image. Výstup **2048×2048 PNG, bezešvý (tileable), pohled kolmo shora, rovnoměrné světlo, žádné stíny**. Normal mapu dopočítám sám.
```
Seamless tileable PBR albedo texture, [MATERIAL], top-down orthographic view, flat even lighting,
no shadows, no perspective, photorealistic, 2048x2048
```
MATERIAL: `old red clay brick wall with lime mortar`, `granite cobblestone street`, `cracked asphalt with patches`, `concrete pavement slabs 60 cm`, `natural slate roof tiles`, `terracotta roof tiles`, `weathered sandstone ashlar wall`, `old plaster wall with stains`, `rusty corrugated metal`, `wet harbour concrete`.

### 2.2 Konceptové obrázky (reference nálady, nejdou do hry)
```
Photorealistic concept photo, [PLACE], North-European city, late October, one year after a total
power blackout, no electric lights anywhere except one warm generator-lit window, quiet, empty,
dusty but intact, overcast cold daylight, a faint dark ring around the sun in the sky,
no colour filter, natural colours, 35mm
```
PLACE: `harbour street with red-brick warehouses and canal`, `old town square with cathedral and cobblestones`, `glass business district with a 180 m tower`, `university campus with autumn trees`, `1970s seaside resort hotels`, `foggy pine forest road in the north`.

### 2.3 Ikony předmětů pro inventář
```
Game inventory icon, [ITEM], realistic rendered object, centered, transparent background,
soft neutral light, 512x512 PNG
```
ITEM: water bottle, canned food, flashlight, batteries, first aid kit, radio, map, fuel can, generator part, key, notebook, rope.

---

## 3. Zvuk a hudba

### 3.1 Ambient (Suno / Udio / ElevenLabs Sound Effects)
Smyčky 60–120 s, bez melodie, bez hlasu:
- `quiet empty harbour at dusk, water lapping, distant gulls, creaking mooring ropes, no traffic, no engines`
- `silent city street after blackout, wind between buildings, a distant dog, a loose sign rattling`
- `old town square at night, light rain on cobblestones, dripping gutters`
- `pine forest in fog, wind in trees, a distant raven`

### 3.2 Zvukové efekty (jednotlivé WAV/MP3)
Petrol generator (start, chod ve smyčce, vypnutí), rozbití skla, otevření dveří auta, zaseknuté dveře, šustění v kontejneru, kroky (dlažba, asfalt, štěrk, dřevo, kov), krátký šum vysílačky, ladění rádia.

### 3.3 Hudba
```
Cinematic ambient score, quiet tension, sparse piano and low strings, melancholic but hopeful,
no drums, slow, 2 minutes, for an exploration game in an abandoned city
```
Vytvoř 3 varianty: průzkum, noc a tichá naděje (bezpečný úkryt).

---

## 4. Texty (ChatGPT / Grok / Gemini)

> **Pozor:** tyhle texty jsou **návrh**. Já je zkontroluji proti kánonu (Story/Character Bible) a případně upravím. Modelu nedávej celé dokumenty; tajemství příběhu je jen v nich.

### 4.1 Krátké poznámky k nalezení ve světě (CZ + EN)
```
Write 12 short handwritten-style notes (40–90 words each) found in a harbour district of a fictional
North-European country called Aurelia, written by ordinary residents during the first 3 days after
a sudden nationwide blackout on 17 October 2034 (phones, internet and grid dead, a dark ring
appeared around the sun). Grounded, human, no zombies, no supernatural explanations, no knowledge
of the cause. Each note: title, author (first name only), date, text. Give each note in Czech and in English.
Output as a markdown table.
```

### 4.2 Rádiové nouzové hlášení (CZ + EN)
```
Write a 45-second emergency radio announcement broadcast on battery-powered radio in the fictional
country Aurelia, 3 days after a total blackout. Official civil-defence tone, calm, practical:
where to get water, stay off roads, help neighbours, generator safety (carbon monoxide), next
broadcast time. Do not explain the cause. Czech version and English version.
```
Hlas pak můžeš vytvořit v ElevenLabs. Hlas vyber z knihovny, žádný klon skutečného člověka. Pošli MP3 i text.

### 4.3 Barky NPC (krátké hlášky, CZ + EN)
```
Write 10 short ambient lines (max 12 words each) for each of these civilians in a harbour district,
one week after a blackout: Tomas (dock worker, 50, practical, dry humour), Irena (neighbour, 40,
organises the water queue, caring but tired), Felix (boy, 12, curious, bored, misses his games).
Lines for situations: greeting, idle, rain, night, player helps them. Czech + English.
```

---

## 5. Kód a kontrola (Codex / jiný agent s přístupem k repu)

Jen **čtení a zpráva**, bez commitů do `main` (abychom si nepřepisovali práci):
```
Repository: PROJECT-ECLIPSE-THE-LAST-HORIZON (Unity 6.7, URP, Netcode for GameObjects).
Do NOT modify files or commit. Review Assets/_Project/Scripts/Runtime for: networking authority
bugs (server vs client), missing null checks, allocations in Update, and anything that would
break with 10 players. Output a markdown report: file:line, problem, suggested fix, severity.
```
Zprávu ulož do `Eclipse_Inbox\review\`. Opravy udělám já.

---

## 6. Co z toho dělat nejdřív

1. **Vozidla 1–8 a motorky 13–15** (kap. 1.2). Hned nahradí krabicová auta.
2. **Generátor, kanystr, bedny, palety a kontejner** (kap. 1.3). Jsou potřeba pro hratelnost.
3. **Postavy Tomas, Irena a Felix** (kap. 1.5).
4. **Ambient přístavu a zvuk generátoru** (kap. 3).
5. Rádiové hlášení a poznámky (kap. 4).

Klidně posílej po částech, třeba jen 2–3 modely. Jakmile něco dorazí, zapracuji to.

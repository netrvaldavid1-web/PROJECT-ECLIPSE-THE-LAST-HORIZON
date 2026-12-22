# Postavy: převod z Microsoft Rocketbox

Zdroj: [microsoft/Microsoft-Rocketbox](https://github.com/microsoft/Microsoft-Rocketbox), licence MIT.
Zdrojové soubory (asi 1,5 GB) v repozitáři nejsou, seznam souborů v jeho repozitáři (cesta, cíl, velikost) je v `urls.txt`. `cast.txt` určuje, z jakého modelu je která postava.

Pracovní složka: `src/<model>/` (FBX a TGA), `src/anim/`, `out/`, `tex/`, `cast.txt`. Pořadí:

1. `texs.py [jména]`: barvy a úpravy oblečení, masky (R kůže, G vlasy, B zastínění, A hladkost), rozbor obličeje (vlasy, vousy, obočí, rty, zornice), vlastní textury očí. Potřebuje `out/<jméno>_masks.json` z kroku 2, poprvé se proto krok 2 spouští dvakrát.
2. `blender -b --factory-startup -P conv.py -- src/<model>/<model>_facial.fbx out <jméno>`: vyhlazení, výrazy, oči, kosti vlasů, chloupky, batoh hráče, úrovně detailu, FBX.
3. `skin.py`: vlastní dlaždicová textura kůže (póry, rýhy, prokrvení). `fabric.py tex`: látka batohu a deka.
4. `view.py`: kontrolní snímky v Blenderu.
5. Zkopírovat `out/*.fbx` do `Art/Characters/Models`, `tex/*` do `Art/Characters/Textures` a v Unity spustit **Eclipse → Characters → Rebuild**.

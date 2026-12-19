# NETWORKING – záznam rozhodnutí (fáze 4)

Doplňuje `08-Multiplayer-Architecture.md`. Před každou změnou síťování ověř, že požadavky níže stále platí.

## 1. Nainstalované verze (citace)
- `ProjectSettings/ProjectVersion.txt`: `m_EditorVersion: 6000.7.1f1`
- `Packages/manifest.json`: `"com.unity.netcode.gameobjects": "3.3.1"`, `"com.unity.multiplayer.playmode": "3.0.0"`
- `Packages/packages-lock.json` (nepřímé závislosti):
  - `com.unity.transport` 6.7.0 (depth 1)
  - `com.unity.netcode` 7.2.0 (depth 1)
  - `com.unity.entities` 6.7.0 (depth 2)
- Automatický bootstrap `com.unity.netcode` je vypnutý: `netcode.config set --field enable_client_server_bootstrap --value DisableAutomaticBootstrap`. Jinak by mohl obsadit port 7979 v každém procesu.

## 2. Stack, topologie a autorita

| Rozhodnutí | Volba | Požadavek, který rozhodl |
|---|---|---|
| Stack | **NGO** (Netcode for GameObjects) | Důvěryhodná příběhová kooperace, max. 10 hráčů (master prompt). Žádný souboj, který by potřeboval predikci nebo kompenzaci latence. Existující GameObject obsah (CharacterController, NavMesh, později Animator). |
| Topologie | **Listen server** (hostitel = jeden z hráčů); dedikovaný server později (08, kap. 3) | Kooperace s přáteli bez nákladů na hosting. Odchod hostitele ukončí relaci (08: bez migrace hostitele). |
| Kapacita | **10 hráčů** (hostitel + 9), vynuceno v connection approval | Master prompt: max. 10 hráčů na server. |
| Svět, příběh, inventáře, interakce | **Server-autoritativní**: klient posílá požadavek (`[Rpc(SendTo.Server)]`), server ověří a provede | Jeden zapisovatel na hodnotu; stav příběhu musí být pro všechny stejný. |
| Pohyb hráče | **Owner-autoritativní** `NetworkTransform` (`AuthorityModes.Owner`) | NGO nemá predikci. Okamžitá odezva vlastního pohybu bez vlastního predikčního kódu. V kooperaci je riziko podvádění přijatelné. PvP zóny (fáze 6) přidají serverovou kontrolu rychlosti. |
| NPC | Server-autoritativní (NavMeshAgent běží jen na serveru, `NetworkTransform` Server) | Jeden zdroj pravdy pro denní režim. |
| Čas a počasí | Server, `NetworkVariable` | Sdílený den/noc. |

Ověřená API v nainstalovaném zdroji (`Library/PackageCache/com.unity.netcode.gameobjects@0387e44dcdf9`):
- `Runtime/Components/NetworkTransform.cs`: `public enum AuthorityModes`, `public AuthorityModes AuthorityMode;`
- `Runtime/Transports/UTP/UnityTransport.cs`: `public void SetConnectionData(string ipv4Address, ushort port, string listenAddress = null)`
- `Documentation~/advanced-topics/message-system/rpc.md`: „`SendTo.Server` – Send to the server, regardless of ownership. Executes locally if invoked on the server.“

## 3. Replikace

| Stav | Zapisuje | Požadavek od klienta | Replikace | Pozdní připojení |
|---|---|---|---|---|
| Pozice a rotace hráče | vlastník | – | NetworkTransform (interpolace) | NGO spawn |
| Jméno a slot hráče | server (při připojení) | – | `NetworkVariable` | NGO spawn |
| Příznaky světa (úkoly, volby) | server | efekty z dialogu (`ApplyEffectsRpc`) | RPC změna klíče a hodnoty; plný snímek novému klientovi | snímek |
| Stav interaktivních objektů (dveře, předměty, kontejnery) | server | `InteractRpc(saveId)` | RPC `(saveId, json)` přes `ISaveable` | snímek všech `ISaveable` |
| Inventář hráče | server | přes interakci a dialog | RPC jen vlastníkovi (json) | při spawnu |
| Hlasování o volbě | server | `VoteRpc(option)` | RPC stav hlasování | probíhající hlasování se pošle |
| Herní čas a počasí | server | – | `NetworkVariable` | NGO |
| UI, zvuk, animace | lokálně | – | nereplikuje se (odvozeno ze stavu) | – |

## 4. Připojení
- **Fáze 4a (teď):** přímé připojení přes IP a port (UnityTransport). Funguje na LAN a v Multiplayer Play Mode. Sólo hra = hostitel bez dalších hráčů, tedy stejná cesta kódu.
- **Fáze 4b:** připojování kódem přes Unity Multiplayer Services (sessions + Relay). Vyžaduje propojení projektu s Unity Cloud (`cloudProjectId`), to musí odsouhlasit uživatel.

## 5. Sonda (brána ověření) – splněno 2026-12-19
Multiplayer Play Mode, scénář `CoopTwo` (hlavní editor = hostitel, virtuální hráč „Player 2“ = klient):
- start relace: hostitel `listening=True host=True clients=2`, klient `listening=True host=False`;
- spawn registrovaného prefabu: `Player_1 slot 1` u obou instancí; `NetWorld` (registrovaný prefab spawnovaný serverem) `IsSpawned=True` u obou;
- čtení `NetworkVariable` (`NetPlayer.Slot`) přes `script eval`: 0 a 1 shodně u obou instancí.
`netcode.gameobjects audit`: 0 chyb, 0 varování.

## 6. Poznámky k implementaci
- Bez správy scén (`EnableSceneManagement = false`) NGO páruje objekty umístěné ve scéně jako prefaby → `NetWorld` je proto prefab spawnovaný hostitelem, ne objekt ve scéně.
- Kamera, UI a ukládání zůstávají ve scéně; `NetBootstrap` je napojí na lokálního hráče po spawnu.
- Klient: `NarrativeDirector.SetRemote()` – úkoly nevyhodnocuje, efekty dialogů a příznaky posílá serveru (`EffectRpc`).
- Interakce s ukládanými objekty (dveře, předměty, kontejnery) jdou přes `Interactor.Router` na server (`InteractRpc`, kontrola vzdálenosti 4 m); dialog, cestování tunelem a dokumenty běží lokálně.
- Ukládá jen hostitel (svět + jeho hráč). Inventáře a potřeby klientů se zatím neukládají.
- **4b – skupinové volby:** uzel dialogu s `groupVote` se ve skupině (víc než 1 klient) nepotvrdí lokálně; `DialogueRunner` sestaví `GroupVoteRequest` (možnosti = volby s efekty) a `GroupVoteHub.Propose` ho pošle serveru (`StartVoteRpc`). Hlas iniciátora se započte hned. Výsledek aplikuje server (efekty vítězné možnosti, `vote.<id>`, deník nesouhlasu).
- **4b – kooperativní mise:** `Party.Count` dodává síťová vrstva (počet připojených klientů). `CoopFuse` drží stav v příznaku světa (`held`/`wedged`); držení je lokální u hráče, který stojí u pojistky, a při odchodu se uvolní. Klíny: `max(0, 3 − hráči)`.

# 09 – Database Design

**Stav dokumentu:** Návrh v1.0
**Databáze:** PostgreSQL (verze 16 nebo novější podporovaná), přístup jen přes backend (ASP.NET Core). Klient hry nikdy nemluví s databází přímo.

---

## 1. Co databáze drží a co ne

| Drží | Nedrží |
|---|---|
| Účty hráčů (vazba na identitu UGS) | hesla (přihlášení řeší Unity Authentication / platformy) |
| Postavy a jejich osobní postup | sólo offline uložení (ta jsou lokálně) |
| Uložení světů dedikovaných serverů a nahraných hostovaných světů | data hlasového chatu |
| Záznamy o relacích a audit podezřelých akcí | platební údaje (hra žádné platby nemá) |
| Nastavení serverů | |

## 2. Schéma (logické)

```
account 1───* character 1───* character_snapshot
   │              │
   │              ├──* character_knowhow
   │              ├──* character_relation
   │              ├──* character_faction_rep
   │              └──* character_journal_entry
   │
   └──* world_membership *───1 world 1───* world_save
                                   │
                                   ├──1 server_config
                                   └──* world_session 1───* audit_event
```

## 3. Tabulky

### 3.1 `account`
| Sloupec | Typ | Poznámka |
|---|---|---|
| id | uuid PK | |
| ugs_player_id | text UNIQUE NOT NULL | identita z Unity Authentication |
| display_name | text NOT NULL | 3–24 znaků, filtrované |
| locale | text | `cs`, `en` |
| created_at | timestamptz | |
| last_login_at | timestamptz | |
| status | text | `active`, `suspended`, `deleted` |

### 3.2 `character`
| Sloupec | Typ | Poznámka |
|---|---|---|
| id | uuid PK | |
| account_id | uuid FK → account | |
| name | text NOT NULL | |
| appearance | jsonb | parametry vzhledu (verzované) |
| inventory | jsonb | obsah batohu a kapes |
| needs | jsonb | jídlo, voda, únava, teplo |
| health_state | text | `ok`, `injured`, `critical`, `down` |
| schema_version | int NOT NULL | |
| revision | bigint NOT NULL | optimistické zamykání (zvyšuje se s každým zápisem) |
| updated_at | timestamptz | |

Max. 4 postavy na účet.

### 3.3 Osobní postup
- `character_knowhow (character_id, skill_key, progress int, unlocked_tier int)` – PK (character_id, skill_key)
- `character_relation (character_id, npc_key, trust smallint CHECK -2..2)` – vztahy s postavami (5 stupňů)
- `character_faction_rep (character_id, faction_key, rep smallint CHECK -3..3)`
- `character_journal_entry (id, character_id, world_id NULL, entry_key, payload jsonb, created_at)` – osobní deník, nalezené stopy, „déjà vu“ záznamy

### 3.4 `character_snapshot`
Záloha celé postavy (jsonb) při každém přechodu kapitoly a 1× denně; uchovává se posledních 10. Slouží pro obnovu.

### 3.5 Svět
- `world (id, owner_account_id, name, kind 'hosted'|'dedicated', chapter smallint, created_at, last_played_at)`
- `world_membership (world_id, account_id, role 'owner'|'admin'|'member', joined_at)`
- `world_save (id, world_id, schema_version, payload bytea /* komprimovaný JSON */, checksum text, reason 'auto'|'manual'|'chapter'|'vote'|'shutdown', created_at)` – drží se posledních 20 + 1 na kapitolu.
- `server_config (world_id PK, max_players smallint CHECK (max_players BETWEEN 1 AND 10), pvp_enabled bool DEFAULT false, pvp_zones jsonb, vote_mode 'majority'|'host', vote_seconds smallint, day_length_min smallint, survival_mode text, language text)`

Limit 10 hráčů je vynucený i v databázi (`CHECK`).

### 3.6 Relace a audit
- `world_session (id, world_id, started_at, ended_at, peak_players, server_build text)`
- `audit_event (id bigserial, session_id, account_id, kind text, detail jsonb, created_at)` – podezřelé akce (rychlost, nemožné předměty), administrativní zásahy, obnovy záloh.

## 4. Pravidla zápisu

- Postava se zapisuje **jen serverem** (dedikovaným nebo backendem po ověření). Každý zápis nese `revision`; při nesouladu se zápis odmítne (ochrana proti souběžným přepisům ze dvou serverů).
- Hráč může být v jednom okamžiku aktivní jen na **jednom** serveru (zámek relace v `account` / cache).
- Uložení světa je atomické (transakce) a nese kontrolní součet.

## 5. Zabezpečení

- Databáze není dostupná z internetu; jen z backendu v privátní síti.
- Přístupové údaje v tajném úložišti (proměnné prostředí / secret manager), nikdy v repozitáři.
- Šifrované spojení (TLS) mezi backendem a databází.
- Role s minimálními právy: `app_rw` (backend), `app_ro` (analytika), migrace pod samostatnou rolí.
- **Zálohy:** denní plná záloha + průběžné WAL archivy; test obnovy jednou za milník.
- **Osobní údaje:** jen herní jméno a identita UGS. Mazání účtu na žádost (GDPR) = anonymizace v `audit_event`, smazání postav.

## 6. Migrace a verze

- Migrace schématu přes nástroj backendu (EF Core migrations), verzované v repozitáři (`Server/`).
- `schema_version` v jsonb datech + migrační funkce v backendu i v klientovi (sólo uložení). Každá migrace má test (staré uložení → nové).

## 7. Odhad objemu
- Postava: ~10–50 kB; uložení světa: ~0,5–5 MB komprimovaně. Pro stovky hráčů je PostgreSQL na jednom malém serveru víc než dostatečný.

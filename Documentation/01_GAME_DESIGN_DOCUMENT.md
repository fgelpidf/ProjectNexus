# 01 — Game Design Document (GDD)

> Direzione artistica aggiornata il 2026-12-05 (HDRP, `05_ART_DIRECTION.md`). Il design di gioco non cambia.

## High concept

**PROJECT NEXUS** — un operatore combatte per sopravvivere all'interno di un impianto energetico automatizzato in cui il sistema di sicurezza ha classificato ogni essere umano come intruso.

## Core loop

1. Main Menu → New Run.
2. Spawn nell'arena con Assault Rifle e munizioni iniziali.
3. Sconfiggi tutti i nemici dell'ondata.
4. Intermission breve: raccogli risorse e seleziona un upgrade.
5. Nuova ondata con composizione/densità più impegnativa.
6. Wave 10: incontro Elite/Boss con supporti limitati.
7. Victory o Game Over → riepilogo run → restart/menu.

## Player

Valori iniziali da playtestare, non bilanciamento definitivo:
- Health: 100.
- Walk speed: 6.0 m/s.
- Sprint speed: 8.5 m/s.
- Jump height equivalente: circa 1.1–1.3 m.
- Mouse sensitivity: configurabile; default da tarare.
- FOV: 90°, opzioni 75°–110°.
- Sprint non deve alterare la mira in modo ingestibile.
- Il giocatore deve poter saltare e attraversare la geometria prevista; evitare salti non intenzionali fuori arena.

## Armi

| Arma | Ruolo | Meccanica | Parametri da configurare |
|---|---|---|---|
| Assault Rifle | Versatile / starter | Hitscan automatico | danno, RPM, caricatore, riserva, reload, spread, recoil |
| Shotgun | Close range | Hitscan multi-pellet | pellet, danno/pellet, falloff, spread, reload |
| Energy Rifle | Precisione / burst damage | hitscan o projectile secondo playtest | danno, charge/fire interval, energia, impatto, cooldown |

Ogni arma deve avere feedback visivo/sonoro distinto, muzzle flash, impatto, rinculo e animazione di ricarica quando disponibile. Le armi sono configurate con ScriptableObject. La logica di sparo non deve dipendere direttamente dall'HUD.

## Nemici

### Rusher
- Ruolo: pressione ravvicinata.
- Comportamento: acquisisce il player, riduce la distanza, telegraph breve e attacco melee.
- Debolezza: poca resistenza e vulnerabilità durante l'approccio.

### Gunner
- Ruolo: pressione a distanza.
- Comportamento: cerca una distanza preferita, mantiene linea di tiro, spara a raffiche e riposiziona.
- Debolezza: vulnerabile quando si sposta o ricarica.

### Heavy
- Ruolo: tank / controllo spazio.
- Comportamento: lento, resistente, attacchi pesanti chiaramente telegraphed.
- Debolezza: punti deboli o finestre di vulnerabilità da definire con test.

### Elite — Warden
- Ruolo: boss finale Wave 10.
- Richiede telegraph chiari, fasi leggibili e supporti limitati.
- Non deve essere semplicemente un Heavy con più salute: deve introdurre almeno una meccanica dedicata.

## Wave design

Numeri iniziali suggeriti, modificabili tramite WaveDefinition:

| Wave | Composizione indicativa | Nota |
|---:|---|---|
| 1 | 5 Rusher | onboarding combattimento |
| 2 | 6 Rusher + 1 Gunner | introduce pressione a distanza |
| 3 | 8 Rusher + 2 Gunner | movimento continuo |
| 4 | 8 Rusher + 3 Gunner + 1 Heavy | introduce tank |
| 5 | 10 Rusher + 4 Gunner + 1 Heavy | check intermedio |
| 6 | 10 Rusher + 5 Gunner + 2 Heavy | più controllo spazio |
| 7 | 12 Rusher + 6 Gunner + 2 Heavy | intensità alta |
| 8 | 14 Rusher + 6 Gunner + 3 Heavy | gestione risorse |
| 9 | 16 Rusher + 8 Gunner + 3 Heavy | preparazione boss |
| 10 | Warden + supporti a budget | encounter finale |

I numeri sono un punto di partenza: il sistema deve supportare budget punti, cap di nemici simultanei, timer/spawn pacing e difficoltà. Evitare spawn visibili direttamente davanti al giocatore o spawn all'interno della linea di fuoco.

## Pickups e upgrade

- Health pack: recupero limitato, non oltre il massimo.
- Ammo pack: ricarica riserve.
- Upgrade tra wave: selezione di una fra 2–3 opzioni.
- Upgrade iniziali possibili: +damage modesto, reload speed, max health, pickup efficiency, weapon handling.
- Evitare stacking che rompa il bilanciamento. Il sistema deve avere cap e dati configurabili.

## Game states

`Boot`, `MainMenu`, `LoadingArena`, `Ready`, `WaveActive`, `Intermission`, `Paused`, `Victory`, `GameOver`.

## Scoring

- Punti per eliminazione, bonus headshot/weak point, wave clear e tempo/sopravvivenza.
- Moltiplicatore combo opzionale, ma deve decadere in modo leggibile.
- Best score salvato localmente.

## Fail states e recovery

- Player health <= 0 → GameOver.
- Boss sconfitto e wave 10 completata → Victory.
- Restart deve azzerare lo stato della run senza riavviare l'applicazione.
- Pause blocca gameplay timer/AI/spawn ma non menu.

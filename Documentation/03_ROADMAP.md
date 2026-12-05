# 03 — Roadmap M0–M8

## M0 — Project Foundation

- Verificare Editor/package version e risolvere i pacchetti.
- Configurare la render pipeline (HDRP dal 2026-12-05, ADR-003) e Input System (New).
- Impostare Windows x64, Player Settings, qualità iniziale e gamma/color space.
- Creare assembly definitions e struttura folder.
- Creare scene Bootstrap, MainMenu e Arena.
- Creare script Editor per generare una graybox idempotente e impostare Build Settings.
- Configurare test/build CLI e progress log.

**Gate:** progetto compila; scene esistenti; una build minima Windows può essere prodotta.

## M1 — Player Controller

- Movimento WASD, mouse look, sprint e salto.
- Cursor lock/unlock.
- Collisione e ground check robusti.
- Settings per sensibilità, FOV e invert Y.
- Graybox con scale, coperture e bounds.

**Gate:** muoversi e saltare nell'arena senza cadere fuori o attraversare collisioni.

## M2 — Combat & Weapons

- Health/damage contracts.
- Assault Rifle funzionante: fire, ammo, reload, hitscan, impact.
- Weapon definition ScriptableObject.
- Recoil/crosshair/hit marker/feedback.
- Implementare base weapon pipeline riutilizzabile.

**Gate:** colpi tracciabili, danno corretto, munizioni/ricarica coerenti, test su target dummy.

## M3 — Enemy AI

- Enemy base e Health.
- Rusher: detect/chase/melee/telegraph/death.
- NavMesh e spawn point.
- Danni al player e Game Over.
- Gunner/Heavy successivamente con pattern dedicati.

**Gate:** almeno un nemico riconosce e attacca il player in modo ripetibile.

## M4 — Wave Director / Vertical Slice

- Wave state machine.
- Spawn pacing, cap attivi, conteggio nemici vivi.
- Wave 1–3 complete.
- Intermission semplice.
- HUD base e restart.

**Gate:** run completa di tre wave, dalla partenza a Game Over/restart, giocabile in Play Mode.

## M5 — Full Combat Content

- Shotgun ed Energy Rifle.
- Rusher, Gunner, Heavy e Warden.
- Dieci wave configurabili.
- Pickups, score e upgrade fra wave.
- Pooling dove necessario.

**Gate:** partita completa wave 1–10 con victory e sconfitta verificabili.

## M6 — UI, Audio, Persistence

- Main Menu / Options / Pause.
- HUD completo e risultati.
- Audio routing/mixer.
- Salvataggio locale di impostazioni e best score.
- Accessibilità minima (rimappatura o controlli spiegati, dimensioni UI, volume separato).

**Gate:** nessun percorso di menu bloccante; impostazioni persistono e il restart resetta la run.

## M7 — Art & Polish

- Sostituire graybox con kit modulare coerente.
- Modelli/rig/animazioni player-view e nemici.
- Materiali PBR, decals, emissive, lighting e post-processing HDRP.
- VFX, audio finali, hit feel e animazioni.
- LOD/culling/texture budgeting.

**Gate:** nessun placeholder evidente nei percorsi di gioco approvati; asset licenze verificate.

## M8 — QA, Optimization, Release

- Profiling su hardware target dichiarato.
- EditMode/PlayMode test e smoke test manuale.
- Verifica input, UI, pause, audio, restart, save, tutte le wave.
- Build Windows x64 non-development.
- Test su macchina senza Unity Editor, se disponibile.
- README finale, controlli, versione, changelog e known issues.

**Gate:** build avviabile e giocabile, risultati test registrati, niente bug bloccanti noti.

## Regole di avanzamento

Non saltare un gate perché il codice sembra completo. Se un gate non è verificabile per mancanza di Unity/GUI/asset, segnalarlo come BLOCKED o NOT VERIFIED, non DONE.

# Development Progress

> Claude Code deve aggiornare questo file dopo ogni milestone. Non contrassegnare come DONE ciò che non è stato verificato.

**Versione:** 0.1.0 — **Verdetto release (2026-12-04): NON ancora READY.** I flussi sono verificati in automatico (test e build giocata da un bot); manca la prova manuale con mouse, tastiera e audio, e la grafica resta procedurale.

| Milestone | Stato | Ultima verifica | Note |
|---|---|---|---|
| M0 Project Foundation | DONE | 2026-12-04 | URP, Input System, Windows x64, asmdef, scene generate, build prodotta |
| M1 Player Controller | DONE (automatico) | 2026-12-04 | PlayMode: movimento, salto, collisioni, look. Feel con input reale: NOT VERIFIED |
| M2 Combat & Weapons | DONE (automatico) | 2026-12-04 | Tre armi, munizioni, ricarica, danno, feedback |
| M3 Enemy AI | DONE (automatico) | 2026-12-04 | Rusher, Gunner, Heavy, Warden su NavMesh |
| M4 Wave Director | DONE (automatico) | 2026-12-04 | Wave, intermissione, game over e restart |
| M5 Full Combat Content | DONE (automatico) | 2026-12-04 | Dieci wave fino a Victory nella build, pickup, score, upgrade, pooling |
| M6 UI, Audio, Persistence | PARZIALE | 2026-12-04 | UI e salvataggio verificati. Audio generato ma mai ascoltato; copertura incompleta (vedi sotto) |
| M7 Art & Polish | PARZIALE / BLOCKED | 2026-12-04 | Rifinitura procedurale fatta. Il gate "nessun placeholder evidente" NON è soddisfatto: mancano modelli, rig e animazioni finali |
| M8 QA, Optimization, Release | PARZIALE | 2026-12-04 | Test, build release, smoke e documenti fatti. Smoke manuale, profiling e PC senza Unity: NOT VERIFIED |

## HDRP — Fase 1 (2026-12-05, branch `feature/art-hdrp`)

**Stato:** migrazione e pipeline asset completate; scena dimostrativa e checklist visiva **non iniziate**, in attesa degli asset (`13_ASSET_SHORTLIST.md`). La grafica del gioco resta procedurale: HDRP da solo non la rende simile ai riferimenti.

| Attività | Stato |
|---|---|
| 1–4 Migrazione HDRP | DONE |
| 5 Documentazione | DONE |
| 6 Pipeline di importazione | DONE (non ancora provata su un pacchetto reale) |
| 7 Lista asset | DONE; download in attesa dell'utente |
| 8 Scena dimostrativa | BLOCKED (asset) |
| 9 Build demo, checklist, approvazione | BLOCKED (dipende da 8) |

| Verifica | Risultato |
|---|---|
| `.\Tools\Unity.ps1 -Task Configure` / `Generate` | OK |
| EditMode | 36/36 PASS |
| PlayMode (eseguiti prima della pipeline asset, che è solo Editor) | 25/25 PASS |
| `.\Tools\Build-Windows.ps1` | OK |
| Smoke Normal, High 1080p | Victory wave 10, 0 errori; wave 9, 11 nemici: media 156 fps, frame peggiore 7,2 ms |
| Smoke Idle | Game Over, 0 errori |
| Smoke God, `-Quality Low` | Victory, 0 errori; media 180 fps, frame peggiore 11,4 ms |

Un primo smoke Normal (arena ancora troppo scura) è finito in Game Over alla wave 9. La riga `quality:` di `report.txt` è scritta prima di applicare il profilo e mostra High anche nei run Low.

NOT VERIFIED: partita manuale, audio, preset Medium e Ultra, arma contro il muro a diversi FOV provata a mano, Profiler, revisione del codice da un revisore indipendente.

Limiti noti: il preset Low non riduce più la risoluzione di rendering; tre shader Editor di ProBuilder danno errore senza URP; le particelle di polvere appaiono come quadratini; lo smoke Normal risulta PASS anche se finisce in Game Over.

## Environment

- Unity: `6000.6.12f1` (`F:\Program Files\Unity\Hub\Editor\6000.6.12f1`)
- Rendering: HDRP 17.6.0 (URP 17.6.0 fino alla 0.1.0), spazio colore lineare, quattro preset (Low / Medium / High / Ultra)
- OS: Windows 11 x64
- Macchina di verifica: Intel i7-9700KF, NVIDIA RTX 2080 SUPER, 32 GB RAM
- Modulo IL2CPP: NON installato → backend Mono (ADR-002)

## Verifiche eseguite (2026-12-04)

| Verifica | Comando | Risultato |
|---|---|---|
| Rigenerazione contenuti | `.\Tools\Unity.ps1 -Task Generate` | OK |
| EditMode | `.\Tools\Test-Unity.ps1 -TestPlatform EditMode` | 28/28 PASS |
| PlayMode | `.\Tools\Test-Unity.ps1 -TestPlatform PlayMode` | 23/23 PASS |
| Build release (non-development) | `.\Tools\Build-Windows.ps1` | OK, `Builds/Windows/PROJECT-NEXUS.exe`, cartella circa 107 MB |
| Smoke vittoria, difficoltà normale | `.\Tools\Smoke-Build.ps1 -Mode Normal` | PASS: Victory alla wave 10, 153 eliminazioni, punteggio 47086, danni subiti 728, 0 errori, restart pulito |
| Smoke sconfitta | `.\Tools\Smoke-Build.ps1 -Mode Idle` | PASS: Game Over alla wave 1, risultati visibili, restart pulito, 0 errori |
| Layout 16:10 (1680×1050) | player con `-nexusSmoke <dir> -nexusIdle` | PASS; controllati a vista menu, opzioni e inizio arena |
| Prestazioni | incluso nello smoke Normal | Wave 9, 12 nemici attivi, 1920×1080 High, vsync off: media 731 fps, frame peggiore 3,6 ms su 6 s |

Screenshot e report: `Artifacts/Smoke/<Mode>/` (non versionati).

Lo smoke è un autopilota che usa le armi reali tramite `IPlayerInput` (mira molto precisa, accuracy circa 85%). Dimostra che il loop è completabile, **non** che il bilanciamento sia adatto a un giocatore umano.

## NOT VERIFIED

- Partita manuale con mouse e tastiera reali (feel, sensibilità, recoil, leggibilità, difficoltà).
- Ascolto dell'audio e del mix.
- Pulsante Quit cliccato a mano (lo smoke chiude il processo via codice).
- Focus da tastiera su tutti i pulsanti, controllato a mano.
- Avvio su un PC senza Unity Editor.
- Build IL2CPP.
- Unity Profiler (CPU/GPU/memoria), preset Low/Medium/Ultra, hardware minimo.

## Known issues e limiti

- Armi, nemici e arena sono composti da primitive e texture generate dal progetto: aspetto da prototipo curato, non asset di produzione.
- Animazioni solo procedurali; nessun LOD, decal o occlusion culling.
- Audio sintetizzato: un solo suono di impatto condiviso, nessun loop "idle" per nemico, ambience limitata al ronzio del reattore, nessun riverbero.
- Nessun gamepad e nessuna rimappatura dei tasti (i comandi sono spiegati nella schermata Options).
- Modificare i default in `GameContent` non aggiorna gli asset dati già creati: si modificano dall'Inspector (o si cancella l'asset prima di rigenerare). Lo stesso vale per il profilo di post-processing `VOL_Arena`.
- La build contiene `PROJECT-NEXUS_BackUpThisFolder_ButDontShipItWithYourGame`: non va distribuita.
- Nulla è ancora committato su Git. I file `.wav` sono destinati a Git LFS (filtri già configurati su questa macchina).

## Prossimi passi

1. Playtest manuale con la checklist qui sopra e ritaratura dei valori in `Assets/_Project/Data`.
2. Decidere l'origine degli asset finali (Blender, asset store con licenza approvata, o altro) per chiudere M7.
3. Installare il modulo IL2CPP e il toolchain C++, ricostruire e ripetere gli smoke.

## Change log

- 2026-12-05: passaggio a HDRP, pipeline di importazione asset.
- 2026-12-04: starter kit iniziale.
- 2026-12-04: implementazione M0–M6, rifinitura procedurale M7, test, build Windows e documentazione (0.1.0).

# Development Progress

> Claude Code deve aggiornare questo file dopo ogni milestone. Non contrassegnare come DONE ciò che non è stato verificato.

**Versione:** 0.1.0 — **Verdetto release (2026-12-04): NON ancora READY.** I flussi sono verificati in automatico (test e build giocata da un bot); manca la prova manuale con mouse, tastiera e audio, e la qualità grafica dei riferimenti non è raggiunta su tutti i punti.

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

## Build da `main` (2026-12-05, commit `d9ab0c2`)

| Verifica (2026-12-05, macchina indicata in Environment) | Risultato |
|---|---|
| `.\Tools\Build-Windows.ps1` | OK |
| `.\Tools\Smoke-Build.ps1 -Mode Normal` (1920×1080 richiesto, High) | PASS: Victory wave 10, 153 eliminazioni, 112 danni subiti, 0 errori; wave 9, 5 nemici: media 112 fps, frame peggiore 11,5 ms |
| Pacchetto `Builds\PROJECT-NEXUS-0.1.0-win64.zip` (186 MB, senza cartelle di debug) | Creato, eseguibile presente nell'archivio. Avvio dallo zip estratto e PC senza Unity: NOT VERIFIED |

## Interfaccia unificata (2026-12-05, branch `feature/ui-hud-redesign`)

**Stato:** UI-1…UI-6 implementate e verificate in automatico. Prova manuale con mouse, tastiera e audio: NOT VERIFIED. Prima del commit (2026-12-05) rieseguiti `Test-Unity.ps1` EditMode 90/90 e PlayMode 39/39 PASS e `Build-Windows.ps1` OK; smoke non rieseguito.

| Verifica (2026-12-05, macchina indicata in Environment) | Risultato | Baseline prima della UI |
|---|---|---|
| `.\Tools\Unity.ps1 -Task Generate` | OK | OK |
| `.\Tools\Test-Unity.ps1 -TestPlatform EditMode` | 90/90 PASS | 63/63 |
| `.\Tools\Test-Unity.ps1 -TestPlatform PlayMode` | 39/39 PASS | 28/28 |
| `.\Tools\Build-Windows.ps1` | OK | OK |
| `.\Tools\Smoke-Build.ps1 -Mode God -Width 2560 -Height 1440` | Victory wave 10, 153 kill, 0 errori | Victory |
| `.\Tools\Smoke-Build.ps1 -Mode Normal -Width 2560 -Height 1440` | Victory wave 10 (letto nel report), danni 17, 0 errori | Victory |
| `.\Tools\Smoke-Build.ps1 -Mode Idle -Width 2560 -Height 1440` | Game Over wave 1, 0 errori | Game Over |
| `.\Tools\Smoke-Build.ps1 -Mode Tour` a 1920×1080, 2560×1440, 1680×1050 con interfaccia 80/100/130% | 9/9 PASS; screenshot guardati a campione su tutte le schermate. Dopo l'ultima correzione (marcatore bussola) rieseguiti solo 1680×1050 130% e 2560×1440 100% | — |

Prestazioni (wave 9, 2560×1440 High, vsync off): media 117 fps e frame peggiore 11,1 ms (God), 115 fps e 12,9 ms (Normal), contro 108 fps e 16,1 ms della baseline God. Il numero di nemici durante il campione differisce (4 e 2 attivi a fine campione contro 8): indica assenza di regressioni evidenti, non un confronto alla pari. L'ultima esecuzione non ha raggiunto la soglia di campionamento. Profiler: NOT VERIFIED.

Contenuti 3D: controller di animazione e prefab dei nemici riscritti dal generatore risultano identici a `HEAD` a meno degli ID interni; in `PF_Player` cambia solo un `rid` generato. Nella scena arena, confrontata durante il lavoro, differiscono solo oggetti e script di interfaccia. Nessuna proprietà o evento aggiunto al gameplay.

NOT VERIFIED, con passi manuali sulla build `Builds\Windows\PROJECT-NEXUS.exe`:

- 3840×2160: la finestra è limitata dal monitor a 2560×1440. Aprire il gioco su un monitor 4K e controllare menu, HUD e finestre.
- Tastiera: nel menu e in pausa percorrere ogni schermata con frecce, Invio ed Esc; il focus deve restare visibile.
- Mouse: hover e click su pulsanti, slider, selettori `< >`, interruttori e carte upgrade.
- Impostazioni video: cambiare risoluzione, qualità e fullscreen, chiudere, riaprire il gioco.
- Feel e audio: giocare una run, giudicando leggibilità in combattimento, intensità del flash di danno e suoni dell'interfaccia.

## HDRP — Fase 2: il gioco con il nuovo aspetto (2026-12-05, commit `2452594`)

**Stato:** il gioco completo (menu, arena, dieci ondate, Warden, vittoria o sconfitta) usa arena, armi e nemici dei pacchetti gratuiti. Gameplay invariato: stessi collider, NavMesh, gate, pickup e valori. Spec: `docs/superpowers/specs/2026-12-05-hdrp-phase2-arena-design.md`.

| Verifica (2026-12-05, macchina indicata in Environment) | Risultato |
|---|---|
| `.\Tools\Test-Unity.ps1 -TestPlatform EditMode` | 63/63 PASS |
| `.\Tools\Test-Unity.ps1 -TestPlatform PlayMode` | 28/28 PASS |
| `.\Tools\Build-Windows.ps1` | OK |
| `.\Tools\Smoke-Build.ps1 -Mode God -Width 2560 -Height 1440` | PASS: Victory wave 10, 153 eliminazioni, 0 errori |
| `.\Tools\Smoke-Build.ps1 -Mode Normal -Width 2560 -Height 1440` | PASS: Victory wave 10, 153 eliminazioni, 70 danni subiti, 0 errori |
| `.\Tools\Smoke-Build.ps1 -Mode Idle -Width 2560 -Height 1440` | PASS: Game Over wave 1, 0 errori |
| Prestazioni 2560×1440 High, vsync off, wave 9 | media 98–108 fps nelle esecuzioni che l'hanno misurata; frame peggiore tra 10,7 e 22,2 ms |

Corretto il bot dello smoke: dopo un cambio arma teneva premuto il grilletto e il fucile automatico non sparava più, con ondate di molti minuti e una prova God non conclusa. Test: `Autopilot_KeepsShooting_AfterSwitchingToTheAutomaticRifle`. Lo smoke annota ora i nemici vivi quando un'ondata supera 90 s simulati.

NOT VERIFIED: partita manuale con mouse e tastiera, audio, preset Low / Medium / Ultra, Profiler, revisione indipendente del codice. La cattura della demo di questa fase (50–61 fps) è avvenuta mentre girava un'altra prova del gioco: il dato non è confrontabile e va ripetuto.

Limiti: mani poco in quadro; punti deboli resi come lenti semplici; Shotgun ed Energy senza animazioni proprie; nemici realizzati con due soli modelli.

## HDRP — Fase 1 (2026-12-05, branch `feature/art-hdrp`)

**Stato:** migrazione, pipeline asset, scena dimostrativa e checklist compilata. **In attesa dell'approvazione visiva.** La checklist (`14_VISUAL_QA_CHECKLIST.md`) contiene voci `FAIL` e `MISSING` (mani, robot realistici, fumo, console, spari): la qualità dei riferimenti non è raggiunta su quei punti. In Fase 1 la grafica del gioco era ancora procedurale (superato dalla Fase 2).

| Attività | Stato |
|---|---|
| 1–4 Migrazione HDRP | DONE |
| 5 Documentazione | DONE |
| 6 Pipeline di importazione | DONE (provata sui sei pacchetti gratuiti) |
| 7 Lista asset e download | DONE |
| 8 Scena dimostrativa | DONE con limiti (vedi checklist) |
| 9 Build demo, checklist, approvazione | Build e checklist DONE; approvazione NOT VERIFIED |

| Verifica (2026-12-05, macchina indicata in Environment) | Risultato |
|---|---|
| `.\Tools\Test-Unity.ps1 -TestPlatform EditMode` | 52/52 PASS |
| `.\Tools\Test-Unity.ps1 -TestPlatform PlayMode` | 26/26 PASS |
| `.\Tools\Build-Windows.ps1` | OK |
| `.\Tools\Smoke-Build.ps1 -Mode God` | Victory wave 10, 0 errori; wave 9, 10 nemici: media 159 fps, frame peggiore 7,0 ms |
| `.\Tools\Smoke-Build.ps1 -Mode Normal` | Il bot perde alla wave 10 (Game Over), 0 errori: vittoria a difficoltà normale non riconfermata in questa esecuzione |
| `.\Tools\Smoke-Build.ps1 -Mode Idle` | Game Over, 0 errori |
| `.\Tools\Capture-Demo.ps1` | PASS: 106–153 fps medi a 1080p High, 0 errori, 4 screenshot |

Corretto un errore preesistente trovato dallo smoke Normal: un proiettile nemico letale chiudeva la run, che svuotava la lista dei proiettili mentre `ProjectileSystem.Update` la percorreva (`ArgumentOutOfRangeException`). Test: `LethalProjectile_EndsTheRun_WithoutErrors`.

NOT VERIFIED: partita manuale, audio, movimento libero nella demo, preset Medium e Ultra, Profiler, revisione del codice da un revisore indipendente.

Limiti noti: il preset Low non riduce più la risoluzione di rendering; tre shader Editor di ProBuilder danno errore senza URP; le particelle di polvere appaiono come quadratini; lo smoke Normal può risultare PASS anche se finisce in Game Over. I pacchetti in `Assets/ThirdParty` non sono in Git: un clone deve riscaricarli (`ASSET_REGISTER.md`).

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

- Senza i pacchetti in `Assets/ThirdParty` armi, nemici e arena tornano a primitive e texture generate dal progetto.
- Animazioni solo procedurali; nessun LOD, decal o occlusion culling.
- Audio sintetizzato: un solo suono di impatto condiviso, nessun loop "idle" per nemico, ambience limitata al ronzio del reattore, nessun riverbero.
- Nessun gamepad e nessuna rimappatura dei tasti (i comandi sono spiegati nella schermata Options).
- Modificare i default in `GameContent` non aggiorna gli asset dati già creati: si modificano dall'Inspector (o si cancella l'asset prima di rigenerare). Lo stesso vale per il profilo di post-processing `VOL_Arena`.
- La build contiene `PROJECT-NEXUS_BackUpThisFolder_ButDontShipItWithYourGame`: non va distribuita.
- I file `.wav` sono destinati a Git LFS (filtri già configurati su questa macchina).

## Prossimi passi

1. Playtest manuale con la checklist qui sopra e ritaratura dei valori in `Assets/_Project/Data`.
2. Decidere l'origine degli asset finali (Blender, asset store con licenza approvata, o altro) per chiudere M7.
3. Installare il modulo IL2CPP e il toolchain C++, ricostruire e ripetere gli smoke.

## Change log

- 2026-12-05: documenti superati (starter kit, design e piano HDRP Fase 1) spostati in `Documentation/Archive/`.
- 2026-12-05: passaggio a HDRP, pipeline di importazione asset.
- 2026-12-04: starter kit iniziale.
- 2026-12-04: implementazione M0–M6, rifinitura procedurale M7, test, build Windows e documentazione (0.1.0).

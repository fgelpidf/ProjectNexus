> **ARCHIVIATO (2026-12-05).** Prompt eseguito: non è un'istruzione. Stato attuale in `Documentation/07_UI_UX.md` e `Documentation/PROGRESS.md`.

# Prompt — Redesign completo dell'interfaccia (HUD, menu, impostazioni)

Apri una nuova chat in Claude Code dalla radice del repository (`F:\GiochiAI\ProjectNexus`), allega l'immagine `References/Visual/09_HUD_REDESIGN_TARGET.jpg` e incolla tutto quello che segue la linea.

---

## TASK: PROJECT NEXUS — UI premium unificata (Unity / C#)

Agisci come Senior Unity Game UI Developer e Game UX Designer specializzato in HUD per FPS AAA. Rifai **tutta** l'interfaccia di PROJECT NEXUS con un unico linguaggio visivo: HUD di gioco, menu principale, impostazioni, credits, pausa, scelta upgrade, risultati. Implementa nel progetto: niente mockup e niente soli suggerimenti.

Questo documento è la specifica approvata: non riaprire le decisioni qui prese. Chiedi solo per quanto elencato in "Quando chiedere". Sviluppa fino in fondo, una milestone alla volta.

Riferimento estetico: `References/Visual/09_HUD_REDESIGN_TARGET.jpg` (HUD militare futuristico, cyberpunk, olografico, pannelli traslucidi, angoli tagliati, neon ciano e magenta). È solo direzione artistica: non usarla, intera o ritagliata, come sprite o texture. Non copiare i suoi errori ("OBLECTIVE", "SEO.RITY", numeri illeggibili sull'arma) né i dati che il gioco non ha.

## 0. Prima di tutto

1. Leggi `CLAUDE.md`, i documenti obbligatori che elenca, `Documentation/07_UI_UX.md`, `Documentation/PROGRESS.md` e `docs/superpowers/specs/2026-12-05-hdrp-phase2-arena-design.md`.
2. Esegui `git status`. Al 2026-12-05 il branch `feature/art-hdrp` aveva lavoro **non committato** (HDRP Fase 2: arena, armi, nemici). Non scartarlo e non mischiarlo con la UI: se è ancora lì, chiedimi di committarlo prima di creare `feature/ui-hud-redesign`.
3. Esegui test EditMode, PlayMode e build **prima** di modificare qualcosa e annota la baseline. Cattura anche gli screenshot "prima" con lo smoke.

## 1. Stato reale dell'interfaccia (verifica, non fidarti ciecamente)

- Unity `6000.6.12f1`, HDRP 17.6.0, uGUI 2.6.0 (TextMeshPro incluso), Input System. Non introdurre UI Toolkit né altre dipendenze.
- **Le scene sono generate da codice.** La UI nasce in `Assets/_Project/Editor/UiFactory.cs`, `UiBuilder.cs` (HUD, schermate di run, Options) e `MenuBuilder.cs` (Bootstrap, menu, credits). `GameplayBuilder.cs` chiama `UiBuilder.Gameplay`. `ProjectGenerator.GenerateAll` rigenera tutto. Il redesign va fatto nei builder: modifiche a mano a scene o prefab andrebbero perse. I "prefab" richiesti vanno salvati dai builder.
- La rigenerazione ricostruisce anche l'arena: verifica che `Assets/ThirdParty` sia presente (non è in Git), altrimenti l'arena torna alle primitive. Dopo la rigenerazione controlla che il diff non alteri gameplay o grafica 3D.
- Script runtime in `Assets/_Project/Scripts/UI/`: `HudPresenter`, `RunScreens`, `MainMenuController`, `OptionsPanel`, `UiScale`.
- Canvas Screen Space - Overlay, 1920x1080, match 0.5. `UiScale` divide la reference resolution per la scala scelta dall'utente (0.8–1.3).
- Asset UI: cartella `Assets/_Project/UI` vuota; unico font Liberation Sans. Sprite bianco da `TextureForge.White()`.
- Palette 3D in `MaterialLibrary` (Cyan, Navy, Ice…): è usata anche dai materiali della scena. **Non cambiarne i valori**: la UI ha un tema proprio.

### Contratti da non rompere
Usati da test PlayMode e `SmokeRunner`:
- `HudPresenter`: `WaveText` (contiene `WAVE 1 / 10`), `HealthText` (contiene `100`), `AmmoText` (contiene `30`), `BossVisible`.
- `RunScreens`: `PauseVisible`, `IntermissionVisible`, `ResultsVisible`, `ResultsTitle` (`VICTORY` / `GAME OVER`), `Options`, `ResumeButton`, `RestartButton`, `Choices`.
- `MainMenuController`: `Options`, `NewRunButton`. `OptionsPanel`: `Open`, `Close`, `IsOpen`, eventi `Changed` e `Closed`.
- `RunController.BackHandler`: ESC chiude prima le Options, poi gestisce la pausa.

Se dividi `HudPresenter` in più componenti, mantieni queste proprietà (facciata) o aggiorna i test senza indebolirli.

### Dati ed eventi disponibili
| Fonte | Cosa offre |
|---|---|
| `RunController` | `State`, `AwaitingUpgrade`, `Countdown`, `Offer`, `Upgrades`, `Modifiers`, `Summary`; eventi `StateChanged`, `IntermissionChanged`, `RunEnded`, `Announcement` |
| `PlayerHealth` / `Health` | `Current`, `Max`, `Fraction`; eventi `Health.Changed`, `Damaged(attackerPos, amount)` |
| `WeaponController` | `Current`, `CurrentIndex`, `Weapons`, `IsUnlocked`, `IsSwitching`; eventi `HitConfirmed(weak, killed)`, `StateChanged`, `Unlocked` |
| `WeaponRuntime` / `WeaponDefinition` | `Ammo.Magazine/Reserve/MagazineSize`, `Spread`, `IsReloading`, `ReloadProgress`; `displayName`, `automatic`, `energyColor`, `unlockWave` |
| `WaveDirector` | `WaveNumber`, `WaveCount`, `Remaining`, `Alive`, `IsRunning`, `Warden`, `Gates`; eventi `WaveStarted`, `WaveCleared`, `RemainingChanged`, `BossAppeared`, `BossGone` |
| `ScoreTracker` | `Score`, `Kills`, `Multiplier`, `ComboFraction`, `Accuracy`, `ElapsedSeconds`; evento `Changed` |
| `EnemyFactory` | `Active`; eventi `Spawned`, `Killed(enemy, damage)` |
| `RunController.Pickups` / `Pickup` | posizione, `Definition.kind`, `IsAvailable`; evento `Collected` |
| `WardenController` | `Phase`, `Shielded`, `Nodes` (`ShieldNode.IsAlive`) |
| `ProfileStore` | impostazioni e best score |

Preferisci gli eventi; leggi per frame solo ciò che cambia in continuo (bussola, radar, spread, ricarica, combo, countdown). Se manca un dato, è ammessa solo l'aggiunta di una proprietà o di un evento in sola lettura, senza cambiare comportamento, e va dichiarata nel riepilogo.

## 2. Un solo design system per tutte le schermate

Prima di disegnare le singole schermate costruisci la base condivisa, e fai passare **ogni** elemento UI da lì (nessun colore, font o misura scritti nei singoli builder o controller):

- `UiTheme` (ScriptableObject): colori, font, dimensioni testo, spaziature, durate e curve delle animazioni.
- Libreria di widget in `UiFactory`: pannello olografico con angoli tagliati, cornice di schermata, intestazione, pulsante (normale, hover, focus tastiera, premuto, disabilitato), slider, toggle, selettore `< valore >`, barra segmentata, barra di avanzamento, riga di dati, card selezionabile, separatore, icona.
- Sprite 9-slice e icone generati dal progetto con uno script Editor idempotente (PNG). Niente package SVG.
- Cornice del visore (angoli e linee ai bordi) e sfondo identici su HUD, menu e modali.

Palette:

| Ruolo | HEX |
|---|---|
| Background | `#050B16` |
| Primary Cyan | `#13DFFF` |
| Electric Blue | `#168BFF` |
| Secondary Magenta | `#D946EF` |
| Primary Text | `#EAF7FF` |
| Secondary Text | `#8BA7BC` |
| Success | `#36E6A0` |
| Warning | `#FFB547` |
| Danger | `#FF365D` |

Stile: PREMIUM FUTURISTIC MILITARY HUD — CYBERNETIC WARFARE. Pannelli semitrasparenti, bordi sottili, angoli tagliati, linee luminose, glow controllato, gerarchia chiara. Deve sembrare integrato nel visore di un soldato, non una dashboard. Il centro dello schermo resta libero per mira, nemici e telegraph; l'arma in basso a destra non va coperta più del necessario.

Nota tecnica: la UI Overlay non riceve il bloom HDRP. Il glow va ottenuto con sprite o con uno shader UI leggero. Niente blur dello sfondo in tempo reale.

### Tipografia (tutta TextMeshPro)
Rajdhani (titoli, numeri, pulsanti), Orbitron (intestazioni speciali), Share Tech Mono (dati tecnici). Oggi **non** sono nel progetto. Sono distribuiti con licenza SIL OFL nel repository ufficiale Google Fonts: chiedimi il permesso di scaricarli (nome file, sorgente, dimensione), poi mettili in `Assets/_Project/UI/Fonts` con i relativi `OFL.txt`, crea gli asset TMP da script Editor, imposta Liberation Sans come fallback, aggiorna `Documentation/ASSET_REGISTER.md` e il testo dei Credits. Se non autorizzo, procedi con Liberation Sans lasciando i font sostituibili dal tema.

Lingua dei testi in gioco: inglese, come oggi.

## 3. HUD di gioco

Componenti indipendenti. Regola assoluta: **nessun valore finto**. Il gioco non ha scudo, granate, rank, XP, missioni né telecamere di sorveglianza: mappa l'immagine sui dati veri come segue.

- **MissionPanel** (alto sinistra): `MISSION UPDATE`; obiettivo derivato dallo stato (preparazione con countdown, sopravvivi alla wave, scegli upgrade, distruggi i nodi scudo, elimina il Warden); `WAVE n / 10`; ostili rimasti; stato obiettivo. Entrata e uscita con CanvasGroup e Coroutine.
- **CompassHUD** (alto centro): cardinali secondo lo yaw reale della camera (N = +Z mondo). Marker e distanza in metri verso: nodo scudo vivo più vicino, altrimenti Warden, altrimenti ostile più vicino. Senza bersaglio, niente marker.
- **RankPanel** (alto destra): al posto di Rank/XP mostra `WAVE` (numero grande), barra animata delle wave completate su totale, `SCORE` con contatore animato, combo `x1.4` con decadimento. Nessuna scritta XP.
- **RadarHUD** (basso sinistra): circolare, anelli concentrici, giocatore al centro orientato con la camera, sweep discreto, nemici da `EnemyFactory.Active` entro un raggio configurabile (oltre il raggio: sul bordo), pickup disponibili distinti per tipo, nodi scudo e Warden come obiettivi, distanza dell'obiettivo. Tipi distinti anche per forma, non solo colore. Blip riusati da pool.
- **HealthShieldHUD** (accanto al radar): HEALTH con icona medica, barra segmentata magenta, numero; flash al danno, scia sul valore perso, stato critico sotto il 35% con segnale non solo cromatico. Il componente deve supportare uno SHIELD ciano, ma la riga resta **nascosta** perché il gioco non ha scudo.
- **Upgrade attivi**: danno, ricarica, maneggevolezza, pickup, come chip compatti.
- **WeaponHUD** (basso destra): nome, silhouette dedicata per Assault, Shotgun ed Energy, caricatore, riserva, `AUTO` / `SEMI` da `automatic`, slot 1-2-3 con stato `LOCKED`, accento da `energyColor`. Nessun contatore granate.
- **Mirino e feedback**: conserva crosshair che si apre con lo spread, hit marker (normale, weak point, kill), flash e indicatore direzionale del danno, barra di ricarica, avvisi `RELOADING` / `LOW AMMO` / `NO AMMO`, countdown con `ENTER`.
- **CombatNotifications**: kill notification (con nome del nemico), combo, transizioni di wave, ricarica, obiettivo completato, arma sbloccata, pickup raccolto, arrivo del Warden. Coda con priorità, durata configurabile, nessuna sovrapposizione tra messaggi.
- **Boss**: barra Warden con fase, stato scudato e istruzione sui nodi, nello stesso stile. Non deve collidere con la bussola.

## 4. Menu e impostazioni (stessa interfaccia dell'HUD)

Stessi widget, font, colori, cornice, suoni di click e transizioni.

- **Main Menu**: titolo `PROJECT NEXUS` e `SECTOR A // REACTOR HALL`, voci New Run, Options, Credits, Quit in colonna a sinistra; pannello record (best score, wave, vittoria); versione. Sfondo del visore animato in modo leggero, senza nuovi asset 3D.
- **Settings** (unica schermata condivisa tra menu e pausa), divisa in schede o sezioni:
  - CONTROLS: mouse sensitivity, invert Y, elenco comandi in tabella (solo lettura).
  - VIDEO: field of view, quality, resolution, fullscreen.
  - AUDIO: master, music, effects.
  - INTERFACE: interface size.
  Quality e Resolution diventano selettori `< >`. Valori numerici sempre visibili. Applicazione live e salvataggio alla chiusura come oggi. Non aggiungere impostazioni che non fanno nulla.
- **Credits**: stesso pannello, testo aggiornato con i font.
- **Pause**: gioco visibile e oscurato; Resume, Options, Restart Run, Main Menu; riepilogo wave, score e upgrade.
- **Intermission**: `WAVE n CLEARED`, tre card upgrade con titolo, descrizione, stack `x / max`, scelta con click o 1/2/3.
- **Results**: Victory e Game Over con identità cromatica distinta; wave, score con conteggio animato, eliminazioni, accuracy, tempo, nuovo record; New Run e Main Menu.

Tutte le schermate: navigazione completa da tastiera, focus sempre visibile, selezione iniziale corretta e ripristinata al ritorno, ESC coerente, cursore libero nei menu e bloccato in gioco.

## 5. Animazioni

Fade e slide in/out, barre animate, contatori numerici, glow pulsante leggero, radar sweep, glitch occasionale solo per eventi speciali (Warden, Game Over, wave finale), flash per danni, transizioni tra wave. Coroutine o un piccolo helper di tween condiviso; nessuna libreria esterna.

- In pausa `Time.timeScale = 0`: le animazioni di menu e modali devono usare tempo non scalato. Il ritardo dei risultati in `RunScreens` usa di proposito il tempo di gioco: lascialo così.
- Le transizioni non devono bloccare input né ritardare le azioni esistenti.
- Le coroutine vanno fermate e lo stato ripristinato in `OnDisable`.

## 6. Architettura e prestazioni

- Struttura sotto `Assets/_Project/Scripts/UI/` (es. `Theme/`, `Widgets/`, `Hud/`, `Screens/`); prefab in `Assets/_Project/Prefabs/UI/`; sprite, font e materiali in `Assets/_Project/UI/`. Namespace `ProjectNexus.UI`.
- Componenti HUD indicativi: `HudController`, `MissionPanelController`, `CompassController`, `RankPanelController`, `RadarController`, `HealthShieldController`, `WeaponHudController`, `CombatNotificationController`.
- `[SerializeField] private` assegnati dai builder; validazione in `Awake`; subscribe e unsubscribe simmetrici in `OnEnable` / `OnDisable`; nessuna dipendenza circolare; il gameplay non conosce la UI.
- Nessun `Find*` o `GameObject.Find` durante il gioco; nessuna allocazione per frame (stringhe aggiornate solo quando il valore cambia).
- Canvas separati per elementi statici e dinamici; `raycastTarget` spento dove non serve.
- Obiettivo: almeno 60 fps a 2560x1440 High sulla macchina di verifica, senza regressioni sensibili rispetto alla baseline.

## 7. Responsive

Canvas Scaler: Scale With Screen Size, 1920x1080, Match Width Or Height. Nessun taglio o sovrapposizione a 1920x1080, 2560x1440, 3840x2160 e 1680x1050 (16:10), con interface size a 80%, 100% e 130%.

## 8. Vincoli

Intervieni solo su UI, pannelli, tipografia, indicatori, notifiche, animazioni dell'interfaccia ed elementi grafici sovrapposti. **Non** modificare modelli di armi, robot e nemici, animazioni dei personaggi, ambiente, mappe, illuminazione, post-processing, camera, gameplay, combattimento, movimento, valori di bilanciamento. Non eliminare funzionalità, non duplicare logiche di gioco nella UI, non riscrivere sistemi che funzionano.

## 9. Milestone

1. **UI-1 Fondazione**: tema, font, sprite, widget, test del tema e dei builder.
2. **UI-2 HUD**: pannelli, radar, bussola (logica di angoli e proiezione radar in funzioni pure testate).
3. **UI-3 Notifiche e boss**.
4. **UI-4 Menu, Settings, Credits**.
5. **UI-5 Pause, Intermission, Results**.
6. **UI-6 Animazioni, responsive, prestazioni, documentazione**.

Ogni milestone si chiude con compilazione pulita, rigenerazione, test e screenshot guardati davvero.

## 10. Validazione

```powershell
.\Tools\Unity.ps1 -Task Generate
```

```powershell
.\Tools\Test-Unity.ps1 -TestPlatform EditMode
```

```powershell
.\Tools\Test-Unity.ps1 -TestPlatform PlayMode
```

```powershell
.\Tools\Build-Windows.ps1
```

```powershell
.\Tools\Smoke-Build.ps1 -Mode God -Width 2560 -Height 1440
```

Esegui anche `-Mode Normal` e `-Mode Idle`. Gli script richiedono `$env:UNITY_EDITOR`.

- Estendi `SmokeRunner` per fotografare credits, ogni sezione Settings, HUD con danno e notifiche, boss, pausa, intermission, Victory e Game Over.
- Ripeti gli screenshot a tutte le risoluzioni e scale; se una risoluzione supera il monitor, dichiara cosa non è stato verificato davvero.
- Confronta gli screenshot con l'immagine di riferimento e correggi le differenze di gerarchia, densità e leggibilità.
- Verifica riferimenti Inspector, assenza di missing script, aggiornamento dei valori, animazioni in pausa.
- Conferma con il diff che gameplay e asset 3D non sono cambiati.
- Il PASS dello smoke Normal può coprire un Game Over: leggi il report.
- Ciò che non puoi verificare (mouse e tastiera reali, feel, audio) segnalo `NOT VERIFIED` con i passi manuali.

Aggiorna `Documentation/07_UI_UX.md`, la parte UI di `05_ART_DIRECTION.md`, `PROGRESS.md`, `CHANGELOG.md`.

## Quando chiedere
Solo per: commit del lavoro HDRP in sospeso, download dei font, asset o dipendenze non previste, modifiche al gameplay (per esempio un vero sistema di scudo, granate o XP), cancellazioni distruttive, commit e push.

## Risultato atteso
Un'interfaccia completamente rinnovata e coerente in ogni schermata, vicina all'immagine di riferimento, con gioco che funziona esattamente come prima. Alla fine: file modificati, funzionalità implementate, risultati delle verifiche, screenshot, cosa resta non verificato.

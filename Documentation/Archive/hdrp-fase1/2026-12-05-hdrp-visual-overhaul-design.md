> **ARCHIVIATO — solo riferimento storico.** Non eseguire queste istruzioni: vedi [l'indice dell'archivio](../README.md).

# Design — Nuova direzione artistica in HDRP

- **Data:** 2026-12-05
- **Stato:** in attesa di approvazione
- Le voci marcate *(scelta mia)* non sono state richieste: si possono correggere.

## Intento

Portare PROJECT NEXUS da arena procedurale a FPS sci-fi realistico, con qualità simile alle immagini in `GraphicExample/`: corridoi industriali futuristici, metallo usurato, dettagli meccanici, luci blu elettrico e arancio, fumo e scintille, armi dettagliate, nemici robotici.

Riferimenti guida: immagini 1, 2, 5, 6 (realismo). L'immagine 3 è più stilizzata e vale solo per la composizione *(scelta mia)*. L'immagine 4 vale per scintille, fuoco ed emissivi sui robot.

## Obiettivi

**Fase 1 (questo design):** progetto in HDRP, documentazione aggiornata, pipeline di importazione, una scena dimostrativa cinematografica, checklist di qualità visiva. Si chiude quando l'utente approva gli screenshot della scena.

**Fase 2 (design separato, dopo l'approvazione):** applicare la direzione ad arena, armi, nemici ed effetti del gioco.

## Non obiettivi

- Nessuna modifica a gameplay, bilanciamento, wave, UI o audio.
- Nessun ray tracing o path tracing *(scelta mia)*.
- Nessun asset a pagamento.
- Nessun multiplayer o altro fuori dal product brief.

## Anti-obiettivi (il lavoro è fallito se)

- Primitive o mesh provvisorie vengono presentate come risultato finale.
- Un asset o un effetto è dichiarato completato senza essere implementato e verificato in un Player.
- Le immagini di riferimento (screenshot di giochi commerciali) finiscono nel gioco o nel repository.
- Dopo la migrazione il gioco attuale non è più completabile.

## Vincoli

- Unity `6000.6.12f1`; HDRP `17.6.0` è incluso nell'Editor.
- HDRP è in manutenzione: Unity non prevede nuove funzioni. Rischio accettato dall'utente con la richiesta; va in ADR-003.
- PC di verifica: i7-9700KF, RTX 2080 SUPER 8 GB, 32 GB RAM.
- Prestazioni: almeno 60 FPS a 1920×1080, preset High, misurati su Player *(scelta mia)*.
- Repository GitHub privato.

## Approcci considerati (asset)

L'utente ha scelto solo risorse gratuite.

| Approccio | Pro | Contro |
|---|---|---|
| **A. Pacchetti gratuiti Asset Store + materiali CC0** | Miglior resa gratuita | Stili da uniformare, conversioni, download a carico dell'utente |
| B. Solo CC0 | Licenze semplici, tutto versionabile | Pochi robot, armi e animazioni realistici |
| C. Kit modellato in Blender + CC0 | Coerenza e controllo | Più lavoro; non copre bene armi e robot |

**Scelto dall'utente: A, usando C solo per i pezzi che mancano.**

## Design

### 1. Migrazione HDRP
- Branch `feature/art-hdrp` da `develop`; la versione URP resta nella storia Git.
- `manifest.json`: via URP, dentro HDRP `17.6.0`. Gli altri package restano invariati se compilano; ogni incompatibilità va documentata.
- Da riscrivere: `ProjectSetup` (asset HDRP e quattro preset), `MaterialLibrary` (HDRP/Lit), materiali particellari in `PrefabBuilder`, post-processing e luci in `GameplayBuilder`, `ArenaBuilder`, `ArenaDressing`, test sulla render pipeline, crediti nel menu.
- L'arma in prima persona usa oggi il camera stacking di URP, che HDRP non offre: va sostituito con una Custom Pass o equivalente, senza compenetrazioni con i muri.
- Le luci HDRP usano unità fisiche: intensità ed esposizione vanno rifatte, non convertite a occhio.
- Il gioco attuale deve restare giocabile e leggibile; non riceve il nuovo look in Fase 1.

### 2. Documentazione
`CLAUDE.md`, `00`–`05`, `09`, `11`, `ASSET_REGISTER.md` (colonna compatibilità HDRP), agente `technical-artist`, `PROGRESS.md`, nuovo `ADR-003` che sostituisce ADR-001 per la pipeline, nuovo documento sulla pipeline asset, nuova checklist visiva.

### 3. Pipeline di importazione asset
1. **Selezione:** propongo una lista con link, autore, licenza, dimensione, versione Unity, pipeline supportata. Prezzo, licenza e contenuto si verificano sulla pagina prima di proporli.
2. **Acquisizione:** per l'Asset Store, l'utente aggiunge al proprio account e scarica dal Package Manager. Per i file CC0, chiedo l'ok indicando nome, fonte e dimensione.
3. **Posizione:** pacchetti Asset Store in `Assets/ThirdParty/`, esclusi da Git per i limiti di ridistribuzione *(scelta mia; conseguenza: un clone richiede di riscaricarli, seguendo il registro)*. File CC0 in `Assets/_Project/Art/CC0/`, versionati con Git LFS.
4. **Conversione:** materiali in HDRP/Lit con mask map (R metallic, G AO, B detail, A smoothness); normal map e spazio colore corretti; scala 1 unità = 1 m; pivot, collider, LOD.
5. **Regole automatiche:** un `AssetPostprocessor` imposta compressione e dimensioni (2K di default, 4K solo per hero asset); un validatore segnala materiali non HDRP, texture mancanti e asset non registrati.
6. **Registro:** nessun asset entra in una scena senza riga in `ASSET_REGISTER.md`.

### 4. Scena dimostrativa `SCN_Demo_Corridor`
- Un corridoio industriale con una sala terminale, percorribile in prima persona e con un percorso camera automatico.
- Contiene: architettura modulare, tubi, cavi, griglie, un'arma con mani in primo piano, almeno un robot, fumo, scintille.
- Generata e ricomponibile da script Editor dove possibile; riferisce prefab propri in `Assets/_Project/Prefabs/Demo/`.
- Non entra nell'ordine delle scene del gioco; ha una build separata per screenshot e misure *(scelta mia)*.

### 5. Materiali, luce, post-processing
- Materiali: metallo grezzo, verniciato usurato, pavimento a griglia con zone bagnate, gomma, cavi, vetro, emissivi; usura tramite decal.
- Luce: contrasto blu elettrico / arancio, area e spot light con ombre realtime, reflection probe.
- Effetti HDRP: volumetric fog con volumi locali, SSAO, SSR, contact shadows, bloom, tonemapping, color grading, vignette leggera, esposizione controllata.
- Particelle: Particle System; VFX Graph solo se il primo non basta *(scelta mia)*.
- Preset Low/Medium/High/Ultra: i preset bassi riducono gli effetti senza perdere leggibilità.

### 6. Checklist di qualità visiva
Per ogni voce un esito tra `PASS`, `FAIL`, `MISSING`, `NOT VERIFIED`, con prova (screenshot o misura). Aree: geometria (nessuna primitiva visibile), materiali, luce e ombre, atmosfera, effetti, armi e mani, robot e animazioni, leggibilità, prestazioni, licenze. Include confronto affiancato con i riferimenti.

## Se un asset manca

Per ogni elemento senza una fonte gratuita adeguata: prima provo a coprirlo con un pezzo modellato in Blender (installazione da approvare). Se resta sotto il livello, è marcato `MISSING` nella checklist e nel report; la scena non si dichiara completa su quel punto. Armi, mani e robot animati sono il rischio maggiore.

## Verifiche per chiudere la Fase 1

- Compilazione senza errori; test EditMode e PlayMode passati.
- Build Windows del gioco e smoke vittoria/sconfitta passati.
- Build della scena demo avviata; screenshot e tempi di frame registrati.
- Checklist compilata.
- Approvazione visiva dell'utente.

## Ordine di lavoro

Migrazione → documentazione e pipeline → lista asset e download → materiali, luci, post-processing → scena demo → checklist e verifiche. La migrazione non dipende dagli asset e può partire subito.

## Lasciato a chi implementa

Struttura degli script, tecnica per l'arma in prima persona, valori di luce ed esposizione, layout del corridoio.

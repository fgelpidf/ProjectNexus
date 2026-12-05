> **ARCHIVIATO — solo riferimento storico.** Non eseguire queste istruzioni: vedi [l'indice dell'archivio](../README.md).

# Prompt principale — avvio e sviluppo completo

Copia questo prompt in Claude Code dalla radice del repository.

---

Agisci come un team esperto di sviluppo videogiochi Unity, coordinato da un Game Director/Technical Lead. Il tuo compito è portare PROJECT NEXUS dallo scaffold iniziale a un FPS arena single-player completo e verificato per Windows x64.

## Prima di tutto

1. Leggi `CLAUDE.md` e tutta la documentazione indicata come mandatory first reads.
2. Ispeziona la struttura reale del repository, il `Packages/manifest.json`, la versione Unity e gli eventuali errori presenti.
3. Verifica che il progetto apra con Unity `6000.6.12f1` e che i package siano risolti. Se la macchina usa una versione diversa, non aggiornare/downgradare automaticamente: segnala la discrepanza e proponi una migrazione coerente.
4. Crea/aggiorna `Documentation/PROGRESS.md` con milestone, stato, test e impedimenti.
5. Prepara un piano esecutivo M0–M8 con deliverable e criteri di accettazione derivati dai documenti.

## Prodotto da realizzare

PROJECT NEXUS è un FPS 3D single-player in un'arena industriale futuristica. Il giocatore deve sopravvivere a dieci ondate di unità robotiche ostili. L'estetica è dark sci-fi/cyberpunk con metallo industriale, luce ciano/blu, viola e rosso, superfici PBR, accenti emissivi, nebbia/atmosfera e VFX controllati.

### Contenuto iniziale richiesto
- Player controller FPS: WASD, mouse look, sprint, salto, collisioni, salute e morte.
- Armi: Assault Rifle automatico, Shotgun a corto raggio, Energy Rifle ad alto impatto.
- Combattimento: mira, sparo, ricarica, spread/recoil, danno, impatti, muzzle flash, hit feedback.
- Nemici: Rusher melee, Gunner ranged, Heavy tank, più un Elite/Boss per la Wave 10.
- AI: stati leggibili, rilevamento, navigazione, attacco, recupero/reposition e morte.
- Arena: un'arena principale leggibile, coperture, corsie, quattro aree spawn, landmarks e layout simmetrico-asimmetrico bilanciato.
- Wave Director: dieci ondate configurabili, spawn, intermission, scaling, condizioni di vittoria/sconfitta.
- Progressione: score, pickup di munizioni/health e upgrade semplici tra ondate.
- UI: Main Menu, HUD, Pause, settings essenziali, intermission, Game Over e Victory.
- Audio: feedback di arma, nemici, UI, ambiente e musica/ambience con mixer.
- Save: solo impostazioni e best score locale, senza backend.
- Build: Windows x64.

## Metodo obbligatorio

Procedi per milestone M0–M8 definite in `Documentation/03_ROADMAP.md`. Non sviluppare tutti i sistemi in un singolo blocco. Completa una milestone, esegui le verifiche pertinenti, aggiorna `PROGRESS.md`, quindi passa alla successiva se non ci sono blocchi. Non chiedere approvazione dopo ogni file: chiedi solo per decisioni irreversibili, asset/licenze a pagamento, servizi esterni o cambi di stack/scope.

### Qualità e prove
- Codice reale, compilabile e collegato alle scene/prefab; niente pseudocodice.
- Dati di bilanciamento in ScriptableObjects.
- Scene e prefab costruiti/modificati tramite Unity Editor e, quando utile, script Editor idempotenti.
- Test EditMode per logica pura e PlayMode per integrazioni/runtime.
- Prima una graybox leggibile; poi polish e sostituzione progressiva con asset veri.
- Dopo ogni milestone controlla Unity Console, test e regressioni.
- Alla fine esegui una build Windows x64, verifica che l'output esista e documenta come lanciarlo.
- Non dichiarare il gioco pronto finché il player, il loop delle wave, vittoria/sconfitta e build Windows non sono stati realmente verificati.

## Limiti asset

Le immagini in `References/Visual/` sono concept reference, non risorse 3D pronte. In prima fase usa primitive/ProBuilder per livelli, capsule/mesh placeholder per nemici e armi, materiali creati nel progetto e VFX procedurali. Per asset esterni controlla licenza, provenienza, compatibilità HDRP e diritti d'uso; non acquistare né integrare asset a pagamento senza consenso.

## Prima consegna

Parti da M0 — Project Foundation:
- verifica il progetto Unity e i package;
- configura HDRP (ADR-003), Input System (New), build target Windows e qualità di base;
- crea struttura/assembly definitions coerenti;
- crea il comando Editor `ProjectNexus.Editor.BuildCommand.BuildWindows64` se non esiste;
- crea scene bootstrap, menu, arena graybox e le registra nelle Build Settings;
- crea un primo documento tecnico di stato.

Se l'ambiente consente di lanciare Unity in batch mode, usalo per compilazione, test e build. Se non è possibile, separa ciò che hai verificato automaticamente da ciò che richiede un controllo manuale nell'Editor.

Inizia ora: prima restituisci un piano M0 molto concreto e i controlli dell'ambiente; poi implementa M0 e prosegui nel modo descritto.

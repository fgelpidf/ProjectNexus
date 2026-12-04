# PROJECT NEXUS — Claude Code Starter Kit

Starter kit per avviare lo sviluppo di un FPS 3D single-player per Windows, ambientato in un'arena sci-fi futuristica.

> **Importante:** questo archivio è un repository di avvio, non un videogioco già compilato. Contiene specifiche, decisioni tecniche, scaffolding Unity, configurazioni per Claude Code, script di build/test e riferimenti visivi. Claude Code dovrà implementare il gameplay, creare e verificare scene/prefab, integrare gli asset e produrre la build.

## Specifiche in sintesi

- **Nome:** PROJECT NEXUS
- **Genere:** FPS Arena Survival, single-player
- **Piattaforma:** Windows x64
- **Engine:** Unity 6.6.12f1 (`6000.6.12f1`)
- **Rendering:** Universal Render Pipeline (URP)
- **Linguaggio:** C#
- **Input:** Unity Input System
- **AI navigation:** Unity AI Navigation / NavMesh
- **Prototipazione livelli:** ProBuilder
- **Assistente di sviluppo:** Claude Code
- **Direzione artistica:** dark sci-fi, industriale, neon blu/ciano, viola e rosso

## Apri il progetto

1. Installa **Unity Hub**.
2. Da Unity Hub installa **Unity 6000.6.12f1**. Aggiungi **Windows Build Support (IL2CPP)**; aggiungi Visual Studio/VS Code come editor di codice se non li hai già configurati.
3. Estrai l'archivio mantenendo la cartella `PROJECT-NEXUS-STARTER`.
4. In Unity Hub seleziona **Add > Add project from disk** e scegli la cartella `PROJECT-NEXUS-STARTER`.
5. Apri il progetto e attendi il completamento del Package Manager e dell'import iniziale.
6. Apri la stessa cartella in Claude Code (terminale: `claude`).
7. Copia il contenuto di `PROMPT_START_HERE.md` nella sessione Claude Code, oppure chiedi a Claude di leggere quel file e iniziare da M0.

Se Unity segnala che un package non è disponibile, non sostituire versioni a caso: chiedi a Claude di verificare la versione compatibile con l'Editor installato e aggiornare `Packages/manifest.json` in modo coerente.

## Perché URP e non HDRP?

Per un nuovo titolo Unity, il kit usa URP. La strategia tecnica Unity pubblicata nel 2026 indica URP come pipeline su cui concentrare l'evoluzione, mentre HDRP è mantenuta principalmente per stabilità. URP consente comunque un risultato Advanced usando illuminazione ben progettata, materiali PBR, Shader Graph, post-processing, decals e VFX mirati. Il passaggio a HDRP resta possibile, ma va trattato come decisione architetturale consapevole, non come default.

## Cosa c'è nello ZIP

- `CLAUDE.md`: istruzioni persistenti per Claude Code.
- `.claude/`: regole, agenti specializzati e skill.
- `Documentation/`: product brief, GDD, architettura, roadmap, criteri di accettazione e linee guida artistiche/tecniche.
- `Assets/`: struttura Unity iniziale, assembly definition e comando Editor per la build Windows.
- `Packages/manifest.json`: dipendenze dichiarate per Unity 6000.6.
- `Tools/`: script PowerShell per controlli ambiente, test e build.
- `References/Visual/`: tavola e immagini concettuali per arena, armi, nemici, mappa e HUD.
- `PROMPT_START_HERE.md`: prompt principale pronto da usare in Claude Code.

## Prima sessione consigliata

Non chiedere a Claude di generare tutto il gioco in un'unica risposta senza verifiche. Chiedigli di eseguire le milestone in sequenza, compilando e testando ciascun incremento. Le immagini in `References/Visual` sono riferimenti di direzione artistica: **non sono modelli 3D, texture PBR o asset di produzione**.

## Riferimenti ufficiali

- Unity 6000.6.12f1: https://unity.com/releases/editor/whats-new/6000.6.12f1
- Unity release support: https://unity.com/releases/unity-6/support
- Unity 6.6 Manual: https://docs.unity.com/en-us/engine/6000.6/manual
- URP: https://docs.unity3d.com/Packages/com.unity.render-pipelines.universal/
- Input System 1.20.1: https://docs.unity.com/en-us/engine/6000.6/manual/packages-list/packages-all/pack-safe/com-unity-inputsystem
- AI Navigation 2.0.17: https://docs.unity.com/en-us/engine/6000.6/manual/packages-list/packages-all/pack-safe/com-unity-ai-navigation
- ProBuilder 6.1.4: https://docs.unity.com/en-us/engine/6000.6/manual/packages-list/packages-all/pack-safe/com-unity-probuilder
- Claude Code memory / CLAUDE.md: https://code.claude.com/docs/en/memory
- Claude Code subagents: https://code.claude.com/docs/en/sub-agents
- Claude Code skills: https://code.claude.com/docs/en/skills

## Stato iniziale

- [x] Requisiti di prodotto e direzione artistica definiti.
- [x] Stack e versioni iniziali dichiarati.
- [x] Struttura repository predisposta.
- [x] Configurazione Claude Code predisposta.
- [x] Script di test/build predisposti.
- [ ] Progetto Unity compilato nell'ambiente locale.
- [ ] Scene e prefab di gioco implementati.
- [ ] Gameplay completato e verificato in Play Mode.
- [ ] Build Windows verificata.

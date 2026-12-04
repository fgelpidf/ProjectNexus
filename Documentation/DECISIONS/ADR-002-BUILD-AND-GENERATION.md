# ADR-002 — Backend, contenuti generati e diagnostica

- **Status:** Accepted
- **Date:** 2026-12-04

## Decisioni

1. **Backend Mono per 0.1.0.** Sulla macchina di build mancano il modulo Windows IL2CPP e il toolchain C++. Da rivedere prima di una distribuzione pubblica.
2. **Scene, prefab, materiali, texture, mesh, audio e dati sono generati da script Editor idempotenti** (`ProjectNexus.EditorTools.ProjectGenerator.GenerateAll`). Nessuno YAML modificato a mano, nessun asset di terzi. Gli asset di bilanciamento ricevono i default solo alla creazione.
3. **Azioni di input definite in codice** (`PlayerInputReader`) con l'Input System: un solo punto di verità e test con input simulato tramite `IPlayerInput`. La rimappatura richiederà di spostarle in un asset `.inputactions`.
4. **AudioMixer creato via reflection sull'API Editor**, perché Unity non espone un'API pubblica. È il punto più fragile in caso di aggiornamento dell'Editor.
5. **Autopilota smoke nell'assembly runtime** (`Diagnostics/`), inattivo senza `-nexusSmoke <cartella>`. Usa un profilo separato. Valutare se escluderlo da una build pubblica.
6. **Namespace degli strumenti:** `ProjectNexus.EditorTools` (non `ProjectNexus.Editor`, per non collidere con il namespace `UnityEditor.Editor`).
7. **Nessun GameManager monolitico:** `RunController` coordina solo lo stato della run; UI collegata tramite eventi e lettura di stato.

# 02 — Architettura tecnica

## Stack deciso

| Area | Scelta |
|---|---|
| Engine | Unity `6000.6.12f1` |
| Language | C# supportato dal runtime/compilatore Unity |
| Render pipeline | HDRP `17.6.0` (ADR-003) |
| Input | Input System `1.20.1` |
| Enemy navigation | AI Navigation `2.0.17` |
| Level grayboxing | ProBuilder `6.1.4` |
| UI | uGUI + TextMeshPro (UI Toolkit ammesso per menu se motivato) |
| VFX | Particle System inizialmente; Shader Graph; VFX Graph solo se necessario |
| Audio | Audio Mixer + AudioSource |
| Tests | Unity Test Framework (EditMode/PlayMode) |
| Target build | Standalone Windows x64 |
| AI coding | Claude Code |

## Principi

- **Composition over inheritance:** componenti piccoli, con responsabilità singola.
- **Data-driven:** ScriptableObjects per configurazioni di gameplay e bilanciamento.
- **Presentation decoupled:** HUD e audio reagiscono a eventi/interfacce, non possiedono logica di combattimento.
- **Explicit ownership:** chi crea un oggetto ne gestisce anche il lifetime o lo affida a un sistema esplicito.
- **Testability:** la logica di wave, danno, score e cooldown deve essere separabile da scene/UI dove possibile.
- **No premature architecture:** introdurre un pattern solo se riduce complessità reale.

## Moduli previsti

### Core
- Bootstrap e scene flow.
- GameState / GameFlowController.
- Eventi di dominio essenziali.
- Save settings e best score.

### Player
- PlayerController (CharacterController o implementazione equivalente motivata).
- PlayerInputReader (Input System).
- PlayerCameraRig.
- PlayerHealth.
- PlayerWeaponHandler.

### Combat
- IDamageable / DamageInfo.
- DamageResolver o servizio semplice.
- Hit detection e layer matrix documentati.
- Feedback: impact, hit marker, audio, camera kick.

### Weapons
- WeaponDefinition (ScriptableObject).
- WeaponRuntime/WeaponController.
- Fire modes: automatic, semi-auto, pellet/burst se serve.
- Ammo/reload state.
- Weapon view model e animazioni separate dalla logica dati.

### Enemies
- EnemyDefinition (ScriptableObject).
- EnemyHealth.
- EnemyBrain con state machine esplicita.
- EnemyMovement basato su NavMeshAgent.
- EnemyAttack / telegraph / cooldown.
- EnemySpawner/EnemyFactory con pooling quando utile.

### Waves
- WaveDefinition (ScriptableObject).
- WaveDirector con state machine e cap spawn.
- SpawnPoint registry.
- Difficulty scaling configurabile.
- Intermission / upgrade selection.

### Arena
- Arena scene e bounds.
- Spawn volumes/points.
- NavMesh bake e ostacoli.
- Cover / traversal / pickups.

### UI & Audio
- HUD presenter.
- Main menu, pause, results.
- Audio event routing e mixer snapshots.

## Diagramma di dipendenze

```mermaid
flowchart TD
  Bootstrap --> GameFlow
  GameFlow --> WaveDirector
  GameFlow --> UIFlow
  GameFlow --> AudioService
  WaveDirector --> SpawnDirector
  SpawnDirector --> EnemyFactory
  EnemyFactory --> EnemyBrain
  PlayerController --> PlayerHealth
  PlayerController --> WeaponHandler
  WeaponHandler --> WeaponRuntime
  WeaponRuntime --> DamageResolver
  EnemyBrain --> DamageResolver
  DamageResolver --> IDamageable
  WaveDirector --> ScoreService
  PlayerHealth --> HUDPresenter
  WeaponHandler --> HUDPresenter
  WaveDirector --> HUDPresenter
```

## Naming

- Namespace radice: `ProjectNexus`.
- ScriptableObject: `*Definition` o `*Config`.
- Eventi: nomi evento espliciti, evitare `OnSomething` come classi generiche.
- Prefab: `PF_` (es. `PF_Enemy_Rusher`).
- Scene: `SCN_` (es. `SCN_Arena_SectorA`).
- Materiali: `MAT_`, texture `T_`, VFX `VFX_`, audio `SFX_` / `AMB_`.

## Assembly definitions

Separare almeno:
- `ProjectNexus.Runtime`
- `ProjectNexus.Editor`
- `ProjectNexus.Tests.EditMode`
- `ProjectNexus.Tests.PlayMode`

Le dipendenze devono essere direzionali: runtime non deve referenziare editor/test.

## Scenes

- `SCN_Bootstrap`: inizializzazione e caricamento.
- `SCN_MainMenu`: menu.
- `SCN_Arena_SectorA`: gameplay arena.

## Configurazione e runtime

Non mutare ScriptableObject condivisi come stato runtime. Copiare i dati necessari in uno stato runtime per ogni sessione. Evitare static state non resettato tra Play Mode e restart.

## Decisioni escluse

- No ECS/DOTS nella prima versione.
- No multiplayer/netcode.
- No backend/database.
- No framework DI esterno.
- No sistema di modding o Addressables prima che servano.

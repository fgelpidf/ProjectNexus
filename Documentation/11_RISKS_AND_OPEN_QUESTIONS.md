# 11 — Rischi e decisioni da confermare

| Rischio/domanda | Impatto | Trattamento |
|---|---|---|
| Pipeline rendering | HDRP è in manutenzione, senza nuove funzioni | Scelta registrata in ADR-003; rivalutare a ogni upgrade dell'Editor |
| Hardware target minimo | influenza risoluzione, luci e VFX | Definire dopo primo profiling |
| Asset art/animazioni | immagini concept non sono modelli/rig | graybox poi asset creati o licenziati |
| AI pathfinding | NavMesh su catwalk/ostacoli può complicarsi | arena iniziale a un livello, testare pathfinding |
| Scope creep | multiplayer/campagna può rallentare la release | escluso dalla v1 |
| Build pipeline | IL2CPP toolchain richiede moduli Unity | installare Windows Build Support IL2CPP e validare |
| Claude non può sempre operare GUI | alcune verifiche richiedono Editor/utente | script Editor idempotenti + passaggi manuali chiari |

## Open decisions

- Hardware minimo e target quality preset.
- Gamepad nella v1 o post vertical slice.
- Visual style definitivo per armi/robot dopo primo blockout.
- Origine degli asset finali: Blender custom, asset store, generazione procedurale o mix.
- Durata target di una run completa.

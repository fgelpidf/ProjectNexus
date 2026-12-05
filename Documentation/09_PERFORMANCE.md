# 09 — Performance & Scalability

## Target da fissare

Obiettivo: almeno 60 FPS a 1920×1080, preset High, su Player con RTX 2080 SUPER (i7-9700KF, 32 GB). Non dichiarare raggiunto il target finché non è stato misurato su hardware reale e con build Player, non solo in Editor.

## Misurazione

- Unity Profiler: CPU, GPU, memory, rendering, physics e audio.
- Frame Debugger per draw calls e state changes.
- Profiler build su player standalone.
- Test con wave alta e numero massimo nemici simultanei.
- Registrare configurazione macchina, risoluzione, preset e scena.

## Regole

- Evitare Instantiate/Destroy ripetuti in combattimento; valutare pool per nemici, projectile e VFX.
- Limitare luci realtime/shadow caster.
- LOD per props e nemici complessi.
- Occlusion culling solo se la geometria e il layout lo giustificano.
- Texture 2K come default per props, 4K solo per hero assets o viste ravvicinate motivate.
- Usare compressione texture e formati appropriati a Windows.
- Evitare Update inutili e allocazioni per frame.
- Profilare prima di ottimizzare.

## Quality levels

Prevedere Low / Medium / High / Ultra con risoluzione ombre, post-processing, render scale, texture quality e VFX density configurabili. Gameplay-critical effects devono restare visibili su preset ridotti.

## HDRP

- Low disattiva SSR e contact shadows; le ombre crescono da 512 a 4096 tra Low e Ultra.
- Voci da profilare: volumetric fog, ombre punctual, SSR, trasparenze di fumo e scintille.

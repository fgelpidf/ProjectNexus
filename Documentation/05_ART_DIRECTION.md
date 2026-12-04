# 05 — Art Direction / Visual Bible

## Identità visiva

Dark sci-fi industriale, arena ad alta leggibilità, dettagli meccanici credibili e accenti emissivi usati per guidare il giocatore. La palette non deve trasformare tutto in neon: la luce emissiva è un accento, mentre superfici e silhouette restano leggibili.

## Palette guida

| Ruolo | Colore | HEX |
|---|---|---|
| Background/ombra | Midnight Navy | `#071321` |
| Strutture | Gunmetal | `#182632` |
| Metallo freddo | Steel | `#52616C` |
| Primary emissive | Cyan | `#00C8FF` |
| Secondary emissive | Violet | `#8A42FF` |
| Alert/damage | Red | `#FF3E4D` |
| Text/highlight | Ice | `#EAF4F8` |
| Caution | Amber | `#F5A623` |

## Materiali

- PBR metal/roughness.
- Metallo scuro con bordi usurati e variazione roughness.
- Vetro tecnico, pannelli verniciati, gomma/grip, cavi, griglie, pavimenti bagnati.
- Emission map solo su segnaletica, reactor, weapon energy, warning lights.
- Evitare emissive e bloom eccessivi che cancellano i dettagli.

## Illuminazione URP

- Mix di luci baked e realtime con budget controllato.
- Volume/post-processing: Bloom contenuto, Color Adjustments, Tonemapping e Vignette leggera.
- Volumetria/nebbia solo con tecnica URP compatibile e testata; non dare per scontato che l'effetto HDRP sia disponibile.
- Probe e reflection per metalli dove necessario.
- Le luci gameplay-critical devono restare leggibili anche a quality preset medio.

## Silhouette nemici

- Rusher: basso/compatto, postura in avanti, nucleo rosso visibile.
- Gunner: umanoide medio, arma e sensori laterali, postura stabile.
- Heavy: largo e pesante, piastre corazzate, nucleo torace rosso.
- Warden: boss più alto e distinto, silhouette centrale e leggibile, attacchi con telegraph luminosi.

## Armi

- Assault Rifle: forma compatta modulare, ciano per indicatori/energia.
- Shotgun: canna/camere robuste, accenti rossi/ambra.
- Energy Rifle: canale energetico viola, silhouette più lunga, carica visibile.

## Regole UX visiva

- Nemico, pickup e proiettili ostili devono distinguersi dallo sfondo.
- Rosso comunica pericolo/danno, ciano feedback positivo/energia, ambra interazione/attenzione.
- Non usare solo il colore: silhouette, animazione e audio devono duplicare l'informazione.
- HUD pulito, leggibile e non eccessivamente invasivo.

## Uso dei riferimenti

`References/Visual/` contiene immagini generate come concept reference. Non sono asset con topology, UV, rig, collision mesh o licenza di un marketplace. Servono come guida per mood, palette, silhouette e composizione.

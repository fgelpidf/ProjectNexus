# 05 — Art Direction / Visual Bible

## Identità visiva

FPS sci-fi realistico: corridoi industriali futuristici, metallo usurato, dettagli meccanici credibili, fumo, scintille, armi dettagliate e nemici robotici. Il contrasto principale è **blu elettrico contro arancio**; l'emissivo guida il giocatore senza trasformare tutto in neon.

## Riferimenti

Le immagini in `GraphicExample/` (non versionate: sono screenshot di giochi commerciali) sono il bersaglio di qualità. Guida: 1, 2, 5, 6. L'immagine 3, più stilizzata, vale solo per la composizione; la 4 per scintille, fuoco ed emissivi sui robot.

## Palette guida

| Ruolo | Colore | HEX |
|---|---|---|
| Background/ombra | Midnight Navy | `#071321` |
| Strutture | Gunmetal | `#182632` |
| Metallo freddo | Steel | `#52616C` |
| Luce primaria fredda | Electric Blue | `#1E7BFF` |
| Luce primaria calda | Industrial Orange | `#FF7A1A` |
| UI / energia | Cyan | `#00C8FF` |
| Energy rifle | Violet | `#8A42FF` |
| Alert/damage | Red | `#FF3E4D` |
| Text/highlight | Ice | `#EAF4F8` |
| Caution | Amber | `#F5A623` |

## Materiali

- PBR metal/roughness.
- Metallo scuro con bordi usurati e variazione roughness.
- Vetro tecnico, pannelli verniciati, gomma/grip, cavi, griglie, pavimenti bagnati.
- Emission map solo su segnaletica, reactor, weapon energy, warning lights.
- Evitare emissive e bloom eccessivi che cancellano i dettagli.

## Illuminazione HDRP

- Luci in unità fisiche con esposizione fissa (`LightingUtil.Exposure`, EV100 6,7).
- Area e spot light con ombre realtime; budget controllato. Reflection probe per i metalli.
- Volume: volumetric fog con volumi locali, SSAO, SSR, contact shadows, bloom contenuto, tonemapping ACES, color grading, vignette leggera.
- Nessun ray tracing o path tracing.
- Le luci critiche per il gameplay restano leggibili anche in preset Low (senza SSR e contact shadows).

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

## Interfaccia (dal 2026-12-05)

Bersaglio: `References/Visual/09_HUD_REDESIGN_TARGET.jpg`, solo come direzione: nessuna parte dell'immagine è usata nel gioco. La palette della UI è separata da quella 3D e vive in `UI_Theme.asset`:

| Ruolo | HEX |
|---|---|
| Background | `#050B16` |
| Cyan (struttura, focus) | `#13DFFF` |
| Electric | `#168BFF` |
| Magenta (salute, accento) | `#D946EF` |
| Text / TextDim | `#EAF7FF` / `#8BA7BC` |
| Success / Warning / Danger | `#36E6A0` / `#FFB547` / `#FF365D` |

Font: Orbitron (titoli), Rajdhani (testo e numeri), Share Tech Mono (dati), Liberation Sans come ripiego. Pannelli 9-slice con angoli tagliati, cornice a visiera identica in HUD, menu e finestre. Nessun bloom sulla UI in overlay e nessun blur realtime: il bagliore è disegnato negli sprite.

## Uso dei riferimenti

`References/Visual/` contiene immagini generate come concept reference. Non sono asset con topology, UV, rig, collision mesh o licenza di un marketplace. Servono come guida per mood, palette, silhouette e composizione.

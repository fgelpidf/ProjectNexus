# ADR-003 — Passaggio a HDRP

- **Status:** Accepted
- **Date:** 2026-12-05
- **Sostituisce:** ADR-001 per la sola render pipeline

## Contesto

Il proprietario del progetto ha chiesto una resa vicina ai riferimenti in `GraphicExample/`, indicando HDRP.

## Decisione

- HDRP `17.6.0` (incluso nell'Editor 6000.6.12f1) al posto di URP.
- Luci in unità fisiche, esposizione fissa EV100 6,7, profili Volume.
- L'arma in prima persona usa una Custom Pass (`ViewModelPass`): HDRP non ha camera stacking.
- Particelle, tracer e trail usano lo shader di progetto `ProjectNexus/AdditiveParticle`, perché HDRP/Unlit ignora i colori per vertice.
- Gli emissivi hanno esposizione peso 0, così i colori della palette restano costanti.

## Conseguenze

- Unity mantiene HDRP senza prevedere nuove funzioni: https://unity.com/topics/render-pipelines-strategy-for-2026
- Il preset Low non riduce più la risoluzione di rendering (URP usava 0,75).
- Dimensione della build e tempi di compilazione shader aumentano.

## Compatibilità package

Versioni risolte in `Packages/packages-lock.json`.

| Package | Versione | Esito |
|---|---|---|
| com.unity.render-pipelines.high-definition | 17.6.0 | Compila; porta core, shadergraph, visualeffectgraph e high-definition-config 17.6.0 |
| com.unity.ai.navigation | 2.0.17 | Test PlayMode passati |
| com.unity.inputsystem | 1.20.1 | Test passati |
| com.unity.probuilder | 6.1.4 | **Incompatibilità parziale:** tre shader Editor `Hidden/ProBuilder/*PickerURP` danno errore perché includono file URP. Il progetto non usa ProBuilder per i contenuti generati. Mantenuto; da rimuovere se la selezione in Editor risultasse compromessa |
| com.unity.ugui | 2.6.0 | UI verificata nei test; gli shader TMP per URP risultano non supportati (attesi quelli HDRP) |
| com.unity.test-framework | 1.8.0 | OK |

Resta in `GraphicsSettings` una voce orfana per le impostazioni globali URP: non ha effetti.

# HDRP Fase 2 — il gioco completo con il nuovo aspetto

## Richiesta
L'utente (2026-12-05): la grafica della demo va bene; il gioco completo deve funzionare come prima (sparare, dieci ondate) ma con quella grafica. La demo è stata percepita come lenta e non si può sparare: è una panoramica, non il gioco.

## Regola principale
Il gameplay non cambia: stessi collider ambientali, NavMesh, gate, pickup, valori di armi, nemici e ondate. Cambia la presentazione.

## Approcci
1. **Rivestire l'arena esistente** (scelto): rischio basso, bilanciamento e test restano validi.
2. Rifare il livello a forma di corridoio e sala come la demo: più fedele, ma cambia il gioco, contro "come prima".

## Parti
- **Arena:** pavimento e pareti con i moduli dei pacchetti, soffitto chiuso, coperture come casse, reattore dettagliato, cavi, usura, fumo, scintille; luci blu/arancio, nebbia volumetrica e post-processing della demo, schiariti quanto serve a leggere i nemici.
- **Armi:** mani e fucile della demo. Assault: SCAR. Energy: SCAR con finitura violacea. Shotgun: l'arma del pacchetto mani. Rinculo, ricarica e cambio restano procedurali; fiammata con le texture del pacchetto.
- **Nemici:** Gunner = Sentry Robot; Rusher, Heavy, Warden = Mech a tre taglie e tinte, con animazione di cammino. Hitbox adattate alla sagoma, punto debole sempre sporgente e luminoso.
- **Ripiego:** senza `Assets/ThirdParty` i generatori producono l'aspetto precedente a primitive.

## Vincoli
60 fps o più a 2560×1440 High sulla macchina di verifica (monitor dell'utente). Nessun asset nuovo, nessun costo.

## Verifica
Test EditMode e PlayMode, build, smoke God/Normal/Idle, screenshot dal player.

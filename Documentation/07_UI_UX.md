# 07 — UI / UX

Un solo linguaggio visivo per HUD, menu, impostazioni, crediti, pausa, scelta upgrade e risultati. Testi in gioco in inglese.

## Architettura

- uGUI + TextMesh Pro; scene e prefab (`Assets/_Project/Prefabs/UI`) generati dagli script in `Assets/_Project/Editor/Ui`. Non modificarli a mano: si rigenerano con `.\Tools\Unity.ps1 -Task Generate`.
- Runtime in `Assets/_Project/Scripts/UI`: `Theme`, `Widgets`, `Hud`, `Screens`.
- `UiTheme` (ScriptableObject) contiene colori, font, dimensioni testo, spaziature, tempi di animazione e sprite. Le modifiche fatte nell'Inspector sopravvivono alla rigenerazione. Le coordinate dei singoli layout restano nei builder.
- La UI legge il gioco tramite proprietà ed eventi esistenti. Logica pura testata in EditMode: bussola, radar, obiettivi, coda notifiche.

## HUD in partita

| Zona | Modulo | Contenuto |
|---|---|---|
| Alto sinistra | Mission | Obiettivo derivato dallo stato della run, wave n/10, nemici |
| Alto centro | Bussola | Cardinali (N = +Z), marcatore e distanza di nodo scudo, Warden o nemico più vicino |
| Alto destra | Rank | Wave, barra delle wave completate, punteggio, combo |
| Basso sinistra | Radar e salute | Radar orientato alla visuale (30 m, oltre sul bordo); salute segmentata con stato critico sotto il 35% a colore, testo e icona; chip upgrade |
| Basso destra | Arma | Nome, sagoma, caricatore, riserva, AUTO/SEMI, slot 1-3 |
| Centro | Mirino | Dispersione, hit marker, direzione del danno, ricarica, avvisi, countdown |
| Centro e destra | Notifiche | Un banner per volta con priorità, più un elenco di massimo quattro eventi |
| Sotto la bussola | Boss | Nome, fase, stato dello scudo, istruzione |

Non si mostrano dati che il gioco non ha: niente scudo del giocatore (la riga è predisposta e nascosta), granate, rank, XP o missioni inventate.

## Menu

- Main Menu: New Run, Options, Credits, Quit; riquadro con record, versione.
- Settings (condivise con la pausa): CONTROLS, VIDEO, AUDIO, INTERFACE. Applicazione immediata, salvataggio alla chiusura.
- Pause: Resume, Options, Restart Run, Main Menu; riepilogo wave, punteggio, eliminazioni, upgrade.
- Intermission: tre carte con titolo, descrizione e livello; click o tasti 1/2/3.
- Results: Victory e Game Over distinti per colore, testo e movimento; wave, punteggio, eliminazioni, accuracy, tempo, nuovo record.

## UX rules

- Ogni controllo ha un focus visibile (colore, bagliore e marcatore) ed è raggiungibile da tastiera; tornando indietro il focus torna al pulsante di partenza.
- Esc chiude prima le impostazioni, poi la pausa o i crediti.
- Cursore libero in menu e bloccato in gioco.
- Le animazioni di menu e finestre usano tempo non scalato e non bloccano l'input; il glitch è riservato a Warden, wave finale e Game Over.
- L'informazione non dipende dal solo colore (forme diverse sul radar, testi e icone sugli stati).
- Canvas Scaler 1920×1080, match 0,5; dimensione interfaccia 80–130%.

## Verifica

`.\Tools\Smoke-Build.ps1 -Mode Tour -Width 2560 -Height 1440 -UiScale 1.3` fotografa tutte le schermate in `Artifacts/Smoke`. Il tour elimina i nemici con danno diretto: serve alle immagini, non al bilanciamento. Esiti in `PROGRESS.md`.

# 04 — Acceptance Criteria

## Regole generali

- Nessun errore di compilazione Unity.
- Nessun errore critico in Console nei flussi testati.
- Le scene si aprono e le dipendenze sono assegnate.
- Nessuna feature dichiarata DONE senza prova ripetibile.
- Test EditMode/PlayMode per la logica critica.

## Criteri per sistema

### Player
- WASD muove relativamente alla direzione della camera.
- Mouse look non produce gimbal/rotazioni incontrollate.
- Sprint modifica velocità e si interrompe nelle condizioni previste.
- Salto funziona da terra e non si riattiva in aria senza doppio salto esplicito.
- Collisioni impediscono di attraversare pareti/ostacoli.
- Escape gestisce pausa/cursor state coerentemente.

### Combat
- Arma spara solo se ha munizioni e non è in reload/cooldown.
- Reload non duplica o perde munizioni.
- DamageInfo ha sorgente, valore e tipo, se necessari.
- Target che riceve danno aggiorna salute e muore una sola volta.
- Hit detection rispetta layer mask e non colpisce il player/arma stessa.

### Enemy AI
- Enemy naviga solo se NavMesh valida.
- Rusher fa telegraph prima di applicare danno.
- Gunner rispetta distanza e cooldown.
- Heavy comunica gli attacchi pesanti e ha finestra di recupero.
- Enemy morto non attacca e non viene contato due volte.

### Waves
- Una wave parte una sola volta.
- Non si passa alla wave successiva finché il conteggio dei nemici vivi non è zero e gli spawn pendenti non sono terminati.
- Nessun spawn fuori navmesh o dentro il player.
- Il cap nemici attivi viene rispettato.
- Pause congela timer/spawn/AI secondo policy.
- Wave 10 può concludersi solo dopo sconfitta del Warden e supporti richiesti.

### UI / Persistence
- HUD riflette salute, arma, munizioni, wave e nemici rimanenti.
- Pause disabilita input di gameplay e mostra UI.
- Restart pulisce stato, eventi, pool e contatori.
- Settings e best score persistono fra sessioni.

### Release
- La build è prodotta per Windows x64.
- L'eseguibile avvia la scena corretta.
- Non richiede Unity Editor installato sulla macchina di test.
- Il test manuale smoke copre menu, gameplay, pause, morte, victory e uscita.

## Qualità visiva

- La checklist `14_VISUAL_QA_CHECKLIST.md` ha un esito e una prova per ogni voce.
- Nessuna primitiva o asset provvisorio presentato come finale; ciò che manca è `MISSING`.
- La direzione visiva si chiude solo con l'approvazione dell'utente sugli screenshot di un Player.

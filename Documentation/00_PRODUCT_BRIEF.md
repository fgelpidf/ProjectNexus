# 00 — Product Brief

## Visione

PROJECT NEXUS è un FPS arena survival in terza? No: la visuale è **prima persona**. Il giocatore affronta ondate crescenti di robot ostili in un complesso industriale sci-fi. L'esperienza deve essere leggibile, reattiva e gratificante: movimento preciso, feedback immediato delle armi, nemici riconoscibili e pressione crescente.

## Piattaforma e pubblico

- Piattaforma primaria: Windows 10/11 x64.
- Modalità: single-player offline.
- Target iniziale: giocatori PC interessati a FPS arcade/survival.
- Input primario: tastiera e mouse; gamepad da valutare dopo il vertical slice.

## Pilastri di design

1. **Combat feel:** spari, danni, hit feedback e ricariche devono essere soddisfacenti.
2. **Readable combat:** silhouette, VFX, suoni e telegraph dei nemici distinguibili anche nel caos.
3. **Wave pressure:** ogni ondata cambia la pressione senza diventare ingiusta.
4. **Arena flow:** l'arena deve incentivare movimento, rotazione e uso delle coperture, non il campeggio in un angolo.
5. **Scalable production:** prima graybox giocabile, poi asset artigianali/esterni verificati.

## Direzione artistica

FPS sci-fi realistico in HDRP: vedi `05_ART_DIRECTION.md`.

## Scope v1

Incluso:
- 1 arena principale (Sector A / Reactor Hall).
- 10 ondate e 1 elite finale.
- 3 armi principali.
- 3 archetipi base di nemici + 1 elite.
- Main Menu, HUD, pause, intermission, Game Over, Victory.
- Salvataggio locale delle impostazioni e best score.
- Build Windows x64.

Escluso:
- Multiplayer/coop/PvP.
- Account, backend, cloud save e leaderboard online.
- Monetizzazione, shop e DLC.
- Campagna narrativa multi-livello.
- Supporto console/mobile.

## Definition of Done del prodotto

Il gioco è considerato consegnabile quando un utente può avviare la build Windows, iniziare una partita, muoversi e sparare, combattere tutti gli archetipi, completare le dieci ondate oppure morire, usare menu/pausa, salvare impostazioni/best score, e quando i flussi principali superano test e smoke test manuale.

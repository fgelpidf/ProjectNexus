# 14 — Checklist di qualità visiva

Esiti ammessi: `PASS`, `FAIL`, `MISSING`, `NOT VERIFIED`. Ogni voce ha una prova. Una voce non provata è `NOT VERIFIED`.

## Compilazione del 2026-12-05 — gioco, `SCN_Arena_SectorA` (Fase 2)

Prove: screenshot dello smoke della build a 2560×1440 High (`Artifacts/Smoke/God/`, non versionati). Giudizi visivi: autore dell'implementazione, su fermi immagine.

| Area | Voce | Esito | Prova / motivo |
|---|---|---|---|
| Geometria | Nessuna superficie graybox visibile | PASS | EditMode `Arena_ShowsNoGrayboxSurfaces` |
| Geometria | Varietà dei moduli | FAIL | Pannelli di parete e casse molto ripetuti |
| Luce | Contrasto blu / arancio | FAIL | Dominante blu e viola, arancio debole |
| Armi | Arma in primo piano e fiammata | PASS | Combattimento wave 4 |
| Mani | Mani credibili in prima persona | FAIL | Quasi fuori quadro |
| Robot | Nemici con modello e animazione di cammino | PASS | EditMode `Enemy_WearsAnAnimatedRobot_ThatFitsItsHitbox`; PlayMode `Rusher_WalksOnScreen_WhileItChases` |
| Leggibilità | Nemici distinguibili a distanza | FAIL | A distanza media i robot sono piccoli e poco contrastati |
| Prestazioni | 2560×1440 High ≥ 60 fps | PASS | media 98–108 fps in wave 9 |
| Approvazione | Approvazione visiva dell'utente | NOT VERIFIED | In attesa |

## Compilazione del 2026-12-05 — scena `SCN_Demo_Corridor`

Ambiente: Unity 6000.6.12f1, HDRP 17.6.0, i7-9700KF, RTX 2080 SUPER, 32 GB, 1920×1080, preset High, vsync off.
Prove: `Artifacts/DemoCapture/view1..4.png` e `report.txt` (`.\Tools\Capture-Demo.ps1`; non versionati). Giudizi visivi: autore dell'implementazione, su screenshot fermi.

| Area | Voce | Esito | Prova / motivo |
|---|---|---|---|
| Geometria | Nessuna primitiva di Unity visibile | PASS | EditMode `DemoScene_HasNoPrimitiveMeshes`; view1–4 |
| Geometria | Dettagli industriali: tubi, cavi, grate | PASS | view1–2 (cavi, corrimani, pavimento a pannelli) |
| Geometria | Console e terminali nella sala finale | MISSING | view3–4: nessun modello adeguato nei pacchetti importati |
| Geometria | Varietà: nessuna ripetizione evidente, soffitto leggibile | FAIL | Logo "THE ARK" ripetuto; alto della sala nero e piatto (view3–4) |
| Materiali | Nessun materiale rosa o senza texture | PASS | view1–4; il validatore segnala solo due vetri a tinta unita (`Glass.mat`, `M_AIM_GLASS_SCOPE.mat`) |
| Materiali | Metallo usurato | FAIL | Decal di sporco presenti ma deboli: pareti troppo pulite rispetto al riferimento 1 |
| Materiali | Pavimento riflettente / bagnato | PASS | view1–2 |
| Luce | Contrasto blu elettrico / arancio | PASS | view1–4 |
| Luce | Ombre realtime, reflection probe | NOT VERIFIED | Configurate in `DemoBuilder`; nessun confronto acceso/spento |
| Luce | SSAO, SSR, contact shadows | NOT VERIFIED | Abilitati in `VOL_Demo`; nessun confronto acceso/spento |
| Atmosfera | Volumetric fog | PASS | view3–4 |
| Atmosfera | Color grading, bloom, ACES | PASS | view1–4 (aloni sulle luci, dominante fredda con accenti caldi) |
| Effetti | Scintille | PASS | view2 |
| Effetti | Fumo | FAIL | Pennacchi appena percepibili |
| Effetti | Fiammata di sparo, proiettili, fuoco | MISSING | La demo non spara |
| Armi | Arma realistica e dettagliata in primo piano | PASS | Fucile SCAR (view1–4); in sala resta quasi in controluce |
| Mani | Mani/guanti credibili in prima persona | FAIL | La mano destra è quasi fuori quadro; il braccio sinistro è ripiegato perché la sua posa è per la spada |
| Armi | Animazioni di ricarica e sparo | MISSING | Solo la posa di attesa |
| Robot | Nemici robotici realistici | FAIL | Mech stilizzato e torretta su zampe (view2–4) |
| Robot | Robot umanoide realistico | MISSING | Nessun candidato gratuito adeguato |
| Robot | Animazioni fluide | NOT VERIFIED | Clip di attesa in loop; movimento non controllato a vista |
| Leggibilità | Nemici distinguibili dallo sfondo | FAIL | Mech leggibile (view3–4); la torretta nel corridoio è una sagoma scura (view2) |
| Prestazioni | High 1080p, 4 punti di vista | PASS | 106–153 fps medi, frame peggiore 10,9 ms, 0 errori |
| Prestazioni | Preset Low / Medium / Ultra nella demo, Profiler | NOT VERIFIED | Non eseguiti |
| Licenze | Ogni pacchetto ha una riga nel registro | PASS | `ASSET_REGISTER.md`, sei pacchetti gratuiti |
| Esplorazione | Movimento libero a mano (WASD) | NOT VERIFIED | Solo punti di vista automatici |
| Approvazione | Approvazione visiva dell'utente | NOT VERIFIED | In attesa |

## Confronto con i riferimenti (`GraphicExample/`, solo direzione artistica)

| Riferimento | Cosa si avvicina | Cosa manca |
|---|---|---|
| 1 — corridoio arancio/rosso con mech | Corridoio modulare, cavi, scintille, mech rosso | Densità di dettagli meccanici, usura, luci di segnalazione, mani e arma in grande |
| 2 — combattimento nel portale in controluce | Nebbia volumetrica, silhouette del fucile | Fonte in controluce forte, nemici umanoidi, spari, esplosione |
| 5 — sala blu con reattore | Dominante blu, atmosfera fredda | Macchinario centrale, archi elettrici, tubature a soffitto |
| 6 — corridoio ambra con terminali | Contrasto caldo, profondità | Schermi, personaggi, foschia calda densa, arma ravvicinata |

**Giudizio complessivo:** il corridoio si avvicina alla direzione richiesta; sala finale, mani, robot ed effetti **non** raggiungono ancora la qualità dei riferimenti. La grafica del gioco è trattata nella sezione Fase 2 qui sopra.

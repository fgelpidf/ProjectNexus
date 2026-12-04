# 06 — Level Design: Sector A / Reactor Hall

## Obiettivo

Un'arena chiusa, leggibile, con percorsi multipli e landmark centrale. Il giocatore deve ruotare per gestire attacchi da più direzioni senza perdere orientamento.

## Dimensioni graybox iniziali

- Area utile: circa 64 × 64 metri.
- Altezza centrale: 16–20 metri.
- Reactor centrale come landmark, non deve occludere tutto il campo visivo.
- Due livelli/catwalk opzionali solo se l'AI e il percorso giocatore li supportano senza pathfinding fragile.
- Quattro zone spawn esterne, fuori vista diretta all'ingresso del player.
- Sei/otto coperture medio-grandi, alternate tra corsie e zone aperte.

## Layout

- Centro: reactor core illuminato, copertura circolare parziale.
- Nord/Sud: ingressi di servizio e passaggi secondari.
- Est/Ovest: corsie larghe per flanking e line-of-sight Gunner.
- Angoli: spawn gates con luce rossa/ambra e telegraph prima dell'ingresso.
- Perimetro: percorso ad anello che evita dead-end permanenti.

## Regole spawn

- Spawn points separati da player start e pickup.
- Controllare NavMesh.SamplePosition e distanza minima player.
- Evitare spawn nella visuale immediata/linea di tiro.
- Usare un breve warning/telegraph e audio per preannunciare l'ingresso.
- Cap simultaneo e budget per wave per evitare picchi incontrollati.

## Regole di combattimento

- Coperture bloccano colpi, ma non creano aree completamente sicure.
- Almeno due vie d'uscita da ogni zona di scontro.
- Nessun corridoio troppo stretto per Heavy e Player.
- Le aree di pickup non devono essere spawn camp.
- Il boss deve avere spazio sufficiente per telegraph e movimento.

## Graybox first

Usare ProBuilder o primitive Unity con materiali temporanei. Non creare props dettagliati prima di aver verificato flow, tempi di attraversamento, line-of-sight, spawn e pathfinding.

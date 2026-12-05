> **ARCHIVIATO — solo riferimento storico.** Non eseguire queste istruzioni: vedi [l'indice dell'archivio](../README.md).

# Parti da qui

## 1. Installazione

Installa Unity Hub e Unity Editor `6000.6.12f1`, includendo Windows Build Support (IL2CPP). Git è necessario per il versionamento; Git LFS è consigliato per file binari di grandi dimensioni (FBX, WAV, PSD, BLEND e texture).

Unity 6000.6.12f1 è una release Supported, non LTS. Alla data di preparazione del kit (4 dicembre 2026) è la release Unity 6 corrente pubblicata il 3 dicembre 2026. La linea 6000.3 è la LTS. Per un progetto appena avviato si usa qui la release corrente; se il team desidera congelare lo stack su una LTS, registrare la scelta in un ADR e riallineare Editor e pacchetti.

## 2. Apri Unity

In Unity Hub > Add > Add project from disk, seleziona questa cartella. Non aprire la cartella `Assets`: va selezionata la radice contenente `Assets`, `Packages` e `ProjectSettings`.

Al primo avvio Unity scarica i package dichiarati e genera i file locali/cache. Attendi che la Console sia priva di errori di compilazione prima di proseguire.

## 3. Apri Claude Code

Apri un terminale PowerShell nella cartella del progetto:

```powershell
claude
```

Nella sessione chiedi a Claude di leggere `CLAUDE.md`, `Documentation/` e `PROMPT_START_HERE.md`, quindi avviare M0.

## 4. Come lavorare

- Una milestone alla volta.
- Ogni milestone deve avere criteri di accettazione verificabili.
- Prima prototipo graybox, poi asset e rifinitura visiva.
- Nessun asset a pagamento o dipendenza commerciale senza approvazione.
- Niente commit che contengano `Library/`, `Temp/`, `Obj/` o build locali.
- Non dichiarare una funzione completata solo perché il codice è stato scritto: va compilata e testata nell'Editor/Player.

## 5. Comandi PowerShell

Configura la variabile d'ambiente `UNITY_EDITOR` con il percorso di `Unity.exe`, ad esempio:

```powershell
$env:UNITY_EDITOR = 'C:\Program Files\Unity\Hub\Editor\6000.6.12f1\Editor\Unity.exe'
```

Controllo ambiente:

```powershell
.\Tools\Check-Environment.ps1
```

Test EditMode:

```powershell
.\Tools\Test-Unity.ps1 -TestPlatform EditMode
```

Build Windows x64 (dopo che Claude ha creato e registrato le scene nella Build Settings):

```powershell
.\Tools\Build-Windows.ps1
```

## 6. Non confondere scaffold e gioco finito

Questo kit non contiene un `.exe`, modelli 3D riggati, animazioni finali o audio commerciale. Contiene materiale sufficiente a specificare il lavoro e avviare Claude Code su un progetto Unity predisposto. La consegna del gioco richiede implementazione, importazione/creazione asset, test in Play Mode e build sul PC locale.

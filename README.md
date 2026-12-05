# PROJECT NEXUS

FPS arena survival single-player in un reattore sci-fi: sopravvivi a dieci wave e sconfiggi il Warden.

**Stato (0.1.0):** giocabile dall'inizio alla fine e verificato in automatico; non ancora validato con un playtest manuale, grafica e audio procedurali. Dettagli, prove e problemi noti in [Documentation/PROGRESS.md](Documentation/PROGRESS.md).

## Avvio della build

Dopo la build, dalla cartella del progetto:

```powershell
.\Builds\Windows\PROJECT-NEXUS.exe
```

Per copiare il gioco su un altro PC copia tutta `Builds/Windows`, esclusa la cartella `PROJECT-NEXUS_BackUpThisFolder_ButDontShipItWithYourGame`.

Requisiti: Windows x64 con GPU DirectX. I requisiti minimi non sono stati misurati; verificato solo su i7-9700KF, RTX 2080 SUPER, 32 GB.

## Comandi

| Azione | Tasto |
|---|---|
| Movimento | WASD o frecce |
| Mira / fuoco | Mouse / tasto sinistro |
| Scatto | Shift sinistro |
| Salto (evita le onde d'urto) | Spazio |
| Ricarica | R |
| Cambio arma | 1, 2, 3 o rotella |
| Avvia la wave successiva | Invio |
| Scelta upgrade | Clic oppure 1, 2, 3 |
| Pausa | Esc o P |

Sensibilità, inversione Y, FOV, volumi, dimensione interfaccia, qualità, risoluzione e fullscreen sono in **Options**. Il profilo (impostazioni e best score) è salvato in `%USERPROFILE%\AppData\LocalLow\ProjectNexus\PROJECT NEXUS\profile.json`.

## Sviluppo

Richiede Unity `6000.6.12f1`. Imposta il percorso dell'Editor:

```powershell
$env:UNITY_EDITOR = 'C:\Program Files\Unity\Hub\Editor\6000.6.12f1\Editor\Unity.exe'
```

Rigenera scene, prefab e contenuti:

```powershell
.\Tools\Unity.ps1 -Task Generate
```

Test (a Editor chiuso):

```powershell
.\Tools\Test-Unity.ps1 -TestPlatform EditMode
```

```powershell
.\Tools\Test-Unity.ps1 -TestPlatform PlayMode
```

Build Windows x64:

```powershell
.\Tools\Build-Windows.ps1
```

Prova automatica della build (si apre e si chiude da sola; modalità `Normal`, `God` o `Idle`):

```powershell
.\Tools\Smoke-Build.ps1 -Mode Normal
```

## Struttura

- `Assets/_Project/Scripts` — gameplay, UI, audio, salvataggio.
- `Assets/_Project/Editor` — generatori e build.
- `Assets/_Project/Data` — bilanciamento (armi, nemici, wave, upgrade, pickup).
- `Assets/Tests` — EditMode e PlayMode.
- `Documentation` — specifiche, ADR, stato di avanzamento.
- `References/Visual` — solo riferimento artistico, mai usato nel gioco.

I documenti superati (starter kit, piani conclusi) sono in [Documentation/Archive](Documentation/Archive/README.md), solo come storico.

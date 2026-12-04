# 10 — Build & Release

## Build target

- Platform: Windows.
- Architecture: x86_64.
- Scene order: Bootstrap, MainMenu, Arena (o flow equivalente documentato).
- Configurazione release: non-development build.
- Backend: scegliere IL2CPP per la release dopo verifica; Mono può essere usato per iterazione/debug se motivato.

## Build automation

- Comando Editor: `ProjectNexus.EditorTools.BuildCommand.BuildWindows64`.
- Script PowerShell: `Tools/Build-Windows.ps1`.
- Output predefinito: `Builds/Windows/PROJECT-NEXUS.exe`.

## Pre-release checklist

- Unity Console senza errori.
- Tutte le scene abilitate nelle Build Settings.
- Tutti i riferimenti prefab/scene risolti.
- EditMode e PlayMode test verdi.
- Smoke test build standalone.
- Nessun asset senza licenza chiara.
- Versione e changelog aggiornati.
- README controlli e requisiti.
- Verificare avvio e chiusura su macchina senza Unity Editor, se possibile.

## Non includere nel repository

`Library/`, `Temp/`, `Obj/`, `Logs/`, `Builds/` (salvo artefatto release separato), file temporanei IDE e cache.

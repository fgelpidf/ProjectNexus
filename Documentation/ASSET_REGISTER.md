# Asset Register

Record every third-party or externally generated production asset before it enters the build.

| Asset | Path | Source/URL | Author/vendor | License | Version | HDRP | Download | Modifications | Approved |
|---|---|---|---|---|---|---|---|---|---|
| Liberation Sans (font TMP Essentials) | `Assets/TextMesh Pro` | Pacchetto Unity `com.unity.ugui` | Red Hat / Liberation Fonts; risorse TMP di Unity | SIL OFL 1.1 (font); licenza Unity per le risorse | ugui 2.6.0 | Sì | Con l'Editor | Nessuna | Incluso con l'Editor, gratuito |
| Texture, mesh, materiali | `Assets/_Project/Art`, `Assets/_Project/Materials` | Generati dagli script Editor del progetto | Progetto | Del progetto | 0.1.0 | Sì | Generati | — | Placeholder, non asset finali |
| Effetti e musica WAV | `Assets/_Project/Audio/Generated` | Sintetizzati da `SoundSynth` | Progetto | Del progetto | 0.1.0 | — | Generati | — | Placeholder, non audio finale |

Concept art generated for this starter kit is stored under `References/Visual/` and is not a production asset.

La colonna `Path` è usata dal validatore (`Project Nexus/Assets/Validate`): ogni cartella sotto `Assets/ThirdParty` e `Assets/_Project/Art/CC0` deve comparire in una riga. `Download` indica come riottenere l'asset dopo un clone.

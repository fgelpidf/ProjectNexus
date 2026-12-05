# 12 — Pipeline di importazione degli asset

Solo risorse gratuite, con licenza che permetta l'uso nella build del gioco.

## 1. Selezione
Ogni candidato in `13_ASSET_SHORTLIST.md` riporta link, autore, licenza, prezzo, dimensione, versione Unity e pipeline. Ciò che non è verificato sulla pagina è marcato `NON VERIFICATO`.

## 2. Acquisizione
- **Asset Store:** l'utente aggiunge il pacchetto al proprio account e lo scarica dal Package Manager.
- **CC0:** download solo dopo ok esplicito, indicando nome file, fonte e dimensione.

## 3. Posizione
| Origine | Cartella | Git |
|---|---|---|
| Asset Store | `Assets/ThirdParty/<pacchetto>/` | Escluso (non ridistribuibile) |
| CC0 | `Assets/_Project/Art/CC0/<raccolta>/` | Versionato, immagini in Git LFS |

## 4. Conversione
- Da un `.unitypackage` si estraggono solo i file grafici con i rispettivi `.meta` (i GUID restano): niente script, scene demo o audio di terzi.
- Menu `Project Nexus/Assets/Inventory`: rapporto di materiali, shader, modelli e clip in `Artifacts/AssetInventory.txt`.
- `MaterialConverter.ConvertProject` porta i materiali non HDRP in `HDRP/Lit` (additivi in `ProjectNexus/AdditiveParticle`).
- Materiali in `HDRP/Lit` (Edit > Rendering > Materials > Convert per materiali Built-in).
- Mask map HDRP: R metallic, G AO, B detail mask, A smoothness (`MaskMapPacker`).
- Albedo in sRGB; mask, roughness, metallic e AO in lineare; normal importate come Normal Map.
- 1 unità = 1 m; pivot alla base o sulla griglia modulare; collider semplici; LOD per props e nemici.

## 5. Regole automatiche
- Suffissi texture: `_Albedo`, `_Normal`, `_Mask`, `_Roughness`, `_Metallic`, `_AO`, `_Hero`.
- `ExternalTexturePostprocessor` (solo cartelle esterne): massimo 2048, 4096 per i nomi con `_Hero`, compressione HQ.
- Menu `Project Nexus/Assets/Validate`: pacchetti non registrati, materiali non HDRP, materiali Lit senza base colour map.

## 6. Registro
Nessun asset entra in una scena senza una riga in `ASSET_REGISTER.md`, con la cartella tra apici inversi nella colonna `Path`.

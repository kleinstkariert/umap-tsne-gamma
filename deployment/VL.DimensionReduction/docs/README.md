# VL.DimensionReduction

NuGet package layout for vvvv Gamma 7.2.

## Nodes

- `CsvFeatureLoader` — load CSV → labels + flat feature spread
- `DimensionReducer` — unified 2D/3D/4D + colors
- `Embed2D`, `Embed3D`, `Embed4D` — dimension-specific outputs

## Pack

```powershell
..\..\scripts\pack_vl_dimred.ps1
```

See repo root `README.md` for wiring and CSV notes.

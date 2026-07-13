# Gamma test patches

From repo root:

```powershell
powershell -ExecutionPolicy Bypass -File .\scripts\install_gamma.ps1
```

Add **Dependencies → Files →** `lib\VL.DimensionReduction.dll` (not Nugets).

| Patch | What it tests |
|-------|----------------|
| `Embed3D_CsvTest.vl` | `CsvFeatureLoader` → `DimensionReducer` on sample CSV |
| `Sebstest_NotWorking.vl` | Your scratch patch — re-wire after API change (see below) |

Bang **Reload CSV**, then **Compute**.

## If your patch shows red / broken nodes

After the API simplification, update wiring:

1. **CsvFeatureLoader** `File Path` expects **IO Path** — remove `ToString` between path pad and loader.
2. Wire **Features** (FeatureMatrix) from loader to reducer — **not** Row/Feature Count, and not a Spread.
3. Delete old `Embed2D` / `Embed3D` / `Embed4D` nodes — use `DimensionReducer` only.
4. Rebuild DLL (`install_gamma.ps1`) and restart Gamma if pins look wrong.

Large CSVs: features auto-pruned to 300 columns; UMAP/t-SNE PCA-preprocess to 50 dims. **Compute can take ~1–2 min** for 3400 rows — watch **Is Computing** and **Compute Error**.

## Test patch structure

Patches must use an **Application** process node (like NBody tests). A flat canvas without Application can poison Gamma with `__AdaptiveImplementations__` compile errors.

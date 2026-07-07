# Gamma test patches

From repo root:

```powershell
powershell -ExecutionPolicy Bypass -File .\scripts\build_deploy.ps1
```

| Patch | What it tests |
|-------|----------------|
| `Embed3D_CsvTest.vl` | `CsvFeatureLoader` (AutoAll) → `Embed3D` on `data/samples/billionaires_minimal.csv` |

Bang **Reload CSV**, then **Compute**. Exclude `x;y;z;ID` so layout comes from metadata, not existing coordinates.

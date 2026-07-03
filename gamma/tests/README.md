# Gamma test patches

Deploy DLL first: `scripts\build_deploy.ps1` from repo root (**quit Gamma** before building).

| Patch | What it tests |
|-------|----------------|
| `Embed3D_CsvTest.vl` | `CsvFeatureLoader` → `Embed3D` on `data/samples/billionaires_minimal.csv` |

Open the patch, bang **Reload CSV**, then bang **Compute**. Check **Is Ready** and **Positions** spread.

For 3D rendering, wire **Positions** to your Stride/Fuse point pipeline (see mass-of-money-nbod test patches).

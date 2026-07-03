# VL.DimensionReduction — PCA, t-SNE, UMAP for vvvv Gamma

CSV-driven dimensionality reduction for **Schaufler Mass of Money** and related wealth / entity datasets. Target: **vvvv Gamma 7.2** (VL.Core **2025.7.2**).

## What it does

Load heterogeneous CSV tables (Forbes billionaires, companies, ETFs, …), extract numeric features, and embed them with:

| Method | Library | Notes |
|--------|---------|-------|
| **PCA** | MathNet.Numerics SVD | Linear baseline, fast |
| **t-SNE** | Accord.MachineLearning (Barnes–Hut) | Non-linear layout; perplexity pin |
| **UMAP** | [UMAP](https://www.nuget.org/packages/UMAP) (C#) | Good for mixed entity point clouds |

Output nodes:

| Node | Output |
|------|--------|
| `Embed2D` | `Spread<Vector2>` |
| `Embed3D` | `Spread<Vector3>` |
| `Embed4D` | `Spread<Vector4>` (XYC + W) and `Spread<Color4>` hue from 4th component |
| `DimensionReducer` | All of the above in one compute pass |

Supporting node: `CsvFeatureLoader` — parses CSV into flat feature spreads.

## Quick start (dev)

```powershell
scripts\build_deploy.ps1    # quit Gamma first
```

Register in Gamma: **Dependencies → Files →** `lib\VL.DimensionReduction.dll`

### Example patch wiring

```
[CsvFeatureLoader]
  File Path → your.csv
  Column Mode → AutoNumeric (or NamedColumns: "NetWorth")
  Label Column → Name
  Reload → bang once

[Embed3D]
  Features / Sample Count / Feature Dimensions ← loader
  Method → UMAP | TSNE | PCA
  Standardize → true
  Normalize Output → true
  Compute → bang
  Positions → Fuse / Stride point render
```

Sample CSV: `data/samples/billionaires_minimal.csv` (subset of Forbes joined data).

**AutoNumeric** skips `ID`, `Name`, `x/y/z`, `industries`, `connections`, etc. For Forbes, the default feature is usually `NetWorth` only — use **NamedColumns** with `NetWorth` or add engineered numeric columns to your CSV.

## NuGet package

```powershell
scripts\pack_vl_dimred.ps1
# → deployment\output\VL.DimensionReduction.0.1.0-alpha.nupkg
```

Source-nuget: add `deployment/VL.DimensionReduction/` as a Gamma package repository (needs `.nuspec` + `.vl`).

Publishing: [Gray Book — Publishing](https://thegraybook.vvvv.org/reference/extending/publishing.html)

## Pins (embedding nodes)

| Pin | Default | Meaning |
|-----|---------|---------|
| Method | PCA | PCA / TSNE / UMAP |
| Standardize | true | Z-score features before embedding |
| Normalize Output | true | Map each output axis to 0…1 |
| Seed | 0 | UMAP random seed |
| Perplexity | 30 | t-SNE perplexity |
| Max Iterations | 0 | UMAP epochs (0 = library default) |
| Neighbors | 15 | UMAP nearest neighbors |
| Min Dist | 0.1 | Reserved for future UMAP tuning |
| Compute | bang | Re-run embedding |

## Related work

- N-body sim package: [mass-of-money-nbod](https://github.com/kleinstkariert/mass-of-money-nbod)
- Agent handoff notes: `../nbod-agent-handoff/`
- [t-SNE paper (van der Maaten & Hinton)](https://www.jmlr.org/papers/volume9/vandermaaten08a/vandermaaten08a.pdf)
- [UMAP paper (McInnes et al.)](https://arxiv.org/pdf/1802.03426)

## Roadmap

- [ ] Categorical / graph feature encoding (connections, industries)
- [ ] Entity-type column for mixed billionaires + companies + ETFs
- [ ] Async compute + progress pin for large N
- [ ] Help patches in package `help/`

## License

MIT

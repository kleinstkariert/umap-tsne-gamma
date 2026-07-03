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

---

## Install in Gamma 7.2

Three ways to use the library — pick one.

### Option A — File reference (development, fastest)

Best while editing C# in this repo.

1. **Quit Gamma** (unlocks the DLL).
2. Build and deploy:

   ```powershell
   scripts\build_deploy.ps1
   ```

3. In your `.vl` document: **Dependencies** (top bar) → **Files** → add  
   `lib\VL.DimensionReduction.dll` (absolute or relative path).
4. Nodes appear under category **DimensionReduction**.

### Option B — Local folder as NuGet source (package layout, no publish)

Best for testing the `.nupkg` layout before pushing to nuget.org.

1. Build the package:

   ```powershell
   scripts\pack_vl_dimred.ps1
   ```

   This copies the DLL into `deployment/VL.DimensionReduction/lib/net8.0-windows/` and creates  
   `deployment/output/VL.DimensionReduction.0.1.0-alpha.nupkg`.

2. In Gamma: **Settings** → **NuGet** → **Package sources** → **Add**  
   - Name: `Umap_TSNE_Gamma local`  
   - Source: full path to `deployment/VL.DimensionReduction`  
     (the folder that contains `VL.DimensionReduction.nuspec` and `VL.DimensionReduction.vl`)

3. In your patch: **Dependencies** → **NuGet** → search **VL.DimensionReduction** → Install.

4. Gamma loads `VL.DimensionReduction.vl`, which forwards to the DLL inside the package folder.

### Option C — Published NuGet (team / production)

After `nuget push` to nuget.org ([Gray Book — Publishing](https://thegraybook.vvvv.org/reference/extending/publishing.html)):

1. Gamma **Settings** → **NuGet** — ensure `nuget.org` is enabled.
2. **Dependencies** → **NuGet** → install **VL.DimensionReduction**.
3. No manual DLL path needed.

---

## Run the test patch

1. Complete **Option A** (file reference) or **Option B/C** (NuGet).
2. Open `gamma/tests/Embed3D_CsvTest.vl`.
3. If nodes are red with Option A, add `lib\VL.DimensionReduction.dll` to **this** document’s dependencies (the test patch also references `../../lib/VL.DimensionReduction.dll`).
4. Set **File Path** to `data\samples\billionaires_minimal.csv` (relative to repo root when opening from there).
5. Bang **Reload CSV** on the loader.
6. Set **Method** to `UMAP` (or `PCA` for a quick sanity check).
7. Bang **Compute**.
8. **Is Ready** should be true; **Sample Count** = 10; **Positions** is a `Spread<Vector3>`.

Wire **Positions** to Stride/Fuse for visualization (see `mass-of-money-nbod/gamma/tests/` for GPU point rendering patterns).

---

## Example wiring (your own patch)

```
[CsvFeatureLoader]
  File Path → your.csv
  Column Mode → AutoNumeric (or NamedColumns + "NetWorth")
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

Sample CSV: `data/samples/billionaires_minimal.csv`.

**AutoNumeric** skips `ID`, `Name`, `x/y/z`, `industries`, `connections`, etc. On the Forbes minimal file that usually leaves **NetWorth** as the only feature — use **NamedColumns** to pick specific columns, or add numeric columns to your CSV first.

---

## What t-SNE / UMAP actually need (not “any raw CSV”)

Your intuition is right for the **embedding step**: once each row is a **numeric feature vector**, PCA / t-SNE / UMAP compare those vectors and place points in 2D/3D so that similar rows sit near each other.

They do **not** read arbitrary text or graph strings by themselves. Each row must become numbers first:

| CSV column | Raw value | Usable as-is? | Typical encoding |
|------------|-----------|---------------|------------------|
| NetWorth | `701141591413` | yes | use directly (after standardize) |
| Name | `Elon Musk` | no | label only (for tooltips), not for embedding |
| industries | `social media/automotive/ai` | no | one-hot, embeddings, or keyword counts |
| connections | `4/395/87/1574` | no | parse to counts, graph degree, etc. |
| x, y, z | existing layout | optional | skip if you want a **new** layout from metadata |

So the pipeline is:

```
CSV  →  numeric feature matrix  →  PCA/t-SNE/UMAP  →  positions for rendering
         (loader / preprocessing)     (embedding)         (Embed2D/3D/4D)
```

**Labels** (`Name`, etc.) are for humans in the UI — they do not affect the cloud unless you convert them to numbers.

To combine billionaires + companies + ETFs in one cloud, you need a **shared feature schema** (same columns, sensible missing values) so every entity is one row × N numbers. That is what “extend the CSV loader” meant — not reading raw data for display, but **turning diverse columns into comparable features** before embedding.

---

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

---

## Build & pack commands

```powershell
scripts\build_deploy.ps1          # dev DLL → lib\
scripts\pack_vl_dimred.ps1        # NuGet → deployment\output\
```

---

## Related work

- N-body sim package: [mass-of-money-nbod](https://github.com/kleinstkariert/mass-of-money-nbod)
- Agent handoff notes: `../nbod-agent-handoff/`
- [Gray Book — Creating packages](https://thegraybook.vvvv.org/reference/extending/creating.html)
- [Gray Book — Publishing](https://thegraybook.vvvv.org/reference/extending/publishing.html)
- [t-SNE paper](https://www.jmlr.org/papers/volume9/vandermaaten08a/vandermaaten08a.pdf)
- [UMAP paper](https://arxiv.org/pdf/1802.03426)

## Roadmap

- [ ] Categorical / graph feature encoding (connections, industries)
- [ ] Entity-type column for mixed billionaires + companies + ETFs
- [ ] Async compute + progress pin for large N
- [ ] Help patches in package `help/`

## License

MIT

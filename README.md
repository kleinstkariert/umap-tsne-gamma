# VL.DimensionReduction — PCA, t-SNE, UMAP for vvvv Gamma

CSV-driven dimensionality reduction for **Schaufler Mass of Money** and related wealth / entity datasets. Target: **vvvv Gamma 7.2** (VL.Core **2025.7.2**).

## What it does

Load heterogeneous CSV tables (Forbes billionaires, companies, ETFs, …), turn every column into numeric features (numbers + tokenized text), and embed with:

| Method | Library | Notes |
|--------|---------|-------|
| **PCA** | MathNet.Numerics SVD | Linear baseline, fast |
| **t-SNE** | Accord.MachineLearning (Barnes–Hut) | Non-linear layout; perplexity pin |
| **UMAP** | [UMAP](https://www.nuget.org/packages/UMAP) (C#) | Good for mixed entity point clouds |

Output: one **`DimensionReducer`** node (2D / 3D / 4D + colors in one pass).

Optional helper: **`CsvFeatureLoader`** — CSV → feature matrix for embedding.

Optional helper: **`CsvCellLoader`** — CSV → `Spread<Spread<string>>` raw cells.

Optional helper: **`ClusterExpand`** — post-embed cluster inflate (real-time **Spread** slider; row order preserved; Cluster Ids use `-1` for none).

Optional helper: **`PointCloudPick`** — camera+mouse ray pick → Hit Index for metadata overlays.

---

## Before you run any script — open the repo root

All commands below assume your shell is in the **repository root** — the folder that contains `scripts\`, `src\`, and `README.md`.

**Full path on this machine:**

```
C:\Users\sebas\Nextcloud\_QUADRATURE\01_PROJECTS\01_Current\2026_Schaufler\_Dev\Umap_TSNE_Gamma
```

### Option 1 — Windows Terminal / PowerShell (recommended)

1. Open **Windows Terminal** or **PowerShell**.
2. Change directory:

   ```powershell
   cd "C:\Users\sebas\Nextcloud\_QUADRATURE\01_PROJECTS\01_Current\2026_Schaufler\_Dev\Umap_TSNE_Gamma"
   ```

3. Confirm you are in the right place — this should list `scripts`, `src`, `README.md`:

   ```powershell
   dir
   ```

### Option 2 — File Explorer

1. Navigate to the folder above in Explorer.
2. Click the address bar, type `powershell`, press Enter.  
   A PowerShell window opens **already in that folder**.

### Option 3 — cmd.exe

```cmd
cd /d "C:\Users\sebas\Nextcloud\_QUADRATURE\01_PROJECTS\01_Current\2026_Schaufler\_Dev\Umap_TSNE_Gamma"
dir
```

---

## PowerShell “running scripts is disabled” (ExecutionPolicy)

If you run `.\scripts\pack_vl_dimred.ps1` and see:

> cannot be loaded because running scripts is disabled on this system

Windows is blocking `.ps1` files. Use **one** of these:

### Quick one-off (what you used — fine for now)

```powershell
powershell -ExecutionPolicy Bypass -File .\scripts\pack_vl_dimred.ps1
```

Run this from the **repo root** (see above).

### Permanent fix for your user account (recommended)

```powershell
Set-ExecutionPolicy -Scope CurrentUser RemoteSigned
```

Then you can run scripts normally:

```powershell
.\scripts\pack_vl_dimred.ps1
```

`RemoteSigned` allows local scripts; downloaded scripts still need a signature. It does **not** require admin.

---

## Install in Gamma 7.2 (working path)

### Use DLL file reference — not VL Nugets

The `.nupkg` install path is **broken** on Gamma 7.2 (same `__AdaptiveImplementations__` error as `VL.NBody.CUDA`). See `../nbod-agent-handoff/umap-tsne-gamma-agent-handoff.md` (full session + NuGet roadmap).

#### 1. Recover if Gamma is broken

1. Quit Gamma  
2. Remove **VL.DimensionReduction** from **Dependencies → Nugets**  
3. Delete (optional): `%LOCALAPPDATA%\vvvv\gamma\nugets\VL.DimensionReduction.0.1.0-alpha`  
4. Restart Gamma; confirm core nodes (e.g. RandomSpread) work in a blank patch  

#### 2. Build DLL (quit Gamma first)

```powershell
powershell -ExecutionPolicy Bypass -File .\scripts\install_gamma.ps1
```

#### 3. Add to your patch

**Dependencies → Files → Add Existing** →  
`...\Umap_TSNE_Gamma\lib\VL.DimensionReduction.dll`

**Important:** Gamma loads dependency DLLs from the same `lib\` folder (`UMAP.dll`, `Accord*.dll`, `MathNet.Numerics.dll`). The deploy script copies them automatically — do not reference only the main DLL in isolation.

Nodes appear under **DimensionReduction**.

#### 4. Test patch

Open `gamma\tests\Embed3D_CsvTest.vl` → bang **Reload CSV** → **Compute**.

---

### Option B — NuGet pack (distribution experiments only)

`scripts\pack_vl_dimred.ps1` / `install_gamma_nuget.ps1` create a `.nupkg` and copy to `%LOCALAPPDATA%\vvvv\gamma\nugets\`.  
**Do not** enable **Dependencies → Nugets → VL.DimensionReduction** until Gamma precompile is implemented.

---

### Option C — Published NuGet (future)

Deferred until precompile pipeline works. See Gray Book publishing docs.

---

## Run the test patch

1. Run `install_gamma.ps1`, add **Files →** `lib\VL.DimensionReduction.dll` (not Nugets).
2. Open `gamma\tests\Embed3D_CsvTest.vl`.
3. Bang **Reload CSV** → **Compute**.

Wire **Positions** to Stride/Fuse for visualization.

---

## Example wiring

```
[CsvFeatureLoader]  (optional)
  File Path → IO Path pad
  Reload → bang
  → Features (FeatureMatrix), Row Count, Feature Count

[DimensionReducer]
  Features ← FeatureMatrix from loader (one wire — not Spread<float>)
  Method → UMAP | TSNE | PCA
  Output Dimensions → 2 | 3 | 4
  Compute → bang
```

Advanced options (standardize, perplexity, neighbors, seed, …) use sensible defaults inside the node.

---

## CSV columns → features (AutoAll, out of the box)

**Default mode is `AutoAll`:** every column is used except the label column and anything in **Exclude Columns**.

| Column content | How it becomes numbers |
|----------------|------------------------|
| `701141591413` (NetWorth) | single numeric feature |
| `social media/automotive/ai` | split on `/ , ; \|` → token features `industries:social media`, `industries:automotive`, … |
| `4/395/87/1574` | split → `connections:4`, `connections:395`, … |
| `Elon Musk` (Name) | **label only** (tooltips), not embedded |
| empty cell | 0 for that column’s features |

Each row becomes a **sparse numeric vector** (bag-of-tokens for text, values for numbers). UMAP / t-SNE / PCA then place points so rows with similar vectors sit near each other — e.g. billionaires sharing industries or connection IDs cluster together.

This is the same idea as [visualizing text embeddings with t-SNE](https://codesignal.com/learn/courses/text-representation-techniques-for-rag-systems-with-rust/lessons/visualizing-sentence-embeddings-with-t-sne-in-rust): text must be turned into numbers first. We use **token counts** (lightweight, no ML model). Neural sentence embeddings would be a future upgrade for richer semantics.

### Column modes

| Mode | Use when |
|------|----------|
| **AutoAll** | General CSV — numbers + text (default) |
| **AutoNumeric** | Legacy: only numeric columns, skip known text headers |
| **NamedColumns** | You pick columns explicitly (`NetWorth;industries`) |

### Excluding columns

**Exclude Columns** pin: semicolon-separated header names, e.g. `x;y;z;ID;url`  
Use this when a column should not influence the layout (existing positions, URLs, internal ids).

---

## Pins (`CsvFeatureLoader`)

| Pin | Type | Default | Meaning |
|-----|------|---------|---------|
| File Path | **Path** | — | CSV file (use IO Path pad, not String) |
| Has Header | bool | true | First row is header |
| Max Features | int | 300 | Cap after tokenization; **0 = no limit** |
| Separator | string | `,` | Field delimiter (first character; use `;` for semicolon CSVs) |
| Reload | bang | — | Load / reload file |

Outputs: `Features` (**FeatureMatrix**), `Row Count`, `Feature Count`, `Labels`, `Load Error`.

Large CSVs use **FeatureMatrix** (object reference) instead of a flat `Spread<float>` wire — Gamma cannot shuttle millions of floats between nodes.

### How features are built

1. **Every CSV column** is used except **`ID`** (row identifier only — feeds the `Labels` output, not the embedding).
2. **Numeric columns** (all cells parse as numbers) → one feature per column (`NetWorth`, `Age`, `x`, `y`, `z`, …).
3. **Text columns** (including `Name`) → split into **tokens**. Each distinct token becomes one feature, named `column:value` (e.g. `name:elon musk`, `industries:technology`). List cells split on `, ; / |` into multiple tokens.
4. **Pruning** — if tokenization yields more than **Max Features** (default 300), **all numeric features are kept** and the **most frequent** text tokens fill the rest. Set **Max Features** to **0** for no cap (production loads). Changing Max Features or Separator after a load re-parses automatically.
5. Empty or unparseable numeric cells → **0**.

For UMAP/t-SNE with >50 feature columns after pruning, a **PCA pre-pass to 50 dims** runs automatically before the non-linear embed.

## Pins (`CsvCellLoader`)

Raw string table — same idea as FileReader + SplitToLines + per-line Split, but one node with quote-aware CSV parsing.

| Pin | Type | Default | Meaning |
|-----|------|---------|---------|
| File Path | **Path** | — | CSV file |
| Has Header | bool | true | First row is header (still included in `Rows`; also on `Header` pin) |
| Separator | string | `,` | Field delimiter (first character used, e.g. `;` for European CSV) |
| Reload | bang | — | Load / reload file |

Outputs: `Rows` (**Spread&lt;Spread&lt;string&gt;&gt;**), `Header`, `Row Count`, `Column Count`, `Load Error`.

State is cached in the node until **Reload** (same role as a **Cache** region). Faster than patching FileReader + ForEach because parsing runs once in C# with proper quoted-field handling (commas inside `"..."` are not split).

## Pins (`DimensionReducer`)

| Pin | Default | Meaning |
|-----|---------|---------|
| Features | — | **FeatureMatrix** from `CsvFeatureLoader` (not a Spread) |
| Method | UMAP | PCA / TSNE / UMAP |
| Output Dimensions | 3 | 2, 3, or 4 |
| Compute | bang | Run embedding |

Outputs: `Positions 2D`, `Positions 3D`, `Positions 4D`, `Colors`, `Compute Error`, `Is Computing`, `Is Ready`.

Embedding runs on a **background thread** so the renderer stays responsive. `Is Computing` is true while a job is running; `Is Ready` is false until it finishes (previous positions stay visible during recompute).

## Pins (`ClusterExpand`)

Post-process after `DimensionReducer` — does **not** recompute t-SNE/UMAP. Wire expanded positions to viz / n-body; keep Colors / Labels / sizes from the original index.

| Pin | Default | Meaning |
|-----|---------|---------|
| Input Positions | — | `Positions 3D` from reducer |
| Spread | 1.5 | `1` = unchanged; `>1` opens dense clusters from their centroids |
| Grid Resolution | 16 | Occupancy grid per axis (like NBody cluster cells) |
| Min Count | 8 | Cells with fewer points stay unexpanded |
| Normalize Output | true | Re-fit to 0–1 after expand |

Outputs: `Positions` (same count/order), `Cluster Ids` (`-1` = sparse/unclustered, `0..N-1` = dense clusters), `Cluster Count`.

## Pins (`PointCloudPick`)

Ray-pick nearest point for overlays / metadata. Use the **same ViewProjection** matrix as the SceneWindow camera.

| Pin | Default | Meaning |
|-----|---------|---------|
| Positions | — | World (or camera-matched) point positions |
| View Projection | — | Camera ViewProjection matrix |
| Mouse | — | Normalized 0–1 (screen / SceneWindow style, Y down) |
| Pick Radius | 0.03 | Max distance from ray to point (in position units; ~0.03 for 0–1 embeds) |
| Enabled | true | Set false to skip / clear hit |

Outputs: `Hit Index` (`-1` = miss), `Hit Position`, `Hit Distance`, `Hit`.

Index matches CSV / Labels / Colors row order.

---

## Build & pack commands (from repo root)

```powershell
powershell -ExecutionPolicy Bypass -File .\scripts\install_gamma.ps1      # build DLL + file-ref instructions
powershell -ExecutionPolicy Bypass -File .\scripts\build_deploy.ps1        # build only
powershell -ExecutionPolicy Bypass -File .\scripts\pack_vl_dimred.ps1      # .nupkg (experimental)
```

---

## Related work

- N-body sim package: [mass-of-money-nbod](https://github.com/kleinstkariert/mass-of-money-nbod)
- [Gray Book — Creating packages](https://thegraybook.vvvv.org/reference/extending/creating.html)
- [Gray Book — Publishing](https://thegraybook.vvvv.org/reference/extending/publishing.html)
- [t-SNE paper](https://www.jmlr.org/papers/volume9/vandermaaten08a/vandermaaten08a.pdf)
- [UMAP paper](https://arxiv.org/pdf/1802.03426)

## Roadmap

- [x] Token-based text encoding (industries, connections, arbitrary CSV text)
- [ ] Neural text embeddings (optional richer semantics)
- [ ] Entity-type column for mixed billionaires + companies + ETFs
- [ ] Async compute + progress pin for large N
- [ ] Help patches in package `help/`

## License

MIT

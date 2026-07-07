# VL.DimensionReduction — PCA, t-SNE, UMAP for vvvv Gamma

CSV-driven dimensionality reduction for **Schaufler Mass of Money** and related wealth / entity datasets. Target: **vvvv Gamma 7.2** (VL.Core **2025.7.2**).

## What it does

Load heterogeneous CSV tables (Forbes billionaires, companies, ETFs, …), turn every column into numeric features (numbers + tokenized text), and embed with:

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

## Install in Gamma 7.2

Three ways to use the library — pick one.

### Option A — File reference (development, fastest)

Best while editing C# in this repo.

1. **Quit Gamma** (unlocks the DLL).
2. From repo root:

   ```powershell
   .\scripts\build_deploy.ps1
   ```

   (Or with Bypass: `powershell -ExecutionPolicy Bypass -File .\scripts\build_deploy.ps1`)

3. In your `.vl` document: **Dependencies** → **Files** → add  
   `lib\VL.DimensionReduction.dll`.
4. Nodes appear under category **DimensionReduction**.

### Option B — Local folder as NuGet source (package layout, no publish)

Best for testing the package layout before pushing to nuget.org.

#### Step 1 — Build the package (from repo root)

```powershell
powershell -ExecutionPolicy Bypass -File .\scripts\pack_vl_dimred.ps1
```

Expected output ends with:

```
Successfully created package '...\deployment\output\VL.DimensionReduction.0.1.0-alpha.nupkg'.
```

This script:

1. Builds `lib\VL.DimensionReduction.dll`
2. Copies it to `deployment\VL.DimensionReduction\lib\net8.0-windows7.0\`
3. Creates the `.nupkg` in `deployment\output\`

> **NU1012 fix:** NuGet requires the Windows TFM `net8.0-windows7.0` (with platform version), not bare `net8.0-windows`. The repo is configured accordingly.

#### Step 2 — Add folder as Gamma package source

1. Open **vvvv Gamma 7.2**.
2. **Settings** (gear) → **NuGet** → **Package sources** → **+**
3. Fill in:
   - **Name:** `Umap_TSNE_Gamma local`
   - **Source:**  
     `C:\Users\sebas\Nextcloud\_QUADRATURE\01_PROJECTS\01_Current\2026_Schaufler\_Dev\Umap_TSNE_Gamma\deployment\VL.DimensionReduction`  
     (must be the folder containing `VL.DimensionReduction.nuspec` and `VL.DimensionReduction.vl`)
4. Save / OK.

#### Step 3 — Install in your patch

1. Open or create a `.vl` document.
2. **Dependencies** → **NuGet** → refresh if needed.
3. Search **VL.DimensionReduction** → **Install**.
4. Nodes appear under **DimensionReduction**.

After changing C# code, re-run the pack script and restart Gamma (or reload dependencies) to pick up the new DLL.

### Option C — Published NuGet (team / production)

After `nuget push` to nuget.org ([Gray Book — Publishing](https://thegraybook.vvvv.org/reference/extending/publishing.html)):

1. Gamma **Settings** → **NuGet** — ensure `nuget.org` is enabled.
2. **Dependencies** → **NuGet** → install **VL.DimensionReduction**.

---

## Run the test patch

1. Complete **Option A** or **Option B** above.
2. Open `gamma\tests\Embed3D_CsvTest.vl`.
3. Set **File Path** to `data\samples\billionaires_minimal.csv`.
4. **Column Mode** → `AutoAll` (default in test patch).
5. **Exclude Columns** → `x;y;z;ID` (skip existing layout / row id).
6. Bang **Reload CSV**.
7. **Method** → `UMAP` (or `PCA` for a quick sanity check).
8. Bang **Compute**.
9. **Is Ready** = true, **Sample Count** = 10, **Feature Dims** > 1 (includes industries + connections tokens).

Wire **Positions** to Stride/Fuse for visualization.

---

## Example wiring

```
[CsvFeatureLoader]
  File Path → your.csv
  Column Mode → AutoAll
  Exclude Columns → x;y;z;ID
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

| Pin | Default | Meaning |
|-----|---------|---------|
| Column Mode | AutoAll | AutoAll / AutoNumeric / NamedColumns |
| Exclude Columns | (empty) | Semicolon-separated headers to skip |
| Named Columns | (empty) | For NamedColumns mode only |
| Label Column | Name | Shown in labels spread, not embedded |
| Delimiter | `,` | CSV separator |
| Has Header | true | First row is header |
| Reload | bang | Load / reload file |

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
| Compute | bang | Re-run embedding |

---

## Build & pack commands (from repo root)

```powershell
.\scripts\build_deploy.ps1          # dev DLL → lib\
.\scripts\pack_vl_dimred.ps1        # NuGet → deployment\output\
```

If ExecutionPolicy blocks you, prefix with:

```powershell
powershell -ExecutionPolicy Bypass -File .\scripts\<script>.ps1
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

namespace VL.DimensionReduction;

/// <summary>
/// Expand dense regions of an embedding so clusters open up for n-body / viz.
/// Runs every frame from Positions only — does not recompute t-SNE/UMAP.
/// Row order is preserved (index i stays entity i).
/// Cluster Ids: 0..N-1 for dense clusters, -1 = sparse / unclustered.
/// </summary>
[ProcessNode]
public sealed class ClusterExpand
{
    public void Update(
        out Spread<Vector3> positions,
        out Spread<int> clusterIds,
        out int clusterCount,
        Spread<Vector3> inputPositions,
        float spread = 1.5f,
        int gridResolution = 16,
        int minCount = 8,
        bool normalizeOutput = true)
    {
        if (inputPositions.Count == 0)
        {
            positions = Spread.Create<Vector3>();
            clusterIds = Spread.Create<int>();
            clusterCount = 0;
            return;
        }

        ClusterExpansion.Expand(
            out var expanded,
            out var ids,
            out clusterCount,
            inputPositions,
            Math.Max(0.01f, spread),
            Math.Clamp(gridResolution, 2, 64),
            Math.Max(1, minCount),
            normalizeOutput);

        positions = expanded;
        clusterIds = ids;
    }
}

internal static class ClusterExpansion
{
    public static void Expand(
        out Spread<Vector3> positions,
        out Spread<int> clusterIds,
        out int clusterCount,
        Spread<Vector3> input,
        float spread,
        int gridResolution,
        int minCount,
        bool normalizeOutput)
    {
        var n = input.Count;
        var pts = new Vector3[n];
        for (var i = 0; i < n; i++)
            pts[i] = input[i];

        GetBounds(pts, out var min, out var size);
        size.X = Math.Max(size.X, 1e-6f);
        size.Y = Math.Max(size.Y, 1e-6f);
        size.Z = Math.Max(size.Z, 1e-6f);

        var cellCount = gridResolution * gridResolution * gridResolution;
        var counts = new int[cellCount];
        var cellOf = new int[n];

        for (var i = 0; i < n; i++)
        {
            var cell = CellIndex(pts[i], min, size, gridResolution);
            cellOf[i] = cell;
            counts[cell]++;
        }

        // Dense cells → cluster ids 0..N-1; sparse cells stay -1.
        var cellToCluster = new int[cellCount];
        Array.Fill(cellToCluster, -1);
        var nextId = 0;
        for (var c = 0; c < cellCount; c++)
        {
            if (counts[c] >= minCount)
                cellToCluster[c] = nextId++;
        }

        clusterCount = nextId;

        var centroids = new Vector3[Math.Max(1, nextId)];
        var centroidCounts = new int[Math.Max(1, nextId)];
        for (var i = 0; i < n; i++)
        {
            var cluster = cellToCluster[cellOf[i]];
            if (cluster < 0)
                continue;
            centroids[cluster] += pts[i];
            centroidCounts[cluster]++;
        }

        for (var c = 0; c < nextId; c++)
        {
            if (centroidCounts[c] > 0)
                centroids[c] /= centroidCounts[c];
        }

        var outPts = new Vector3[n];
        var ids = new int[n];
        for (var i = 0; i < n; i++)
        {
            var cluster = cellToCluster[cellOf[i]];
            ids[i] = cluster;
            if (cluster < 0 || Math.Abs(spread - 1f) < 1e-6f)
            {
                outPts[i] = pts[i];
                continue;
            }

            var centroid = centroids[cluster];
            outPts[i] = centroid + (pts[i] - centroid) * spread;
        }

        if (normalizeOutput)
            Normalize(outPts);

        var posBuilder = new SpreadBuilder<Vector3>(n);
        var idBuilder = new SpreadBuilder<int>(n);
        for (var i = 0; i < n; i++)
        {
            posBuilder.Add(outPts[i]);
            idBuilder.Add(ids[i]);
        }

        positions = posBuilder.ToSpread();
        clusterIds = idBuilder.ToSpread();
    }

    static void GetBounds(Vector3[] pts, out Vector3 min, out Vector3 size)
    {
        min = new Vector3(float.PositiveInfinity);
        var max = new Vector3(float.NegativeInfinity);
        foreach (var p in pts)
        {
            min = Vector3.Min(min, p);
            max = Vector3.Max(max, p);
        }

        size = max - min;
    }

    static int CellIndex(Vector3 p, Vector3 min, Vector3 size, int res)
    {
        var nx = Math.Clamp((int)((p.X - min.X) / size.X * res), 0, res - 1);
        var ny = Math.Clamp((int)((p.Y - min.Y) / size.Y * res), 0, res - 1);
        var nz = Math.Clamp((int)((p.Z - min.Z) / size.Z * res), 0, res - 1);
        return nx + res * (ny + res * nz);
    }

    static void Normalize(Vector3[] pts)
    {
        GetBounds(pts, out var min, out var size);
        size.X = Math.Max(size.X, 1e-6f);
        size.Y = Math.Max(size.Y, 1e-6f);
        size.Z = Math.Max(size.Z, 1e-6f);
        for (var i = 0; i < pts.Length; i++)
        {
            var p = pts[i];
            pts[i] = new Vector3(
                (p.X - min.X) / size.X,
                (p.Y - min.Y) / size.Y,
                (p.Z - min.Z) / size.Z);
        }
    }
}

namespace VL.DimensionReduction;

/// <summary>Optional CSV loader with sensible defaults (AutoAll columns, exclude x/y/z/ID).</summary>
[ProcessNode]
public sealed class CsvFeatureLoader
{
    FeatureSet featureSet = FeatureSet.Empty;
    string error = "";

    public void Update(
        out Spread<float> features,
        out int rowCount,
        out int columnCount,
        out Spread<string> labels,
        out string loadError,
        VL.Lib.IO.Path filePath,
        bool reload,
        bool hasHeader = true)
    {
        if (reload)
        {
            var path = filePath.ToString();
            if (!string.IsNullOrWhiteSpace(path))
            {
                try
                {
                    featureSet = CsvFeatureParser.Load(
                        path,
                        FeatureColumnMode.AutoAll,
                        "",
                        "x;y;z;ID",
                        "Name",
                        ',',
                        hasHeader);
                    error = "";
                }
                catch (Exception ex)
                {
                    featureSet = FeatureSet.Empty;
                    error = ex.Message;
                }
            }
        }

        features = featureSet.Features;
        rowCount = featureSet.SampleCount;
        columnCount = featureSet.FeatureDimensions;
        labels = featureSet.Labels;
        loadError = error;
    }
}

/// <summary>PCA / t-SNE / UMAP reducer. Feed a flat feature spread plus row/column counts.</summary>
[ProcessNode]
public sealed class DimensionReducer
{
    const int DefaultSeed = 42;
    const float DefaultPerplexity = 30f;
    const int DefaultMaxIterations = 500;
    const int DefaultNeighbors = 15;
    const float DefaultMinDist = 0.1f;

    Spread<Vector2> positions2D = Spread.Create<Vector2>();
    Spread<Vector3> positions3D = Spread.Create<Vector3>();
    Spread<Vector4> positions4D = Spread.Create<Vector4>();
    Spread<Color4> colors = Spread.Create<Color4>();
    string error = "";
    bool isReady;

    public void Update(
        out Spread<Vector2> positions2D,
        out Spread<Vector3> positions3D,
        out Spread<Vector4> positions4D,
        out Spread<Color4> colors,
        out string computeError,
        out bool isReady,
        Spread<float> features,
        int rowCount,
        int columnCount,
        EmbeddingMethod method = EmbeddingMethod.UMAP,
        int outputDimensions = 3,
        bool compute = false)
    {
        if (EmbeddingEngine.TryCompute(
                out var embedding,
                out error,
                features,
                rowCount,
                columnCount,
                method,
                outputDimensions,
                standardize: true,
                normalizeOutput: true,
                DefaultSeed,
                DefaultPerplexity,
                DefaultMaxIterations,
                DefaultNeighbors,
                DefaultMinDist,
                compute))
        {
            this.positions2D = EmbeddingOutputs.Build2D(embedding);
            this.positions3D = EmbeddingOutputs.Build3D(embedding);
            this.positions4D = EmbeddingOutputs.Build4D(embedding);
            this.colors = EmbeddingOutputs.BuildColors(embedding, outputDimensions);
            this.isReady = true;
        }
        else if (compute)
        {
            this.positions2D = Spread.Create<Vector2>();
            this.positions3D = Spread.Create<Vector3>();
            this.positions4D = Spread.Create<Vector4>();
            this.colors = Spread.Create<Color4>();
            this.isReady = false;
        }

        positions2D = this.positions2D;
        positions3D = this.positions3D;
        positions4D = this.positions4D;
        colors = this.colors;
        computeError = error;
        isReady = this.isReady;
    }
}

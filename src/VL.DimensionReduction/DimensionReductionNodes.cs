namespace VL.DimensionReduction;

/// <summary>Load heterogeneous CSV tables into a flat numeric feature matrix for embedding.</summary>
[ProcessNode]
public sealed class CsvFeatureLoader
{
    FeatureSet featureSet = FeatureSet.Empty;
    string error = "";

    public void Update(
        out Spread<string> labels,
        out Spread<float> features,
        out int sampleCount,
        out int featureDimensions,
        out Spread<string> columnNames,
        out string loadError,
        string filePath,
        FeatureColumnMode columnMode,
        string namedColumns,
        string excludeColumns,
        string labelColumn,
        char delimiter,
        bool hasHeader,
        bool reload)
    {
        if (reload && !string.IsNullOrWhiteSpace(filePath))
        {
            try
            {
                featureSet = CsvFeatureParser.Load(filePath, columnMode, namedColumns, excludeColumns, labelColumn, delimiter, hasHeader);
                error = "";
            }
            catch (Exception ex)
            {
                featureSet = FeatureSet.Empty;
                error = ex.Message;
            }
        }

        labels = featureSet.Labels;
        features = featureSet.Features;
        sampleCount = featureSet.SampleCount;
        featureDimensions = featureSet.FeatureDimensions;
        columnNames = featureSet.ColumnNames;
        loadError = error;
    }
}

/// <summary>Unified reducer exposing 2D, 3D, and 4D outputs from one compute pass.</summary>
[ProcessNode]
public sealed class DimensionReducer
{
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
        int sampleCount,
        int featureDimensions,
        EmbeddingMethod method,
        int outputDimensions,
        bool standardize,
        bool normalizeOutput,
        int seed,
        float perplexity,
        int maxIterations,
        int neighbors,
        float minDist,
        bool compute)
    {
        if (EmbeddingEngine.TryCompute(
                out var embedding,
                out error,
                features,
                sampleCount,
                featureDimensions,
                method,
                outputDimensions,
                standardize,
                normalizeOutput,
                seed,
                perplexity,
                maxIterations,
                neighbors,
                minDist,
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

/// <summary>2D embedding output node (Spread of Vector2).</summary>
[ProcessNode]
public sealed class Embed2D
{
    Spread<Vector2> positions = Spread.Create<Vector2>();
    string error = "";
    bool isReady;

    public void Update(
        out Spread<Vector2> positions,
        out string computeError,
        out bool isReady,
        Spread<float> features,
        int sampleCount,
        int featureDimensions,
        EmbeddingMethod method,
        bool standardize,
        bool normalizeOutput,
        int seed,
        float perplexity,
        int maxIterations,
        int neighbors,
        float minDist,
        bool compute)
    {
        if (EmbeddingEngine.TryCompute(
                out var embedding,
                out error,
                features,
                sampleCount,
                featureDimensions,
                method,
                2,
                standardize,
                normalizeOutput,
                seed,
                perplexity,
                maxIterations,
                neighbors,
                minDist,
                compute))
        {
            this.positions = EmbeddingOutputs.Build2D(embedding);
            this.isReady = true;
        }
        else if (compute)
        {
            this.positions = Spread.Create<Vector2>();
            this.isReady = false;
        }

        positions = this.positions;
        computeError = error;
        isReady = this.isReady;
    }
}

/// <summary>3D embedding output node (Spread of Vector3).</summary>
[ProcessNode]
public sealed class Embed3D
{
    Spread<Vector3> positions = Spread.Create<Vector3>();
    string error = "";
    bool isReady;

    public void Update(
        out Spread<Vector3> positions,
        out string computeError,
        out bool isReady,
        Spread<float> features,
        int sampleCount,
        int featureDimensions,
        EmbeddingMethod method,
        bool standardize,
        bool normalizeOutput,
        int seed,
        float perplexity,
        int maxIterations,
        int neighbors,
        float minDist,
        bool compute)
    {
        if (EmbeddingEngine.TryCompute(
                out var embedding,
                out error,
                features,
                sampleCount,
                featureDimensions,
                method,
                3,
                standardize,
                normalizeOutput,
                seed,
                perplexity,
                maxIterations,
                neighbors,
                minDist,
                compute))
        {
            this.positions = EmbeddingOutputs.Build3D(embedding);
            this.isReady = true;
        }
        else if (compute)
        {
            this.positions = Spread.Create<Vector3>();
            this.isReady = false;
        }

        positions = this.positions;
        computeError = error;
        isReady = this.isReady;
    }
}

/// <summary>4D embedding: XYZC positions plus hue colors from the 4th component.</summary>
[ProcessNode]
public sealed class Embed4D
{
    Spread<Vector4> positions = Spread.Create<Vector4>();
    Spread<Color4> colors = Spread.Create<Color4>();
    string error = "";
    bool isReady;

    public void Update(
        out Spread<Vector4> positions,
        out Spread<Color4> colors,
        out string computeError,
        out bool isReady,
        Spread<float> features,
        int sampleCount,
        int featureDimensions,
        EmbeddingMethod method,
        bool standardize,
        bool normalizeOutput,
        int seed,
        float perplexity,
        int maxIterations,
        int neighbors,
        float minDist,
        bool compute)
    {
        if (EmbeddingEngine.TryCompute(
                out var embedding,
                out error,
                features,
                sampleCount,
                featureDimensions,
                method,
                4,
                standardize,
                normalizeOutput,
                seed,
                perplexity,
                maxIterations,
                neighbors,
                minDist,
                compute))
        {
            this.positions = EmbeddingOutputs.Build4D(embedding);
            this.colors = EmbeddingOutputs.BuildColors(embedding, 4);
            this.isReady = true;
        }
        else if (compute)
        {
            this.positions = Spread.Create<Vector4>();
            this.colors = Spread.Create<Color4>();
            this.isReady = false;
        }

        positions = this.positions;
        colors = this.colors;
        computeError = error;
        isReady = this.isReady;
    }
}

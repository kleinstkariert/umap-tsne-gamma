namespace VL.DimensionReduction;

/// <summary>Optional CSV loader: numeric + text-token features from any CSV.</summary>
[ProcessNode]
public sealed class CsvFeatureLoader
{
    FeatureSet featureSet = FeatureSet.Empty;
    string error = "";
    string loadedPath = "";
    int appliedMaxFeatures = -1;
    char appliedDelimiter = '\0';

    public void Update(
        out FeatureMatrix features,
        out int rowCount,
        out int featureCount,
        out Spread<string> labels,
        out string loadError,
        VL.Lib.IO.Path filePath,
        bool reload,
        bool hasHeader = true,
        int maxFeatures = FeatureMath.DefaultMaxFeatures,
        string separator = ",")
    {
        var path = filePath.ToString();
        var delimiter = CsvLineParser.ParseDelimiter(separator);
        var shouldLoad = !string.IsNullOrWhiteSpace(path)
            && (reload
                || (path == loadedPath && maxFeatures != appliedMaxFeatures && appliedMaxFeatures >= 0)
                || (path == loadedPath && delimiter != appliedDelimiter && appliedDelimiter != '\0'));

        if (shouldLoad)
        {
            try
            {
                featureSet = CsvFeatureParser.Load(
                    path,
                    FeatureColumnMode.AutoAll,
                    "",
                    "ID",
                    "ID",
                    delimiter,
                    hasHeader,
                    maxFeatures);
                error = "";
                loadedPath = path;
                appliedMaxFeatures = maxFeatures;
                appliedDelimiter = delimiter;
            }
            catch (Exception ex)
            {
                featureSet = FeatureSet.Empty;
                error = ex.Message;
                loadedPath = "";
                appliedMaxFeatures = -1;
                appliedDelimiter = '\0';
            }
        }

        features = new FeatureMatrix(featureSet.Matrix);
        rowCount = featureSet.SampleCount;
        featureCount = featureSet.FeatureDimensions;
        labels = featureSet.Labels;
        loadError = error;
    }
}

/// <summary>Load CSV as raw string cells (Spread of Spread of string).</summary>
[ProcessNode]
public sealed class CsvCellLoader
{
    CsvTable table = CsvTable.Empty;
    string error = "";
    string loadedPath = "";
    char appliedDelimiter = '\0';

    public void Update(
        out Spread<Spread<string>> rows,
        out Spread<string> header,
        out int rowCount,
        out int columnCount,
        out string loadError,
        VL.Lib.IO.Path filePath,
        bool reload,
        bool hasHeader = true,
        string separator = ",")
    {
        var path = filePath.ToString();
        var delimiter = CsvLineParser.ParseDelimiter(separator);
        var shouldLoad = !string.IsNullOrWhiteSpace(path)
            && (reload || (path == loadedPath && delimiter != appliedDelimiter && appliedDelimiter != '\0'));

        if (shouldLoad)
        {
            try
            {
                table = CsvTable.Load(path, delimiter, hasHeader);
                error = "";
                loadedPath = path;
                appliedDelimiter = delimiter;
            }
            catch (Exception ex)
            {
                table = CsvTable.Empty;
                error = ex.Message;
                loadedPath = "";
                appliedDelimiter = '\0';
            }
        }

        rows = table.Rows;
        header = table.Header;
        rowCount = table.RowCount;
        columnCount = table.ColumnCount;
        loadError = error;
    }
}

/// <summary>PCA / t-SNE / UMAP reducer. Connect FeatureMatrix from loader (not a flat Spread).</summary>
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
    bool isComputing;
    bool prevCompute;
    Task<ComputeResult>? computeTask;

    public void Update(
        out Spread<Vector2> positions2D,
        out Spread<Vector3> positions3D,
        out Spread<Vector4> positions4D,
        out Spread<Color4> colors,
        out string computeError,
        out bool isComputing,
        out bool isReady,
        FeatureMatrix features,
        EmbeddingMethod method = EmbeddingMethod.UMAP,
        int outputDimensions = 3,
        bool compute = false)
    {
        if (computeTask is { IsCompleted: true })
        {
            try
            {
                ApplyResult(computeTask.GetAwaiter().GetResult());
            }
            catch (Exception ex)
            {
                computeTask = null;
                this.isComputing = false;
                this.isReady = false;
                error = ex.Message;
            }
        }

        var bang = compute && !prevCompute;
        prevCompute = compute;

        if (bang && computeTask is not { IsCompleted: false })
        {
            if (!features.IsValid)
            {
                error = "No feature matrix. Bang Reload on CsvFeatureLoader first.";
                this.isReady = false;
                this.isComputing = false;
            }
            else
            {
                this.isReady = false;
                this.isComputing = true;
                var snapshot = features.Clone();
                var dims = outputDimensions;
                computeTask = Task.Run(() => RunCompute(snapshot, method, dims));
            }
        }

        if (computeTask is { IsCompleted: false })
        {
            this.isComputing = true;
            this.isReady = false;
        }

        positions2D = this.positions2D;
        positions3D = this.positions3D;
        positions4D = this.positions4D;
        colors = this.colors;
        computeError = error;
        isComputing = this.isComputing;
        isReady = this.isReady;
    }

    void ApplyResult(ComputeResult result)
    {
        computeTask = null;
        isComputing = false;
        error = result.Error;

        if (result.Success)
        {
            positions2D = EmbeddingOutputs.Build2D(result.Embedding);
            positions3D = EmbeddingOutputs.Build3D(result.Embedding);
            positions4D = EmbeddingOutputs.Build4D(result.Embedding);
            colors = EmbeddingOutputs.BuildColors(result.Embedding, result.OutputDimensions);
            isReady = true;
        }
        else
        {
            isReady = false;
        }
    }

    static ComputeResult RunCompute(FeatureMatrix features, EmbeddingMethod method, int outputDimensions)
    {
        if (!EmbeddingEngine.TryCompute(
                out var embedding,
                out var error,
                features,
                method,
                outputDimensions,
                standardize: true,
                normalizeOutput: true,
                DefaultSeed,
                DefaultPerplexity,
                DefaultMaxIterations,
                DefaultNeighbors,
                DefaultMinDist,
                compute: true))
        {
            return new ComputeResult(false, Array.Empty<float[]>(), error, outputDimensions);
        }

        return new ComputeResult(true, embedding, error, outputDimensions);
    }

    readonly record struct ComputeResult(bool Success, float[][] Embedding, string Error, int OutputDimensions);
}

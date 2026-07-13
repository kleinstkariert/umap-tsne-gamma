using Accord.MachineLearning.Clustering;
using MathNet.Numerics.LinearAlgebra;
using MathNet.Numerics.LinearAlgebra.Double;
using UMAP;

namespace VL.DimensionReduction;

internal sealed class SeededRandomGenerator : IProvideRandomValues
{
    readonly Random random;

    public SeededRandomGenerator(int seed) => random = new Random(seed);

    public bool IsThreadSafe => false;

    public int Next(int minValueInclusive, int maxValueExclusive) => random.Next(minValueInclusive, maxValueExclusive);

    public float NextFloat() => (float)random.NextDouble();

    public void NextFloats(Span<float> buffer)
    {
        for (var i = 0; i < buffer.Length; i++)
            buffer[i] = NextFloat();
    }
}

internal static class FeatureMath
{
    public const int DefaultMaxFeatures = 300;
    public const int MaxNonLinearInputDims = 50;

    public static double[][] ToJagged(float[][] data)
    {
        if (data.Length == 0)
            return Array.Empty<double[]>();

        var result = new double[data.Length][];
        for (var i = 0; i < data.Length; i++)
        {
            var row = data[i];
            var converted = new double[row.Length];
            for (var j = 0; j < row.Length; j++)
                converted[j] = row[j];
            result[i] = converted;
        }

        return result;
    }

    public static double[][] ReduceInputForNonLinear(EmbeddingMethod method, double[][] data)
    {
        if (method == EmbeddingMethod.PCA || data.Length == 0 || data[0].Length <= MaxNonLinearInputDims)
            return data;

        var projected = PcaReduce(data, MaxNonLinearInputDims);
        return projected.Select(row => row.Select(v => (double)v).ToArray()).ToArray();
    }

    public static double[][] ToJagged(Spread<float> features, int sampleCount, int featureDimensions)
    {
        if (sampleCount <= 0 || featureDimensions <= 0)
            return Array.Empty<double[]>();

        var data = new double[sampleCount][];
        for (var i = 0; i < sampleCount; i++)
        {
            var row = new double[featureDimensions];
            var baseIndex = i * featureDimensions;
            for (var j = 0; j < featureDimensions; j++)
                row[j] = features[baseIndex + j];
            data[i] = row;
        }

        return data;
    }

    public static double[][] Standardize(double[][] data)
    {
        if (data.Length == 0)
            return data;

        var dimensions = data[0].Length;
        var means = new double[dimensions];
        var stds = new double[dimensions];

        for (var j = 0; j < dimensions; j++)
        {
            double sum = 0;
            for (var i = 0; i < data.Length; i++)
                sum += data[i][j];
            means[j] = sum / data.Length;
        }

        for (var j = 0; j < dimensions; j++)
        {
            double sumSq = 0;
            for (var i = 0; i < data.Length; i++)
            {
                var d = data[i][j] - means[j];
                sumSq += d * d;
            }

            var std = Math.Sqrt(sumSq / Math.Max(1, data.Length - 1));
            stds[j] = std > 1e-12 ? std : 1.0;
        }

        var normalized = new double[data.Length][];
        for (var i = 0; i < data.Length; i++)
        {
            var row = new double[dimensions];
            for (var j = 0; j < dimensions; j++)
                row[j] = (data[i][j] - means[j]) / stds[j];
            normalized[i] = row;
        }

        return normalized;
    }

    public static float[][] Reduce(
        EmbeddingMethod method,
        double[][] data,
        int outputDimensions,
        int seed,
        float perplexity,
        int maxIterations,
        int neighbors,
        float minDist)
    {
        return method switch
        {
            EmbeddingMethod.PCA => PcaReduce(data, outputDimensions),
            EmbeddingMethod.TSNE => TsneReduce(data, outputDimensions, perplexity),
            EmbeddingMethod.UMAP => UmapReduce(data, outputDimensions, seed, neighbors, maxIterations),
            _ => throw new ArgumentOutOfRangeException(nameof(method), method, "Unknown embedding method."),
        };
    }

    static float[][] PcaReduce(double[][] data, int outputDimensions)
    {
        if (data.Length == 0)
            return Array.Empty<float[]>();

        var sampleCount = data.Length;
        var featureDimensions = data[0].Length;
        outputDimensions = Math.Clamp(outputDimensions, 1, Math.Min(sampleCount, featureDimensions));

        if (featureDimensions > 256 || featureDimensions > sampleCount)
            return PcaReduceViaGram(data, outputDimensions);

        var matrix = DenseMatrix.Create(sampleCount, featureDimensions, 0.0);
        for (var i = 0; i < sampleCount; i++)
        for (var j = 0; j < featureDimensions; j++)
            matrix[i, j] = data[i][j];

        var svd = matrix.Svd(true);
        var vt = svd.VT;
        var result = new float[sampleCount][];
        for (var i = 0; i < sampleCount; i++)
        {
            var row = new float[outputDimensions];
            for (var d = 0; d < outputDimensions; d++)
            {
                double sum = 0;
                for (var j = 0; j < featureDimensions; j++)
                    sum += matrix[i, j] * vt[d, j];
                row[d] = (float)sum;
            }

            result[i] = row;
        }

        return result;
    }

    static float[][] PcaReduceViaGram(double[][] data, int outputDimensions)
    {
        var sampleCount = data.Length;
        var featureDimensions = data[0].Length;

        var means = new double[featureDimensions];
        for (var j = 0; j < featureDimensions; j++)
        {
            double sum = 0;
            for (var i = 0; i < sampleCount; i++)
                sum += data[i][j];
            means[j] = sum / sampleCount;
        }

        var matrix = DenseMatrix.Create(sampleCount, featureDimensions, (i, j) => data[i][j] - means[j]);
        var gram = matrix * matrix.Transpose();
        var evd = gram.Evd(Symmetricity.Symmetric);

        var pairs = new List<(double Value, int Index)>(sampleCount);
        for (var i = 0; i < sampleCount; i++)
            pairs.Add((evd.EigenValues[i].Real, i));

        pairs.Sort((a, b) => b.Value.CompareTo(a.Value));

        var result = new float[sampleCount][];
        for (var row = 0; row < sampleCount; row++)
        {
            var coords = new float[outputDimensions];
            for (var d = 0; d < outputDimensions; d++)
            {
                var idx = pairs[d].Index;
                var scale = Math.Sqrt(Math.Max(0, pairs[d].Value));
                coords[d] = (float)(evd.EigenVectors[row, idx] * scale);
            }

            result[row] = coords;
        }

        return result;
    }

    static float[][] TsneReduce(double[][] data, int outputDimensions, float perplexity)
    {
        if (data.Length == 0)
            return Array.Empty<float[]>();

        outputDimensions = Math.Clamp(outputDimensions, 1, 3);
        perplexity = Math.Clamp(perplexity, 5f, Math.Max(5f, data.Length / 3f));

        var tsne = new TSNE
        {
            NumberOfOutputs = outputDimensions,
            Perplexity = perplexity,
            Theta = 0.5f,
        };

        var embedded = tsne.Transform(data);
        var result = new float[embedded.Length][];
        for (var i = 0; i < embedded.Length; i++)
        {
            var row = new float[outputDimensions];
            for (var d = 0; d < outputDimensions; d++)
                row[d] = (float)embedded[i][d];
            result[i] = row;
        }

        return result;
    }

    static float[][] UmapReduce(double[][] data, int outputDimensions, int seed, int neighbors, int maxIterations)
    {
        if (data.Length == 0)
            return Array.Empty<float[]>();

        outputDimensions = Math.Clamp(outputDimensions, 1, 4);
        neighbors = Math.Clamp(neighbors, 2, Math.Max(2, data.Length - 1));

        var vectors = data.Select(row => row.Select(v => (float)v).ToArray()).ToArray();
        DistanceCalculation distance = EuclideanDistance;
        IProvideRandomValues random = new SeededRandomGenerator(seed);
        int? epochs = maxIterations > 0 ? maxIterations : null;

        var umap = new Umap(distance, random, outputDimensions, neighbors, epochs, null);
        var suggestedEpochs = umap.InitializeFit(vectors);
        var totalEpochs = epochs ?? suggestedEpochs;
        for (var epoch = 0; epoch < totalEpochs; epoch++)
            umap.Step();

        var embedding = umap.GetEmbedding();
        var result = new float[embedding.Length][];
        for (var i = 0; i < embedding.Length; i++)
        {
            var row = new float[outputDimensions];
            for (var d = 0; d < outputDimensions; d++)
                row[d] = embedding[i][d];
            result[i] = row;
        }

        return result;
    }

    static float EuclideanDistance(float[] a, float[] b)
    {
        float sum = 0;
        for (var i = 0; i < a.Length; i++)
        {
            var d = a[i] - b[i];
            sum += d * d;
        }

        return MathF.Sqrt(sum);
    }

    public static void NormalizeComponents(float[][] embedding)
    {
        if (embedding.Length == 0)
            return;

        var dimensions = embedding[0].Length;
        for (var d = 0; d < dimensions; d++)
        {
            var min = float.PositiveInfinity;
            var max = float.NegativeInfinity;
            for (var i = 0; i < embedding.Length; i++)
            {
                min = MathF.Min(min, embedding[i][d]);
                max = MathF.Max(max, embedding[i][d]);
            }

            var range = max - min;
            if (range < 1e-8f)
                range = 1f;

            for (var i = 0; i < embedding.Length; i++)
                embedding[i][d] = (embedding[i][d] - min) / range;
        }
    }

    public static Color4 HueFromUnit(float unit) => ColorFromHsl(unit * 360f, 0.85f, 0.55f, 1f);

    static Color4 ColorFromHsl(float hue, float saturation, float lightness, float alpha)
    {
        hue %= 360f;
        if (hue < 0f)
            hue += 360f;

        var chroma = (1f - MathF.Abs(2f * lightness - 1f)) * saturation;
        var x = chroma * (1f - MathF.Abs(hue / 60f % 2f - 1f));
        var match = lightness - chroma / 2f;

        float r = 0f, g = 0f, b = 0f;
        if (hue < 60f)
        {
            r = chroma;
            g = x;
        }
        else if (hue < 120f)
        {
            r = x;
            g = chroma;
        }
        else if (hue < 180f)
        {
            g = chroma;
            b = x;
        }
        else if (hue < 240f)
        {
            g = x;
            b = chroma;
        }
        else if (hue < 300f)
        {
            r = x;
            b = chroma;
        }
        else
        {
            r = chroma;
            b = x;
        }

        return new Color4(r + match, g + match, b + match, alpha);
    }
}

internal static class EmbeddingOutputs
{
    public static Spread<Vector2> Build2D(float[][] embedding)
    {
        var builder = new SpreadBuilder<Vector2>(embedding.Length);
        foreach (var row in embedding)
            builder.Add(new Vector2(row[0], row.Length > 1 ? row[1] : 0f));
        return builder.ToSpread();
    }

    public static Spread<Vector3> Build3D(float[][] embedding)
    {
        var builder = new SpreadBuilder<Vector3>(embedding.Length);
        foreach (var row in embedding)
            builder.Add(new Vector3(row[0], row.Length > 1 ? row[1] : 0f, row.Length > 2 ? row[2] : 0f));
        return builder.ToSpread();
    }

    public static Spread<Vector4> Build4D(float[][] embedding)
    {
        var builder = new SpreadBuilder<Vector4>(embedding.Length);
        foreach (var row in embedding)
            builder.Add(new Vector4(
                row[0],
                row.Length > 1 ? row[1] : 0f,
                row.Length > 2 ? row[2] : 0f,
                row.Length > 3 ? row[3] : 0f));
        return builder.ToSpread();
    }

    public static Spread<Color4> BuildColors(float[][] embedding, int outputDimensions)
    {
        var builder = new SpreadBuilder<Color4>(embedding.Length);
        foreach (var row in embedding)
        {
            var hueSource = outputDimensions >= 4 ? row[3] : row[Math.Min(2, row.Length - 1)];
            builder.Add(FeatureMath.HueFromUnit(hueSource));
        }

        return builder.ToSpread();
    }
}

internal static class EmbeddingEngine
{
    public static bool TryCompute(
        out float[][] embedding,
        out string error,
        FeatureMatrix features,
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
        embedding = Array.Empty<float[]>();
        error = "";

        if (!compute)
            return false;

        if (!features.IsValid)
        {
            error = "No feature matrix. Bang Reload on CsvFeatureLoader first.";
            return false;
        }

        try
        {
            var inputDims = features.ColumnCount;
            var raw = FeatureMath.ToJagged(features.Data);
            if (standardize)
                raw = FeatureMath.Standardize(raw);

            raw = FeatureMath.ReduceInputForNonLinear(method, raw);
            var reducedDims = raw.Length > 0 ? raw[0].Length : 0;
            if (reducedDims < inputDims && method != EmbeddingMethod.PCA)
                error = $"PCA pre-pass: {inputDims} -> {reducedDims} dims before {method}.";

            outputDimensions = Math.Clamp(outputDimensions, 2, 4);
            embedding = FeatureMath.Reduce(method, raw, outputDimensions, seed, perplexity, maxIterations, neighbors, minDist);
            if (normalizeOutput)
                FeatureMath.NormalizeComponents(embedding);
            return true;
        }
        catch (Exception ex)
        {
            error = string.IsNullOrEmpty(error) ? ex.Message : $"{error} {ex.Message}";
            embedding = Array.Empty<float[]>();
            return false;
        }
    }
}

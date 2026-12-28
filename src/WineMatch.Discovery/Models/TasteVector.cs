namespace WineMatch.Discovery.Models;

/// <summary>
/// Sparse vector of a taste card: feature keys sorted ordinally (drink, style, region, country, category) with
/// non-negative weights. The cosine of two vectors is therefore in [0, 1].
/// </summary>
public sealed record TasteVector(IReadOnlyList<string> Keys, IReadOnlyList<double> Weights)
{
    public static TasteVector Empty { get; } = new([], []);

    public double Norm
    {
        get
        {
            var sum = 0.0;
            foreach (var weight in Weights)
            {
                sum += weight * weight;
            }

            return Math.Sqrt(sum);
        }
    }

    /// <summary>Cosine similarity; 0 when either vector is empty.</summary>
    public double CosineWith(TasteVector other)
    {
        var norms = Norm * other.Norm;
        if (norms <= 0)
        {
            return 0;
        }

        var dot = 0.0;
        int i = 0, j = 0;
        while (i < Keys.Count && j < other.Keys.Count)
        {
            var order = string.CompareOrdinal(Keys[i], other.Keys[j]);
            if (order == 0)
            {
                dot += Weights[i] * other.Weights[j];
                i++;
                j++;
            }
            else if (order < 0)
            {
                i++;
            }
            else
            {
                j++;
            }
        }

        return Math.Clamp(dot / norms, 0, 1);
    }
}

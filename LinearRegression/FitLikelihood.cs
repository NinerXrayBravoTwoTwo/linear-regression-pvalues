namespace LinearRegression;

/// <summary>
///     Compare original-units AIC, AICc and BIC of two fits, and profile ℓ over log offsets.
///     Ordinary mismatched samples return NaN. Null arguments throw
///     <see cref="ArgumentNullException" />, the same structural rule as <see cref="SlopeComparisons" />.
/// </summary>
public static partial class FitLikelihood
{
    /// <summary>
    ///     AIC of <paramref name="a" /> minus AIC of <paramref name="b" />. Negative means
    ///     <paramref name="a" /> ranks better. NaN when either AIC is NaN or the samples do not match.
    /// </summary>
    public static double DeltaAic(RegressionPvalue a, RegressionPvalue b,
        int extraParametersA = 0, int extraParametersB = 0)
        => Delta(a, b, extraParametersA, extraParametersB, Criterion.Aic);

    /// <summary>
    ///     AICc of <paramref name="a" /> minus AICc of <paramref name="b" />. Same mismatch rule as
    ///     <see cref="DeltaAic" />.
    /// </summary>
    public static double DeltaAicc(RegressionPvalue a, RegressionPvalue b,
        int extraParametersA = 0, int extraParametersB = 0)
        => Delta(a, b, extraParametersA, extraParametersB, Criterion.Aicc);

    /// <summary>
    ///     BIC of <paramref name="a" /> minus BIC of <paramref name="b" />. Same mismatch rule as
    ///     <see cref="DeltaAic" />.
    /// </summary>
    public static double DeltaBic(RegressionPvalue a, RegressionPvalue b,
        int extraParametersA = 0, int extraParametersB = 0)
        => Delta(a, b, extraParametersA, extraParametersB, Criterion.Bic);

    private enum Criterion { Aic, Aicc, Bic }

    private static double Delta(RegressionPvalue a, RegressionPvalue b,
        int extraA, int extraB, Criterion criterion)
    {
        ArgumentNullException.ThrowIfNull(a);
        ArgumentNullException.ThrowIfNull(b);
        if (!SameSample(a, b))
            return double.NaN;

        var left = Score(a, extraA, criterion);
        var right = Score(b, extraB, criterion);
        if (double.IsNaN(left) || double.IsNaN(right))
            return double.NaN;
        return left - right;
    }

    private static double Score(RegressionPvalue fit, int extra, Criterion criterion) => criterion switch
    {
        Criterion.Aicc => fit.Aicc(extra),
        Criterion.Bic => fit.Bic(extra),
        _ => fit.Aic(extra)
    };

    /// <summary>
    ///     True when two fits may be ranked: equal N, equal ExcludedPointCount, and, when both store
    ///     points, matching recovered original (x, y) multisets.
    /// </summary>
    internal static bool SameSample(RegressionPvalue a, RegressionPvalue b)
    {
        if (a.N != b.N || a.ExcludedPointCount != b.ExcludedPointCount)
            return false;
        if (a.DataPointsCount() == 0 || b.DataPointsCount() == 0)
            return true;
        return SameRecoveredPoints(a, b);
    }

    private static bool SameRecoveredPoints(RegressionPvalue a, RegressionPvalue b)
    {
        if (!TryRecoverOriginalPoints(a, out var left) || !TryRecoverOriginalPoints(b, out var right))
            return false;
        if (left.Count != right.Count)
            return false;

        left.Sort(ComparePoint);
        right.Sort(ComparePoint);
        for (var i = 0; i < left.Count; i++)
        {
            if (!Close(left[i].x, right[i].x) || !Close(left[i].y, right[i].y))
                return false;
        }

        return true;
    }

    private static bool TryRecoverOriginalPoints(RegressionPvalue fit, out List<(double x, double y)> points)
    {
        points = [];
        var inverseX = fit.Transform.InverseX;
        var inverseY = fit.Transform.InverseY;
        if (inverseX is null || inverseY is null)
            return false;

        foreach (var (xPrime, yPrime) in fit.DataPoints)
        {
            var x = inverseX(xPrime);
            var y = inverseY(yPrime);
            if (!double.IsFinite(x) || !double.IsFinite(y))
                return false;
            points.Add((x, y));
        }

        return true;
    }

    private static int ComparePoint((double x, double y) a, (double x, double y) b)
    {
        var cx = a.x.CompareTo(b.x);
        return cx != 0 ? cx : a.y.CompareTo(b.y);
    }

    private static bool Close(double a, double b)
    {
        if (a == b)
            return true;
        if (!double.IsFinite(a) || !double.IsFinite(b))
            return false;
        var scale = Math.Max(1.0, Math.Max(Math.Abs(a), Math.Abs(b)));
        return Math.Abs(a - b) <= 1e-9 * scale;
    }
}

using MathNet.Numerics.Distributions;

namespace LinearRegression;

/// <summary>
///     How a pairwise slope comparison estimates the residual variance.
///     <see cref="Pairwise" /> is what <see cref="StackedRegression" /> uses, so those results do not change.
/// </summary>
public enum SlopeVariancePooling
{
    /// <summary>
    ///     Pool only the two groups in the pair:
    ///     s_p² = (RSS_i + RSS_j) / (n_i + n_j − 4), df = n_i + n_j − 4.
    /// </summary>
    Pairwise = 0,

    /// <summary>
    ///     Pool every group whose slope test is defined:
    ///     MSE = Σ RSS_k / (N − 2K), df = N − 2K, the same denominator as
    ///     <see cref="SlopeComparisons.TestSlopeHomogeneity" />.
    ///     With exactly two valid groups this is the same number as <see cref="Pairwise" />.
    /// </summary>
    Overall = 1
}

/// <summary>
///     Multiple-testing adjustment for the pairwise p-values from
///     <see cref="SlopeComparisons.CompareSlopes(IEnumerable{RegressionPvalue}, double, SlopeVariancePooling, PValueAdjustment)" />.
///     Invalid p-values stay NaN and are left out of the family, the same rule as <see cref="RegressionQValue" />.
/// </summary>
public enum PValueAdjustment
{
    /// <summary>Leave each pairwise <see cref="SlopeComparison.PValue" /> as it is.
    ///     <see cref="SlopeComparison.AdjustedPValue" /> equals <see cref="SlopeComparison.PValue" />.</summary>
    None = 0,

    /// <summary>Holm FWER-adjusted p-values (<see cref="RegressionQValue.Holm" />).</summary>
    Holm = 1,

    /// <summary>Benjamini-Hochberg q-values (<see cref="RegressionQValue.BenjaminiHochberg" />).</summary>
    BenjaminiHochberg = 2,

    /// <summary>Benjamini-Yekutieli q-values (<see cref="RegressionQValue.BenjaminiYekutieli" />).</summary>
    BenjaminiYekutieli = 3
}

/// <summary>
///     One pairwise test of H₀: m_i = m_j on the linearized slope (<see cref="Regression.CurveM" />,
///     which equals <see cref="Regression.Slope" />). <see cref="Difference" /> is m_j − m_i
///     (the second fit minus the first, or fits[IndexB] − fits[IndexA]).
/// </summary>
/// <param name="IndexA">Index of the first fit in the list passed to <see cref="SlopeComparisons.CompareSlopes(IEnumerable{RegressionPvalue}, double, SlopeVariancePooling, PValueAdjustment)" />.
///     0 for <see cref="SlopeComparisons.CompareSlopes(RegressionPvalue, RegressionPvalue, double, SlopeVariancePooling)" />.</param>
/// <param name="IndexB">Index of the second fit. 1 for the two-fit method.</param>
/// <param name="Difference">m at <paramref name="IndexB" /> minus m at <paramref name="IndexA" />. NaN when either slope test is undefined.</param>
/// <param name="StandardError">√(s² (1/Sxx_i + 1/Sxx_j)). NaN when the comparison is undefined. 0 when both fits are perfect.</param>
/// <param name="TStatistic"><see cref="Difference" /> / <see cref="StandardError" />. ±∞ when the fits are perfect and the slopes differ. NaN for 0/0.</param>
/// <param name="DegreesOfFreedom">n_i + n_j − 4 for <see cref="SlopeVariancePooling.Pairwise" />, or N − 2K for <see cref="SlopeVariancePooling.Overall" />.</param>
/// <param name="PValue">Two-tailed Student t probability. NaN when the statistic is undefined.</param>
/// <param name="Log10PValue">Base-10 logarithm of <see cref="PValue" />, using the same underflow-safe Student-t tail as <see cref="RegressionPvalue.Log10PValue" />. −∞ when the slopes differ and both fits are perfect.</param>
/// <param name="CiLower">Lower end of the confidence interval for <see cref="Difference" />. NaN when the interval is undefined or the confidence level is outside (0, 1).</param>
/// <param name="CiUpper">Upper end of that interval.</param>
/// <param name="AdjustedPValue">
///     <see cref="PValue" /> after <see cref="PValueAdjustment" />. Equals <see cref="PValue" /> when the
///     adjustment is <see cref="PValueAdjustment.None" /> (including the two-fit method). For Holm this is
///     an FWER-adjusted p-value; for Benjamini-Hochberg and Benjamini-Yekutieli it is a q-value.
///     NaN when <see cref="PValue" /> is NaN.
/// </param>
public readonly record struct SlopeComparison(
    int IndexA,
    int IndexB,
    double Difference,
    double StandardError,
    double TStatistic,
    double DegreesOfFreedom,
    double PValue,
    double Log10PValue,
    double CiLower,
    double CiUpper,
    double AdjustedPValue);

/// <summary>
///     ANCOVA parallel-slopes F test, H₀: m_1 = m_2 = … = m_K, on the linearized slopes.
///     Groups whose slope test is undefined are excluded.
/// </summary>
/// <param name="FStatistic">[(Σ Sxx_k (m_k − m_common)²) / df1] / [Σ RSS_k / df2].</param>
/// <param name="Df1">K − 1, K the number of groups used. NaN when fewer than 2 groups qualify.</param>
/// <param name="Df2">N − 2K. NaN when fewer than 2 groups qualify or the denominator is not positive.</param>
/// <param name="PValue">Upper tail of F. NaN when the statistic is undefined, including 0/0.</param>
/// <param name="CommonSlope">Σ (m_k Sxx_k) / Σ Sxx_k over the groups used. NaN when that weight is not positive.</param>
/// <param name="GroupCount">How many groups were used (those with <c>IsSlopeTestDefined</c>).</param>
/// <param name="GroupIndices">Indexes, into the list that was passed in, of the groups that were used. Empty when none qualify.</param>
public readonly record struct SlopeHomogeneityResult(
    double FStatistic,
    double Df1,
    double Df2,
    double PValue,
    double CommonSlope,
    int GroupCount,
    IReadOnlyList<int> GroupIndices);

/// <summary>
///     Every pairwise slope comparison among K fits, plus the overall homogeneity test.
/// </summary>
public sealed class SlopeComparisonResult
{
    internal SlopeComparisonResult(
        SlopeHomogeneityResult homogeneity,
        IReadOnlyList<SlopeComparison> pairwise,
        SlopeVariancePooling pooling,
        PValueAdjustment adjustment,
        double confidenceLevel)
    {
        Homogeneity = homogeneity;
        Pairwise = pairwise;
        Pooling = pooling;
        Adjustment = adjustment;
        ConfidenceLevel = confidenceLevel;
    }

    /// <summary>The parallel-slopes F test over the fits whose slope is defined.</summary>
    public SlopeHomogeneityResult Homogeneity { get; }

    /// <summary>
    ///     All K(K − 1) / 2 pairs, in order (0, 1), (0, 2), …, (1, 2), ….
    ///     <see cref="SlopeComparison.Difference" /> is the later index minus the earlier index.
    /// </summary>
    public IReadOnlyList<SlopeComparison> Pairwise { get; }

    /// <summary>The variance pooling used for <see cref="Pairwise" />.</summary>
    public SlopeVariancePooling Pooling { get; }

    /// <summary>The multiple-testing adjustment applied to <see cref="SlopeComparison.AdjustedPValue" />.</summary>
    public PValueAdjustment Adjustment { get; }

    /// <summary>The confidence level used for each pairwise interval, including a value outside (0, 1).</summary>
    public double ConfidenceLevel { get; }
}

/// <summary>
///     Compare linearized slopes across two or more <see cref="RegressionPvalue" /> fits
///     (<see cref="CurveFit.Linear" />, <see cref="CurveFit.Exponential" />, <see cref="CurveFit.Power" />,
///     <see cref="CurveFit.Logarithmic" /> or <see cref="CurveFit.Custom" />).
///     Every fit must use the same curve (<see cref="CurveTransform.IsCompatibleWith" />).
///     Point fits and <see cref="RegressionPvalue.FromSums(double, double, double, double, double, double, CurveFit, double?, double?, double?, double?)" />
///     fits are both accepted. A group whose slope test is undefined (fewer than 3 points, a non-finite
///     coordinate, or Sxx ≤ 0) makes every pair that includes it NaN, and is left out of the F test.
/// </summary>
public static class SlopeComparisons
{
    /// <summary>
    ///     Pooled two-sample t-test of H₀: the linearized slope of <paramref name="a" /> equals the
    ///     linearized slope of <paramref name="b" />. The difference is b − a.
    ///     With two fits, <see cref="SlopeVariancePooling.Overall" /> and
    ///     <see cref="SlopeVariancePooling.Pairwise" /> are the same test.
    /// </summary>
    /// <param name="a">The first fit (index 0).</param>
    /// <param name="b">The second fit (index 1). The difference is this slope minus <paramref name="a" />'s.</param>
    /// <param name="confidenceLevel">Confidence level for the interval on the difference, strictly inside (0, 1).
    ///     Outside that range the interval is NaN and the test itself is unchanged. Default 0.95.</param>
    /// <param name="pooling">Which residual variance to use. Default <see cref="SlopeVariancePooling.Pairwise" />.</param>
    /// <exception cref="ArgumentNullException"><paramref name="a" /> or <paramref name="b" /> is null.</exception>
    /// <exception cref="ArgumentException">The two fits do not use a compatible curve.</exception>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="pooling" /> is not a defined value.</exception>
    public static SlopeComparison CompareSlopes(
        RegressionPvalue a,
        RegressionPvalue b,
        double confidenceLevel = 0.95,
        SlopeVariancePooling pooling = SlopeVariancePooling.Pairwise)
    {
        ArgumentNullException.ThrowIfNull(a);
        ArgumentNullException.ThrowIfNull(b);
        return CompareSlopes([a, b], confidenceLevel, pooling).Pairwise[0];
    }

    /// <summary>
    ///     All K(K − 1) / 2 pairwise slope tests and the overall homogeneity F test.
    ///     K is the number of fits, which must be at least 2.
    /// </summary>
    /// <param name="fits">The fits, in the index order reported on each comparison. Not null, length ≥ 2, no null entry.</param>
    /// <param name="confidenceLevel">Confidence level for each pairwise interval. Default 0.95. Outside (0, 1) the intervals are NaN.</param>
    /// <param name="pooling">Residual variance for the pairs. Default <see cref="SlopeVariancePooling.Pairwise" />, which leaves a two-group <see cref="StackedRegression" /> comparison unchanged.</param>
    /// <param name="adjustment">Adjustment applied to the pairwise p-values. Default <see cref="PValueAdjustment.None" />. The F test is not adjusted.</param>
    /// <exception cref="ArgumentNullException"><paramref name="fits" /> is null, or any fit is null.</exception>
    /// <exception cref="ArgumentException">Fewer than two fits, or two fits use incompatible curves.</exception>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="pooling" /> or <paramref name="adjustment" /> is not a defined value.</exception>
    public static SlopeComparisonResult CompareSlopes(
        IEnumerable<RegressionPvalue> fits,
        double confidenceLevel = 0.95,
        SlopeVariancePooling pooling = SlopeVariancePooling.Pairwise,
        PValueAdjustment adjustment = PValueAdjustment.None)
    {
        var list = CopyFits(fits);
        RequireDefined(pooling);
        RequireDefined(adjustment);
        var work = ComputeHomogeneity(list);
        var overall = pooling == SlopeVariancePooling.Overall;
        var pairs = new SlopeComparison[list.Count * (list.Count - 1) / 2];
        var p = 0;
        for (var i = 0; i < list.Count; i++)
        {
            for (var j = i + 1; j < list.Count; j++)
            {
                pairs[p++] = ComparePair(
                    list[i], list[j], i, j, confidenceLevel,
                    overall, work.MeanSquare, work.Result.Df2, work.MeanSquareReady);
            }
        }

        if (adjustment != PValueAdjustment.None)
            ApplyAdjustment(pairs, adjustment);

        return new SlopeComparisonResult(work.Result, pairs, pooling, adjustment, confidenceLevel);
    }

    /// <summary>
    ///     ANCOVA parallel-slopes F test of H₀: every linearized slope is equal.
    /// </summary>
    /// <param name="fits">At least two fits sharing one curve. Null entries are rejected.</param>
    /// <returns>The F test. Fields are NaN when fewer than two groups have a defined slope, except
    ///     <see cref="SlopeHomogeneityResult.GroupCount" /> and <see cref="SlopeHomogeneityResult.GroupIndices" />,
    ///     which still report who qualified.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="fits" /> is null, or any fit is null.</exception>
    /// <exception cref="ArgumentException">Fewer than two fits, or two fits use incompatible curves.</exception>
    public static SlopeHomogeneityResult TestSlopeHomogeneity(IEnumerable<RegressionPvalue> fits)
    {
        var list = CopyFits(fits);
        return ComputeHomogeneity(list).Result;
    }

    private static List<RegressionPvalue> CopyFits(IEnumerable<RegressionPvalue> fits)
    {
        ArgumentNullException.ThrowIfNull(fits);
        var list = new List<RegressionPvalue>();
        foreach (var fit in fits)
        {
            if (fit is null)
                throw new ArgumentNullException(nameof(fits));
            list.Add(fit);
        }

        if (list.Count < 2)
            throw new ArgumentException("At least two fits are required.", nameof(fits));

        var first = list[0].Transform;
        for (var i = 1; i < list.Count; i++)
        {
            if (!first.IsCompatibleWith(list[i].Transform))
                throw new ArgumentException(
                    $"Fit {i} ({Describe(list[i].Transform)}) does not match fit 0 ({Describe(first)}). " +
                    "Slope comparison requires the same curve.",
                    nameof(fits));
        }

        return list;
    }

    private static string Describe(CurveTransform transform)
    {
        if (transform.Curve != CurveFit.Custom)
            return transform.Name;
        return string.IsNullOrEmpty(transform.Name) ? "custom (unnamed)" : $"custom \"{transform.Name}\"";
    }

    private static void RequireDefined(SlopeVariancePooling pooling)
    {
        if (!Enum.IsDefined(pooling))
            throw new ArgumentOutOfRangeException(nameof(pooling), pooling, "Unknown slope variance pooling.");
    }

    private static void RequireDefined(PValueAdjustment adjustment)
    {
        if (!Enum.IsDefined(adjustment))
            throw new ArgumentOutOfRangeException(nameof(adjustment), adjustment, "Unknown p-value adjustment.");
    }

    private readonly struct HomogeneityWork
    {
        public SlopeHomogeneityResult Result { get; init; }
        public double MeanSquare { get; init; }
        public bool MeanSquareReady { get; init; }
    }

    private static HomogeneityWork ComputeHomogeneity(IReadOnlyList<RegressionPvalue> fits)
    {
        var nan = double.NaN;
        var indices = new List<int>();
        for (var i = 0; i < fits.Count; i++)
        {
            if (fits[i].IsSlopeTestDefined())
                indices.Add(i);
        }

        IReadOnlyList<int> used = indices.ToArray();
        var k = indices.Count;
        if (k < 2)
        {
            return new HomogeneityWork
            {
                Result = new SlopeHomogeneityResult(nan, nan, nan, nan, nan, k, used)
            };
        }

        double n = 0, rssSeparate = 0, sxxTotal = 0, weightedSlope = 0;
        foreach (var index in indices)
        {
            var r = fits[index];
            n += r.N;
            rssSeparate += r.ResidualSumOfSquares;
            sxxTotal += r.SumOfSquaresX;
            weightedSlope += r.Slope * r.SumOfSquaresX;
        }

        var df1 = k - 1.0;
        var df2 = n - 2.0 * k;
        var common = sxxTotal > 0 && double.IsFinite(weightedSlope) ? weightedSlope / sxxTotal : nan;
        var ready = df2 > 0 && sxxTotal > 0 && double.IsFinite(rssSeparate);
        if (!ready)
        {
            return new HomogeneityWork
            {
                Result = new SlopeHomogeneityResult(nan, df1, df2 > 0 ? df2 : nan, nan, common, k, used)
            };
        }

        double extra = 0;
        foreach (var index in indices)
        {
            var d = fits[index].Slope - common;
            extra += fits[index].SumOfSquaresX * d * d;
        }

        double f;
        double p;
        if (rssSeparate == 0)
        {
            if (extra == 0)
            {
                return new HomogeneityWork
                {
                    Result = new SlopeHomogeneityResult(nan, df1, df2, nan, common, k, used),
                    MeanSquare = 0,
                    MeanSquareReady = true
                };
            }

            f = double.PositiveInfinity;
            p = 0;
        }
        else
        {
            f = (extra / df1) / (rssSeparate / df2);
            if (!double.IsFinite(f))
            {
                if (!double.IsPositiveInfinity(f))
                {
                    return new HomogeneityWork
                    {
                        Result = new SlopeHomogeneityResult(nan, df1, df2, nan, common, k, used),
                        MeanSquare = rssSeparate / df2,
                        MeanSquareReady = true
                    };
                }

                p = 0;
            }
            else
            {
                p = UpperTailFPValue(f, df1, df2);
            }
        }

        return new HomogeneityWork
        {
            Result = new SlopeHomogeneityResult(f, df1, df2, p, common, k, used),
            MeanSquare = rssSeparate / df2,
            MeanSquareReady = true
        };
    }

    private static SlopeComparison ComparePair(
        RegressionPvalue a, RegressionPvalue b, int indexA, int indexB, double confidenceLevel,
        bool overall, double overallMse, double overallDf, bool overallReady)
    {
        var nan = double.NaN;
        if (!a.IsSlopeTestDefined() || !b.IsSlopeTestDefined())
            return Blank(indexA, indexB);

        var diff = b.Slope - a.Slope;
        double df;
        double pooled;
        if (overall)
        {
            df = overallReady ? overallDf : nan;
            if (!overallReady || !(df > 0) || !double.IsFinite(diff))
                return Finish(indexA, indexB, diff, nan, nan, df > 0 ? df : nan, nan, confidenceLevel);
            pooled = overallMse;
        }
        else
        {
            df = a.N + b.N - 4;
            if (!(df > 0) || !double.IsFinite(diff))
                return Finish(indexA, indexB, diff, nan, nan, df > 0 ? df : nan, nan, confidenceLevel);
            pooled = (a.ResidualSumOfSquares + b.ResidualSumOfSquares) / df;
        }

        var se = Math.Sqrt(pooled * (1.0 / a.SumOfSquaresX + 1.0 / b.SumOfSquaresX));
        if (!double.IsFinite(se))
            return Finish(indexA, indexB, diff, nan, nan, df, nan, confidenceLevel);

        if (se == 0)
        {
            if (diff == 0)
                return Finish(indexA, indexB, diff, 0, nan, df, nan, confidenceLevel);
            var tInf = diff > 0 ? double.PositiveInfinity : double.NegativeInfinity;
            return Finish(indexA, indexB, diff, 0, tInf, df, 0, confidenceLevel);
        }

        var t = diff / se;
        var p = TwoTailedTPValue(t, df);
        return Finish(indexA, indexB, diff, se, t, df, p, confidenceLevel);
    }

    private static SlopeComparison Blank(int indexA, int indexB)
    {
        var nan = double.NaN;
        return new SlopeComparison(indexA, indexB, nan, nan, nan, nan, nan, nan, nan, nan, nan);
    }

    private static SlopeComparison Finish(
        int indexA, int indexB, double diff, double se, double t, double df, double p, double confidenceLevel)
    {
        var (lo, hi) = ConfidenceInterval(diff, se, df, confidenceLevel);
        return new SlopeComparison(indexA, indexB, diff, se, t, df, p, Log10OfT(p, t, df), lo, hi, p);
    }

    private static (double Lower, double Upper) ConfidenceInterval(double diff, double se, double df, double confidenceLevel)
    {
        var nan = double.NaN;
        if (!(confidenceLevel > 0.0) || !(confidenceLevel < 1.0)
            || !double.IsFinite(diff) || !double.IsFinite(se) || !(df > 0))
            return (nan, nan);
        if (se == 0.0)
            return diff == 0.0 ? (nan, nan) : (diff, diff);

        var tCritical = new StudentT(0, 1, df).InverseCumulativeDistribution(1 - (1 - confidenceLevel) / 2.0);
        if (!double.IsFinite(tCritical))
            return (nan, nan);
        var margin = tCritical * se;
        return (diff - margin, diff + margin);
    }

    private static double Log10OfT(double p, double t, double df)
    {
        if (double.IsNaN(p))
            return double.NaN;
        if (p > 0.0)
            return Math.Log10(p);
        if (double.IsInfinity(t))
            return double.NegativeInfinity;
        if (!double.IsFinite(t) || !(df > 0))
            return double.NaN;
        return RegressionPvalue.Log10TwoTailedStudentT(t, df);
    }

    private static void ApplyAdjustment(SlopeComparison[] pairs, PValueAdjustment adjustment)
    {
        var pValues = new double[pairs.Length];
        for (var i = 0; i < pairs.Length; i++)
            pValues[i] = pairs[i].PValue;

        var adjusted = adjustment switch
        {
            PValueAdjustment.Holm => RegressionQValue.Holm(pValues),
            PValueAdjustment.BenjaminiHochberg => RegressionQValue.BenjaminiHochberg(pValues),
            PValueAdjustment.BenjaminiYekutieli => RegressionQValue.BenjaminiYekutieli(pValues),
            _ => throw new ArgumentOutOfRangeException(nameof(adjustment), adjustment, "Unknown p-value adjustment.")
        };

        for (var i = 0; i < pairs.Length; i++)
            pairs[i] = pairs[i] with { AdjustedPValue = adjusted[i] };
    }

    private static double TwoTailedTPValue(double t, double df)
    {
        if (double.IsPositiveInfinity(t) || double.IsNegativeInfinity(t))
            return 0;
        if (!double.IsFinite(t) || !(df > 0))
            return double.NaN;
        var p = 2 * new StudentT(0, 1, df).CumulativeDistribution(-Math.Abs(t));
        return double.IsNaN(p) ? double.NaN : Math.Clamp(p, 0.0, 1.0);
    }

    /// <summary>
    ///     Upper tail of the F distribution, P(F ≥ f), via the regularized incomplete beta:
    ///     P(F_{d1,d2} ≥ f) = I_{d2/(d2 + d1 f)}(d2/2, d1/2). Computing 1 − CDF loses the tail.
    /// </summary>
    private static double UpperTailFPValue(double f, double df1, double df2)
    {
        if (f < 0 || !(df1 > 0) || !(df2 > 0) || double.IsNaN(f))
            return double.NaN;
        if (double.IsPositiveInfinity(f))
            return 0;
        var x = df2 / (df2 + df1 * f);
        var p = Beta.CDF(df2 / 2.0, df1 / 2.0, x);
        return double.IsNaN(p) ? double.NaN : Math.Clamp(p, 0.0, 1.0);
    }
}

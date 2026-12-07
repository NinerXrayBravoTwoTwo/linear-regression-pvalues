using MathNet.Numerics.Distributions;

namespace LinearRegression;

// Slope comparisons between stacked levels: adjacent-pair pooled t-test and the overall
// homogeneity-of-slopes F test. Formulas are in docs/MATH.md and docs/stacked-regression-contract.md.
public static partial class StackedRegression
{
    private static StackedSlopeComparison[] BuildSlopeComparisons(List<FittedLevel> fitted)
    {
        if (fitted.Count < 2)
            return [];

        var result = new StackedSlopeComparison[fitted.Count - 1];
        for (var i = 0; i < fitted.Count - 1; i++)
            result[i] = CompareSlopes(fitted[i], fitted[i + 1]);
        return result;
    }

    /// <summary>
    ///     Pooled two-sample t-test of H0: slope(from) = slope(to).
    ///     s_p² = (RSS_from + RSS_to) / (n_from + n_to − 4),
    ///     SE = √(s_p² (1/Sxx_from + 1/Sxx_to)),
    ///     t = (b_to − b_from) / SE, df = n_from + n_to − 4.
    /// </summary>
    private static StackedSlopeComparison CompareSlopes(FittedLevel from, FittedLevel to)
    {
        var nan = double.NaN;
        var a = from.Regression;
        var b = to.Regression;
        if (!a.SlopeTestDefined || !b.SlopeTestDefined)
            return new StackedSlopeComparison(from.Z, to.Z, nan, nan, nan, nan, nan);

        var n1 = a.N;
        var n2 = b.N;
        var df = n1 + n2 - 4;
        var diff = b.Slope - a.Slope;
        if (!(df > 0) || !double.IsFinite(diff))
            return new StackedSlopeComparison(from.Z, to.Z, diff, nan, nan, df > 0 ? df : nan, nan);

        var pooled = (a.ResidualSumOfSquaresValue + b.ResidualSumOfSquaresValue) / df;
        var se = Math.Sqrt(pooled * (1.0 / a.SumOfSquaresXValue + 1.0 / b.SumOfSquaresXValue));
        if (!double.IsFinite(se))
            return new StackedSlopeComparison(from.Z, to.Z, diff, nan, nan, df, nan);

        double t;
        double p;
        if (se == 0)
        {
            // Both fits are perfect. Equal slopes: 0/0. Different slopes: the difference is certain.
            if (diff == 0)
                return new StackedSlopeComparison(from.Z, to.Z, diff, 0, nan, df, nan);
            t = diff > 0 ? double.PositiveInfinity : double.NegativeInfinity;
            p = 0;
        }
        else
        {
            t = diff / se;
            p = TwoTailedTPValue(t, df);
        }

        return new StackedSlopeComparison(from.Z, to.Z, diff, se, t, df, p);
    }

    /// <summary>
    ///     ANCOVA parallel-slopes F test over the levels whose slope is defined.
    ///     RSS_separate = Σ RSS_k.
    ///     b_common = Σ (b_k Sxx_k) / Σ Sxx_k.
    ///     RSS_common − RSS_separate = Σ Sxx_k (b_k − b_common)².
    ///     df1 = K − 1, df2 = N − 2K.
    /// </summary>
    private static StackedSlopeHomogeneity BuildSlopeHomogeneity(List<FittedLevel> fitted)
    {
        var nan = double.NaN;
        var valid = new List<RegressionPvalue>();
        foreach (var level in fitted)
        {
            if (level.Regression.SlopeTestDefined)
                valid.Add(level.Regression);
        }

        var k = valid.Count;
        if (k < 2)
            return new StackedSlopeHomogeneity(nan, nan, nan, nan);

        double n = 0, rssSeparate = 0, sxxTotal = 0, weightedSlope = 0;
        foreach (var r in valid)
        {
            n += r.N;
            rssSeparate += r.ResidualSumOfSquaresValue;
            sxxTotal += r.SumOfSquaresXValue;
            weightedSlope += r.Slope * r.SumOfSquaresXValue;
        }

        var df1 = k - 1;
        var df2 = n - 2 * k;
        if (!(df2 > 0) || !(sxxTotal > 0) || !double.IsFinite(rssSeparate))
            return new StackedSlopeHomogeneity(nan, df1, df2 > 0 ? df2 : nan, nan);

        var common = weightedSlope / sxxTotal;
        double extra = 0;
        foreach (var r in valid)
        {
            var d = r.Slope - common;
            extra += r.SumOfSquaresXValue * d * d;
        }

        double f;
        double p;
        if (rssSeparate == 0)
        {
            if (extra == 0)
                return new StackedSlopeHomogeneity(nan, df1, df2, nan); // 0/0
            f = double.PositiveInfinity;
            p = 0;
        }
        else
        {
            f = (extra / df1) / (rssSeparate / df2);
            if (!double.IsFinite(f))
            {
                if (double.IsPositiveInfinity(f))
                    p = 0;
                else
                    return new StackedSlopeHomogeneity(nan, df1, df2, nan);
            }
            else
            {
                p = UpperTailFPValue(f, df1, df2);
            }
        }

        return new StackedSlopeHomogeneity(f, df1, df2, p);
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

using MathNet.Numerics.Distributions;
using LinearRegression;

namespace RegressionTest;

/// <summary>
///     Public slope comparison: two groups, K groups, pooling, adjustments, sums-only fits and curves.
/// </summary>
public class SlopeComparisonTests
{
    private static readonly List<(double x, double y)> Tiny5 = [(1, 2), (2, 4), (3, 5), (4, 4), (5, 5)];
    private static readonly List<(double x, double y)> Wide = [(0, 1), (2, 3), (4, 4), (6, 8), (8, 9)];
    private static readonly List<(double x, double y)> Third = [(1, 3), (2, 3.5), (3, 6), (4, 5), (5, 8), (6, 7)];

    [Fact]
    public void CompareSlopes_TwoGroups_MatchesPooledHandCalculation()
    {
        // scipy: tiny5 slope 0.6, wide slope 1.05; RSS 2.4 and 1.9; Sxx 10 and 40; n 5 and 5.
        var tiny = new RegressionPvalue(Tiny5);
        var wide = new RegressionPvalue(Wide);
        var cmp = SlopeComparisons.CompareSlopes(tiny, wide);

        Assert.Equal(0, cmp.IndexA);
        Assert.Equal(1, cmp.IndexB);
        Assert.Equal(0.45, cmp.Difference, 12);
        Assert.Equal(0.2993047499344661, cmp.StandardError, 12);
        Assert.Equal(1.5034843252522028, cmp.TStatistic, 12);
        Assert.Equal(6, cmp.DegreesOfFreedom);
        Assert.Equal(0.18340772065199126, cmp.PValue, 12);
        Assert.Equal(Math.Log10(cmp.PValue), cmp.Log10PValue, 12);
        Assert.Equal(cmp.PValue, cmp.AdjustedPValue);

        var tCrit = new StudentT(0, 1, cmp.DegreesOfFreedom).InverseCumulativeDistribution(0.975);
        Assert.Equal(cmp.Difference - tCrit * cmp.StandardError, cmp.CiLower, 10);
        Assert.Equal(cmp.Difference + tCrit * cmp.StandardError, cmp.CiUpper, 10);
        Assert.True(cmp.CiLower < cmp.Difference && cmp.Difference < cmp.CiUpper);
    }

    [Fact]
    public void CompareSlopes_TwoGroups_OverallPoolingEqualsPairwise()
    {
        var pair = SlopeComparisons.CompareSlopes(new RegressionPvalue(Tiny5), new RegressionPvalue(Wide));
        var overall = SlopeComparisons.CompareSlopes(
            new RegressionPvalue(Tiny5), new RegressionPvalue(Wide), pooling: SlopeVariancePooling.Overall);

        Assert.Equal(pair.Difference, overall.Difference);
        Assert.Equal(pair.StandardError, overall.StandardError);
        Assert.Equal(pair.TStatistic, overall.TStatistic);
        Assert.Equal(pair.DegreesOfFreedom, overall.DegreesOfFreedom);
        Assert.Equal(pair.PValue, overall.PValue);
        Assert.Equal(pair.CiLower, overall.CiLower);
        Assert.Equal(pair.CiUpper, overall.CiUpper);
    }

    [Fact]
    public void ConfidenceLevelOutsideUnitInterval_MakesOnlyTheIntervalNaN()
    {
        var cmp = SlopeComparisons.CompareSlopes(new RegressionPvalue(Tiny5), new RegressionPvalue(Wide), confidenceLevel: 1.5);
        Assert.Equal(0.18340772065199126, cmp.PValue, 12);
        Assert.False(double.IsNaN(cmp.Log10PValue));
        Assert.True(double.IsNaN(cmp.CiLower));
        Assert.True(double.IsNaN(cmp.CiUpper));

        var zero = SlopeComparisons.CompareSlopes(new RegressionPvalue(Tiny5), new RegressionPvalue(Wide), 0);
        Assert.True(double.IsNaN(zero.CiLower) && double.IsNaN(zero.CiUpper));
        Assert.Equal(cmp.PValue, zero.PValue);
    }

    [Fact]
    public void ThreeGroups_ReturnsEveryPair_AndTheHomogeneityReference()
    {
        var fits = new RegressionPvalue[]
        {
            new(Tiny5), new(Wide), new(Third)
        };
        var result = SlopeComparisons.CompareSlopes(fits);

        Assert.Equal(3, result.Pairwise.Count);
        Assert.Equal([(0, 1), (0, 2), (1, 2)], result.Pairwise.Select(p => (p.IndexA, p.IndexB)).ToArray());
        Assert.Equal(0.45, result.Pairwise[0].Difference, 12);
        Assert.Equal(6, result.Pairwise[0].DegreesOfFreedom);
        Assert.Equal(fits[2].Slope - fits[0].Slope, result.Pairwise[1].Difference, 12);
        Assert.Equal(fits[2].Slope - fits[1].Slope, result.Pairwise[2].Difference, 12);

        var h = result.Homogeneity;
        Assert.Equal(0.969708396178988, h.FStatistic, 10);
        Assert.Equal(2, h.Df1);
        Assert.Equal(10, h.Df2);
        Assert.Equal(0.41217764532838763, h.PValue, 10);
        Assert.Equal(3, h.GroupCount);
        Assert.Equal([0, 1, 2], h.GroupIndices.ToArray());

        var alone = SlopeComparisons.TestSlopeHomogeneity(fits);
        Assert.Equal(h.FStatistic, alone.FStatistic);
        Assert.Equal(h.PValue, alone.PValue);
        Assert.Equal(h.CommonSlope, alone.CommonSlope);

        double weight = 0, weighted = 0;
        foreach (var fit in fits)
        {
            var sxx = fit.VarianceX * (fit.N - 1);
            weight += sxx;
            weighted += fit.Slope * sxx;
        }
        Assert.Equal(weighted / weight, h.CommonSlope, 12);

        // Two levels: F = t² and the p-values agree.
        var two = SlopeComparisons.CompareSlopes(fits.Take(2));
        Assert.Equal(two.Pairwise[0].TStatistic * two.Pairwise[0].TStatistic, two.Homogeneity.FStatistic, 10);
        Assert.Equal(two.Pairwise[0].PValue, two.Homogeneity.PValue, 10);
    }

    [Fact]
    public void OverallPooling_UsesTheHomogeneityDegreesOfFreedom()
    {
        var fits = new[] { new RegressionPvalue(Tiny5), new RegressionPvalue(Wide), new RegressionPvalue(Third) };
        var pairwise = SlopeComparisons.CompareSlopes(fits, pooling: SlopeVariancePooling.Pairwise);
        var overall = SlopeComparisons.CompareSlopes(fits, pooling: SlopeVariancePooling.Overall);

        Assert.Equal(SlopeVariancePooling.Overall, overall.Pooling);
        Assert.Equal(10, overall.Pairwise[0].DegreesOfFreedom);
        Assert.Equal(6, pairwise.Pairwise[0].DegreesOfFreedom);
        Assert.NotEqual(pairwise.Pairwise[0].StandardError, overall.Pairwise[0].StandardError);
        Assert.Equal(pairwise.Pairwise[0].Difference, overall.Pairwise[0].Difference);

        double rss = 0, n = 0;
        foreach (var fit in fits)
        {
            rss += fit.ResidualStandardError * fit.ResidualStandardError * (fit.N - 2);
            n += fit.N;
        }
        var mse = rss / (n - 2 * fits.Length);
        var sxx0 = fits[0].VarianceX * (fits[0].N - 1);
        var sxx1 = fits[1].VarianceX * (fits[1].N - 1);
        var expectedSe = Math.Sqrt(mse * (1 / sxx0 + 1 / sxx1));
        Assert.Equal(expectedSe, overall.Pairwise[0].StandardError, 10);
        Assert.Equal(overall.Pairwise[0].Difference / overall.Pairwise[0].StandardError, overall.Pairwise[0].TStatistic, 10);
    }

    [Theory]
    [InlineData(PValueAdjustment.Holm)]
    [InlineData(PValueAdjustment.BenjaminiHochberg)]
    [InlineData(PValueAdjustment.BenjaminiYekutieli)]
    public void Adjustments_MatchRegressionQValue(PValueAdjustment adjustment)
    {
        var result = SlopeComparisons.CompareSlopes(
            [new RegressionPvalue(Tiny5), new RegressionPvalue(Wide), new RegressionPvalue(Third)],
            adjustment: adjustment);
        var raw = result.Pairwise.Select(p => p.PValue).ToArray();
        var expected = adjustment switch
        {
            PValueAdjustment.Holm => RegressionQValue.Holm(raw),
            PValueAdjustment.BenjaminiHochberg => RegressionQValue.BenjaminiHochberg(raw),
            PValueAdjustment.BenjaminiYekutieli => RegressionQValue.BenjaminiYekutieli(raw),
            _ => throw new InvalidOperationException()
        };

        Assert.Equal(expected, result.Pairwise.Select(p => p.AdjustedPValue).ToArray());
        Assert.Equal(raw, result.Pairwise.Select(p => p.PValue).ToArray());
    }

    [Fact]
    public void DegenerateGroup_MakesItsPairsNaN_AndIsLeftOutOfTheFTest()
    {
        var flat = new RegressionPvalue([(2.0, 1), (2, 3), (2, 5)]);
        var result = SlopeComparisons.CompareSlopes(
            [new RegressionPvalue(Tiny5), flat, new RegressionPvalue(Wide)]);

        Assert.True(double.IsNaN(result.Pairwise[0].Difference));
        Assert.True(double.IsNaN(result.Pairwise[0].PValue));
        Assert.True(double.IsNaN(result.Pairwise[0].Log10PValue));
        Assert.True(double.IsNaN(result.Pairwise[0].AdjustedPValue));
        Assert.True(double.IsNaN(result.Pairwise[2].PValue));
        Assert.False(double.IsNaN(result.Pairwise[1].PValue));
        Assert.Equal(0, result.Pairwise[1].IndexA);
        Assert.Equal(2, result.Pairwise[1].IndexB);
        Assert.Equal([0, 2], result.Homogeneity.GroupIndices.ToArray());
        Assert.Equal(2, result.Homogeneity.GroupCount);
        Assert.False(double.IsNaN(result.Homogeneity.FStatistic));

        var adjusted = SlopeComparisons.CompareSlopes(
            [new RegressionPvalue(Tiny5), flat, new RegressionPvalue(Wide)],
            adjustment: PValueAdjustment.Holm);
        Assert.True(double.IsNaN(adjusted.Pairwise[0].AdjustedPValue));
        Assert.Equal(adjusted.Pairwise[1].PValue, adjusted.Pairwise[1].AdjustedPValue);
    }

    [Fact]
    public void FromSums_MatchesThePointFitComparison()
    {
        var tiny = new RegressionPvalue(Tiny5);
        var wide = new RegressionPvalue(Wide);
        var tinySums = RegressionPvalue.FromSums(
            tiny.N, tiny.Sx, tiny.Sy, tiny.Sx2, tiny.Sy2, tiny.Sxy,
            minX: tiny.MinX, maxX: tiny.MaxX, minY: tiny.MinY, maxY: tiny.MaxY);
        var wideSums = RegressionPvalue.FromCenteredSums(
            wide.N, wide.MeanX, wide.MeanY,
            wide.VarianceX * (wide.N - 1), wide.VarianceY * (wide.N - 1), wide.Slope * wide.VarianceX * (wide.N - 1),
            minX: wide.MinX, maxX: wide.MaxX, minY: wide.MinY, maxY: wide.MaxY);

        var fromPoints = SlopeComparisons.CompareSlopes(tiny, wide);
        var fromSums = SlopeComparisons.CompareSlopes(tinySums, wideSums);

        Assert.Equal(fromPoints.Difference, fromSums.Difference, 12);
        Assert.Equal(fromPoints.StandardError, fromSums.StandardError, 12);
        Assert.Equal(fromPoints.PValue, fromSums.PValue, 12);
        Assert.Equal(fromPoints.DegreesOfFreedom, fromSums.DegreesOfFreedom);
        Assert.Equal(0, tinySums.ExcludedPointCount);
    }

    [Fact]
    public void CurveFits_CompareTheLinearizedSlope()
    {
        var rawA = new List<(double x, double y)> { (1, 2), (2, 3), (3, 5), (4, 4), (5, 8) };
        var rawB = new List<(double x, double y)> { (1, 1.5), (2, 2.2), (3, 4), (4, 7), (5, 11) };
        var curveA = new RegressionPvalue(rawA, CurveFit.Exponential);
        var curveB = new RegressionPvalue(rawB, CurveFit.Exponential);
        var linearA = new RegressionPvalue(rawA.Select(p => (p.x, Math.Log(p.y))).ToList());
        var linearB = new RegressionPvalue(rawB.Select(p => (p.x, Math.Log(p.y))).ToList());

        var fromCurves = SlopeComparisons.CompareSlopes(curveA, curveB);
        var fromLogs = SlopeComparisons.CompareSlopes(linearA, linearB);

        Assert.Equal(curveB.CurveM - curveA.CurveM, fromCurves.Difference);
        Assert.Equal(fromLogs.Difference, fromCurves.Difference, 12);
        Assert.Equal(fromLogs.StandardError, fromCurves.StandardError, 12);
        Assert.Equal(fromLogs.PValue, fromCurves.PValue, 12);
        Assert.Equal(fromLogs.Log10PValue, fromCurves.Log10PValue, 12);
    }

    [Fact]
    public void PerfectFits_WithDifferentSlopes_AreCertain()
    {
        var a = new RegressionPvalue([(1.0, 1), (2, 2), (3, 3), (4, 4)]);
        var b = new RegressionPvalue([(1.0, 2), (2, 4), (3, 6), (4, 8)]);
        var cmp = SlopeComparisons.CompareSlopes(a, b);

        Assert.Equal(1, cmp.Difference);
        Assert.Equal(0, cmp.StandardError);
        Assert.True(double.IsPositiveInfinity(cmp.TStatistic));
        Assert.Equal(0, cmp.PValue);
        Assert.True(double.IsNegativeInfinity(cmp.Log10PValue));
        Assert.Equal(cmp.Difference, cmp.CiLower);
        Assert.Equal(cmp.Difference, cmp.CiUpper);
    }

    [Fact]
    public void CustomTransforms_MatchByName()
    {
        var namedA = new CurveTransform("ln-y", null, Math.Log, null, Math.Exp);
        var namedB = new CurveTransform("ln-y", null, v => Math.Log(v), null, Math.Exp);
        var other = new CurveTransform("ln-x", Math.Log, null, Math.Exp, null);
        var data = new List<(double x, double y)> { (1, 2), (2, 3), (3, 5), (4, 4), (5, 6) };

        var ok = SlopeComparisons.CompareSlopes(
            new RegressionPvalue(data, namedA),
            new RegressionPvalue(data, namedB));
        Assert.Equal(0, ok.Difference, 12);

        Assert.Throws<ArgumentException>(() => SlopeComparisons.CompareSlopes(
            new RegressionPvalue(data, namedA),
            new RegressionPvalue([(1.0, 1), (2, 2), (3, 4), (4, 4)], other)));

        var shared = new CurveTransform(null, Math.Log, null, Math.Exp);
        var sameInstance = SlopeComparisons.CompareSlopes(
            new RegressionPvalue(data, shared),
            new RegressionPvalue(data, shared));
        Assert.False(double.IsNaN(sameInstance.PValue));

        Assert.Throws<ArgumentException>(() => SlopeComparisons.CompareSlopes(
            new RegressionPvalue(data, new CurveTransform(null, Math.Log, null, Math.Exp)),
            new RegressionPvalue(data, new CurveTransform(null, Math.Log, null, Math.Exp))));

        Assert.Throws<ArgumentException>(() => SlopeComparisons.CompareSlopes(
            new RegressionPvalue(data, CurveFit.Exponential),
            new RegressionPvalue(data, namedA)));
    }

    [Fact]
    public void NullAndTooFewFits_Throw()
    {
        var fit = new RegressionPvalue(Tiny5);
        Assert.Throws<ArgumentNullException>(() => SlopeComparisons.CompareSlopes(null!, fit));
        Assert.Throws<ArgumentNullException>(() => SlopeComparisons.CompareSlopes(fit, null!));
        Assert.Throws<ArgumentNullException>(() => SlopeComparisons.CompareSlopes((IEnumerable<RegressionPvalue>)null!));
        Assert.Throws<ArgumentNullException>(() => SlopeComparisons.TestSlopeHomogeneity(null!));
        Assert.Throws<ArgumentNullException>(() => SlopeComparisons.CompareSlopes([fit, null!]));
        Assert.Throws<ArgumentException>(() => SlopeComparisons.CompareSlopes([fit]));
        Assert.Throws<ArgumentException>(() => SlopeComparisons.TestSlopeHomogeneity(Array.Empty<RegressionPvalue>()));
        Assert.Throws<ArgumentException>(() =>
            SlopeComparisons.CompareSlopes(new RegressionPvalue(Tiny5, CurveFit.Power), new RegressionPvalue(Wide, CurveFit.Exponential)));
    }
}

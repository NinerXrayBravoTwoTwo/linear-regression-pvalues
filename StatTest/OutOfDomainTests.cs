using LinearRegression;

namespace RegressionTest;

/// <summary>
///     Dropping points that a curve transform cannot accept, and <see cref="CurveTransform.Name" />.
/// </summary>
public class OutOfDomainTests
{
    private static readonly List<(double x, double y)> Small =
        [(1, 2), (2, 3), (3, 5), (4, 4), (5, 6)];

    [Fact]
    public void Include_IsTheDefault_AndStillPoisonsTheFit()
    {
        var data = new List<(double x, double y)>(Small) { (3, 0) };
        var kept = new RegressionPvalue(data, CurveFit.Exponential);

        Assert.Equal(OutOfDomainPoints.Include, kept.OutOfDomain);
        Assert.Equal(0, kept.ExcludedPointCount);
        Assert.Equal(data.Count, kept.N);
        Assert.True(double.IsNaN(kept.PValue));
        Assert.True(double.IsNaN(kept.Slope));
    }

    [Theory]
    [InlineData(CurveFit.Exponential, 3.0, 0.0)]
    [InlineData(CurveFit.Exponential, 3.0, -1.0)]
    [InlineData(CurveFit.Power, 0.0, 5.0)]
    [InlineData(CurveFit.Power, -2.0, 4.0)]
    [InlineData(CurveFit.Logarithmic, -3.0, 5.0)]
    [InlineData(CurveFit.Logarithmic, 0.0, 5.0)]
    public void Drop_OmitsTheBadPoint_AndMatchesTheFitWithoutIt(CurveFit curve, double badX, double badY)
    {
        var clean = new RegressionPvalue(Small, curve);
        var data = new List<(double x, double y)>(Small) { (badX, badY) };
        var dropped = new RegressionPvalue(data, curve, OutOfDomainPoints.Drop);

        Assert.Equal(OutOfDomainPoints.Drop, dropped.OutOfDomain);
        Assert.Equal(1, dropped.ExcludedPointCount);
        Assert.Equal(clean.N, dropped.N);
        Assert.Equal(data.Count, dropped.N + dropped.ExcludedPointCount);
        Assert.Equal(clean.Slope, dropped.Slope);
        Assert.Equal(clean.YIntercept, dropped.YIntercept);
        Assert.Equal(clean.PValue, dropped.PValue);
        Assert.Equal(clean.DataPointsCount(), dropped.DataPointsCount());
    }

    [Fact]
    public void Drop_CustomNonFinite_IncludesInfinity()
    {
        var transform = new CurveTransform("recip", x: null, y: v => v == 0 ? double.PositiveInfinity : 1 / v, inverseY: v => 1 / v);
        var data = new List<(double x, double y)>(Small) { (9, 0) };
        var dropped = new RegressionPvalue(data, transform, OutOfDomainPoints.Drop);
        var clean = new RegressionPvalue(Small, transform);

        Assert.Equal(1, dropped.ExcludedPointCount);
        Assert.Equal(clean.Slope, dropped.Slope);
        Assert.Equal(clean.PValue, dropped.PValue);
    }

    [Fact]
    public void Drop_KeepsIdsAligned_WhenTheMiddlePointIsOutOfDomain()
    {
        var data = new List<(string id, double x, double y)>
        {
            ("a", 1, 2), ("bad", 2, -1), ("c", 3, 5), ("d", 4, 4)
        };
        var fit = new RegressionPvalue(data, CurveFit.Exponential, OutOfDomainPoints.Drop);

        Assert.Equal(1, fit.ExcludedPointCount);
        Assert.Equal(["a", "c", "d"], fit.IdPoints.ToArray());
        Assert.Equal(3, fit.DataPointsCount());
        Assert.Equal(1, fit.DataPoints.ElementAt(0).x);
        Assert.Equal(Math.Log(5), fit.DataPoints.ElementAt(1).y, 12);
    }

    [Fact]
    public void Drop_SpanConstructor_SkipsTheBadPointAndItsId()
    {
        string[] ids = ["a", "bad", "c"];
        double[] xs = [1, 2, 3];
        double[] ys = [2, 0, 5];
        var fit = new RegressionPvalue(ids, xs, ys, CurveFit.Power, OutOfDomainPoints.Drop);

        Assert.Equal(1, fit.ExcludedPointCount);
        Assert.Equal(2, fit.N);
        Assert.Equal(["a", "c"], fit.IdPoints.ToArray());
    }

    [Fact]
    public void Drop_OnLaterAdd_AndDecOfADroppedPointIsANoOp()
    {
        var fit = new RegressionPvalue(CurveFit.Logarithmic, OutOfDomainPoints.Drop);
        foreach (var (x, y) in Small)
            fit.Add(x, y);
        fit.Add(-1, 5);
        fit.Add(0, 5);

        Assert.Equal(2, fit.ExcludedPointCount);
        Assert.Equal(Small.Count, fit.N);
        var slope = fit.Slope;
        fit.Dec(-1, 5);
        Assert.Equal(2, fit.ExcludedPointCount);
        Assert.Equal(slope, fit.Slope);
        Assert.Equal(Small.Count, fit.N);
    }

    [Fact]
    public void Drop_LinearNonFinitePoint_IsExcluded()
    {
        var data = new List<(double x, double y)> { (1, 2), (2, double.NaN), (3, 4), (4, 5) };
        var dropped = new RegressionPvalue(data, OutOfDomainPoints.Drop);
        var clean = new RegressionPvalue([(1, 2.0), (3, 4), (4, 5)]);

        Assert.Equal(1, dropped.ExcludedPointCount);
        Assert.Equal(clean.Slope, dropped.Slope);
        Assert.Equal(clean.PValue, dropped.PValue);
        Assert.False(double.IsNaN(dropped.PValue));
    }

    [Fact]
    public void Drop_QValueConstructor_UsesTheSameRule()
    {
        var data = new List<(double x, double y)>(Small) { (6, -2) };
        var q = new RegressionQValue(data, CurveFit.Exponential, OutOfDomainPoints.Drop);
        var clean = new RegressionPvalue(Small, CurveFit.Exponential);

        Assert.Equal(1, q.ExcludedPointCount);
        Assert.Equal(clean.PValue, q.PValue);
    }

    [Fact]
    public void UndefinedOutOfDomainPolicy_Throws()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new RegressionPvalue((OutOfDomainPoints)99));
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            StackedRegression.Fit([new StackedLevelInput(0, null, Small)], outOfDomain: (OutOfDomainPoints)99));
    }

    [Fact]
    public void BuiltInNames_AreCanonical()
    {
        Assert.Equal("Linear", CurveTransform.Linear.Name);
        Assert.Equal("Exponential", CurveTransform.Exponential.Name);
        Assert.Equal("Power", CurveTransform.Power.Name);
        Assert.Equal("Logarithmic", CurveTransform.Logarithmic.Name);
        Assert.Equal("Exponential", CurveTransform.For(CurveFit.Exponential).Name);
        Assert.True(CurveTransform.Exponential.IsCompatibleWith(CurveTransform.For(CurveFit.Exponential)));
    }

    [Fact]
    public void CustomName_MatchesByOrdinalName_AndUnnamedFallsBackToReference()
    {
        var unnamed = new CurveTransform(x: null, y: Math.Log, inverseY: Math.Exp);
        var alsoUnnamed = new CurveTransform(x: null, y: Math.Log, inverseY: Math.Exp);
        var named = new CurveTransform("ln-y", x: null, y: Math.Log, inverseY: Math.Exp);
        var sameName = new CurveTransform("ln-y", x: null, y: v => Math.Log(v), inverseY: Math.Exp);
        var otherName = new CurveTransform("other", x: null, y: Math.Log, inverseY: Math.Exp);
        var blank = new CurveTransform("", x: null, y: Math.Log, inverseY: Math.Exp);

        Assert.Equal("", unnamed.Name);
        Assert.Equal("ln-y", named.Name);
        Assert.True(named.IsCompatibleWith(sameName));
        Assert.False(named.IsCompatibleWith(otherName));
        Assert.False(unnamed.IsCompatibleWith(alsoUnnamed));
        Assert.True(unnamed.IsCompatibleWith(unnamed));
        Assert.False(named.IsCompatibleWith(unnamed));
        Assert.False(blank.IsCompatibleWith(alsoUnnamed));
        Assert.False(named.IsCompatibleWith(CurveTransform.Exponential));
        Assert.False(named.IsCompatibleWith(null));
        Assert.False(string.Equals(named.Name, "LN-Y", StringComparison.Ordinal));
        Assert.False(named.IsCompatibleWith(new CurveTransform("LN-Y", null, Math.Log, null, Math.Exp)));
    }
}

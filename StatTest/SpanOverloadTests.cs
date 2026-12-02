#if !LIB_NETSTANDARD20
using LinearRegression;

namespace RegressionTest;

/// <summary>
///     Span overloads (net8.0 and net10.0 builds of the library; netstandard2.0 has none) must give exactly the
///     same results as the table-based constructors, because both run the same Add path over the same values.
/// </summary>
public class SpanOverloadTests
{
    private static readonly (double x, double y)[] Tiny5 = [(1, 2), (2, 4), (3, 5), (4, 4), (5, 5)];

    private static readonly (double x, double y)[] Census =
    [
        (1890, 62947714), (1900, 75994575), (1910, 91972266), (1920, 105710620), (1930, 122775046),
        (1940, 131669275), (1950, 150697361), (1960, 179323175), (1970, 203235298)
    ];

    private static readonly (double x, double y)[] Small = [(1, 2.1), (2, 3.9), (3, 6.2), (4, 7.8), (5, 10.5), (6, 11.9)];

    private static (double[] xs, double[] ys) Split((double x, double y)[] points) =>
        (points.Select(p => p.x).ToArray(), points.Select(p => p.y).ToArray());

    private static void AssertSameSums(Regression table, Regression span)
    {
        Assert.Equal(table.N, span.N);
        Assert.Equal(table.Sx, span.Sx);
        Assert.Equal(table.Sy, span.Sy);
        Assert.Equal(table.Sx2, span.Sx2);
        Assert.Equal(table.Sy2, span.Sy2);
        Assert.Equal(table.Sxy, span.Sxy);
        Assert.Equal(table.MinX, span.MinX);
        Assert.Equal(table.MaxX, span.MaxX);
        Assert.Equal(table.MinY, span.MinY);
        Assert.Equal(table.MaxY, span.MaxY);
        Assert.Equal(table.Slope, span.Slope);
        Assert.Equal(table.YIntercept, span.YIntercept);
        Assert.Equal(table.Correlation, span.Correlation);
        Assert.Equal(table.VarianceX, span.VarianceX);
        Assert.Equal(table.VarianceY, span.VarianceY);
        Assert.Equal(table.StdDevX, span.StdDevX);
        Assert.Equal(table.CurveB, span.CurveB);
        Assert.Equal(table.Curve, span.Curve);
    }

    private static void AssertSamePointBased(RegressionPvalue table, RegressionPvalue span, double probeX)
    {
        AssertSameSums(table, span);
        Assert.Equal(table.DataPoints, span.DataPoints);
        Assert.Equal(table.IdPoints, span.IdPoints);
        Assert.Equal(table.PValue, span.PValue);
        Assert.Equal(table.ConfidenceInterval(), span.ConfidenceInterval());
        Assert.Equal(table.InterceptStandardError, span.InterceptStandardError);
        Assert.Equal(table.MeanResponseInterval(probeX), span.MeanResponseInterval(probeX));
        Assert.Equal(table.PredictionInterval(probeX), span.PredictionInterval(probeX));
        Assert.Equal(table.Residuals(), span.Residuals());
        Assert.Equal(table.CurveResiduals(), span.CurveResiduals());
        Assert.Equal(table.CurveMeanResponseInterval(probeX), span.CurveMeanResponseInterval(probeX));
    }

    [Fact]
    public void Regression_FromSpans_EqualsTableConstructor()
    {
        var (xs, ys) = Split(Tiny5);
        AssertSameSums(new Regression(Tiny5), new Regression(xs, ys));
        AssertSameSums(new Regression(Tiny5), new Regression(xs.AsSpan(), ys.AsSpan()));
        AssertSameSums(new Regression(Tiny5), new Regression(new ReadOnlySpan<double>(xs), new ReadOnlySpan<double>(ys)));
    }

    [Fact]
    public void Regression_FromStackallocSpans_Works()
    {
        Span<double> xs = stackalloc double[] { 1, 2, 3, 4, 5 };
        Span<double> ys = stackalloc double[] { 2, 4, 5, 4, 5 };
        AssertSameSums(new Regression(Tiny5), new Regression(xs, ys));
    }

    [Theory]
    [InlineData(CurveFit.Linear)]
    [InlineData(CurveFit.Exponential)]
    [InlineData(CurveFit.Power)]
    [InlineData(CurveFit.Logarithmic)]
    public void Regression_CurveFromSpans_EqualsTableConstructor(CurveFit curve)
    {
        var (xs, ys) = Split(Small);
        AssertSameSums(new Regression(Small, curve), new Regression(xs, ys, curve));
        var t = CurveTransform.For(curve);
        AssertSameSums(new Regression(Small, t), new Regression(xs, ys, t));
    }

    [Fact]
    public void Regression_CustomTransformFromSpans_EqualsTableConstructor()
    {
        var (xs, ys) = Split(Census);
        var custom = new CurveTransform(x: null, y: v => 1 / v, inverseY: v => 1 / v);
        AssertSameSums(new Regression(Census, custom), new Regression(xs, ys, custom));
    }

    [Fact]
    public void RegressionPvalue_FromSpans_EqualsTableConstructor_Exactly()
    {
        var (xs, ys) = Split(Tiny5);
        AssertSamePointBased(new RegressionPvalue(Tiny5.ToList()), new RegressionPvalue(xs, ys), 3);
    }

    [Theory]
    [InlineData(CurveFit.Exponential)]
    [InlineData(CurveFit.Power)]
    [InlineData(CurveFit.Logarithmic)]
    [InlineData(CurveFit.Linear)]
    public void RegressionPvalue_CurveFromSpans_EqualsTableConstructor_Exactly(CurveFit curve)
    {
        var (xs, ys) = Split(Small);
        AssertSamePointBased(new RegressionPvalue(Small.ToList(), curve), new RegressionPvalue(xs, ys, curve), 3.5);
        var t = CurveTransform.For(curve);
        AssertSamePointBased(new RegressionPvalue(Small.ToList(), t), new RegressionPvalue(xs, ys, t), 3.5);
    }

    [Fact]
    public void RegressionPvalue_CensusExponentialFromSpans_MatchesTable()
    {
        var (xs, ys) = Split(Census);
        var span = new RegressionPvalue(xs, ys, CurveFit.Exponential);
        AssertSamePointBased(new RegressionPvalue(Census.ToList(), CurveFit.Exponential), span, 2000);
        Assert.Equal(314510828.7531725, span.PredictY(2000), 3);
    }

    [Fact]
    public void RegressionPvalue_WithIds_EqualsIdListConstructor()
    {
        string[] ids = ["a", "b", "c", "d", "e"];
        var (xs, ys) = Split(Tiny5);
        var tagged = Tiny5.Select((p, i) => (ids[i], p.x, p.y)).ToList();
        AssertSamePointBased(new RegressionPvalue(tagged), new RegressionPvalue(ids, xs, ys), 3);
        Assert.Equal(ids, new RegressionPvalue(ids.AsSpan(), xs.AsSpan(), ys.AsSpan()).IdPoints);
    }

    [Fact]
    public void RegressionPvalue_WithIdsAndCurve_EqualsIdListConstructor()
    {
        string[] ids = ["a", "b", "c", "d", "e", "f"];
        var (xs, ys) = Split(Small);
        var tagged = Small.Select((p, i) => (ids[i], p.x, p.y)).ToList();
        AssertSamePointBased(new RegressionPvalue(tagged, CurveFit.Power), new RegressionPvalue(ids, xs, ys, CurveFit.Power), 3.5);
        var t = CurveTransform.For(CurveFit.Exponential);
        AssertSamePointBased(new RegressionPvalue(tagged, t), new RegressionPvalue(ids, xs, ys, t), 3.5);
    }

    [Fact]
    public void RegressionQValue_FromSpans_EqualsTableConstructor()
    {
        var (xs, ys) = Split(Tiny5);
        var table = new RegressionQValue(Tiny5.ToList());
        var span = new RegressionQValue(xs, ys);
        AssertSamePointBased(table, span, 3);
        Assert.Equal(table.QValue(new List<double> { 0.01, 0.2, table.PValue }), span.QValue(new List<double> { 0.01, 0.2, span.PValue }));
        string[] ids = ["a", "b", "c", "d", "e"];
        Assert.Equal(ids, new RegressionQValue(ids, xs, ys).IdPoints);
    }

    [Fact]
    public void RegressionPvalue_FromSpans_KeepsAddAndDecInSync()
    {
        var (xs, ys) = Split(Tiny5);
        var span = new RegressionPvalue(xs, ys);
        span.Add(6, 8);
        span.Dec(1, 2);
        var expected = Tiny5.Skip(1).Append((6.0, 8.0)).ToList();
        AssertSamePointBased(new RegressionPvalue(expected), span, 3);
    }

    [Fact]
    public void LengthMismatch_Throws_ArgumentException()
    {
        double[] xs = [1, 2, 3];
        double[] ys = [1, 2];
        string[] ids = ["a", "b"];
        Assert.Throws<ArgumentException>(() => new Regression(xs, ys));
        Assert.Throws<ArgumentException>(() => new Regression(xs, ys, CurveFit.Exponential));
        Assert.Throws<ArgumentException>(() => new Regression(xs, ys, CurveTransform.Linear));
        Assert.Throws<ArgumentException>(() => new RegressionPvalue(xs, ys));
        Assert.Throws<ArgumentException>(() => new RegressionPvalue(xs, ys, CurveFit.Power));
        Assert.Throws<ArgumentException>(() => new RegressionPvalue(xs, ys, CurveTransform.Linear));
        Assert.Throws<ArgumentException>(() => new RegressionPvalue(ids, xs, [1.0, 2, 3]));
        Assert.Throws<ArgumentException>(() => new RegressionPvalue(["a", "b", "c"], xs, ys));
        Assert.Throws<ArgumentException>(() => new RegressionPvalue(ids, xs, ys, CurveFit.Linear));
        Assert.Throws<ArgumentException>(() => new RegressionQValue(xs, ys));
        var ex = Assert.Throws<ArgumentException>(() => new Regression(xs, ys));
        Assert.Equal("ys", ex.ParamName);
        Assert.Contains("same length", ex.Message);
    }

    [Fact]
    public void CurveFitCustom_WithSpans_ThrowsLikeTheListConstructor()
    {
        double[] xs = [1, 2, 3];
        Assert.Throws<ArgumentOutOfRangeException>(() => new Regression(xs, xs, CurveFit.Custom));
        Assert.Throws<ArgumentOutOfRangeException>(() => new RegressionPvalue(xs, xs, CurveFit.Custom));
    }

    [Fact]
    public void EmptySpans_GiveEmptyInstance()
    {
        var r = new RegressionPvalue(ReadOnlySpan<double>.Empty, ReadOnlySpan<double>.Empty);
        var empty = new RegressionPvalue();
        Assert.Equal(0, r.N);
        Assert.Empty(r.DataPoints);
        Assert.Empty(r.IdPoints);
        Assert.Equal(empty.MinX, r.MinX);
        Assert.True(double.IsNaN(r.PValue));
        Assert.Empty(new RegressionPvalue(ReadOnlySpan<string>.Empty, ReadOnlySpan<double>.Empty, ReadOnlySpan<double>.Empty).IdPoints);
    }

    [Fact]
    public void AddRange_EqualsAddLoop_AndIsAllOrNothingOnMismatch()
    {
        var (xs, ys) = Split(Tiny5);
        var loop = new RegressionPvalue();
        foreach (var (x, y) in Tiny5) loop.Add(x, y);
        var range = new RegressionPvalue();
        range.AddRange(xs, ys);
        AssertSamePointBased(loop, range, 3);

        range.AddRange(xs.AsSpan(0, 2), ys.AsSpan(0, 2)); // append more
        Assert.Equal(7, range.N);
        Assert.Equal(7, range.DataPointsCount());

        var n = range.N;
        Assert.Throws<ArgumentException>(() => range.AddRange(xs, ys.AsSpan(0, 3)));
        Assert.Equal(n, range.N); // nothing was added
        Assert.Equal(n, range.DataPointsCount());
    }

    [Fact]
    public void AddRange_OnPlainRegression_AppliesTheCurveTransform()
    {
        var (xs, ys) = Split(Census);
        var stream = new Regression(CurveFit.Exponential);
        stream.AddRange(xs, ys);
        Assert.Equal(314510828.7531725, stream.PredictY(2000), 3);
        AssertSameSums(new Regression(Census, CurveFit.Exponential), stream);
    }

    [Fact]
    public void AddRange_OnIdInstance_AppendsEmptyIds()
    {
        string[] ids = ["a", "b"];
        var r = new RegressionPvalue(ids, [1.0, 2.0], [2.0, 4.0]);
        r.AddRange([3.0, 4.0], [5.0, 4.0]);
        Assert.Equal(["a", "b", "", ""], r.IdPoints);
        Assert.Equal(4, r.DataPointsCount());
    }

    [Fact]
    public void SpanConstructors_CopyTheData()
    {
        var xs = new double[] { 1, 2, 3, 4, 5 };
        var ys = new double[] { 2, 4, 5, 4, 5 };
        var r = new RegressionPvalue(xs, ys);
        xs[0] = 1000;
        ys[4] = -1000;
        Assert.Equal((1.0, 2.0), r.DataPoints.First());
        Assert.Equal((5.0, 5.0), r.DataPoints.Last());
    }

    [Fact]
    public void LargeSpan_EqualsTable()
    {
        var rng = new Random(7);
        var pts = Enumerable.Range(0, 5000).Select(i => (x: 1e6 + i * 0.01, y: rng.NextDouble() * 10 + i * 0.001)).ToArray();
        var (xs, ys) = Split(pts);
        AssertSamePointBased(new RegressionPvalue(pts.ToList()), new RegressionPvalue(xs, ys), 1e6 + 20);
    }
}
#endif

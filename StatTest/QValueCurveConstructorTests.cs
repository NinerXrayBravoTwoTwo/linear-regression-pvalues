using LinearRegression;

namespace RegressionTest;

/// <summary>
///     Curve-fit constructors on <see cref="RegressionQValue" /> must match the equivalent
///     <see cref="RegressionPvalue" /> constructors. The q-value uses the linearized-space slope p-value.
/// </summary>
public class QValueCurveConstructorTests
{
    // TI Applied Statistics p. 5-11: US census 1890-1970.
    private static readonly List<(double x, double y)> Census =
    [
        (1890, 62947714), (1900, 75994575), (1910, 91972266), (1920, 105710620), (1930, 122775046),
        (1940, 131669275), (1950, 150697361), (1960, 179323175), (1970, 203235298)
    ];

    private static readonly List<(double x, double y)> Small =
        [(1, 2.1), (2, 3.9), (3, 6.2), (4, 7.8), (5, 10.5), (6, 11.9)];

    private static readonly List<(double x, double y)> Tiny5 = [(1, 2), (2, 4), (3, 5), (4, 4), (5, 5)];

    private static void AssertMatchesPvalue(RegressionPvalue expected, RegressionQValue actual, double probeX)
    {
        Assert.Equal(expected.Curve, actual.Curve);
        if (expected.Curve != CurveFit.Custom)
            Assert.Same(expected.Transform, actual.Transform); // built-in transforms are shared instances
        Assert.Equal(expected.DataPoints, actual.DataPoints);
        Assert.Equal(expected.IdPoints, actual.IdPoints);
        Assert.Equal(expected.N, actual.N);
        Assert.Equal(expected.PValue, actual.PValue);
        Assert.Equal(expected.Slope, actual.Slope);
        Assert.Equal(expected.CurveB, actual.CurveB);
        Assert.Equal(expected.PredictY(probeX), actual.PredictY(probeX));
        Assert.Equal(expected.CurveResiduals(), actual.CurveResiduals());
        Assert.Equal(expected.CurveMeanResponseInterval(probeX), actual.CurveMeanResponseInterval(probeX));
    }

    [Theory]
    [InlineData(CurveFit.Linear)]
    [InlineData(CurveFit.Exponential)]
    [InlineData(CurveFit.Power)]
    [InlineData(CurveFit.Logarithmic)]
    public void ListAndCurve_MatchesRegressionPvalue(CurveFit curve)
    {
        var data = curve is CurveFit.Linear ? Tiny5 : Small;
        var probe = curve is CurveFit.Linear ? 3.0 : 3.5;
        AssertMatchesPvalue(new RegressionPvalue(data, curve), new RegressionQValue(data, curve), probe);
    }

    [Theory]
    [InlineData(CurveFit.Linear)]
    [InlineData(CurveFit.Exponential)]
    [InlineData(CurveFit.Power)]
    [InlineData(CurveFit.Logarithmic)]
    public void ListAndTransform_MatchesRegressionPvalue(CurveFit curve)
    {
        var data = curve is CurveFit.Linear ? Tiny5 : Small;
        var t = CurveTransform.For(curve);
        AssertMatchesPvalue(new RegressionPvalue(data, t), new RegressionQValue(data, t), 3.5);
    }

    [Fact]
    public void CensusExponential_MatchesPvalueAndManualPrediction()
    {
        var q = new RegressionQValue(Census, CurveFit.Exponential);
        AssertMatchesPvalue(new RegressionPvalue(Census, CurveFit.Exponential), q, 2000);
        Assert.Equal(314510828.7531725, q.PredictY(2000), 3);
        Assert.False(double.IsNaN(q.PValue));
    }

    [Fact]
    public void CustomTransform_MatchesRegressionPvalue()
    {
        var t = new CurveTransform(null, Math.Log, null, Math.Exp);
        AssertMatchesPvalue(new RegressionPvalue(Census, t), new RegressionQValue(Census, t), 2000);
        Assert.Equal(CurveFit.Custom, new RegressionQValue(Census, t).Curve);
    }

    [Fact]
    public void WithIdsAndCurve_MatchesAndKeepsIds()
    {
        var tagged = Small.Select((p, i) => ($"id{i}", p.x, p.y)).ToList();
        var q = new RegressionQValue(tagged, CurveFit.Power);
        AssertMatchesPvalue(new RegressionPvalue(tagged, CurveFit.Power), q, 3.5);
        Assert.Equal(tagged.Select(p => p.Item1), q.IdPoints);
    }

    [Fact]
    public void WithIdsAndTransform_MatchesAndKeepsIds()
    {
        var tagged = Small.Select((p, i) => ($"id{i}", p.x, p.y)).ToList();
        var t = CurveTransform.For(CurveFit.Logarithmic);
        AssertMatchesPvalue(new RegressionPvalue(tagged, t), new RegressionQValue(tagged, t), 3.5);
        Assert.Equal(tagged.Select(p => p.Item1), new RegressionQValue(tagged, t).IdPoints);
    }

    [Fact]
    public void EmptyCurveCtor_AddRawPoints_MatchesTableCtor()
    {
        var q = new RegressionQValue(CurveFit.Exponential);
        Assert.Equal(0, q.N);
        Assert.Empty(q.DataPoints);
        Assert.True(double.IsNaN(q.PValue));
        Assert.True(double.IsNaN(q.QValue([0.01, 0.05])));

        foreach (var (x, y) in Census) q.Add(x, y);
        AssertMatchesPvalue(new RegressionPvalue(Census, CurveFit.Exponential), q, 2000);
    }

    [Fact]
    public void EmptyTransformCtor_AddRawPoints_MatchesTableCtor()
    {
        var t = CurveTransform.For(CurveFit.Power);
        var q = new RegressionQValue(t);
        foreach (var (x, y) in Small) q.Add(x, y);
        AssertMatchesPvalue(new RegressionPvalue(Small, t), q, 3.5);
    }

    [Fact]
    public void LinearCurve_EqualsPlainListConstructor()
    {
        AssertMatchesPvalue(new RegressionPvalue(Tiny5), new RegressionQValue(Tiny5, CurveFit.Linear), 3);
        Assert.Equal(new RegressionQValue(Tiny5).PValue, new RegressionQValue(Tiny5, CurveFit.Linear).PValue);
    }

    [Fact]
    public void CurveFitCustom_ThrowsLikePvalue()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new RegressionQValue(CurveFit.Custom));
        Assert.Throws<ArgumentOutOfRangeException>(() => new RegressionQValue(Tiny5, CurveFit.Custom));
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            new RegressionQValue(Tiny5.Select((p, i) => ($"{i}", p.x, p.y)).ToList(), CurveFit.Custom));
    }

    [Fact]
    public void QValue_UsesLinearizedSlopePValue()
    {
        var q = new RegressionQValue(Census, CurveFit.Exponential);
        var p = q.PValue; // test of m = 0 on (x, ln y)
        Assert.False(double.IsNaN(p));
        Assert.Equal(p, new RegressionPvalue(Census, CurveFit.Exponential).PValue);

        // Family: a much smaller p, this p, and a large p. q for this rank must match BH on the linearized p.
        double[] family = [1e-8, p, 0.4];
        var expected = RegressionQValue.BenjaminiHochberg(family);
        Assert.Equal(expected[1], q.QValue(family), 12);

        var fromList = q.QValue(new List<RegressionPvalue>
        {
            q,
            new RegressionQValue(Tiny5) // a weaker linear slope, still a valid p
        });
        Assert.InRange(fromList, 0, 1);
        Assert.False(double.IsNaN(fromList));
    }

    [Fact]
    public void BenjaminiHochberg_OnCurveFitPValues_AgreesWithPvalueFamily()
    {
        var qExp = new RegressionQValue(Census, CurveFit.Exponential);
        var qPow = new RegressionQValue(Small, CurveFit.Power);
        var qLin = new RegressionQValue(Tiny5);
        var family = new List<RegressionPvalue> { qExp, qPow, qLin };
        var fromQ = RegressionQValue.BenjaminiHochberg(family.Select(r => r.PValue).ToList());
        var fromP = RegressionQValue.BenjaminiHochberg(
            new List<RegressionPvalue>
            {
                new RegressionPvalue(Census, CurveFit.Exponential),
                new RegressionPvalue(Small, CurveFit.Power),
                new RegressionPvalue(Tiny5)
            }.Select(r => r.PValue).ToList());
        Assert.Equal(fromP, fromQ);
        Assert.Equal(fromQ[0], qExp.QValue(family), 12);
    }

    [Fact]
    public void Degenerate_FewerThanThreePoints_PValueAndQValueAreNaN()
    {
        var q = new RegressionQValue([(1.0, 2.0), (2.0, 4.0)], CurveFit.Exponential);
        Assert.True(double.IsNaN(q.PValue));
        Assert.True(double.IsNaN(q.QValue([0.01, 0.05, 0.2])));
        Assert.Equal(CurveFit.Exponential, q.Curve);
    }

    [Fact]
    public void Degenerate_OutOfDomainPoint_PValueAndQValueAreNaN()
    {
        // ln of a non-positive y: the fit is undefined, as for RegressionPvalue.
        var q = new RegressionQValue([(1, 2), (2, 4), (3, -1), (4, 9)], CurveFit.Exponential);
        Assert.True(double.IsNaN(new RegressionPvalue([(1, 2), (2, 4), (3, -1), (4, 9)], CurveFit.Exponential).PValue));
        Assert.True(double.IsNaN(q.PValue));
        Assert.True(double.IsNaN(q.QValue([0.01, 0.05])));
    }

    [Fact]
    public void Degenerate_AllXEqual_PValueAndQValueAreNaN()
    {
        var q = new RegressionQValue([(2, 1), (2, 3), (2, 7)], CurveFit.Linear);
        Assert.True(double.IsNaN(q.PValue));
        Assert.True(double.IsNaN(q.QValue([0.1])));
    }

    [Fact]
    public void Degenerate_NaNInData_PValueAndQValueAreNaN()
    {
        var q = new RegressionQValue([(1, 2), (2, double.NaN), (3, 5), (4, 4)], CurveFit.Linear);
        Assert.True(double.IsNaN(q.PValue));
        Assert.True(double.IsNaN(q.QValue([0.1])));
    }

    private static (double[] xs, double[] ys) Split(List<(double x, double y)> points) =>
        (points.Select(p => p.x).ToArray(), points.Select(p => p.y).ToArray());

    [Theory]
    [InlineData(CurveFit.Linear)]
    [InlineData(CurveFit.Exponential)]
    [InlineData(CurveFit.Power)]
    [InlineData(CurveFit.Logarithmic)]
    public void SpanAndCurve_MatchesPvalueAndListCtor_Exactly(CurveFit curve)
    {
        var data = curve is CurveFit.Linear ? Tiny5 : Small;
        var probe = curve is CurveFit.Linear ? 3.0 : 3.5;
        var (xs, ys) = Split(data);
        var fromSpan = new RegressionQValue(xs, ys, curve);
        AssertMatchesPvalue(new RegressionPvalue(xs, ys, curve), fromSpan, probe);
        AssertMatchesPvalue(new RegressionPvalue(data, curve), fromSpan, probe);
        AssertMatchesPvalue(new RegressionQValue(data, curve), fromSpan, probe);
    }

    [Theory]
    [InlineData(CurveFit.Linear)]
    [InlineData(CurveFit.Exponential)]
    [InlineData(CurveFit.Power)]
    [InlineData(CurveFit.Logarithmic)]
    public void SpanAndTransform_MatchesPvalueAndListCtor_Exactly(CurveFit curve)
    {
        var data = curve is CurveFit.Linear ? Tiny5 : Small;
        var t = CurveTransform.For(curve);
        var (xs, ys) = Split(data);
        var fromSpan = new RegressionQValue(xs, ys, t);
        AssertMatchesPvalue(new RegressionPvalue(xs, ys, t), fromSpan, 3.5);
        AssertMatchesPvalue(new RegressionQValue(data, t), fromSpan, 3.5);
    }

    [Fact]
    public void CensusExponential_FromSpans_MatchesTableCtor()
    {
        var (xs, ys) = Split(Census);
        var q = new RegressionQValue(xs, ys, CurveFit.Exponential);
        AssertMatchesPvalue(new RegressionPvalue(Census, CurveFit.Exponential), q, 2000);
        AssertMatchesPvalue(new RegressionQValue(Census, CurveFit.Exponential), q, 2000);
        Assert.Equal(314510828.7531725, q.PredictY(2000), 3);
    }

    [Fact]
    public void SpanIdsAndCurve_MatchesIdListCtor()
    {
        string[] ids = ["a", "b", "c", "d", "e", "f"];
        var (xs, ys) = Split(Small);
        var tagged = Small.Select((p, i) => (ids[i], p.x, p.y)).ToList();
        var q = new RegressionQValue(ids, xs, ys, CurveFit.Power);
        AssertMatchesPvalue(new RegressionPvalue(tagged, CurveFit.Power), q, 3.5);
        AssertMatchesPvalue(new RegressionQValue(tagged, CurveFit.Power), q, 3.5);
        Assert.Equal(ids, q.IdPoints);
        var t = CurveTransform.For(CurveFit.Exponential);
        AssertMatchesPvalue(new RegressionQValue(tagged, t), new RegressionQValue(ids, xs, ys, t), 3.5);
    }

    [Fact]
    public void SpanAndCurve_LengthMismatch_ThrowsArgumentException()
    {
        double[] xs = [1, 2, 3];
        double[] ys = [1, 2];
        string[] ids = ["a", "b"];
        Assert.Throws<ArgumentException>(() => new RegressionQValue(xs, ys, CurveFit.Exponential));
        Assert.Throws<ArgumentException>(() => new RegressionQValue(xs, ys, CurveTransform.Linear));
        Assert.Throws<ArgumentException>(() => new RegressionQValue(ids, xs, [1.0, 2, 3], CurveFit.Power));
        Assert.Throws<ArgumentException>(() => new RegressionQValue(["a", "b", "c"], xs, ys, CurveFit.Linear));
        var ex = Assert.Throws<ArgumentException>(() => new RegressionQValue(xs, ys, CurveFit.Linear));
        Assert.Equal("ys", ex.ParamName);
        Assert.Throws<ArgumentOutOfRangeException>(() => new RegressionQValue(xs, xs, CurveFit.Custom));
    }

    [Fact]
    public void SpanAndCurve_QValue_UsesLinearizedSlopePValue()
    {
        var (xs, ys) = Split(Census);
        var q = new RegressionQValue(xs, ys, CurveFit.Exponential);
        var p = q.PValue;
        Assert.Equal(new RegressionPvalue(Census, CurveFit.Exponential).PValue, p);
        double[] family = [1e-8, p, 0.4];
        Assert.Equal(RegressionQValue.BenjaminiHochberg(family)[1], q.QValue(family), 12);
    }

}

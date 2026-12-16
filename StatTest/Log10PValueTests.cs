using LinearRegression;

namespace RegressionTest;

/// <summary>
///     <see cref="RegressionPvalue.Log10PValue" /> is log10 of the two-tailed slope p-value.
///     Reference values are mpmath <c>betainc</c> (regularized) at 40 decimal places:
///     log10(I_x(df/2, 1/2)) with x = df/(df+t²), the same probability as
///     log10(2) + scipy.stats.t.logsf(|t|, df) / ln(10).
/// </summary>
public class Log10PValueTests
{
    public static TheoryData<double, double, double> MpmathCases { get; } = new()
    {
        { 1.0, 0.5, -0.15191391561006296 },
        { 1.0, 2.0, -0.529931852532505 },
        { 1.0, 10.0, -1.197561290341486 },
        { 1.0, 50.0, -1.895147777262524 },
        { 1.0, 1000000.0, -6.196119877030298 },
        { 1.0, 1e20, -20.196119877030153 },
        { 2.0, 0.5, -0.17609125905568124 },
        { 2.0, 2.0, -0.7363558394751704 },
        { 2.0, 10.0, -2.006455450862076 },
        { 2.0, 50.0, -3.3982004898650064 },
        { 2.0, 1000000.0, -12.000000000000652 },
        { 3.0, 1e15, -44.65652925400634 },
        { 5.0, 0.5, -0.19497592329783267 },
        { 5.0, 2.0, -0.9916575910915842 },
        { 5.0, 10.0, -3.7671370536794306 },
        { 5.0, 50.0, -7.218405622192511 },
        { 5.0, 1000000.0, -28.721696138258498 },
        { 5.0, 1e20, -98.72169613825385 },
        { 8.0, 0.5, -0.2002900606101394 },
        { 8.0, 2.0, -1.0941165252956853 },
        { 8.0, 10.0, -5.071185341217417 },
        { 8.0, 50.0, -10.547537229608007 },
        { 8.0, 1000000.0, -44.950781977342324 },
        { 8.0, 1e10, -76.95078197732983 },
        { 10.0, 0.5, -0.2021139396278792 },
        { 10.0, 2.0, -1.134374741945427 },
        { 10.0, 10.0, -5.798724938978017 },
        { 10.0, 50.0, -12.606545831848514 },
        { 10.0, 1000000.0, -55.60889941587817 },
        { 30.0, 0.5, -0.20710215873974094 },
        { 30.0, 2.0, -1.2626081925447727 },
        { 30.0, 10.0, -10.33958503663427 },
        { 30.0, 50.0, -29.7278004765874 },
        { 30.0, 1000000.0, -158.6834201966349 },
        { 30.0, 1e16, -458.6834201964456 },
        { 100.0, 0.5, -0.2088895700576266 },
        { 100.0, 2.0, -1.3168432421007157 },
        { 100.0, 10.0, -16.004290719127123 },
        { 100.0, 50.0, -71.83946653426217 },
        { 100.0, 80.0, -91.74151330052146 },
        { 100.0, 1000000.0, -501.0991456587766 },
        { 100.0, 1e10, -901.0991456566264 },
        { 1000.0, 0.5, -0.20958458064815388 },
        { 1000.0, 2.0, -1.3394157998397396 },
        { 1000.0, 10.0, -21.778046086758422 },
        { 1000.0, 50.0, -273.5592998681929 },
        { 1000.0, 100.0, -522.2738580806306 },
        { 1000.0, 1000000.0, -4501.598168729048 },
        { 1000.0, 1e20, -18501.59816851212 },
        // Large df, |t| past the double underflow of the CDF. This is where subtracting ln(df+t²) loses the log.
        { 1000000.0, 50.0, -543.9873075148072 }
    };

    private static readonly double[] X10 = [1, 2, 3, 4, 5, 6, 7, 8, 9, 10];

    private static void AssertLog10(double expected, double actual)
    {
        Assert.False(double.IsNaN(actual), $"NaN, expected {expected:R}");
        var ulp = Math.BitIncrement(Math.Abs(expected)) - Math.Abs(expected);
        var tol = Math.Max(1e-12, 32 * ulp);
        Assert.True(Math.Abs(actual - expected) <= tol,
            $"expected {expected:R}, got {actual:R}, |diff| {Math.Abs(actual - expected):R}, tol {tol:R}");
    }

    [Theory]
    [MemberData(nameof(MpmathCases))]
    public void StudentTLog10_MatchesMpmath(double df, double t, double expected)
    {
        AssertLog10(expected, RegressionPvalue.Log10TwoTailedStudentT(t, df));
        // The slope test is two-tailed, so the sign of t does not matter.
        AssertLog10(expected, RegressionPvalue.Log10TwoTailedStudentT(-t, df));
    }

    [Theory]
    [InlineData(0.5)]
    [InlineData(2.0)]
    [InlineData(10.0)]
    [InlineData(1e6)]
    [InlineData(1e20)]
    public void DegreesOfFreedomOne_MatchesCauchyClosedForm(double t)
    {
        // df = 1 is Cauchy: 2 * CDF(-|t|) = 2 * atan(1/|t|) / π.
        var closed = Math.Log10(2.0 * Math.Atan(1.0 / t) / Math.PI);
        AssertLog10(closed, RegressionPvalue.Log10TwoTailedStudentT(t, 1.0));
    }

    [Fact]
    public void RepresentablePValues_MatchMathLog10Exactly()
    {
        var cases = new List<RegressionPvalue>
        {
            new([(1.0, 2.0), (2.0, 3.0), (3.0, 5.0), (4.0, 4.0), (5.0, 6.0)]),
            new(X10.Zip([5.0, 3, 6, 2, 7, 4, 4, 6, 3, 5]).ToList()),
            new(X10.Zip([3.0, 1, 4, 1, 5, 9, 2, 6, 5, 3]).ToList()),
            new(X10.Zip([2.0, 4, 6, 8, 10.0001, 12, 14, 16, 18, 20]).ToList()),
            TinyButRepresentable(),
            new([(1.0, 1.0), (2.0, 3.0), (3.0, 3.0), (4.0, 1.0)]) // slope 0, p = 1
        };

        foreach (var r in cases)
        {
            Assert.True(r.PValue > 0.0, $"p should be representable, was {r.PValue:R}");
            Assert.Equal(Math.Log10(r.PValue), r.Log10PValue);
        }
    }

    [Fact]
    public void PublishedReferencePValues_Log10Agrees()
    {
        // Same series as SmallPValuePrecisionTests. Absolute tolerance on log10 is about the
        // relative tolerance those tests already allow on p, divided by ln(10).
        // mpmath p = 1.4925003880152055e-43 (SmallPValuePrecisionTests).
        AssertLog10Close(Math.Log10(1.4925003880152055e-43),
            new RegressionPvalue(X10.Zip([2.0, 4, 6, 8, 10.0001, 12, 14, 16, 18, 20]).ToList()), 1e-6);
        AssertLog10Close(Math.Log10(0.9239332723098314), new RegressionPvalue(X10.Zip([5.0, 3, 6, 2, 7, 4, 4, 6, 3, 5]).ToList()), 1e-8);
        AssertLog10Close(Math.Log10(0.345071047733112), new RegressionPvalue(X10.Zip([3.0, 1, 4, 1, 5, 9, 2, 6, 5, 3]).ToList()), 1e-8);
        AssertLog10Close(Math.Log10(0.03738607346849862),
            new RegressionPvalue([(1.0, 2), (2, 3), (3, 5), (4, 4), (5, 6)]), 1e-8);
    }

    [Fact]
    public void NegativeSlope_SameLog10AsReflectedY()
    {
        List<(double x, double y)> up = [(1, 1), (2, 2.2), (3, 2.9), (4, 4.1), (5, 5.4)];
        var positive = new RegressionPvalue(up);
        var negative = new RegressionPvalue(up.Select(p => (p.x, -p.y)).ToList());
        Assert.Equal(positive.Log10PValue, negative.Log10PValue);
        Assert.True(negative.Slope < 0);
    }

    [Fact]
    public void Underflow_StaysFinite_AndMatchesLogScaleMethod()
    {
        // n = 400, df = 398, alternating residual. t ≈ 230, so p is far below 1e-308.
        var points = new List<(double x, double y)>(400);
        for (var i = 0; i < 400; i++)
            points.Add((i, 2.0 * i + (i % 2 == 0 ? 20.0 : -20.0)));

        var r = new RegressionPvalue(points);
        Assert.Equal(0.0, r.PValue);
        Assert.True(double.IsFinite(r.Log10PValue), $"expected a finite log10, got {r.Log10PValue:R}");
        Assert.True(r.Log10PValue < -400, r.Log10PValue.ToString("R"));

        var t = Math.Abs(r.Slope / r.SlopeStandardError);
        Assert.Equal(RegressionPvalue.Log10TwoTailedStudentT(t, r.DataPointsCount() - 2.0), r.Log10PValue);
        // mpmath log10 at this fit's t (df = 398, t ≈ 230.277).
        AssertLog10(-424.8419572561612, r.Log10PValue);
    }

    [Fact]
    public void PerfectFit_IsNegativeInfinity()
    {
        var r = new RegressionPvalue([(1.0, 2), (2, 4), (3, 6), (4, 8)]);
        Assert.Equal(0.0, r.PValue);
        Assert.True(double.IsNegativeInfinity(r.Log10PValue));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(2)]
    public void TooFewPoints_NaN(int n)
    {
        var all = new List<(double x, double y)> { (1, 2), (2, 3), (3, 5) };
        var r = new RegressionPvalue(all.Take(n).ToList());
        Assert.True(double.IsNaN(r.PValue));
        Assert.True(double.IsNaN(r.Log10PValue));
    }

    [Fact]
    public void ConstantY_NaN()
    {
        var r = new RegressionPvalue([(1.0, 7), (2, 7), (3, 7), (4, 7)]);
        Assert.True(double.IsNaN(r.PValue));
        Assert.True(double.IsNaN(r.Log10PValue));
    }

    [Fact]
    public void AllXEqual_NaN()
    {
        var r = new RegressionPvalue([(2.0, 1), (2, 2), (2, 4), (2, 3)]);
        Assert.True(double.IsNaN(r.Log10PValue));
    }

    [Fact]
    public void NaNAndInfinity_NaN()
    {
        Assert.True(double.IsNaN(new RegressionPvalue([(1.0, 2), (double.NaN, 3), (3, 5), (4, 4)]).Log10PValue));
        Assert.True(double.IsNaN(new RegressionPvalue([(1.0, 2), (2, double.PositiveInfinity), (3, 5), (4, 4)]).Log10PValue));
        Assert.True(double.IsNaN(new RegressionPvalue([(1.0, 2), (double.NegativeInfinity, 3), (3, 5), (4, 4)]).Log10PValue));
    }

    [Fact]
    public void AddAndDec_MatchAFreshFit()
    {
        var points = new List<(double x, double y)> { (1, 2), (2, 3), (3, 5), (4, 4) };
        var r = new RegressionPvalue(points.Take(3).ToList());
        r.Add(4, 4);
        Assert.Equal(new RegressionPvalue(points).Log10PValue, r.Log10PValue);

        r.Dec(4, 4);
        Assert.Equal(new RegressionPvalue(points.Take(3).ToList()).Log10PValue, r.Log10PValue);
    }

    [Fact]
    public void CurveFit_UsesLinearizedPoints()
    {
        var raw = new List<(double x, double y)>();
        for (var i = 1; i <= 12; i++)
            raw.Add((i, Math.Exp(0.15 * i) * (i == 6 ? 1.02 : 1.0)));

        var curve = new RegressionPvalue(raw, CurveFit.Exponential);
        var linear = new RegressionPvalue(curve.DataPoints.ToList());
        Assert.Equal(linear.PValue, curve.PValue);
        Assert.Equal(linear.Log10PValue, curve.Log10PValue);
        Assert.False(double.IsNaN(curve.Log10PValue));
        if (curve.PValue > 0.0)
            Assert.Equal(Math.Log10(curve.PValue), curve.Log10PValue);
    }

    [Fact]
    public void PValueOne_Log10IsZero()
    {
        var r = new RegressionPvalue([(1.0, 1), (2, 3), (3, 3), (4, 1)]);
        Assert.Equal(1.0, r.PValue, 12);
        Assert.Equal(0.0, r.Log10PValue);
    }

    private static RegressionPvalue TinyButRepresentable()
    {
        // df = 20, alternating residual small enough that p ≈ 1e-100, still a normal double.
        var points = new List<(double x, double y)>();
        for (var i = 0; i < 22; i++)
            points.Add((i, 2.0 * i + (i % 2 == 0 ? 1e-4 : -1e-4)));
        return new RegressionPvalue(points);
    }

    private static void AssertLog10Close(double expected, RegressionPvalue r, double tol)
    {
        Assert.True(r.PValue > 0.0);
        Assert.Equal(Math.Log10(r.PValue), r.Log10PValue);
        Assert.True(Math.Abs(r.Log10PValue - expected) <= tol,
            $"expected {expected:R}, got {r.Log10PValue:R}");
    }
}

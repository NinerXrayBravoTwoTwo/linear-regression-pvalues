using LinearRegression;

namespace RegressionTest;

/// <summary>
///     Slope standard error (<see cref="RegressionPvalue.SlopeStandardError" />), issue #31.
///     Reference: statsmodels OLS bse for the slope (= Excel LINEST row 2, column 1).
/// </summary>
public class SlopeStandardErrorTests
{
    private static readonly List<(double x, double y)> Advertising =
        [(1000, 101000), (1250, 116000), (1500, 165000), (2000, 209000), (2500, 264000)];

    private static readonly List<(double x, double y)> Tiny5 = [(1, 2), (2, 4), (3, 5), (4, 4), (5, 5)];

    private static void AssertRelative(double expected, double actual, double relTol)
    {
        var scale = Math.Max(Math.Abs(expected), 1e-300);
        Assert.True(Math.Abs(expected - actual) / scale <= relTol,
            $"expected {expected:R}, got {actual:R}");
    }

    private static List<(double x, double y)> RandomData(int seed, int n)
    {
        var rng = new Random(seed);
        var list = new List<(double x, double y)>();
        for (var i = 0; i < n; i++)
        {
            var x = rng.NextDouble() * 10 - 5;
            list.Add((x, 0.7 * x + rng.NextDouble() * 4 - 2));
        }
        return list;
    }

    [Fact]
    public void Advertising_MatchesStatsmodels()
    {
        var r = new RegressionPvalue(Advertising);
        AssertRelative(7.3174710440953135, r.SlopeStandardError, 1e-12); // statsmodels OLS bse[1]
    }

    [Fact]
    public void Tiny5_MatchesLinest()
    {
        // s^2 = 0.8, Sxx = 10 -> sqrt(0.08)
        AssertRelative(Math.Sqrt(0.08), new RegressionPvalue(Tiny5).SlopeStandardError, 1e-12);
    }

    public static TheoryData<int, int> RandomCases => new() { { 1, 3 }, { 2, 10 }, { 3, 50 }, { 4, 1000 } };

    [Theory]
    [MemberData(nameof(RandomCases))]
    public void EqualsConfidenceIntervalPlusStandardError(int seed, int n)
    {
        foreach (var data in new[] { RandomData(seed, n), Advertising, Tiny5 })
        {
            var r = new RegressionPvalue(data);
            Assert.Equal(r.ConfidenceIntervalPlus().StandardError, r.SlopeStandardError);
        }
    }

    public static TheoryData<List<(double x, double y)>> InvalidData => new()
    {
        new List<(double x, double y)>(),
        new List<(double x, double y)> { (1, 2), (2, 3) },
        new List<(double x, double y)> { (2, 1), (2, 2), (2, 3) },
        new List<(double x, double y)> { (1, 1), (2, double.NaN), (3, 3) },
        new List<(double x, double y)> { (1, 1), (2, 2), (double.PositiveInfinity, 3) }
    };

    [Theory]
    [MemberData(nameof(InvalidData))]
    public void InvalidData_NaN_NeverThrows(List<(double x, double y)> data)
    {
        var r = new RegressionPvalue(data);
        Assert.True(double.IsNaN(r.SlopeStandardError));
        Assert.True(double.IsNaN(r.ConfidenceIntervalPlus().StandardError));
    }

    [Fact]
    public void PerfectFit_Zero()
    {
        var r = new RegressionPvalue([(1, 5), (2, 7), (3, 9), (4, 11)]);
        Assert.Equal(0.0, r.SlopeStandardError, 12);
    }

    [Fact]
    public void ConstantY_Zero()
    {
        var r = new RegressionPvalue([(1, 4), (2, 4), (3, 4), (4, 4)]);
        Assert.Equal(0.0, r.SlopeStandardError, 12);
    }

    [Theory]
    [InlineData(CurveFit.Exponential)]
    [InlineData(CurveFit.Power)]
    [InlineData(CurveFit.Logarithmic)]
    public void CurveFit_EqualsLinearFitOnTransformedPoints(CurveFit curve)
    {
        var rng = new Random(7);
        var data = Enumerable.Range(1, 20)
            .Select(i => ((double)i, 3.0 * Math.Exp(0.2 * i) * (1 + 0.1 * rng.NextDouble()))).ToList();
        var t = curve switch
        {
            CurveFit.Exponential => CurveTransform.Exponential,
            CurveFit.Power => CurveTransform.Power,
            _ => CurveTransform.Logarithmic
        };
        var transformed = data.Select(p => (t.X(p.Item1), t.Y(p.Item2))).ToList();

        var curved = new RegressionPvalue(data, curve);
        var linear = new RegressionPvalue(transformed);
        AssertRelative(linear.SlopeStandardError, curved.SlopeStandardError, 1e-10);
        Assert.Equal(curved.ConfidenceIntervalPlus().StandardError, curved.SlopeStandardError);
    }

    [Fact]
    public void RegressionQValue_InheritsProperty()
    {
        var q = new RegressionQValue(Advertising);
        AssertRelative(7.3174710440953135, q.SlopeStandardError, 1e-12);
    }

    [Fact]
    public void AfterAddAndDec_MatchesFreshInstance()
    {
        var r = new RegressionPvalue(Advertising);
        r.Add(3000, 300000);
        r.Add(1800, 190000);
        r.Dec(3000, 300000);

        var fresh = new RegressionPvalue([.. Advertising, (1800, 190000)]);
        AssertRelative(fresh.SlopeStandardError, r.SlopeStandardError, 1e-9);
        Assert.Equal(r.ConfidenceIntervalPlus().StandardError, r.SlopeStandardError);
    }
}

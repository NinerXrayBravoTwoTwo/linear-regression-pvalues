using System.Text.Json;
using LinearRegression;

namespace RegressionTest;

/// <summary>
///     Residual standard error (n − 2), RMSE (n) and adjusted R², on <see cref="RegressionPvalue" /> and
///     per level in <see cref="StackedRegressionResult" /> (including ToJson).
///     Reference values were computed independently with Python scipy.stats.linregress / statsmodels OLS
///     (sqrt(mse_resid), rsquared_adj) and numpy.
/// </summary>
public class FitStatisticsTests
{
    private static readonly List<(double x, double y)> Tiny5 = [(1, 2), (2, 4), (3, 5), (4, 4), (5, 5)];
    private static readonly List<(double x, double y)> Wide = [(0, 1), (2, 3), (4, 4), (6, 8), (8, 9)];
    private static readonly List<(double x, double y)> Third = [(1, 3), (2, 3.5), (3, 6), (4, 5), (5, 8), (6, 7)];

    private const double Tol = 1e-12;

    [Theory]
    // dataset, residual SE = sqrt(RSS/(n-2)), RMSE = sqrt(RSS/n), adjusted R²
    [InlineData("tiny5", 0.8944271909999157, 0.6928203230275508, 0.46666666666666645)]
    [InlineData("wide", 0.7958224257542212, 0.6164414002968974, 0.9449275362318841)]
    [InlineData("third", 1.0147718486250517, 0.8285577448240625, 0.7319491788038426)]
    public void FitStatistics_MatchIndependentReference(string name, double resSe, double rmse, double adjR2)
    {
        var r = new RegressionPvalue(Data(name));
        Assert.Equal(resSe, r.ResidualStandardError, Tol);
        Assert.Equal(rmse, r.RootMeanSquareError, Tol);
        Assert.Equal(adjR2, r.AdjustedRSquared, Tol);
    }

    [Fact]
    public void ResidualStandardError_IsSqrtOfRssOverNMinus2_AndRmseIsSqrtOfRssOverN()
    {
        var r = new RegressionPvalue(Third);
        var n = Third.Count;
        var rss = r.Residuals().Sum(p => p.Residual * p.Residual);
        Assert.Equal(Math.Sqrt(rss / (n - 2)), r.ResidualStandardError, Tol);
        Assert.Equal(Math.Sqrt(rss / n), r.RootMeanSquareError, Tol);
        Assert.Equal(r.ResidualStandardError * Math.Sqrt((n - 2.0) / n), r.RootMeanSquareError, Tol);
        // Residual SE is the s used by the slope standard error: SE_b = s / sqrt(Sxx).
        var sxx = Third.Sum(p => (p.x - Third.Average(q => q.x)) * (p.x - Third.Average(q => q.x)));
        Assert.Equal(r.SlopeStandardError, r.ResidualStandardError / Math.Sqrt(sxx), Tol);
    }

    [Fact]
    public void AdjustedRSquared_FollowsFormulaFromRSquared()
    {
        var r = new RegressionPvalue(Wide);
        var n = Wide.Count;
        Assert.Equal(1 - (1 - r.RSquared) * (n - 1) / (n - 2), r.AdjustedRSquared, Tol);
        Assert.True(r.AdjustedRSquared < r.RSquared);
    }

    [Fact]
    public void PerfectFit_GivesZeroErrors_AndAdjustedRSquaredOne()
    {
        var r = new RegressionPvalue([(1, 3), (2, 5), (3, 7), (4, 9)]);
        Assert.Equal(0, r.ResidualStandardError, Tol);
        Assert.Equal(0, r.RootMeanSquareError, Tol);
        Assert.Equal(1, r.AdjustedRSquared, Tol);
    }

    [Fact]
    public void TwoPoints_RmseIsZero_ResidualSeAndAdjustedRSquaredAreNaN()
    {
        var r = new RegressionPvalue([(1, 2), (3, 5)]);
        Assert.Equal(0, r.RootMeanSquareError, Tol);
        Assert.True(double.IsNaN(r.ResidualStandardError));
        Assert.True(double.IsNaN(r.AdjustedRSquared));
    }

    [Fact]
    public void FewerThanTwoPoints_AllNaN()
    {
        foreach (var pts in new List<(double x, double y)>[] { [], [(1, 2)] })
        {
            var r = new RegressionPvalue(pts);
            Assert.True(double.IsNaN(r.ResidualStandardError));
            Assert.True(double.IsNaN(r.RootMeanSquareError));
            Assert.True(double.IsNaN(r.AdjustedRSquared));
        }
    }

    [Fact]
    public void InvalidData_AllNaN()
    {
        List<(double x, double y)>[] bad =
        [
            [(2, 1), (2, 3), (2, 5)],                       // all x equal
            [(1, 2), (2, double.NaN), (3, 5), (4, 6)],      // NaN in data
            [(1, 2), (2, 3), (double.PositiveInfinity, 5)], // infinity in data
        ];
        foreach (var pts in bad)
        {
            var r = new RegressionPvalue(pts);
            Assert.True(double.IsNaN(r.ResidualStandardError));
            Assert.True(double.IsNaN(r.RootMeanSquareError));
            Assert.True(double.IsNaN(r.AdjustedRSquared));
        }
    }

    [Fact]
    public void ConstantY_ResidualSeAndRmseAreZero_AdjustedRSquaredIsNaNLikeRSquared()
    {
        var r = new RegressionPvalue([(1, 4), (2, 4), (3, 4), (4, 4)]);
        Assert.Equal(0, r.ResidualStandardError, Tol);
        Assert.Equal(0, r.RootMeanSquareError, Tol);
        Assert.True(double.IsNaN(r.RSquared));
        Assert.True(double.IsNaN(r.AdjustedRSquared));
    }

    [Fact]
    public void StackedLevels_ExposeTheSameValuesAsRegressionPvalue()
    {
        var result = StackedRegression.Fit(
        [
            new StackedLevelInput(0.0, "tiny5", Tiny5),
            new StackedLevelInput(1.0, "wide", Wide),
            new StackedLevelInput(2.0, "third", Third),
            new StackedLevelInput(3.0, "two", [(1, 2), (3, 5)]),
            new StackedLevelInput(4.0, "flatx", [(2, 1), (2, 3), (2, 5)]),
        ], gridCount: 4);

        foreach (var (level, pts) in result.Levels.Zip(new[] { Tiny5, Wide, Third, new List<(double x, double y)> { (1, 2), (3, 5) }, [(2, 1), (2, 3), (2, 5)] }))
        {
            var r = new RegressionPvalue(pts);
            Assert.Equal(r.ResidualStandardError, level.ResidualStandardError);
            Assert.Equal(r.RootMeanSquareError, level.RootMeanSquareError);
            Assert.Equal(r.AdjustedRSquared, level.AdjustedRSquared);
        }

        Assert.Equal(0.8944271909999157, result.Levels[0].ResidualStandardError, Tol);
        Assert.Equal(0.6928203230275508, result.Levels[0].RootMeanSquareError, Tol);
        Assert.Equal(0.46666666666666645, result.Levels[0].AdjustedRSquared, Tol);

        Assert.Equal(0, result.Levels[3].RootMeanSquareError, Tol);
        Assert.True(double.IsNaN(result.Levels[3].ResidualStandardError));
        Assert.True(double.IsNaN(result.Levels[3].AdjustedRSquared));
        Assert.True(double.IsNaN(result.Levels[4].RootMeanSquareError));
    }

    [Fact]
    public void Json_HasCamelCaseFieldsAfterPoints_AndWritesNaNAsNull()
    {
        var result = StackedRegression.Fit(
        [
            new StackedLevelInput(0.0, "tiny5", Tiny5),
            new StackedLevelInput(1.0, "two", [(1, 2), (3, 5)]),
        ], gridCount: 3);

        using var doc = JsonDocument.Parse(result.ToJson());
        Assert.Equal(1, doc.RootElement.GetProperty("schemaVersion").GetInt32());
        var levels = doc.RootElement.GetProperty("levels");

        var names = levels[0].EnumerateObject().Select(p => p.Name).ToArray();
        Assert.Equal(["residualStandardError", "rootMeanSquareError", "adjustedRSquared", "excludedPointCount"], names[^4..]);
        Assert.Equal("points", names[^5]);

        Assert.Equal(0.8944271909999157, levels[0].GetProperty("residualStandardError").GetDouble(), Tol);
        Assert.Equal(0.6928203230275508, levels[0].GetProperty("rootMeanSquareError").GetDouble(), Tol);
        Assert.Equal(0.46666666666666645, levels[0].GetProperty("adjustedRSquared").GetDouble(), Tol);

        Assert.Equal(JsonValueKind.Null, levels[1].GetProperty("residualStandardError").ValueKind);
        Assert.Equal(0, levels[1].GetProperty("rootMeanSquareError").GetDouble());
        Assert.Equal(JsonValueKind.Null, levels[1].GetProperty("adjustedRSquared").ValueKind);

        var back = StackedRegressionResult.FromJson(result.ToJson());
        Assert.Equal(result.Levels[0].ResidualStandardError, back.Levels[0].ResidualStandardError);
        Assert.Equal(result.Levels[0].RootMeanSquareError, back.Levels[0].RootMeanSquareError);
        Assert.Equal(result.Levels[0].AdjustedRSquared, back.Levels[0].AdjustedRSquared);
        Assert.True(double.IsNaN(back.Levels[1].ResidualStandardError));
        Assert.True(double.IsNaN(back.Levels[1].AdjustedRSquared));
    }

    [Fact]
    public void FromJson_MissingFitStatisticFields_AreZero_LikeMissingPredictionBounds()
    {
        var json = StackedRegression.Fit([new StackedLevelInput(0.0, "tiny5", Tiny5)], gridCount: 3).ToJson();
        var node = System.Text.Json.Nodes.JsonNode.Parse(json)!;
        var level = node["levels"]![0]!.AsObject();
        level.Remove("residualStandardError");
        level.Remove("rootMeanSquareError");
        level.Remove("adjustedRSquared");

        var back = StackedRegressionResult.FromJson(node.ToJsonString());
        // Same System.Text.Json behaviour as a missing predictionLower / predictionUpper: an absent
        // value-type property is read as 0, not NaN. JSON written by this library always has the keys.
        Assert.Equal(0, back.Levels[0].ResidualStandardError);
        Assert.Equal(0, back.Levels[0].RootMeanSquareError);
        Assert.Equal(0, back.Levels[0].AdjustedRSquared);
        Assert.Equal(0.6, back.Levels[0].RSquared, Tol);
    }

    private static List<(double x, double y)> Data(string name) => name switch
    {
        "tiny5" => Tiny5,
        "wide" => Wide,
        _ => Third
    };
}

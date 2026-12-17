using System.Text.Json;
using LinearRegression;

namespace RegressionTest;

/// <summary>
///     Stacked extras: raw points per level, the prediction band, adjacent-pair slope t-tests,
///     the overall homogeneity-of-slopes F test, and optional axis metadata.
/// </summary>
public class StackedExtrasTests
{
    private static readonly List<(double x, double y)> Tiny5 = [(1, 2), (2, 4), (3, 5), (4, 4), (5, 5)];
    private static readonly List<(double x, double y)> Wide = [(0, 1), (2, 3), (4, 4), (6, 8), (8, 9)];
    private static readonly List<(double x, double y)> Third = [(1, 3), (2, 3.5), (3, 6), (4, 5), (5, 8), (6, 7)];

    private static List<StackedLevelInput> ThreeLevels() =>
    [
        new(0.0, "tiny5", Tiny5),
        new(1.0, "wide", Wide),
        new(2.0, "third", Third)
    ];

    [Fact]
    public void Points_MatchResiduals_AndIdsAreNullWithoutIds()
    {
        var result = StackedRegression.Fit([new StackedLevelInput(0.0, "tiny5", Tiny5)], gridCount: 5);
        var level = result.Levels[0];
        var residuals = new RegressionPvalue(Tiny5).Residuals();

        Assert.Equal(Tiny5.Count, level.Points.Count);
        for (var i = 0; i < Tiny5.Count; i++)
        {
            Assert.Null(level.Points[i].Id);
            Assert.Equal(residuals[i].X, level.Points[i].X);
            Assert.Equal(residuals[i].Y, level.Points[i].Y);
            Assert.Equal(residuals[i].Fit, level.Points[i].YHat);
            Assert.Equal(residuals[i].Residual, level.Points[i].Residual);
        }

        // Hand values: slope 0.6, intercept 2.2. First point (1, 2): ŷ = 2.8, residual = −0.8.
        Assert.Equal(2.8, level.Points[0].YHat, 12);
        Assert.Equal(-0.8, level.Points[0].Residual, 12);
        Assert.Equal(1.0, level.Points[2].Residual, 12);
    }

    [Fact]
    public void Points_CarryIds_AndEmptyIdIsNull()
    {
        var result = StackedRegression.Fit(
        [
            StackedLevelInput.WithIds(0.0, "t0", [("a", 1, 2), ("", 2, 4), ("c", 3, 5)])
        ]);
        var points = result.Levels[0].Points;
        Assert.Equal("a", points[0].Id);
        Assert.Null(points[1].Id);
        Assert.Equal("c", points[2].Id);
    }

    [Fact]
    public void DegenerateLevel_PointsHaveNullFitAndResidualInJson()
    {
        // All x equal: slope undefined.
        var result = StackedRegression.Fit([new StackedLevelInput(0.0, null, [(2, 1), (2, 3), (2, 5)])]);
        Assert.All(result.Levels[0].Points, p =>
        {
            Assert.True(double.IsNaN(p.YHat));
            Assert.True(double.IsNaN(p.Residual));
            Assert.Equal(2.0, p.X);
        });

        using var doc = JsonDocument.Parse(result.ToJson());
        var p0 = doc.RootElement.GetProperty("levels")[0].GetProperty("points")[0];
        Assert.Equal(JsonValueKind.Null, p0.GetProperty("yHat").ValueKind);
        Assert.Equal(JsonValueKind.Null, p0.GetProperty("residual").ValueKind);
        Assert.Equal(1.0, p0.GetProperty("y").GetDouble());
    }

    [Fact]
    public void PredictionBand_MatchesPredictionInterval_AndIsWiderThanMeanBand()
    {
        var result = StackedRegression.Fit(
            [new StackedLevelInput(1.0, "tiny5", Tiny5)],
            xGrid: new[] { 0.0, 2.0, 4.0, 6.0, 8.0 });
        var r = new RegressionPvalue(Tiny5);
        foreach (var point in result.Levels[0].Line)
        {
            var (_, lo, hi) = r.PredictionInterval(point.X, 0.95);
            Assert.Equal(lo, point.PredictionLower);
            Assert.Equal(hi, point.PredictionUpper);
            Assert.True(point.PredictionLower < point.MeanLower);
            Assert.True(point.PredictionUpper > point.MeanUpper);
        }

        // scipy/hand: at x = 0 the 95% prediction interval is [−1.9249218582299692, 6.3249218582299696].
        Assert.Equal(-1.9249218582299692, result.Levels[0].Line[0].PredictionLower, 12);
        Assert.Equal(6.3249218582299696, result.Levels[0].Line[0].PredictionUpper, 12);
    }

    [Fact]
    public void AdjacentSlopeTest_MatchesPooledHandCalculation()
    {
        // scipy: tiny5 slope 0.6, wide slope 1.05; RSS 2.4 and 1.9; Sxx 10 and 40; n 5 and 5.
        // df = 6, s_p² = 4.3/6, SE = 0.2993047499344661, t = 1.5034843252522028, p = 0.18340772065199126.
        var result = StackedRegression.Fit(ThreeLevels());
        Assert.Equal(2, result.SlopeComparisons.Count);

        var c = result.SlopeComparisons[0];
        Assert.Equal(0.0, c.FromZ);
        Assert.Equal(1.0, c.ToZ);
        Assert.Equal(0.45, c.SlopeDifference, 12);
        Assert.Equal(0.2993047499344661, c.StandardError, 12);
        Assert.Equal(1.5034843252522028, c.T, 12);
        Assert.Equal(6.0, c.DegreesOfFreedom);
        Assert.Equal(0.18340772065199126, c.PValue, 12);

        Assert.Equal(1.0, result.SlopeComparisons[1].FromZ);
        Assert.Equal(2.0, result.SlopeComparisons[1].ToZ);
    }

    [Fact]
    public void HomogeneityOfSlopes_MatchesAncovaReference()
    {
        // scipy OLS: separate lines vs common slope with separate intercepts.
        // F = 0.969708396178988, df1 = 2, df2 = 10, p = 0.41217764532838763.
        var h = StackedRegression.Fit(ThreeLevels()).SlopeHomogeneity;
        Assert.Equal(0.969708396178988, h.F, 10);
        Assert.Equal(2.0, h.Df1);
        Assert.Equal(10.0, h.Df2);
        Assert.Equal(0.41217764532838763, h.PValue, 10);
    }

    [Fact]
    public void HomogeneityOfSlopes_TwoLevels_EqualsSquaredPooledT()
    {
        // With two levels the F test is the square of the pooled t, same p-value.
        var result = StackedRegression.Fit(
        [
            new StackedLevelInput(0.0, null, Tiny5),
            new StackedLevelInput(1.0, null, Wide)
        ]);
        var t = result.SlopeComparisons[0];
        var h = result.SlopeHomogeneity;
        Assert.Equal(1.0, h.Df1);
        Assert.Equal(t.DegreesOfFreedom, h.Df2);
        Assert.Equal(t.T * t.T, h.F, 10);
        Assert.Equal(t.PValue, h.PValue, 10);
    }

    [Fact]
    public void SlopeTests_AreNaN_WhenNotComputable()
    {
        var one = StackedRegression.Fit([new StackedLevelInput(0.0, null, Tiny5)]);
        Assert.Empty(one.SlopeComparisons);
        Assert.True(double.IsNaN(one.SlopeHomogeneity.F));
        Assert.True(double.IsNaN(one.SlopeHomogeneity.PValue));

        // One valid level and one degenerate (all x equal): no comparison is defined.
        var mixed = StackedRegression.Fit(
        [
            new StackedLevelInput(0.0, null, Tiny5),
            new StackedLevelInput(1.0, null, [(2, 1), (2, 3), (2, 5)])
        ]);
        var c = Assert.Single(mixed.SlopeComparisons);
        Assert.True(double.IsNaN(c.SlopeDifference));
        Assert.True(double.IsNaN(c.PValue));
        Assert.True(double.IsNaN(mixed.SlopeHomogeneity.F));

        using var doc = JsonDocument.Parse(mixed.ToJson());
        Assert.Equal(JsonValueKind.Null, doc.RootElement.GetProperty("slopeHomogeneity").GetProperty("f").ValueKind);
        Assert.Equal(JsonValueKind.Null,
            doc.RootElement.GetProperty("slopeComparisons")[0].GetProperty("pValue").ValueKind);
    }

    [Fact]
    public void Axes_AreOptional_AndRoundTrip()
    {
        var plain = StackedRegression.Fit(ThreeLevels());
        Assert.Null(plain.Axes.XLabel);
        Assert.Null(plain.Axes.ZUnit);

        var axes = new StackedAxes("age", "years", "CAC", "Agatston", "visit", "months");
        var result = StackedRegression.Fit(ThreeLevels(), confidenceLevel: 0.95, gridCount: 5, axes: axes);
        Assert.Equal(axes, result.Axes);

        var gridResult = StackedRegression.Fit(ThreeLevels(), new[] { 1.0, 3.0 }, axes: axes);
        Assert.Equal("Agatston", gridResult.Axes.YUnit);

        var copy = StackedRegressionResult.FromJson(result.ToJson());
        Assert.Equal(axes, copy.Axes);
        Assert.Equal(result.SlopeComparisons, copy.SlopeComparisons);
        Assert.Equal(result.SlopeHomogeneity, copy.SlopeHomogeneity);
        Assert.Equal(result.Levels[0].Points, copy.Levels[0].Points);
        Assert.Equal(result.Levels[0].Line[0].PredictionLower, copy.Levels[0].Line[0].PredictionLower);
    }

    [Fact]
    public void Json_NewFields_HaveStableOrder()
    {
        var result = StackedRegression.Fit(
        [
            StackedLevelInput.WithIds(0.0, "t0", [("a", 1, 2), ("b", 2, 4), ("c", 3, 5)])
        ], gridCount: 3);
        using var doc = JsonDocument.Parse(result.ToJson());
        var level = doc.RootElement.GetProperty("levels")[0];
        Assert.Equal(
            ["z", "label", "n", "slope", "intercept", "slopeStandardError", "interceptStandardError",
             "slopePValue", "interceptPValue", "rSquared", "slopeCI", "interceptCI", "xMin", "xMax", "line", "points", "residualStandardError", "rootMeanSquareError", "adjustedRSquared", "excludedPointCount"],
            level.EnumerateObject().Select(p => p.Name).ToArray());
        Assert.Equal(
            ["x", "yHat", "meanLower", "meanUpper", "inRange", "predictionLower", "predictionUpper"],
            level.GetProperty("line")[0].EnumerateObject().Select(p => p.Name).ToArray());
        Assert.Equal(
            ["id", "x", "y", "yHat", "residual"],
            level.GetProperty("points")[0].EnumerateObject().Select(p => p.Name).ToArray());
        Assert.Equal(
            ["xLabel", "xUnit", "yLabel", "yUnit", "zLabel", "zUnit"],
            doc.RootElement.GetProperty("axes").EnumerateObject().Select(p => p.Name).ToArray());
        Assert.Equal(1, doc.RootElement.GetProperty("schemaVersion").GetInt32());
    }
}

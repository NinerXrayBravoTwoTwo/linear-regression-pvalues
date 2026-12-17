using System.Text.Json;
using LinearRegression;

namespace RegressionTest;

/// <summary>
///     <see cref="StackedRegression" /> and its JSON contract (docs/stacked-regression-contract.md).
/// </summary>
public class StackedRegressionTests
{
    private static readonly List<(double x, double y)> Tiny5 = [(1, 2), (2, 4), (3, 5), (4, 4), (5, 5)];

    // Wider x-range than Tiny5, so the union grid extends past Tiny5's [1, 5].
    private static readonly List<(double x, double y)> Wide = [(0, 1), (2, 3), (4, 4), (6, 8), (8, 9)];

    private static List<StackedLevelInput> TwoLevels() =>
    [
        new(2.0, "wide", Wide),
        new(1.0, "tiny5", Tiny5)
    ];

    [Fact]
    public void PerLevelValues_MatchStandaloneRegressionPvalue()
    {
        var stacked = StackedRegression.Fit(TwoLevels(), confidenceLevel: 0.95, gridCount: 11);

        Assert.Equal(2, stacked.Levels.Count);
        AssertEqualToStandalone(Tiny5, stacked.Levels[0], 0.95);
        AssertEqualToStandalone(Wide, stacked.Levels[1], 0.95);
    }

    private static void AssertEqualToStandalone(
        List<(double x, double y)> points, StackedLevelFit level, double confidenceLevel)
    {
        var r = new RegressionPvalue(points);
        Assert.Equal(r.N, level.N);
        Assert.Equal(r.Slope, level.Slope);
        Assert.Equal(r.YIntercept, level.Intercept);
        Assert.Equal(r.SlopeStandardError, level.SlopeStandardError);
        Assert.Equal(r.InterceptStandardError, level.InterceptStandardError);
        Assert.Equal(r.PValue, level.SlopePValue);
        Assert.Equal(r.InterceptPValue, level.InterceptPValue);
        Assert.Equal(r.RSquared, level.RSquared);
        var (sLo, sHi) = r.ConfidenceInterval(confidenceLevel);
        Assert.Equal(sLo, level.SlopeCI.Lower);
        Assert.Equal(sHi, level.SlopeCI.Upper);
        var (iLo, iHi) = r.InterceptConfidenceInterval(confidenceLevel);
        Assert.Equal(iLo, level.InterceptCI.Lower);
        Assert.Equal(iHi, level.InterceptCI.Upper);
        Assert.Equal(r.MinX, level.XMin);
        Assert.Equal(r.MaxX, level.XMax);
    }

    [Fact]
    public void Levels_AreSortedByZ()
    {
        var result = StackedRegression.Fit(TwoLevels());
        Assert.Equal(new[] { 1.0, 2.0 }, result.Levels.Select(l => l.Z).ToArray());
        Assert.Equal("tiny5", result.Levels[0].Label);
        Assert.Equal("wide", result.Levels[1].Label);
    }

    [Fact]
    public void SharedGrid_IsIdenticalAcrossLevels_AndCoversUnionRange()
    {
        var result = StackedRegression.Fit(TwoLevels(), gridCount: 11);

        Assert.Equal(11, result.XGrid.Count);
        Assert.Equal(0.0, result.XGrid[0]);
        Assert.Equal(8.0, result.XGrid[^1]);
        Assert.Equal(result.XGrid.Count, result.Levels[0].Line.Count);
        Assert.Equal(result.XGrid.Count, result.Levels[1].Line.Count);
        for (var i = 0; i < result.XGrid.Count; i++)
        {
            Assert.Equal(result.XGrid[i], result.Levels[0].Line[i].X);
            Assert.Equal(result.XGrid[i], result.Levels[1].Line[i].X);
        }
    }

    [Fact]
    public void LinePoints_EqualInterceptPlusSlopeTimesX()
    {
        var result = StackedRegression.Fit(TwoLevels(), gridCount: 11);
        foreach (var level in result.Levels)
        {
            foreach (var p in level.Line)
                Assert.Equal(level.Intercept + level.Slope * p.X, p.YHat);
        }
    }

    [Fact]
    public void InRange_FlagsExtrapolationOutsideEachLevel()
    {
        var result = StackedRegression.Fit(TwoLevels(), gridCount: 11);
        var tiny = result.Levels[0];
        var wide = result.Levels[1];

        Assert.Equal(1.0, tiny.XMin);
        Assert.Equal(5.0, tiny.XMax);
        foreach (var p in tiny.Line)
            Assert.Equal(p.X >= 1.0 && p.X <= 5.0, p.InRange);

        Assert.Equal(0.0, wide.XMin);
        Assert.Equal(8.0, wide.XMax);
        Assert.All(wide.Line, p => Assert.True(p.InRange));
    }

    [Fact]
    public void CallerSuppliedGrid_IsCopiedAndUsed()
    {
        double[] grid = [1.0, 3.0, 5.0];
        var result = StackedRegression.Fit(TwoLevels(), grid, confidenceLevel: 0.90);
        Assert.Equal(grid, result.XGrid);
        Assert.Equal(0.90, result.ConfidenceLevel);
        grid[0] = 99;
        Assert.Equal(1.0, result.XGrid[0]);
    }

    [Fact]
    public void ConfidenceLevel_IsPassedThrough_EvenWhenInvalid()
    {
        var result = StackedRegression.Fit(TwoLevels(), confidenceLevel: 1.5, gridCount: 4);
        Assert.Equal(1.5, result.ConfidenceLevel);
        foreach (var level in result.Levels)
        {
            Assert.True(double.IsNaN(level.SlopeCI.Lower) && double.IsNaN(level.SlopeCI.Upper));
            Assert.True(double.IsNaN(level.InterceptCI.Lower) && double.IsNaN(level.InterceptCI.Upper));
            Assert.All(level.Line, p => Assert.True(double.IsNaN(p.MeanLower) && double.IsNaN(p.MeanUpper)));
            // The line itself does not depend on the confidence level.
            Assert.All(level.Line, p => Assert.False(double.IsNaN(p.YHat)));
        }
    }

    [Fact]
    public void DegenerateLevel_YieldsNaNFields_AndNullInJson_WithoutThrowing()
    {
        List<StackedLevelInput> levels =
        [
            new(1.0, "ok", Tiny5),
            new(2.0, "n2", [(1, 2), (2, 3)]),          // n < 3
            new(3.0, "vertical", [(5, 1), (5, 2), (5, 3)]) // no x variation
        ];

        var result = StackedRegression.Fit(levels, gridCount: 5);
        Assert.Equal(3, result.Levels.Count);

        Assert.False(double.IsNaN(result.Levels[0].Slope));

        foreach (var level in new[] { result.Levels[1], result.Levels[2] })
        {
            Assert.True(double.IsNaN(level.SlopePValue));
            Assert.True(double.IsNaN(level.SlopeStandardError));
            Assert.True(double.IsNaN(level.InterceptStandardError));
            Assert.True(double.IsNaN(level.SlopeCI.Lower));
            Assert.All(level.Line, p => Assert.True(double.IsNaN(p.MeanLower)));
        }

        // n = 2 with x variation still has a slope; a vertical line does not.
        Assert.False(double.IsNaN(result.Levels[1].Slope));
        Assert.True(double.IsNaN(result.Levels[2].Slope));
        Assert.All(result.Levels[2].Line, p => Assert.True(double.IsNaN(p.YHat)));

        var json = result.ToJson();
        using var doc = JsonDocument.Parse(json);
        var vertical = doc.RootElement.GetProperty("levels")[2];
        Assert.Equal(JsonValueKind.Null, vertical.GetProperty("slope").ValueKind);
        Assert.Equal(JsonValueKind.Null, vertical.GetProperty("slopePValue").ValueKind);
        Assert.Equal(JsonValueKind.Null, vertical.GetProperty("line")[0].GetProperty("yHat").ValueKind);
        Assert.Equal(JsonValueKind.Null, vertical.GetProperty("line")[0].GetProperty("meanLower").ValueKind);
    }

    [Fact]
    public void DuplicateZ_ThrowsArgumentException()
    {
        List<StackedLevelInput> levels = [new(1.0, "a", Tiny5), new(1.0, "b", Wide)];
        var ex = Assert.Throws<ArgumentException>(() => StackedRegression.Fit(levels));
        Assert.Contains("distinct", ex.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void EmptyInput_ThrowsArgumentException()
    {
        Assert.Throws<ArgumentException>(() => StackedRegression.Fit([]));
    }

    [Fact]
    public void NonFiniteZ_ThrowsArgumentException()
    {
        Assert.Throws<ArgumentException>(() =>
            StackedRegression.Fit([new(double.NaN, "bad", Tiny5)]));
        Assert.Throws<ArgumentException>(() =>
            StackedRegression.Fit([new(double.PositiveInfinity, "bad", Tiny5)]));
    }

    [Fact]
    public void NullLevelsOrPoints_ThrowsArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(() => StackedRegression.Fit(null!));
        Assert.Throws<ArgumentNullException>(() =>
            StackedRegression.Fit([new(1.0, "x", null!)]));
        Assert.Throws<ArgumentNullException>(() =>
            StackedRegression.Fit(TwoLevels(), xGrid: null!));
    }

    [Fact]
    public void GridCountLessThanTwo_ThrowsArgumentException()
    {
        Assert.Throws<ArgumentException>(() => StackedRegression.Fit(TwoLevels(), gridCount: 1));
    }

    [Fact]
    public void Json_HasSchemaVersionCamelCaseAndRoundTrips()
    {
        var result = StackedRegression.Fit(TwoLevels(), confidenceLevel: 0.95, gridCount: 5);
        var json = result.ToJson();

        using (var doc = JsonDocument.Parse(json))
        {
            var root = doc.RootElement;
            Assert.Equal(["schemaVersion", "confidenceLevel", "xGrid", "levels", "displacements", "unpairedCounts", "slopeComparisons", "slopeHomogeneity", "axes", "curve", "curveName"],
                root.EnumerateObject().Select(p => p.Name).ToArray());
            Assert.Equal(0, root.GetProperty("displacements").GetArrayLength());
            Assert.Equal(0, root.GetProperty("unpairedCounts").GetArrayLength());
            Assert.Equal(1, root.GetProperty("schemaVersion").GetInt32());
            Assert.Equal(0.95, root.GetProperty("confidenceLevel").GetDouble());
            Assert.Equal(5, root.GetProperty("xGrid").GetArrayLength());

            var levelNames = root.GetProperty("levels")[0].EnumerateObject().Select(p => p.Name).ToArray();
            Assert.Equal([
                "z", "label", "n", "slope", "intercept", "slopeStandardError", "interceptStandardError",
                "slopePValue", "interceptPValue", "rSquared", "slopeCI", "interceptCI", "xMin", "xMax", "line", "points", "residualStandardError", "rootMeanSquareError", "adjustedRSquared", "excludedPointCount"
            ], levelNames);
            Assert.Equal(["lower", "upper"],
                root.GetProperty("levels")[0].GetProperty("slopeCI").EnumerateObject().Select(p => p.Name).ToArray());
            Assert.Equal(["x", "yHat", "meanLower", "meanUpper", "inRange", "predictionLower", "predictionUpper"],
                root.GetProperty("levels")[0].GetProperty("line")[0].EnumerateObject().Select(p => p.Name).ToArray());
        }

        var copy = StackedRegressionResult.FromJson(json);
        Assert.Equal(result.SchemaVersion, copy.SchemaVersion);
        Assert.Equal(result.ConfidenceLevel, copy.ConfidenceLevel);
        Assert.Equal(result.XGrid, copy.XGrid);
        Assert.Equal(result.Levels.Count, copy.Levels.Count);
        Assert.Empty(copy.Displacements);
        Assert.Empty(copy.UnpairedCounts);
        for (var i = 0; i < result.Levels.Count; i++)
        {
            var a = result.Levels[i];
            var b = copy.Levels[i];
            Assert.Equal(a.Z, b.Z);
            Assert.Equal(a.Label, b.Label);
            Assert.Equal(a.N, b.N);
            Assert.Equal(a.Slope, b.Slope);
            Assert.Equal(a.Intercept, b.Intercept);
            Assert.Equal(a.SlopeStandardError, b.SlopeStandardError);
            Assert.Equal(a.RSquared, b.RSquared);
            Assert.Equal(a.XMin, b.XMin);
            Assert.Equal(a.XMax, b.XMax);
            Assert.Equal(a.Line.Count, b.Line.Count);
            for (var j = 0; j < a.Line.Count; j++)
            {
                Assert.Equal(a.Line[j].X, b.Line[j].X);
                Assert.Equal(a.Line[j].YHat, b.Line[j].YHat);
                Assert.Equal(a.Line[j].InRange, b.Line[j].InRange);
            }
        }
    }

    [Fact]
    public void SchemaVersion_IsOne()
    {
        Assert.Equal(1, StackedRegression.Fit(TwoLevels(), gridCount: 3).SchemaVersion);
        Assert.Equal(1, StackedRegressionResult.CurrentSchemaVersion);
    }

    [Fact]
    public void MeanResponseBand_MatchesStandalone()
    {
        var result = StackedRegression.Fit([new(1.0, "tiny5", Tiny5)], gridCount: 5);
        var r = new RegressionPvalue(Tiny5);
        foreach (var p in result.Levels[0].Line)
        {
            var (fit, lo, hi) = r.MeanResponseInterval(p.X);
            Assert.Equal(lo, p.MeanLower);
            Assert.Equal(hi, p.MeanUpper);
            Assert.Equal(fit, p.YHat, 12);
        }
    }
}

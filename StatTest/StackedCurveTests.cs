using System.Text.Json;
using System.Text.Json.Nodes;
using LinearRegression;

namespace RegressionTest;

/// <summary>
///     Curve fits inside <see cref="StackedRegression" />: original-unit grid, back-transformed
///     bands, displacements, slope tests and JSON that still accepts a linear document.
/// </summary>
public class StackedCurveTests
{
    private static readonly List<(double x, double y)> Tiny5 = [(1, 2), (2, 4), (3, 5), (4, 4), (5, 5)];
    private static readonly List<(double x, double y)> Wide = [(1, 1), (2, 3), (4, 4), (6, 8), (8, 9)];

    [Fact]
    public void Exponential_GridAndBands_AreBackTransformed()
    {
        var result = StackedRegression.Fit(
            [new StackedLevelInput(0, "tiny", Tiny5), new StackedLevelInput(1, "wide", Wide)],
            gridCount: 5,
            curve: CurveFit.Exponential);
        var standalone = new RegressionPvalue(Tiny5, CurveFit.Exponential);

        Assert.Equal(CurveFit.Exponential, result.Curve);
        Assert.Equal("Exponential", result.CurveName);
        Assert.Equal(1, result.SchemaVersion);
        Assert.Equal(1, result.XGrid[0]);
        Assert.Equal(8, result.XGrid[^1]);
        Assert.Equal(standalone.Slope, result.Levels[0].Slope);
        Assert.Equal(standalone.YIntercept, result.Levels[0].Intercept);
        Assert.Equal(0, result.Levels[0].ExcludedPointCount);

        var x = result.XGrid[2];
        var mean = standalone.CurveMeanResponseInterval(x, result.ConfidenceLevel);
        var pred = standalone.CurvePredictionInterval(x, result.ConfidenceLevel);
        var point = result.Levels[0].Line[2];
        Assert.Equal(standalone.PredictY(x), point.YHat, 12);
        Assert.Equal(mean.Lower, point.MeanLower, 12);
        Assert.Equal(mean.Upper, point.MeanUpper, 12);
        Assert.Equal(pred.Lower, point.PredictionLower, 12);
        Assert.Equal(pred.Upper, point.PredictionUpper, 12);
        Assert.NotEqual(standalone.YIntercept + standalone.Slope * x, point.YHat);

        var observed = standalone.CurveResiduals();
        Assert.Equal(observed[0].X, result.Levels[0].Points[0].X);
        Assert.Equal(observed[0].Y, result.Levels[0].Points[0].Y);
        Assert.Equal(observed[0].Fit, result.Levels[0].Points[0].YHat);
    }

    [Fact]
    public void Power_GridUsesOriginalX_NotTheLog()
    {
        var result = StackedRegression.Fit(
            [new StackedLevelInput(0, null, Tiny5)],
            gridCount: 4,
            curve: CurveFit.Power);
        var fit = new RegressionPvalue(Tiny5, CurveFit.Power);

        Assert.Equal(1, result.Levels[0].XMin);
        Assert.Equal(5, result.Levels[0].XMax);
        Assert.Equal(1, result.XGrid[0]);
        Assert.Equal(5, result.XGrid[^1]);
        Assert.True(fit.MinX < 1); // stored x is ln x, which is not the grid
        Assert.Equal(fit.PredictY(result.XGrid[1]), result.Levels[0].Line[1].YHat, 12);
        Assert.Equal(fit.Slope, result.Levels[0].Slope);
    }

    [Fact]
    public void Logarithmic_GridPointOutsideTheDomain_IsNaN()
    {
        var result = StackedRegression.Fit(
            [new StackedLevelInput(0, null, Tiny5)],
            xGrid: [-1, 0, 1, 5],
            curve: CurveFit.Logarithmic);
        var fit = new RegressionPvalue(Tiny5, CurveFit.Logarithmic);

        Assert.True(double.IsNaN(result.Levels[0].Line[0].YHat));
        Assert.True(double.IsNaN(result.Levels[0].Line[0].MeanLower));
        Assert.True(double.IsNaN(result.Levels[0].Line[0].PredictionUpper));
        Assert.True(double.IsNaN(result.Levels[0].Line[1].YHat));
        Assert.Equal(fit.PredictY(1), result.Levels[0].Line[2].YHat, 12);
        Assert.Equal(fit.PredictY(5), result.Levels[0].Line[3].YHat, 12);
    }

    [Fact]
    public void SlopeComparisons_UseTheLinearizedSlope()
    {
        var result = StackedRegression.Fit(
        [
            new StackedLevelInput(0, "a", Tiny5),
            new StackedLevelInput(1, "b", Wide)
        ], curve: CurveFit.Exponential);
        var compared = SlopeComparisons.CompareSlopes(
            new RegressionPvalue(Tiny5, CurveFit.Exponential),
            new RegressionPvalue(Wide, CurveFit.Exponential));

        var pair = Assert.Single(result.SlopeComparisons);
        Assert.Equal(compared.Difference, pair.SlopeDifference, 12);
        Assert.Equal(compared.StandardError, pair.StandardError, 12);
        Assert.Equal(compared.TStatistic, pair.T, 12);
        Assert.Equal(compared.DegreesOfFreedom, pair.DegreesOfFreedom);
        Assert.Equal(compared.PValue, pair.PValue, 12);

        var h = SlopeComparisons.TestSlopeHomogeneity(
        [
            new RegressionPvalue(Tiny5, CurveFit.Exponential),
            new RegressionPvalue(Wide, CurveFit.Exponential)
        ]);
        Assert.Equal(h.FStatistic, result.SlopeHomogeneity.F, 10);
        Assert.Equal(h.Df1, result.SlopeHomogeneity.Df1);
        Assert.Equal(h.Df2, result.SlopeHomogeneity.Df2);
        Assert.Equal(h.PValue, result.SlopeHomogeneity.PValue, 10);
    }

    [Fact]
    public void Displacements_StayInOriginalUnits()
    {
        var result = StackedRegression.Fit(
        [
            StackedLevelInput.WithIds(0, "t0", [("a", 1, 2), ("b", 2, 4), ("c", 3, 5)]),
            StackedLevelInput.WithIds(2, "t1", [("a", 1.5, 3), ("b", 2.5, 6), ("c", 4, 5)])
        ], curve: CurveFit.Exponential);

        var a = result.Displacements.Single(d => d.Id == "a");
        Assert.Equal(1, a.X0);
        Assert.Equal(2, a.Y0);
        Assert.Equal(1.5, a.X1);
        Assert.Equal(3, a.Y1);
        Assert.Equal(0.5, a.DeltaX);
        Assert.Equal(1, a.DeltaY);
        Assert.Equal(1, a.Direction);

        var r0 = new RegressionPvalue([(1.0, 2), (2, 4), (3, 5)], CurveFit.Exponential);
        var r1 = new RegressionPvalue([(1.5, 3), (2.5, 6), (4.0, 5)], CurveFit.Exponential);
        var expected = Math.Sqrt(
            Math.Pow(r0.PredictionStandardErrorInOriginalUnits(1), 2) +
            Math.Pow(r1.PredictionStandardErrorInOriginalUnits(1.5), 2)) / 2;
        Assert.Equal(expected, a.RateYStandardDeviation, 10);
        Assert.NotEqual(r0.PredictionStandardError(1), r0.PredictionStandardErrorInOriginalUnits(1));
    }

    [Fact]
    public void Drop_RemovesOutOfDomainPointsFromTheLevel()
    {
        var dirty = new List<(double x, double y)>(Tiny5) { (2, -1), (3, 0) };
        var result = StackedRegression.Fit(
            [new StackedLevelInput(0, "e", dirty)],
            curve: CurveFit.Exponential,
            outOfDomain: OutOfDomainPoints.Drop,
            gridCount: 3);
        var clean = new RegressionPvalue(Tiny5, CurveFit.Exponential);

        Assert.Equal(2, result.Levels[0].ExcludedPointCount);
        Assert.Equal(clean.N, result.Levels[0].N);
        Assert.Equal(clean.Slope, result.Levels[0].Slope, 12);
        Assert.Equal(clean.PValue, result.Levels[0].SlopePValue, 12);
        Assert.Equal(Tiny5.Count, result.Levels[0].Points.Count);
    }

    [Fact]
    public void CustomTransform_RoundTripsTheName_AndTheEvaluatedLine()
    {
        var transform = new CurveTransform("ln-y", null, Math.Log, null, Math.Exp);
        var result = StackedRegression.Fit(
            [new StackedLevelInput(0, "c", Tiny5)],
            transform,
            gridCount: 4);
        var fit = new RegressionPvalue(Tiny5, transform);

        Assert.Equal(CurveFit.Custom, result.Curve);
        Assert.Equal("ln-y", result.CurveName);
        Assert.Equal(fit.PredictY(result.XGrid[1]), result.Levels[0].Line[1].YHat, 12);

        var copy = StackedRegressionResult.FromJson(result.ToJson());
        Assert.Equal(CurveFit.Custom, copy.Curve);
        Assert.Equal("ln-y", copy.CurveName);
        Assert.Equal(result.Levels[0].Line[1].YHat, copy.Levels[0].Line[1].YHat);
        Assert.Equal(result.Levels[0].Slope, copy.Levels[0].Slope);

        using var doc = JsonDocument.Parse(result.ToJson());
        Assert.Equal("custom", doc.RootElement.GetProperty("curve").GetString());
        Assert.Equal("ln-y", doc.RootElement.GetProperty("curveName").GetString());
        Assert.Equal(1, doc.RootElement.GetProperty("schemaVersion").GetInt32());
    }

    [Fact]
    public void Json_RoundTripsCurve_AndOldLinearJsonStillReads()
    {
        var result = StackedRegression.Fit(
            [new StackedLevelInput(1, "tiny", Tiny5)],
            gridCount: 4,
            curve: CurveFit.Power);
        var copy = StackedRegressionResult.FromJson(result.ToJson());
        Assert.Equal(CurveFit.Power, copy.Curve);
        Assert.Equal("Power", copy.CurveName);
        Assert.Equal(result.Levels[0].Slope, copy.Levels[0].Slope);
        Assert.Equal(result.Levels[0].Line[0].YHat, copy.Levels[0].Line[0].YHat);
        Assert.Equal(0, copy.Levels[0].ExcludedPointCount);

        var linear = StackedRegression.Fit([new StackedLevelInput(1, "tiny", Tiny5)], gridCount: 4);
        var node = JsonNode.Parse(linear.ToJson())!.AsObject();
        node.Remove("curve");
        node.Remove("curveName");
        var level = node["levels"]![0]!.AsObject();
        level.Remove("excludedPointCount");

        var restored = StackedRegressionResult.FromJson(node.ToJsonString());
        Assert.Equal(CurveFit.Linear, restored.Curve);
        Assert.Null(restored.CurveName);
        Assert.Equal(0, restored.Levels[0].ExcludedPointCount);
        Assert.Equal(linear.Levels[0].Slope, restored.Levels[0].Slope);
        Assert.Equal(linear.Levels[0].Line[2].YHat, restored.Levels[0].Line[2].YHat);
        Assert.Equal(linear.XGrid, restored.XGrid);
    }

    [Fact]
    public void CustomCurveEnum_IsRejected()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            StackedRegression.Fit([new StackedLevelInput(0, null, Tiny5)], curve: CurveFit.Custom));
    }

    [Fact]
    public void LinearFit_StillWritesCurveLinear_WithoutChangingTheLine()
    {
        var linear = StackedRegression.Fit([new StackedLevelInput(0, "t", Tiny5)], gridCount: 5);
        var fit = new RegressionPvalue(Tiny5);
        Assert.Equal(CurveFit.Linear, linear.Curve);
        Assert.Equal("Linear", linear.CurveName);
        Assert.Equal(fit.YIntercept + fit.Slope * linear.XGrid[3], linear.Levels[0].Line[3].YHat, 12);
    }
}

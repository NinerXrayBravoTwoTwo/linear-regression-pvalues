using System.Text.Json;
using LinearRegression;
using MathNet.Numerics.Distributions;

namespace RegressionTest;

/// <summary>
///     Per-point displacements between consecutive identified Z levels
///     (<see cref="StackedDisplacement" />), and
///     <see cref="RegressionPvalue.PredictionStandardError" /> used for the rate SD.
/// </summary>
public class StackedDisplacementTests
{
    // Same x as Tiny5 at z = 0; y drops for a–c (regressing), stays for d, rises for e (progressing).
    private static readonly (string id, double x, double y)[] Level0 =
        [("a", 1, 2), ("b", 2, 4), ("c", 3, 5), ("d", 4, 4), ("e", 5, 5)];

    private static readonly (string id, double x, double y)[] Level1 =
        [("a", 1, 1), ("b", 2, 3), ("c", 3, 4), ("d", 4, 4), ("e", 5, 7)];

    private static List<StackedLevelInput> TwoIdentified() =>
    [
        StackedLevelInput.WithIds(0.0, "t0", Level0),
        StackedLevelInput.WithIds(1.0, "t1", Level1)
    ];

    private static double IndependentPredictionSe(RegressionPvalue r, double x)
    {
        var n = r.N;
        var sxx = r.VarianceX * (n - 1);
        var rss = r.Residuals().Sum(p => p.Residual * p.Residual);
        var s2 = rss / (n - 2);
        return Math.Sqrt(s2 * (1.0 + 1.0 / n + (x - r.MeanX) * (x - r.MeanX) / sxx));
    }

    [Fact]
    public void UnidentifiedInput_HasNoDisplacements()
    {
        var result = StackedRegression.Fit(
        [
            new StackedLevelInput(0.0, "t0", Level0.Select(p => (p.x, p.y))),
            new StackedLevelInput(1.0, "t1", Level1.Select(p => (p.x, p.y)))
        ]);
        Assert.Empty(result.Displacements);
        Assert.Empty(result.UnpairedCounts);
    }

    [Fact]
    public void DeltasAndRates_MatchHandCalculation()
    {
        var result = StackedRegression.Fit(TwoIdentified(), gridCount: 5);
        Assert.Equal(5, result.Displacements.Count);

        var a = result.Displacements.Single(d => d.Id == "a");
        Assert.Equal(0.0, a.FromZ);
        Assert.Equal(1.0, a.ToZ);
        Assert.Equal(1.0, a.X0);
        Assert.Equal(2.0, a.Y0);
        Assert.Equal(1.0, a.X1);
        Assert.Equal(1.0, a.Y1);
        Assert.Equal(0.0, a.DeltaX);
        Assert.Equal(-1.0, a.DeltaY);
        Assert.Equal(1.0, a.DeltaZ);
        Assert.Equal(0.0, a.RateX);
        Assert.Equal(-1.0, a.RateY);
        Assert.Equal(-1, a.Direction);

        var e = result.Displacements.Single(d => d.Id == "e");
        Assert.Equal(0.0, e.DeltaX);
        Assert.Equal(2.0, e.DeltaY);
        Assert.Equal(2.0, e.RateY);
        Assert.Equal(1, e.Direction);

        var d = result.Displacements.Single(d => d.Id == "d");
        Assert.Equal(0.0, d.DeltaY);
        Assert.Equal(0.0, d.RateY);
        Assert.Equal(0, d.Direction);
    }

    [Fact]
    public void Direction_RegressingProgressingAndZero()
    {
        var result = StackedRegression.Fit(TwoIdentified(), gridCount: 3);
        Assert.Equal(-1, result.Displacements.Single(d => d.Id == "a").Direction);
        Assert.Equal(-1, result.Displacements.Single(d => d.Id == "b").Direction);
        Assert.Equal(-1, result.Displacements.Single(d => d.Id == "c").Direction);
        Assert.Equal(0, result.Displacements.Single(d => d.Id == "d").Direction);
        Assert.Equal(1, result.Displacements.Single(d => d.Id == "e").Direction);
    }

    [Fact]
    public void RateYStandardDeviation_MatchesPropagatedPredictionSe()
    {
        var result = StackedRegression.Fit(TwoIdentified(), gridCount: 5);
        var r0 = new RegressionPvalue(Level0.Select(p => (p.x, p.y)).ToList());
        var r1 = new RegressionPvalue(Level1.Select(p => (p.x, p.y)).ToList());

        foreach (var d in result.Displacements)
        {
            var s0 = IndependentPredictionSe(r0, d.X0);
            var s1 = IndependentPredictionSe(r1, d.X1);
            var expected = Math.Sqrt(s0 * s0 + s1 * s1) / d.DeltaZ;
            Assert.Equal(s0, r0.PredictionStandardError(d.X0), 12);
            Assert.Equal(s1, r1.PredictionStandardError(d.X1), 12);
            Assert.Equal(expected, d.RateYStandardDeviation, 12);
        }
    }

    [Fact]
    public void PredictionStandardError_TimesT_MatchesPredictionIntervalHalfWidth()
    {
        var r = new RegressionPvalue(Level0.Select(p => (p.x, p.y)).ToList());
        const double x = 2.0;
        var se = r.PredictionStandardError(x);
        var (_, lo, hi) = r.PredictionInterval(x);
        var t = new StudentT(0, 1, 3).InverseCumulativeDistribution(0.975);
        Assert.Equal((hi - lo) / 2.0, se * t, 12);
        Assert.Equal(IndependentPredictionSe(r, x), se, 12);
    }

    [Fact]
    public void UnpairedIds_AreSkippedAndCounted()
    {
        (string id, double x, double y)[] t0 = [("a", 1, 2), ("b", 2, 4), ("c", 3, 5), ("only0", 4, 4)];
        (string id, double x, double y)[] t1 = [("a", 1, 3), ("b", 2, 5), ("only1", 6, 8), ("", 7, 9)];
        var result = StackedRegression.Fit(
            [StackedLevelInput.WithIds(0.0, "t0", t0), StackedLevelInput.WithIds(1.0, "t1", t1)],
            gridCount: 4);

        Assert.Equal(new[] { "a", "b" }, result.Displacements.Select(d => d.Id).ToArray());
        Assert.Single(result.UnpairedCounts);
        var u = result.UnpairedCounts[0];
        Assert.Equal(0.0, u.FromZ);
        Assert.Equal(1.0, u.ToZ);
        Assert.Equal(2, u.UnpairedFrom); // c and only0
        Assert.Equal(2, u.UnpairedTo);   // only1 and empty id
    }

    [Fact]
    public void ThreeLevels_YieldTwoIntervals()
    {
        (string id, double x, double y)[] t0 = [("a", 1, 2), ("b", 2, 4), ("c", 3, 5)];
        (string id, double x, double y)[] t1 = [("a", 1, 3), ("b", 2, 3), ("c", 3, 6)];
        (string id, double x, double y)[] t2 = [("a", 1, 4), ("b", 2, 2), ("c", 3, 7)];
        var result = StackedRegression.Fit(
        [
            StackedLevelInput.WithIds(0.0, "t0", t0),
            StackedLevelInput.WithIds(2.0, "t2", t2), // out of order on purpose
            StackedLevelInput.WithIds(1.0, "t1", t1)
        ], gridCount: 4);

        Assert.Equal(6, result.Displacements.Count);
        Assert.Equal(2, result.UnpairedCounts.Count);
        Assert.Equal([0.0, 0.0, 0.0, 1.0, 1.0, 1.0], result.Displacements.Select(d => d.FromZ).ToArray());
        Assert.Equal([1.0, 1.0, 1.0, 2.0, 2.0, 2.0], result.Displacements.Select(d => d.ToZ).ToArray());

        var a01 = result.Displacements.Single(d => d.Id == "a" && d.FromZ == 0.0);
        Assert.Equal(1.0, a01.DeltaY);
        Assert.Equal(1.0, a01.RateY); // Δz = 1
        var a12 = result.Displacements.Single(d => d.Id == "a" && d.FromZ == 1.0);
        Assert.Equal(1.0, a12.DeltaY);
        Assert.Equal(1.0, a12.RateY);
    }

    [Fact]
    public void DuplicateIdWithinLevel_ThrowsArgumentException()
    {
        (string id, double x, double y)[] dup = [("a", 1, 2), ("a", 2, 3), ("b", 3, 4)];
        var ex = Assert.Throws<ArgumentException>(() =>
            StackedRegression.Fit([StackedLevelInput.WithIds(0.0, "t0", dup), StackedLevelInput.WithIds(1.0, "t1", Level1)]));
        Assert.Contains("unique", ex.Message, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("a", ex.Message);
    }

    [Fact]
    public void DegenerateLevel_GivesNaNRateSd_AndNullInJson()
    {
        // n = 3 but all x equal at z = 1: slope test undefined, prediction SE is NaN.
        (string id, double x, double y)[] ok = [("a", 1, 2), ("b", 2, 4), ("c", 3, 5)];
        (string id, double x, double y)[] vertical = [("a", 5, 1), ("b", 5, 2), ("c", 5, 3)];
        var result = StackedRegression.Fit(
            [StackedLevelInput.WithIds(0.0, "ok", ok), StackedLevelInput.WithIds(1.0, "vert", vertical)],
            gridCount: 3);

        Assert.Equal(3, result.Displacements.Count);
        Assert.All(result.Displacements, d => Assert.True(double.IsNaN(d.RateYStandardDeviation)));

        var json = result.ToJson();
        using var doc = JsonDocument.Parse(json);
        var first = doc.RootElement.GetProperty("displacements")[0];
        Assert.Equal(JsonValueKind.Null, first.GetProperty("rateYStandardDeviation").ValueKind);
        Assert.Equal("a", first.GetProperty("id").GetString());
    }

    [Fact]
    public void Json_RoundTripsDisplacementsAndUnpairedCounts()
    {
        (string id, double x, double y)[] t0 = [("a", 1, 2), ("b", 2, 4), ("c", 3, 5), ("only0", 4, 6)];
        (string id, double x, double y)[] t1 = [("b", 2, 5), ("a", 1.5, 3), ("c", 3, 5)];
        var result = StackedRegression.Fit(
            [StackedLevelInput.WithIds(0.0, "t0", t0), StackedLevelInput.WithIds(2.0, "t1", t1)],
            gridCount: 4);
        var copy = StackedRegressionResult.FromJson(result.ToJson());

        Assert.Equal(1, copy.SchemaVersion);
        Assert.Equal(result.Displacements.Count, copy.Displacements.Count);
        for (var i = 0; i < result.Displacements.Count; i++)
        {
            var a = result.Displacements[i];
            var b = copy.Displacements[i];
            Assert.Equal(a.Id, b.Id);
            Assert.Equal(a.FromZ, b.FromZ);
            Assert.Equal(a.ToZ, b.ToZ);
            Assert.Equal(a.X0, b.X0);
            Assert.Equal(a.Y0, b.Y0);
            Assert.Equal(a.X1, b.X1);
            Assert.Equal(a.Y1, b.Y1);
            Assert.Equal(a.DeltaX, b.DeltaX);
            Assert.Equal(a.DeltaY, b.DeltaY);
            Assert.Equal(a.DeltaZ, b.DeltaZ);
            Assert.Equal(a.RateX, b.RateX);
            Assert.Equal(a.RateY, b.RateY);
            Assert.Equal(a.RateYStandardDeviation, b.RateYStandardDeviation, 12);
            Assert.Equal(a.Direction, b.Direction);
        }

        Assert.Single(copy.UnpairedCounts);
        Assert.Equal(1, copy.UnpairedCounts[0].UnpairedFrom);
        Assert.Equal(0, copy.UnpairedCounts[0].UnpairedTo);

        using var doc = JsonDocument.Parse(result.ToJson());
        var names = doc.RootElement.GetProperty("displacements")[0].EnumerateObject().Select(p => p.Name).ToArray();
        Assert.Equal([
            "id", "fromZ", "toZ", "x0", "y0", "x1", "y1",
            "deltaX", "deltaY", "deltaZ", "rateX", "rateY", "rateYStandardDeviation", "direction"
        ], names);
        // a: x 1 → 1.5, y 2 → 3, Δz = 2 → rateY = 0.5, direction +1
        var aJson = doc.RootElement.GetProperty("displacements")[0];
        Assert.Equal("a", aJson.GetProperty("id").GetString());
        Assert.Equal(0.5, aJson.GetProperty("rateY").GetDouble());
        Assert.Equal(1, aJson.GetProperty("direction").GetInt32());
    }
}

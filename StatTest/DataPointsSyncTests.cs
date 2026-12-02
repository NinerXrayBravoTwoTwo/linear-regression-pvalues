using LinearRegression;

namespace RegressionTest;

/// <summary>
///     After any sequence of Add/Dec, RegressionPvalue point-based members must match a fresh instance
///     built from the resulting point set: DataPoints, IdPoints, Min/Max, intervals, residuals, curve residuals.
/// </summary>
public class DataPointsSyncTests
{
    private static readonly List<(double x, double y)> Tiny5 = [(1, 2), (2, 4), (3, 5), (4, 4), (5, 5)];

    // TI Applied Statistics p. 5-11: US census 1890-1970.
    private static readonly List<(double x, double y)> Census =
    [
        (1890, 62947714), (1900, 75994575), (1910, 91972266), (1920, 105710620), (1930, 122775046),
        (1940, 131669275), (1950, 150697361), (1960, 179323175), (1970, 203235298)
    ];

    private const double Tol = 1e-9;

    private static void Close(double expected, double actual, string what, double tol = Tol)
    {
        if (double.IsNaN(expected))
        {
            Assert.True(double.IsNaN(actual), $"{what}: expected NaN, got {actual:R}");
            return;
        }
        Assert.False(double.IsNaN(actual), $"{what}: unexpected NaN (expected {expected:R})");
        var scale = Math.Max(Math.Abs(expected), 1.0);
        Assert.True(Math.Abs(actual - expected) <= tol * scale, $"{what}: expected {expected:R}, got {actual:R}");
    }

    private static void AssertSamePointBased(RegressionPvalue fresh, RegressionPvalue live, double probeX = 3)
    {
        Assert.Equal(fresh.N, live.N);
        Assert.Equal(fresh.DataPointsCount(), live.DataPointsCount());
        Assert.Equal(fresh.N, live.DataPointsCount());
        Assert.Equal(fresh.DataPoints, live.DataPoints);
        Assert.Equal(fresh.IdPoints, live.IdPoints);
        Assert.Equal(fresh.MinX, live.MinX);
        Assert.Equal(fresh.MaxX, live.MaxX);
        Assert.Equal(fresh.MinY, live.MinY);
        Assert.Equal(fresh.MaxY, live.MaxY);
        Close(fresh.Slope, live.Slope, "Slope");
        Close(fresh.YIntercept, live.YIntercept, "YIntercept");
        Close(fresh.PValue, live.PValue, "PValue");
        var fBand = fresh.MeanResponseInterval(probeX);
        var lBand = live.MeanResponseInterval(probeX);
        Close(fBand.Fit, lBand.Fit, "Mean.Fit");
        Close(fBand.Lower, lBand.Lower, "Mean.Lower");
        Close(fBand.Upper, lBand.Upper, "Mean.Upper");
        var fPred = fresh.PredictionInterval(probeX);
        var lPred = live.PredictionInterval(probeX);
        Close(fPred.Fit, lPred.Fit, "Pred.Fit");
        Close(fPred.Lower, lPred.Lower, "Pred.Lower");
        Close(fPred.Upper, lPred.Upper, "Pred.Upper");
        var fRes = fresh.Residuals();
        var lRes = live.Residuals();
        Assert.Equal(fRes.Count, lRes.Count);
        for (var i = 0; i < fRes.Count; i++)
        {
            Close(fRes[i].X, lRes[i].X, $"X[{i}]", 0);
            Close(fRes[i].Y, lRes[i].Y, $"Y[{i}]", 0);
            Close(fRes[i].Fit, lRes[i].Fit, $"Fit[{i}]");
            Close(fRes[i].Residual, lRes[i].Residual, $"Residual[{i}]");
            Close(fRes[i].Standardized, lRes[i].Standardized, $"Standardized[{i}]");
            Close(fRes[i].Studentized, lRes[i].Studentized, $"Studentized[{i}]");
            Close(fRes[i].Leverage, lRes[i].Leverage, $"Leverage[{i}]");
            Close(fRes[i].CooksDistance, lRes[i].CooksDistance, $"Cooks[{i}]");
        }
    }

    [Fact]
    public void AddSequence_MatchesFreshInstance()
    {
        var live = new RegressionPvalue();
        foreach (var (x, y) in Tiny5) live.Add(x, y);
        AssertSamePointBased(new RegressionPvalue(Tiny5), live);
    }

    [Fact]
    public void ListCtorThenAddThenDec_MatchesFreshInstance()
    {
        var live = new RegressionPvalue(Tiny5.Take(3).ToList());
        live.Add(4, 4);
        live.Add(5, 5);
        live.Add(6, 8);
        live.Dec(6, 8);
        AssertSamePointBased(new RegressionPvalue(Tiny5), live);
    }

    [Fact]
    public void DecOfExistingPoint_MatchesFreshWithoutThatPoint()
    {
        var live = new RegressionPvalue(Tiny5);
        live.Dec(3, 5);
        var remaining = Tiny5.Where(p => p != (3.0, 5.0)).ToList();
        AssertSamePointBased(new RegressionPvalue(remaining), live);
        Assert.Equal(4, live.DataPointsCount());
        Assert.DoesNotContain((3.0, 5.0), live.DataPoints);
    }

    [Fact]
    public void Duplicates_DecRemovesFirstMatchingOccurrenceOnly()
    {
        var points = new List<(double x, double y)> { (1, 1), (2, 2), (3, 3), (2, 2), (4, 4) };
        var live = new RegressionPvalue(points);
        live.Dec(2, 2);
        var expected = new List<(double x, double y)> { (1, 1), (3, 3), (2, 2), (4, 4) };
        Assert.Equal(expected, live.DataPoints);
        AssertSamePointBased(new RegressionPvalue(expected), live, probeX: 2);
    }

    [Fact]
    public void DecOfAbsentPoint_IsNoOp()
    {
        var live = new RegressionPvalue(Tiny5);
        var n = live.N;
        var sx = live.Sx;
        var points = live.DataPoints.ToList();
        var p = live.PValue;
        var minX = live.MinX;
        live.Dec(99, 99);
        live.Dec(1, 999);
        Assert.Equal(n, live.N);
        Assert.Equal(sx, live.Sx);
        Assert.Equal(points, live.DataPoints);
        Assert.Equal(p, live.PValue);
        Assert.Equal(minX, live.MinX);
        AssertSamePointBased(new RegressionPvalue(Tiny5), live);
    }

    [Fact]
    public void DecToEmpty_BehavesLikeEmptyInstance()
    {
        var live = new RegressionPvalue(Tiny5);
        foreach (var (x, y) in Tiny5.AsEnumerable().Reverse()) live.Dec(x, y);
        var empty = new RegressionPvalue();
        Assert.Equal(0, live.N);
        Assert.Equal(0, live.DataPointsCount());
        Assert.Empty(live.DataPoints);
        Assert.Empty(live.IdPoints);
        Assert.Equal(empty.MinX, live.MinX);
        Assert.Equal(empty.MaxX, live.MaxX);
        Assert.Equal(empty.MinY, live.MinY);
        Assert.Equal(empty.MaxY, live.MaxY);
        Assert.Equal(0, live.Sx);
        Assert.Equal(0, live.Sy);
        Assert.True(double.IsNaN(live.PValue));
        Assert.Empty(live.Residuals());
        Assert.True(double.IsNaN(live.MeanResponseInterval(3).Fit));
    }

    [Fact]
    public void DecOfUniqueMinAndMax_UpdatesExtrema()
    {
        var live = new RegressionPvalue(Tiny5); // x in [1,5], y in [2,5]
        Assert.Equal(1, live.MinX);
        Assert.Equal(5, live.MaxX);
        Assert.Equal(2, live.MinY);
        Assert.Equal(5, live.MaxY);
        live.Dec(1, 2);
        Assert.Equal(2, live.MinX);
        Assert.Equal(4, live.MinY);
        live.Dec(5, 5);
        Assert.Equal(4, live.MaxX);
        Assert.Equal(5, live.MaxY); // (3, 5) remains
        AssertSamePointBased(new RegressionPvalue(Tiny5.Skip(1).Take(3).ToList()), live);
    }

    [Fact]
    public void DecOfDuplicateMin_LeavesMinUnchanged()
    {
        var points = new List<(double x, double y)> { (1, 10), (1, 11), (2, 12) };
        var live = new RegressionPvalue(points);
        live.Dec(1, 10);
        Assert.Equal(1, live.MinX);
        Assert.Equal(11, live.MinY);
        Assert.Equal(2, live.MaxX);
    }

    [Fact]
    public void IdPoints_StayAlignedWithDataPoints()
    {
        var tagged = new List<(string id, double x, double y)>
        {
            ("a", 1, 2), ("b", 2, 4), ("c", 3, 5), ("d", 4, 4), ("e", 5, 5)
        };
        var live = new RegressionPvalue(tagged);
        live.Dec("c", 3, 5);
        live.Add("f", 6, 7);
        Assert.Equal(["a", "b", "d", "e", "f"], live.IdPoints);
        Assert.Equal([(1.0, 2.0), (2.0, 4.0), (4.0, 4.0), (5.0, 5.0), (6.0, 7.0)], live.DataPoints);
        Assert.Equal(live.DataPointsCount(), live.IdPoints.Count());
    }

    [Fact]
    public void AddWithoutId_OnIdInstance_AppendsEmptyId()
    {
        var live = new RegressionPvalue(new List<(string id, double x, double y)> { ("a", 1, 2), ("b", 2, 4) });
        live.Add(3, 5);
        Assert.Equal(["a", "b", ""], live.IdPoints);
        Assert.Equal(3, live.DataPointsCount());
    }

    [Fact]
    public void AddWithId_OnPlainInstance_PadsExistingWithEmptyIds()
    {
        var live = new RegressionPvalue(Tiny5.Take(2).ToList());
        live.Add("z", 3, 5);
        Assert.Equal(["", "", "z"], live.IdPoints);
        Assert.Equal(3, live.DataPointsCount());
    }

    [Fact]
    public void DecById_RemovesMatchingIdAndPoint_LeavesOtherDuplicate()
    {
        var tagged = new List<(string id, double x, double y)>
        {
            ("first", 2, 2), ("keep", 2, 2), ("tail", 3, 3)
        };
        var live = new RegressionPvalue(tagged);
        live.Dec("first", 2, 2);
        Assert.Equal(["keep", "tail"], live.IdPoints);
        Assert.Equal([(2.0, 2.0), (3.0, 3.0)], live.DataPoints);
        live.Dec("missing", 2, 2); // no-op: id does not match
        Assert.Equal(2, live.N);
        Assert.Equal(["keep", "tail"], live.IdPoints);
    }

    [Fact]
    public void DecById_WhenNoIds_IsNoOp()
    {
        var live = new RegressionPvalue(Tiny5);
        live.Dec("a", 1, 2);
        Assert.Equal(5, live.N);
        Assert.Equal(Tiny5, live.DataPoints);
    }

    [Fact]
    public void AddViaRegressionReference_StillStoresPoints()
    {
        Regression r = new RegressionPvalue();
        r.Add(1, 2);
        r.Add(2, 4);
        r.Add(3, 5);
        var p = (RegressionPvalue)r;
        Assert.Equal(3, p.DataPointsCount());
        AssertSamePointBased(new RegressionPvalue([(1, 2), (2, 4), (3, 5)]), p);
    }

    [Fact]
    public void PValueCache_InvalidatedAfterAddAndDec()
    {
        var live = new RegressionPvalue(Tiny5.Take(4).ToList());
        var before = live.PValue;
        Assert.False(double.IsNaN(before));
        live.Add(5, 5);
        Close(new RegressionPvalue(Tiny5).PValue, live.PValue, "p after add");
        Assert.NotEqual(before, live.PValue);
        live.Dec(5, 5);
        Close(before, live.PValue, "p after dec");
    }

    [Fact]
    public void QValueSubclass_AddDec_KeepsDataPoints()
    {
        var live = new RegressionQValue(Tiny5.Take(3).ToList());
        live.Add(4, 4);
        live.Add(5, 5);
        AssertSamePointBased(new RegressionPvalue(Tiny5), live);
    }

    [Fact]
    public void Curve_AddDec_MatchesFresh_CurveResidualsAndIntervals()
    {
        var live = new RegressionPvalue(CurveFit.Exponential);
        foreach (var p in Census) live.Add(p.x, p.y);
        live.Dec(1940, 131669275);
        var remaining = Census.Where(p => p != (1940.0, 131669275.0)).ToList();
        var fresh = new RegressionPvalue(remaining, CurveFit.Exponential);
        Assert.Equal(fresh.DataPoints, live.DataPoints);
        Assert.Equal(fresh.N, live.DataPointsCount());
        Close(fresh.PValue, live.PValue, "PValue");
        Close(fresh.CurveB, live.CurveB, "CurveB");
        var fBand = fresh.CurveMeanResponseInterval(2000);
        var lBand = live.CurveMeanResponseInterval(2000);
        Close(fBand.Fit, lBand.Fit, "CurveMean.Fit");
        Close(fBand.Lower, lBand.Lower, "CurveMean.Lower");
        Close(fBand.Upper, lBand.Upper, "CurveMean.Upper");
        var fRes = fresh.CurveResiduals();
        var lRes = live.CurveResiduals();
        Assert.Equal(fRes.Count, lRes.Count);
        for (var i = 0; i < fRes.Count; i++)
        {
            Close(fRes[i].X, lRes[i].X, $"X[{i}]");
            Close(fRes[i].Y, lRes[i].Y, $"Y[{i}]");
            Close(fRes[i].Fit, lRes[i].Fit, $"Fit[{i}]");
            Close(fRes[i].Residual, lRes[i].Residual, $"Residual[{i}]");
            Close(fRes[i].Studentized, lRes[i].Studentized, $"Studentized[{i}]");
            Close(fRes[i].CooksDistance, lRes[i].CooksDistance, $"Cooks[{i}]");
        }
    }

    [Fact]
    public void Curve_DataPointsAreLinearized()
    {
        var live = new RegressionPvalue(CurveFit.Exponential);
        live.Add(1890, 62947714);
        Assert.Equal(1890, live.DataPoints.Single().x);
        Close(Math.Log(62947714), live.DataPoints.Single().y, "ln y", 1e-14);
    }

    [Fact]
    public void AddThenRemoveNaN_RestoresDefinedFit()
    {
        var live = new RegressionPvalue(Tiny5);
        Assert.False(double.IsNaN(live.PValue));
        live.Add(6, double.NaN);
        Assert.True(double.IsNaN(live.PValue));
        live.Dec(6, double.NaN);
        AssertSamePointBased(new RegressionPvalue(Tiny5), live);
        Assert.False(double.IsNaN(live.PValue));
    }

    [Fact]
    public void Regression_DecToEmpty_ResetsMinMax()
    {
        var r = new Regression();
        r.Add(1, 2);
        r.Add(5, 9);
        r.Dec(5, 9);
        r.Dec(1, 2);
        var empty = new Regression();
        Assert.Equal(0, r.N);
        Assert.Equal(empty.MinX, r.MinX);
        Assert.Equal(empty.MaxX, r.MaxX);
        Assert.Equal(empty.MinY, r.MinY);
        Assert.Equal(empty.MaxY, r.MaxY);
    }

    [Fact]
    public void Regression_DecOfUniqueMax_LeavesMaxUnchanged()
    {
        // Documented limitation: Regression does not store points, so it cannot rescan.
        var r = new Regression();
        r.Add(1, 2);
        r.Add(5, 9);
        r.Dec(5, 9);
        Assert.Equal(5, r.MaxX);
        Assert.Equal(9, r.MaxY);
        Assert.Equal(1, r.MinX);
        Assert.Equal(2, r.MinY);
        Assert.Equal(1, r.N);
    }

    [Fact]
    public void CallerListUnchanged_StillHoldsAfterAddOnTheInstance()
    {
        var points = new List<(double x, double y)> { (1, 2), (2, 3), (3, 5) };
        var live = new RegressionPvalue(points);
        live.Add(4, 4);
        Assert.Equal(3, points.Count); // defensive copy: the caller's list is not a live view
        Assert.Equal(4, live.DataPointsCount());
    }
}

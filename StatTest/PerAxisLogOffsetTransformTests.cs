using LinearRegression;

namespace RegressionTest;

/// <summary>
///     Per-axis <see cref="CurveTransform.SignedLogXY(double, double)" /> and
///     <see cref="CurveTransform.UnsignedLogXY(double, double)" /> factories.
/// </summary>
public class PerAxisLogOffsetTransformTests
{
    private const double Ax = 0.5;
    private const double Ay = 10.0;
    private const double RelTol = 1e-12;

    private static readonly List<(double x, double y)> SignedData =
        [(-4, -3.2), (-1.5, -0.4), (0, 0.2), (1.5, 1.8), (3, 3.5), (5, 6.1)];

    private static readonly List<(double x, double y)> UnsignedData =
        [(0.2, 0.4), (0.5, 1.1), (1, 2.0), (2, 3.4), (4, 5.5), (7, 8.2)];

    private static void AssertRelative(double expected, double actual, double relTol = RelTol)
    {
        Assert.False(double.IsNaN(actual), $"unexpected NaN (expected {expected:R})");
        Assert.True(Math.Abs(actual - expected) <= relTol * Math.Max(Math.Abs(expected), 1e-18),
            $"expected {expected:R}, got {actual:R}");
    }

    private static void AssertClose(double expected, double actual, double relTol = RelTol, double absTol = 1e-15)
    {
        Assert.False(double.IsNaN(actual), $"unexpected NaN (expected {expected:R})");
        double diff = Math.Abs(actual - expected);
        Assert.True(diff <= absTol || diff <= relTol * Math.Max(Math.Abs(expected), 1e-18),
            $"expected {expected:R}, got {actual:R}");
    }

    private static double SignedForward(double w, double a) =>
        w == 0.0 ? 0.0 : Math.Sign(w) * double.LogP1(Math.Abs(w) / a);

    private static void AssertOutOfRange(Action call, string paramName, string sentence)
    {
        var ex = Assert.Throws<ArgumentOutOfRangeException>(call);
        Assert.Equal(paramName, ex.ParamName);
        Assert.Contains(sentence, ex.Message);
    }

    // ---------- names and compatibility with the one-argument factories ----------

    [Fact]
    public void EqualOffsets_ShareTheOneArgumentName()
    {
        Assert.Equal("signed-log-xy(a=0.5)", CurveTransform.SignedLogXY(0.5, 0.5).Name);
        Assert.Equal(CurveTransform.SignedLogXY(0.5).Name, CurveTransform.SignedLogXY(0.5, 0.5).Name);
        Assert.Equal(CurveTransform.SignedLogXY(0.50).Name, CurveTransform.SignedLogXY(0.50, 0.50).Name);
        Assert.Equal("unsigned-log-xy(a=0.5)", CurveTransform.UnsignedLogXY(0.5, 0.5).Name);
        Assert.Equal(CurveTransform.UnsignedLogXY(0.5).Name, CurveTransform.UnsignedLogXY(0.5, 0.5).Name);
        Assert.Equal(CurveTransform.UnsignedLogXY(0.50).Name, CurveTransform.UnsignedLogXY(0.50, 0.50).Name);
        Assert.Equal("unsigned-log-xy(a=0)", CurveTransform.UnsignedLogXY(0, 0).Name);
        Assert.Equal(CurveTransform.UnsignedLogXY(0).Name, CurveTransform.UnsignedLogXY(0, 0).Name);
        Assert.Equal("unsigned-log-xy(a=0)", CurveTransform.UnsignedLogXY(-0.0, -0.0).Name);
        Assert.Equal(CurveTransform.UnsignedLogXY(-0.0).Name, CurveTransform.UnsignedLogXY(-0.0, 0.0).Name);
    }

    [Fact]
    public void UnequalOffsets_UseThePerAxisName()
    {
        Assert.Equal("signed-log-xy(ax=0.5,ay=10)", CurveTransform.SignedLogXY(0.5, 10).Name);
        Assert.Equal("unsigned-log-xy(ax=0,ay=10)", CurveTransform.UnsignedLogXY(0, 10).Name);
        Assert.Equal("unsigned-log-xy(ax=0,ay=10)", CurveTransform.UnsignedLogXY(-0.0, 10).Name);
        Assert.Equal("signed-log-xy(ax=1E-10,ay=0.5)", CurveTransform.SignedLogXY(1e-10, 0.5).Name);
        Assert.DoesNotContain(" ", CurveTransform.SignedLogXY(0.5, 10).Name);
        Assert.DoesNotContain("-0", CurveTransform.UnsignedLogXY(-0.0, 10).Name);
    }

    [Fact]
    public void EqualOffsetOverloads_AreCompatibleWithTheOneArgumentFactory()
    {
        var signedOne = CurveTransform.SignedLogXY(0.5);
        var signedTwo = CurveTransform.SignedLogXY(0.5, 0.5);
        var unsignedOne = CurveTransform.UnsignedLogXY(0.5);
        var unsignedTwo = CurveTransform.UnsignedLogXY(0.50, 0.50);

        Assert.True(signedOne.IsCompatibleWith(signedTwo));
        Assert.True(signedTwo.IsCompatibleWith(signedOne));
        Assert.True(unsignedOne.IsCompatibleWith(unsignedTwo));
        Assert.False(signedOne.IsCompatibleWith(CurveTransform.SignedLogXY(0.5, 10)));
        Assert.False(CurveTransform.SignedLogXY(0.5, 10).IsCompatibleWith(CurveTransform.UnsignedLogXY(0.5, 10)));
        Assert.Equal(signedOne.X(-4), signedTwo.X(-4));
        Assert.Equal(signedOne.Y(6.1), signedTwo.Y(6.1));
        Assert.Equal(unsignedOne.X(2), unsignedTwo.X(2));
        Assert.Equal(unsignedOne.Y(3.4), unsignedTwo.Y(3.4));
    }

    // ---------- per-axis maps ----------

    [Theory]
    [InlineData(-8.0)]
    [InlineData(-0.5)]
    [InlineData(0.0)]
    [InlineData(0.5)]
    [InlineData(8.0)]
    public void Signed_RoundTrip_UsesEachAxisOffset(double w)
    {
        var t = CurveTransform.SignedLogXY(Ax, Ay);
        double zx = t.X(w);
        double zy = t.Y(w);
        Assert.Equal(SignedForward(w, Ax), zx);
        Assert.Equal(SignedForward(w, Ay), zy);
        AssertClose(w, t.InverseX!(zx));
        AssertClose(w, t.InverseY!(zy));
        if (w != 0.0)
            Assert.NotEqual(zx, zy);
    }

    [Theory]
    [InlineData(0.0, 0.5, 10.0)]
    [InlineData(0.25, 0.5, 10.0)]
    [InlineData(1.0, 0.0, 10.0)]
    [InlineData(4.0, 0.0, 0.0)]
    public void Unsigned_RoundTrip_UsesEachAxisOffset(double w, double ax, double ay)
    {
        var t = CurveTransform.UnsignedLogXY(ax, ay);
        if (w == 0.0 && ax == 0.0)
        {
            Assert.True(double.IsNaN(t.X(w)));
        }
        else
        {
            double zx = t.X(w);
            Assert.Equal(Math.Log(w + ax), zx);
            double backX = t.InverseX!(zx);
            Assert.True(backX >= 0);
            AssertClose(w, backX, absTol: 1e-14);
        }

        if (w == 0.0 && ay == 0.0)
        {
            Assert.True(double.IsNaN(t.Y(w)));
        }
        else
        {
            double zy = t.Y(w);
            Assert.Equal(Math.Log(w + ay), zy);
            double backY = t.InverseY!(zy);
            Assert.True(backY >= 0);
            AssertClose(w, backY, absTol: 1e-14);
        }
    }

    [Theory]
    [InlineData(-0.1, 2.0, 0.5, 10.0)]
    [InlineData(2.0, -0.1, 0.5, 10.0)]
    [InlineData(0.0, 2.0, 0.0, 10.0)]
    [InlineData(2.0, 0.0, 0.5, 0.0)]
    public void Unsigned_NaNOnEitherAxis_MakesThePointOutOfDomain(double x, double y, double ax, double ay)
    {
        var t = CurveTransform.UnsignedLogXY(ax, ay);
        var (tx, ty) = t.Apply(x, y);
        Assert.True(double.IsNaN(tx) || double.IsNaN(ty));
        if (x >= 0 && !(x == 0.0 && ax == 0.0))
            Assert.False(double.IsNaN(tx));
        if (y >= 0 && !(y == 0.0 && ay == 0.0))
            Assert.False(double.IsNaN(ty));
    }

    [Fact]
    public void Unsigned_InverseBelowLnA_IsNaNOnThatAxisOnly()
    {
        var t = CurveTransform.UnsignedLogXY(0.5, 10);
        Assert.True(double.IsNaN(t.InverseX!(Math.Log(0.5) - 1e-6)));
        Assert.False(double.IsNaN(t.InverseY!(Math.Log(10))));
        Assert.True(t.InverseY!(Math.Log(10)) >= 0);
        Assert.True(double.IsNaN(t.InverseY!(Math.Log(10) - 1e-6)));
        Assert.False(double.IsNaN(t.InverseX!(Math.Log(0.5))));
    }

    // ---------- validation ----------

    [Theory]
    [InlineData(double.NaN)]
    [InlineData(double.PositiveInfinity)]
    [InlineData(double.NegativeInfinity)]
    [InlineData(-1.0)]
    [InlineData(-0.5)]
    [InlineData(0.0)]
    public void Signed_InvalidAxOrAy_ThrowsNamingThatParameter(double bad)
    {
        const string signed = "must be a finite value strictly greater than 0";
        AssertOutOfRange(() => CurveTransform.SignedLogXY(bad, 0.5), "ax", signed);
        AssertOutOfRange(() => CurveTransform.SignedLogXY(0.5, bad), "ay", signed);
        AssertOutOfRange(() => CurveTransform.SignedLogXY(bad, bad), "ax", signed);
        Assert.Contains("Signed log offset ax", Assert.Throws<ArgumentOutOfRangeException>(
            () => CurveTransform.SignedLogXY(bad, 0.5)).Message);
        Assert.Contains("Signed log offset ay", Assert.Throws<ArgumentOutOfRangeException>(
            () => CurveTransform.SignedLogXY(0.5, bad)).Message);
    }

    [Theory]
    [InlineData(double.NaN)]
    [InlineData(double.PositiveInfinity)]
    [InlineData(double.NegativeInfinity)]
    [InlineData(-1.0)]
    [InlineData(-0.5)]
    public void Unsigned_InvalidAxOrAy_ThrowsNamingThatParameter(double bad)
    {
        const string unsigned = "must be a finite value greater than or equal to 0";
        AssertOutOfRange(() => CurveTransform.UnsignedLogXY(bad, 0.5), "ax", unsigned);
        AssertOutOfRange(() => CurveTransform.UnsignedLogXY(0.5, bad), "ay", unsigned);
        AssertOutOfRange(() => CurveTransform.UnsignedLogXY(bad, bad), "ax", unsigned);
        Assert.Contains("Unsigned log offset ax", Assert.Throws<ArgumentOutOfRangeException>(
            () => CurveTransform.UnsignedLogXY(bad, 0.5)).Message);
        Assert.Contains("Unsigned log offset ay", Assert.Throws<ArgumentOutOfRangeException>(
            () => CurveTransform.UnsignedLogXY(0.5, bad)).Message);
    }

    [Fact]
    public void Signed_NegativeZeroAxOrAy_ThrowsNamingThatParameter()
    {
        const string signed = "must be a finite value strictly greater than 0";
        AssertOutOfRange(() => CurveTransform.SignedLogXY(-0.0, 0.5), "ax", signed);
        AssertOutOfRange(() => CurveTransform.SignedLogXY(0.5, -0.0), "ay", signed);
    }

    [Fact]
    public void OneArgumentFactories_StillNameParameterA()
    {
        var signed = Assert.Throws<ArgumentOutOfRangeException>(() => CurveTransform.SignedLogXY(0.0));
        Assert.Equal("a", signed.ParamName);
        Assert.Contains("Signed log offset a must be a finite value strictly greater than 0", signed.Message);

        var unsigned = Assert.Throws<ArgumentOutOfRangeException>(() => CurveTransform.UnsignedLogXY(-1.0));
        Assert.Equal("a", unsigned.ParamName);
        Assert.Contains("Unsigned log offset a must be a finite value greater than or equal to 0", unsigned.Message);
    }

    // ---------- rescaling ----------

    [Theory]
    [InlineData(10.0)]
    [InlineData(1000.0)]
    public void Signed_RescaleXAndAx_LeavesLinearizedFitUnchanged(double c)
    {
        AssertSignedRescale(c, scaleX: true);
        AssertSignedRescale(c, scaleX: false);
    }

    [Theory]
    [InlineData(10.0)]
    [InlineData(1000.0)]
    public void Unsigned_RescaleOneAxisAndItsOffset_LeavesSlopePValueAndRSquared(double c)
    {
        AssertUnsignedRescale(c, scaleX: true);
        AssertUnsignedRescale(c, scaleX: false);
    }

    [Fact]
    public void SharedOffset_ScalingOnlyX_ChangesTheSlope()
    {
        const double c = 1000.0;
        var original = new RegressionPvalue(SignedData, CurveTransform.SignedLogXY(Ax));
        var scaled = SignedData.Select(p => (p.x * c, p.y)).ToList();
        var shared = new RegressionPvalue(scaled, CurveTransform.SignedLogXY(Ax));
        Assert.NotEqual(original.Slope, shared.Slope);

        var unsignedOriginal = new RegressionPvalue(UnsignedData, CurveTransform.UnsignedLogXY(Ax));
        var unsignedScaled = UnsignedData.Select(p => (p.x * c, p.y)).ToList();
        var unsignedShared = new RegressionPvalue(unsignedScaled, CurveTransform.UnsignedLogXY(Ax));
        Assert.NotEqual(unsignedOriginal.Slope, unsignedShared.Slope);
    }

    [Fact]
    public void SignedAndUnsigned_ShareSlopeAndPValueOnNonNegativeData()
    {
        var signed = new RegressionPvalue(UnsignedData, CurveTransform.SignedLogXY(Ax, Ay));
        var unsigned = new RegressionPvalue(UnsignedData, CurveTransform.UnsignedLogXY(Ax, Ay));
        AssertRelative(signed.Slope, unsigned.Slope);
        AssertRelative(signed.PValue, unsigned.PValue);
        Assert.NotEqual(signed.YIntercept, unsigned.YIntercept);
    }

    private static void AssertSignedRescale(double c, bool scaleX)
    {
        var original = new RegressionPvalue(SignedData, CurveTransform.SignedLogXY(Ax, Ay));
        var scaled = SignedData.Select(p => scaleX ? (p.x * c, p.y) : (p.x, p.y * c)).ToList();
        var transform = scaleX
            ? CurveTransform.SignedLogXY(Ax * c, Ay)
            : CurveTransform.SignedLogXY(Ax, Ay * c);
        var rescaled = new RegressionPvalue(scaled, transform);

        Assert.Equal(original.N, rescaled.N);
        for (int i = 0; i < original.N; i++)
        {
            Assert.Equal(original.DataPoints.ElementAt(i).x, rescaled.DataPoints.ElementAt(i).x);
            Assert.Equal(original.DataPoints.ElementAt(i).y, rescaled.DataPoints.ElementAt(i).y);
        }

        Assert.Equal(original.Slope, rescaled.Slope);
        Assert.Equal(original.PValue, rescaled.PValue);
        Assert.Equal(original.RSquared, rescaled.RSquared);
    }

    private static void AssertUnsignedRescale(double c, bool scaleX)
    {
        var original = new RegressionPvalue(UnsignedData, CurveTransform.UnsignedLogXY(Ax, Ay));
        var scaled = UnsignedData.Select(p => scaleX ? (p.x * c, p.y) : (p.x, p.y * c)).ToList();
        var transform = scaleX
            ? CurveTransform.UnsignedLogXY(Ax * c, Ay)
            : CurveTransform.UnsignedLogXY(Ax, Ay * c);
        var rescaled = new RegressionPvalue(scaled, transform);

        AssertRelative(original.Slope, rescaled.Slope);
        AssertRelative(original.PValue, rescaled.PValue);
        AssertRelative(original.RSquared, rescaled.RSquared);
    }

    // ---------- slope comparison and stacking ----------

    [Fact]
    public void SlopeComparisons_AcceptMatchingPerAxisOffsets_AndRejectMismatches()
    {
        var a = new RegressionPvalue(SignedData, CurveTransform.SignedLogXY(0.5, 10));
        var same = new RegressionPvalue(SignedData, CurveTransform.SignedLogXY(0.50, 10.0));
        var oneArgEqual = new RegressionPvalue(SignedData, CurveTransform.SignedLogXY(0.5));
        var equalTwo = new RegressionPvalue(SignedData, CurveTransform.SignedLogXY(0.5, 0.5));
        var other = new RegressionPvalue(SignedData, CurveTransform.SignedLogXY(0.5));
        var unsigned = new RegressionPvalue(UnsignedData, CurveTransform.UnsignedLogXY(0.5, 10));

        var ok = SlopeComparisons.CompareSlopes(a, same);
        Assert.Equal(0, ok.Difference, 12);
        Assert.Equal(0, SlopeComparisons.CompareSlopes(oneArgEqual, equalTwo).Difference, 12);

        Assert.Throws<ArgumentException>(() => SlopeComparisons.CompareSlopes(a, other));
        Assert.Throws<ArgumentException>(() => SlopeComparisons.CompareSlopes(a, unsigned));
    }

    [Fact]
    public void StackedRegression_ReportsThePerAxisName()
    {
        var transform = CurveTransform.SignedLogXY(Ax, Ay);
        var result = StackedRegression.Fit(
            [new StackedLevelInput(0, "a", SignedData), new StackedLevelInput(1, "b", SignedData)],
            transform,
            gridCount: 4);
        var fit = new RegressionPvalue(SignedData, transform);

        Assert.Equal(CurveFit.Custom, result.Curve);
        Assert.Equal("signed-log-xy(ax=0.5,ay=10)", result.CurveName);
        Assert.Equal(fit.Slope, result.Levels[0].Slope);
        Assert.Equal(fit.PredictY(result.XGrid[1]), result.Levels[0].Line[1].YHat, 12);
        Assert.False(double.IsNaN(result.SlopeComparisons[0].PValue));

        var unsigned = CurveTransform.UnsignedLogXY(0, 10);
        var unsignedResult = StackedRegression.Fit(
            [new StackedLevelInput(0, "a", UnsignedData), new StackedLevelInput(1, "b", UnsignedData)],
            unsigned,
            gridCount: 4);
        Assert.Equal("unsigned-log-xy(ax=0,ay=10)", unsignedResult.CurveName);
    }

    // ---------- out of domain ----------

    [Fact]
    public void Unsigned_Drop_CountsAPointBadOnEitherAxisOnce()
    {
        var clean = new RegressionPvalue(UnsignedData, CurveTransform.UnsignedLogXY(0.0, 10));
        var dirty = new List<(double x, double y)>(UnsignedData) { (-1, 2), (1, -2), (0, 0), (-3, -4) };
        var dropped = new RegressionPvalue(dirty, CurveTransform.UnsignedLogXY(0.0, 10), OutOfDomainPoints.Drop);

        Assert.Equal(4, dropped.ExcludedPointCount);
        Assert.Equal(clean.N, dropped.N);
        Assert.Equal(dirty.Count, dropped.N + dropped.ExcludedPointCount);
        Assert.Equal(clean.Slope, dropped.Slope);
        Assert.Equal(clean.PValue, dropped.PValue);
    }

    [Fact]
    public void Unsigned_Include_PoisonsWhenEitherAxisIsOutOfDomain()
    {
        var dirtyX = new List<(double x, double y)>(UnsignedData) { (-1, 2) };
        var dirtyY = new List<(double x, double y)>(UnsignedData) { (1, -2) };
        var keptX = new RegressionPvalue(dirtyX, CurveTransform.UnsignedLogXY(0.5, 10));
        var keptY = new RegressionPvalue(dirtyY, CurveTransform.UnsignedLogXY(0.5, 10));

        Assert.Equal(0, keptX.ExcludedPointCount);
        Assert.Equal(dirtyX.Count, keptX.N);
        Assert.True(double.IsNaN(keptX.PValue));
        Assert.True(double.IsNaN(keptY.Slope));
        Assert.Equal(dirtyY.Count, keptY.N + keptY.ExcludedPointCount);
    }

    // ---------- fits, predictions, streaming ----------

    [Fact]
    public void Signed_PredictAndCurveIntervals_BackTransformPerAxis()
    {
        var t = CurveTransform.SignedLogXY(Ax, Ay);
        var r = new RegressionPvalue(SignedData, t);

        Assert.Equal(CurveFit.Custom, r.Curve);
        Assert.Equal(t.Name, r.Transform.Name);
        Assert.Equal(r.YIntercept, r.CurveB);
        Assert.False(double.IsNaN(r.PValue));

        const double x = 1.5;
        double yHat = r.PredictY(x);
        double yLinear = r.YIntercept + r.Slope * t.X(x);
        Assert.Equal(t.InverseY!(yLinear), yHat);
        AssertRelative(x, r.PredictX(yHat), 1e-9);
        Assert.Equal(t.InverseX!((t.Y(yHat) - r.YIntercept) / r.Slope), r.PredictX(yHat), 12);

        var linearBand = r.MeanResponseInterval(t.X(x));
        var band = r.CurveMeanResponseInterval(x);
        Assert.Equal(t.InverseY!(linearBand.Fit), band.Fit);
        Assert.Equal(Math.Min(t.InverseY!(linearBand.Lower), t.InverseY!(linearBand.Upper)), band.Lower);
        Assert.Equal(Math.Max(t.InverseY!(linearBand.Lower), t.InverseY!(linearBand.Upper)), band.Upper);

        var linearPred = r.PredictionInterval(t.X(x));
        var pred = r.CurvePredictionInterval(x);
        Assert.Equal(t.InverseY!(linearPred.Fit), pred.Fit);
        Assert.True(band.Lower <= band.Fit && band.Fit <= band.Upper);
        Assert.True(pred.Lower <= pred.Fit && pred.Fit <= pred.Upper);

        var residuals = r.CurveResiduals();
        Assert.Equal(SignedData.Count, residuals.Count);
        Assert.Equal(SignedData[0].x, residuals[0].X, 12);
        Assert.Equal(SignedData[0].y, residuals[0].Y, 12);

        Assert.Throws<InvalidOperationException>(() => r.ToJson());
    }

    [Fact]
    public void Unsigned_PredictAndCurveIntervals_BackTransformPerAxis()
    {
        var t = CurveTransform.UnsignedLogXY(Ax, Ay);
        var r = new RegressionPvalue(UnsignedData, t);

        Assert.Equal(r.YIntercept, r.CurveB);
        Assert.False(double.IsNaN(r.Slope));

        const double x = 2.0;
        double yHat = r.PredictY(x);
        Assert.True(yHat >= 0);
        Assert.Equal(t.InverseY!(r.YIntercept + r.Slope * t.X(x)), yHat);
        AssertRelative(x, r.PredictX(yHat), 1e-9);

        var linearBand = r.MeanResponseInterval(t.X(x));
        var band = r.CurveMeanResponseInterval(x);
        Assert.Equal(t.InverseY!(linearBand.Fit), band.Fit);
        Assert.True(band.Lower <= band.Fit && band.Fit <= band.Upper);

        Assert.True(double.IsNaN(r.PredictY(-1)));
        Assert.True(double.IsNaN(r.PredictX(-1)));
        Assert.Throws<InvalidOperationException>(() => r.ToJson());
    }

    [Fact]
    public void AddDec_RestoreThePerAxisFit()
    {
        AssertAddDec(CurveTransform.SignedLogXY(Ax, Ay), SignedData);
        AssertAddDec(CurveTransform.UnsignedLogXY(Ax, Ay), UnsignedData);
    }

    private static void AssertAddDec(CurveTransform transform, List<(double x, double y)> data)
    {
        var table = new RegressionPvalue(data, transform);
        var stream = new RegressionPvalue(transform);
        foreach (var (x, y) in data) stream.Add(x, y);
        Assert.Equal(table.N, stream.N);
        Assert.Equal(table.Slope, stream.Slope);
        Assert.Equal(table.YIntercept, stream.YIntercept);
        Assert.Equal(table.PValue, stream.PValue);

        var withoutLast = new RegressionPvalue(data.Take(data.Count - 1).ToList(), transform);
        stream.Dec(data[^1].x, data[^1].y);
        Assert.Equal(withoutLast.N, stream.N);
        AssertRelative(withoutLast.Slope, stream.Slope);
        AssertRelative(withoutLast.YIntercept, stream.YIntercept);
        AssertRelative(withoutLast.PredictY(data[1].x), stream.PredictY(data[1].x));
    }
}

using LinearRegression;

namespace RegressionTest;

/// <summary>
///     Named signed and unsigned log-offset <see cref="CurveTransform" /> factories.
/// </summary>
public class LogOffsetTransformTests
{
    private const double Offset = 0.5;
    private const double RelTol = 1e-12;

    private static readonly List<(double x, double y)> SignedData =
        [(-4, -3.2), (-1.5, -0.4), (0, 0.2), (1.5, 1.8), (3, 3.5), (5, 6.1)];

    private static readonly List<(double x, double y)> UnsignedData =
        [(0, 0.4), (0.5, 1.1), (1, 2.0), (2, 3.4), (4, 5.5), (7, 8.2)];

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

    private static double SignedInverse(double z, double a) =>
        z == 0.0 ? 0.0 : Math.Sign(z) * a * double.ExpM1(Math.Abs(z));

    // ---------- signed round-trip ----------

    [Theory]
    [InlineData(-8.0)]
    [InlineData(-0.5)]
    [InlineData(-1e-12)]
    [InlineData(0.0)]
    [InlineData(1e-12)]
    [InlineData(0.5)]
    [InlineData(8.0)]
    public void Signed_ForwardInverse_RoundTrip(double w)
    {
        var t = CurveTransform.SignedLogY(Offset);
        double z = t.Y(w);
        Assert.False(double.IsNaN(z));
        AssertClose(w, t.InverseY!(z));
        Assert.Equal(SignedForward(w, Offset), z);
        AssertClose(w, SignedInverse(z, Offset));
    }

    [Fact]
    public void Signed_ZeroAndNegativeZero_MapToZero()
    {
        var t = CurveTransform.SignedLogXY(Offset);
        Assert.Equal(0.0, t.X(0.0));
        Assert.Equal(0.0, t.Y(-0.0));
        Assert.Equal(0.0, t.InverseX!(0.0));
        Assert.Equal(0.0, t.InverseY!(-0.0));
        Assert.False(double.IsNegative(t.X(-0.0)));
        Assert.False(double.IsNegative(t.InverseY!(-0.0)));
    }

    [Fact]
    public void Signed_TinyMagnitude_KeepsLogP1ExpM1Precision()
    {
        const double a = 1.0;
        const double w = 1e-10; // |w| << a
        var t = CurveTransform.SignedLogX(a);

        double z = t.X(w);
        Assert.Equal(double.LogP1(w / a), z);
        Assert.True(z > 0);

        double back = t.InverseX!(z);
        AssertClose(w, back);
        Assert.Equal(a * double.ExpM1(z), back);
    }

    [Theory]
    [InlineData(double.NaN)]
    [InlineData(double.PositiveInfinity)]
    [InlineData(double.NegativeInfinity)]
    public void Signed_NonFiniteInput_IsNaN(double w)
    {
        var t = CurveTransform.SignedLogY(Offset);
        Assert.True(double.IsNaN(t.Y(w)));
        Assert.True(double.IsNaN(t.InverseY!(w)));
    }

    [Fact]
    public void Signed_InverseOverflow_IsNaN()
    {
        var t = CurveTransform.SignedLogY(1.0);
        Assert.True(double.IsNaN(t.InverseY!(1000)));
        Assert.True(double.IsNaN(t.InverseY!(-1000)));
    }

    // ---------- unsigned domain ----------

    [Theory]
    [InlineData(0.0, 0.5)]
    [InlineData(0.25, 0.5)]
    [InlineData(1.0, 0.5)]
    [InlineData(4.0, 0.0)]
    [InlineData(1.0, 0.0)]
    public void Unsigned_ForwardInverse_RoundTripOnNonNegative(double w, double a)
    {
        var t = CurveTransform.UnsignedLogY(a);
        double z = t.Y(w);
        Assert.False(double.IsNaN(z));
        Assert.Equal(Math.Log(w + a), z);
        double back = t.InverseY!(z);
        Assert.False(double.IsNaN(back), $"inverse of {z:R} was NaN");
        AssertRelative(w, back, 1e-12);
    }

    [Fact]
    public void Unsigned_ZeroOffset_MatchesStandardLogOnPositiveValues()
    {
        var unsigned = CurveTransform.UnsignedLogY(0.0);
        var builtIn = CurveTransform.Exponential;
        foreach (double y in new[] { 0.25, 1.0, 2.5, 10.0 })
        {
            Assert.Equal(builtIn.Y(y), unsigned.Y(y));
            Assert.Equal(builtIn.InverseY!(Math.Log(y)), unsigned.InverseY!(Math.Log(y)));
        }
    }

    [Theory]
    [InlineData(-0.1, 0.5)]
    [InlineData(-4.0, 0.0)]
    [InlineData(0.0, 0.0)]
    [InlineData(double.NaN, 0.5)]
    [InlineData(double.PositiveInfinity, 0.5)]
    [InlineData(double.NegativeInfinity, 0.5)]
    public void Unsigned_OutOfDomainForward_IsNaN(double w, double a)
    {
        var t = CurveTransform.UnsignedLogX(a);
        Assert.True(double.IsNaN(t.X(w)));
    }

    [Fact]
    public void Unsigned_InverseBelowDomain_IsNaN()
    {
        const double a = 0.5;
        var t = CurveTransform.UnsignedLogY(a);
        double lnA = Math.Log(a);

        Assert.True(double.IsNaN(t.InverseY!(lnA - 1e-6)));
        Assert.True(double.IsNaN(t.InverseY!(-10)));
        Assert.True(double.IsNaN(t.InverseY!(double.NaN)));
        Assert.True(double.IsNaN(t.InverseY!(double.PositiveInfinity)));
        Assert.True(double.IsNaN(t.InverseY!(double.NegativeInfinity)));
        Assert.True(double.IsNaN(t.InverseY!(1000))); // Exp overflow

        double atBoundary = t.InverseY!(lnA);
        Assert.False(double.IsNaN(atBoundary));
        Assert.True(atBoundary >= 0);
    }

    // ---------- validation ----------

    [Theory]
    [InlineData(double.NaN)]
    [InlineData(double.PositiveInfinity)]
    [InlineData(double.NegativeInfinity)]
    [InlineData(-1.0)]
    [InlineData(-0.5)]
    [InlineData(0.0)]
    public void Signed_InvalidOffset_Throws(double a)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => CurveTransform.SignedLogX(a));
        Assert.Throws<ArgumentOutOfRangeException>(() => CurveTransform.SignedLogY(a));
        Assert.Throws<ArgumentOutOfRangeException>(() => CurveTransform.SignedLogXY(a));
    }

    [Theory]
    [InlineData(double.NaN)]
    [InlineData(double.PositiveInfinity)]
    [InlineData(double.NegativeInfinity)]
    [InlineData(-1.0)]
    [InlineData(-0.5)]
    public void Unsigned_InvalidOffset_Throws(double a)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => CurveTransform.UnsignedLogX(a));
        Assert.Throws<ArgumentOutOfRangeException>(() => CurveTransform.UnsignedLogY(a));
        Assert.Throws<ArgumentOutOfRangeException>(() => CurveTransform.UnsignedLogXY(a));
    }

    [Theory]
    [InlineData(0.0)]
    [InlineData(0.5)]
    public void Unsigned_ZeroAndPositiveOffset_AreAccepted(double a)
    {
        Assert.Equal(CurveFit.Custom, CurveTransform.UnsignedLogX(a).Curve);
        Assert.Equal(CurveFit.Custom, CurveTransform.UnsignedLogY(a).Curve);
        Assert.Equal(CurveFit.Custom, CurveTransform.UnsignedLogXY(a).Curve);
    }

    [Fact]
    public void Signed_NegativeZeroOffset_Throws()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => CurveTransform.SignedLogX(-0.0));
        Assert.Throws<ArgumentOutOfRangeException>(() => CurveTransform.SignedLogY(-0.0));
        Assert.Throws<ArgumentOutOfRangeException>(() => CurveTransform.SignedLogXY(-0.0));
    }

    [Fact]
    public void Unsigned_NegativeZeroOffset_IsAccepted_AndNegativeZeroInput_IsNaNWhenOffsetIsZero()
    {
        Assert.Equal("unsigned-log-y(a=0)", CurveTransform.UnsignedLogY(-0.0).Name);
        Assert.True(double.IsNaN(CurveTransform.UnsignedLogX(0.0).X(-0.0)));
    }

    // ---------- names and compatibility ----------

    [Fact]
    public void Names_AreCanonical_AndNormalizeOffset()
    {
        Assert.Equal("signed-log-x(a=0.5)", CurveTransform.SignedLogX(0.5).Name);
        Assert.Equal("signed-log-y(a=0.5)", CurveTransform.SignedLogY(0.5).Name);
        Assert.Equal("signed-log-xy(a=0.5)", CurveTransform.SignedLogXY(0.5).Name);
        Assert.Equal("unsigned-log-x(a=0.5)", CurveTransform.UnsignedLogX(0.5).Name);
        Assert.Equal("unsigned-log-y(a=0.5)", CurveTransform.UnsignedLogY(0.5).Name);
        Assert.Equal("unsigned-log-xy(a=0.5)", CurveTransform.UnsignedLogXY(0.5).Name);

        Assert.Equal(CurveTransform.SignedLogY(0.5).Name, CurveTransform.SignedLogY(0.50).Name);
        Assert.Equal("unsigned-log-x(a=0)", CurveTransform.UnsignedLogX(0.0).Name);
        Assert.Equal(CurveTransform.UnsignedLogX(0.0).Name, CurveTransform.UnsignedLogX(-0.0).Name);
        Assert.DoesNotContain("-0", CurveTransform.UnsignedLogY(-0.0).Name);
    }

    [Fact]
    public void IsCompatibleWith_RequiresMatchingModeAxisAndOffset()
    {
        var signedY = CurveTransform.SignedLogY(0.5);
        var signedYAgain = CurveTransform.SignedLogY(0.50);
        var signedYOtherA = CurveTransform.SignedLogY(1.0);
        var signedX = CurveTransform.SignedLogX(0.5);
        var unsignedY = CurveTransform.UnsignedLogY(0.5);

        Assert.True(signedY.IsCompatibleWith(signedYAgain));
        Assert.False(signedY.IsCompatibleWith(signedYOtherA));
        Assert.False(signedY.IsCompatibleWith(signedX));
        Assert.False(signedY.IsCompatibleWith(unsignedY));
        Assert.False(signedY.IsCompatibleWith(CurveTransform.Exponential));
        Assert.Equal(CurveFit.Custom, signedY.Curve);
    }

    [Fact]
    public void SlopeComparisons_MatchByCanonicalName()
    {
        var a = new RegressionPvalue(SignedData, CurveTransform.SignedLogY(0.5));
        var same = new RegressionPvalue(SignedData, CurveTransform.SignedLogY(0.50));
        var otherA = new RegressionPvalue(SignedData, CurveTransform.SignedLogY(1.0));
        var unsigned = new RegressionPvalue(UnsignedData, CurveTransform.UnsignedLogY(0.5));

        var ok = SlopeComparisons.CompareSlopes(a, same);
        Assert.Equal(0, ok.Difference, 12);

        Assert.Throws<ArgumentException>(() => SlopeComparisons.CompareSlopes(a, otherA));
        Assert.Throws<ArgumentException>(() => SlopeComparisons.CompareSlopes(a, unsigned));
    }

    // ---------- out of domain ----------

    [Fact]
    public void Unsigned_Drop_OmitsNegativeAndZeroDomainPoints()
    {
        var clean = new RegressionPvalue(UnsignedData, CurveTransform.UnsignedLogY(0.0));
        var dirty = new List<(double x, double y)>(UnsignedData) { (1, -2), (2, 0) };
        var dropped = new RegressionPvalue(dirty, CurveTransform.UnsignedLogY(0.0), OutOfDomainPoints.Drop);

        Assert.Equal(2, dropped.ExcludedPointCount);
        Assert.Equal(clean.N, dropped.N);
        Assert.Equal(dirty.Count, dropped.N + dropped.ExcludedPointCount);
        Assert.Equal(clean.Slope, dropped.Slope);
        Assert.Equal(clean.PValue, dropped.PValue);
    }

    [Fact]
    public void Unsigned_Include_PoisonsTheFit()
    {
        var dirty = new List<(double x, double y)>(UnsignedData) { (1, -2) };
        var kept = new RegressionPvalue(dirty, CurveTransform.UnsignedLogY(0.5));

        Assert.Equal(OutOfDomainPoints.Include, kept.OutOfDomain);
        Assert.Equal(0, kept.ExcludedPointCount);
        Assert.Equal(dirty.Count, kept.N);
        Assert.True(double.IsNaN(kept.PValue));
        Assert.True(double.IsNaN(kept.Slope));
    }

    [Fact]
    public void Unsigned_ZeroOffsetAndZeroValue_IsDroppedOrPoisons()
    {
        var dirty = new List<(double x, double y)>(UnsignedData) { (3, 0) };
        var dropped = new RegressionPvalue(dirty, CurveTransform.UnsignedLogY(0.0), OutOfDomainPoints.Drop);
        var kept = new RegressionPvalue(dirty, CurveTransform.UnsignedLogY(0.0));

        Assert.Equal(1, dropped.ExcludedPointCount);
        Assert.Equal(UnsignedData.Count, dropped.N);
        Assert.True(double.IsNaN(kept.PValue));
    }

    // ---------- fits, predictions, streaming ----------

    [Fact]
    public void Signed_RegressionPvalue_PredictsIntervalsResidualsAndCurveB()
    {
        var t = CurveTransform.SignedLogY(Offset);
        var r = new RegressionPvalue(SignedData, t);

        Assert.Equal(CurveFit.Custom, r.Curve);
        Assert.Equal(t.Name, r.Transform.Name);
        Assert.Equal(r.YIntercept, r.CurveB);
        Assert.NotEqual(Math.Exp(r.YIntercept), r.CurveB);
        Assert.False(double.IsNaN(r.PValue));

        double yHat = r.PredictY(1.5);
        Assert.False(double.IsNaN(yHat));
        AssertRelative(1.5, r.PredictX(yHat), 1e-9);

        var band = r.CurveMeanResponseInterval(1.5);
        var pred = r.CurvePredictionInterval(1.5);
        Assert.False(double.IsNaN(band.Fit) || double.IsNaN(band.Lower) || double.IsNaN(band.Upper));
        Assert.True(band.Lower <= band.Fit && band.Fit <= band.Upper);
        Assert.True(pred.Lower <= pred.Fit && pred.Fit <= pred.Upper);
        Assert.Equal(yHat, band.Fit, 12);

        var residuals = r.CurveResiduals();
        Assert.Equal(SignedData.Count, residuals.Count);
        Assert.Equal(SignedData[0].x, residuals[0].X);
        Assert.Equal(SignedData[0].y, residuals[0].Y, 12);
        Assert.False(double.IsNaN(residuals[0].Fit));

        Assert.Throws<InvalidOperationException>(() => r.ToJson());
    }

    [Fact]
    public void Unsigned_RegressionPvalue_PredictsIntervalsAndResiduals()
    {
        var t = CurveTransform.UnsignedLogXY(Offset);
        var r = new RegressionPvalue(UnsignedData, t);

        Assert.Equal(CurveFit.Custom, r.Curve);
        Assert.Equal(r.YIntercept, r.CurveB);
        Assert.False(double.IsNaN(r.Slope));

        double yHat = r.PredictY(2.0);
        Assert.False(double.IsNaN(yHat));
        Assert.True(yHat >= 0);
        AssertRelative(2.0, r.PredictX(yHat), 1e-9);

        var band = r.CurveMeanResponseInterval(2.0);
        Assert.True(band.Lower <= band.Fit && band.Fit <= band.Upper);
        Assert.Equal(UnsignedData.Count, r.CurveResiduals().Count);

        Assert.True(double.IsNaN(r.PredictY(-1)));
        Assert.True(double.IsNaN(r.PredictX(-1)));
    }

    [Fact]
    public void SignedAndUnsigned_AddDec_RestoreTheFit()
    {
        AssertAddDec(CurveTransform.SignedLogY(Offset), SignedData);
        AssertAddDec(CurveTransform.UnsignedLogY(Offset), UnsignedData);
        AssertAddDec(CurveTransform.SignedLogXY(Offset), SignedData);
        AssertAddDec(CurveTransform.UnsignedLogX(Offset), UnsignedData);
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

    [Fact]
    public void StackedRegression_FitsSignedAndUnsignedOffsets()
    {
        AssertStacked(CurveTransform.SignedLogY(Offset), SignedData);
        AssertStacked(CurveTransform.UnsignedLogY(Offset), UnsignedData);
    }

    private static void AssertStacked(CurveTransform transform, List<(double x, double y)> data)
    {
        var result = StackedRegression.Fit(
            [new StackedLevelInput(0, "a", data), new StackedLevelInput(1, "b", data)],
            transform,
            gridCount: 4);
        var fit = new RegressionPvalue(data, transform);

        Assert.Equal(CurveFit.Custom, result.Curve);
        Assert.Equal(transform.Name, result.CurveName);
        Assert.Equal(fit.Slope, result.Levels[0].Slope);
        Assert.Equal(fit.PredictY(result.XGrid[1]), result.Levels[0].Line[1].YHat, 12);
        Assert.Equal(0, result.Levels[0].ExcludedPointCount);
        Assert.False(double.IsNaN(result.SlopeComparisons[0].PValue));
    }

    [Fact]
    public void AxisFactories_LeaveTheOtherAxisUnchanged()
    {
        var xOnly = CurveTransform.SignedLogX(Offset);
        var yOnly = CurveTransform.UnsignedLogY(Offset);
        Assert.Equal(3.0, xOnly.Y(3.0));
        Assert.Equal(3.0, xOnly.InverseY!(3.0));
        Assert.Equal(3.0, yOnly.X(3.0));
        Assert.Equal(3.0, yOnly.InverseX!(3.0));
        Assert.NotEqual(3.0, xOnly.X(3.0));
        Assert.NotEqual(3.0, yOnly.Y(3.0));
    }
}

using LinearRegression;

namespace RegressionTest;

/// <summary>
///     <see cref="RegressionPvalue.FromSums(double, double, double, double, double, double, CurveFit, double?, double?, double?, double?)" />
///     and <see cref="RegressionPvalue.FromCenteredSums(double, double, double, double, double, double, CurveFit, double?, double?, double?, double?)" />:
///     inference from summary statistics, with an empty point list.
/// </summary>
public class FromSumsTests
{
    private static readonly List<(double x, double y)> Tiny5 = [(1, 2), (2, 4), (3, 5), (4, 4), (5, 5)];

    private static readonly List<(double x, double y)> Anscombe =
    [
        (10, 8.04), (8, 6.95), (13, 7.58), (9, 8.81), (11, 8.33), (14, 9.96),
        (6, 7.24), (4, 4.26), (12, 10.84), (7, 4.82), (5, 5.68)
    ];

    // x = 1e9 + {4, 7, 13, 16, 10, 1, 19}. Point fit: VarianceX = 42. Raw Σx² loses that.
    private static readonly List<(double x, double y)> FarX =
    [
        (1e9 + 4, 2.5), (1e9 + 7, 3.1), (1e9 + 13, 6.2), (1e9 + 16, 7.9),
        (1e9 + 10, 5.0), (1e9 + 1, 0.7), (1e9 + 19, 9.6)
    ];

    private const double Tol = 1e-9;

    private static void AssertClose(double expected, double actual, double relTol = Tol)
    {
        if (expected.Equals(actual))
            return; // covers ±∞ and exact zeros; NaN is not equal to NaN
        if (double.IsNaN(expected) && double.IsNaN(actual))
            return;
        Assert.False(double.IsNaN(actual), $"expected {expected:R}, got NaN");
        Assert.False(double.IsNaN(expected), $"expected NaN, got {actual:R}");
        var scale = Math.Max(Math.Abs(expected), 1e-15);
        var err = Math.Abs(actual - expected);
        Assert.True(err <= relTol * scale,
            $"expected {expected:R}, got {actual:R} (abs {err:E3}, rel {err / scale:E3})");
    }

    private static void AssertSameFit(RegressionPvalue expected, RegressionPvalue actual, double xProbe, double relTol = Tol)
    {
        AssertClose(expected.Slope, actual.Slope, relTol);
        AssertClose(expected.YIntercept, actual.YIntercept, relTol);
        AssertClose(expected.Correlation, actual.Correlation, relTol);
        AssertClose(expected.RSquared, actual.RSquared, relTol);
        AssertClose(expected.VarianceX, actual.VarianceX, relTol);
        AssertClose(expected.VarianceY, actual.VarianceY, relTol);
        AssertClose(expected.StdDevX, actual.StdDevX, relTol);
        AssertClose(expected.StdDevY, actual.StdDevY, relTol);
        AssertClose(expected.SlopeStandardError, actual.SlopeStandardError, relTol);
        AssertClose(expected.InterceptStandardError, actual.InterceptStandardError, relTol);
        AssertClose(expected.PValue, actual.PValue, relTol);
        AssertClose(expected.Log10PValue, actual.Log10PValue, relTol);
        AssertClose(expected.InterceptPValue, actual.InterceptPValue, relTol);
        AssertClose(expected.ResidualStandardError, actual.ResidualStandardError, relTol);
        AssertClose(expected.RootMeanSquareError, actual.RootMeanSquareError, relTol);
        AssertClose(expected.AdjustedRSquared, actual.AdjustedRSquared, relTol);
        AssertClose(expected.ResidualSumOfSquares, actual.ResidualSumOfSquares, relTol);

        var eCi = expected.ConfidenceInterval();
        var aCi = actual.ConfidenceInterval();
        AssertClose(eCi.Lower, aCi.Lower, relTol);
        AssertClose(eCi.Upper, aCi.Upper, relTol);
        var ePlus = expected.ConfidenceIntervalPlus();
        var aPlus = actual.ConfidenceIntervalPlus();
        AssertClose(ePlus.StandardError, aPlus.StandardError, relTol);
        AssertClose(ePlus.PValue, aPlus.PValue, relTol);

        var eInt = expected.InterceptConfidenceInterval();
        var aInt = actual.InterceptConfidenceInterval();
        AssertClose(eInt.Lower, aInt.Lower, relTol);
        AssertClose(eInt.Upper, aInt.Upper, relTol);

        var eMean = expected.MeanResponseInterval(xProbe);
        var aMean = actual.MeanResponseInterval(xProbe);
        AssertClose(eMean.Fit, aMean.Fit, relTol);
        AssertClose(eMean.Lower, aMean.Lower, relTol);
        AssertClose(eMean.Upper, aMean.Upper, relTol);

        var ePred = expected.PredictionInterval(xProbe);
        var aPred = actual.PredictionInterval(xProbe);
        AssertClose(ePred.Fit, aPred.Fit, relTol);
        AssertClose(ePred.Lower, aPred.Lower, relTol);
        AssertClose(ePred.Upper, aPred.Upper, relTol);
        AssertClose(expected.PredictionStandardError(xProbe), actual.PredictionStandardError(xProbe), relTol);

        var eMoe = expected.MarginOfError(useY: true);
        var aMoe = actual.MarginOfError(useY: true);
        AssertClose(eMoe.Mean, aMoe.Mean, relTol);
        AssertClose(eMoe.MarginOfError, aMoe.MarginOfError, relTol);
        var eMoeX = expected.MarginOfError();
        var aMoeX = actual.MarginOfError();
        AssertClose(eMoeX.Mean, aMoeX.Mean, relTol);
        AssertClose(eMoeX.MarginOfError, aMoeX.MarginOfError, relTol);
    }

    private static RegressionPvalue FromRaw(RegressionPvalue fit) =>
        RegressionPvalue.FromSums(
            fit.N, fit.Sx, fit.Sy, fit.Sx2, fit.Sy2, fit.Sxy,
            fit.Curve, fit.MinX, fit.MaxX, fit.MinY, fit.MaxY);

    private static double StableMean(IEnumerable<double> values)
    {
        using var e = values.GetEnumerator();
        Assert.True(e.MoveNext());
        var shift = e.Current;
        double sum = 0;
        var n = 0;
        do
        {
            sum += e.Current - shift;
            n++;
        } while (e.MoveNext());
        return shift + sum / n;
    }

    private static RegressionPvalue FromCentered(RegressionPvalue fit, IReadOnlyList<(double x, double y)> points)
    {
        var n = fit.N;
        var sxx = fit.VarianceX * (n - 1);
        var syy = fit.VarianceY * (n - 1);
        var cxy = fit.Slope * sxx;
        return RegressionPvalue.FromCenteredSums(
            n,
            StableMean(points.Select(p => p.x)),
            StableMean(points.Select(p => p.y)),
            sxx, syy, cxy,
            fit.Curve, fit.MinX, fit.MaxX, fit.MinY, fit.MaxY);
    }

    [Theory]
    [InlineData("tiny5")]
    [InlineData("anscombe")]
    [InlineData("perfect")]
    public void RawSums_MatchPointFit(string name)
    {
        var points = name switch
        {
            "tiny5" => Tiny5,
            "anscombe" => Anscombe,
            "perfect" => new List<(double x, double y)> { (1, 2), (2, 4), (3, 6), (4, 8) },
            _ => throw new ArgumentOutOfRangeException(nameof(name))
        };
        var fit = new RegressionPvalue(points);
        var sums = FromRaw(fit);

        Assert.Equal(fit.N, sums.N);
        Assert.Equal(fit.Sx, sums.Sx);
        Assert.Equal(fit.Sy, sums.Sy);
        Assert.Equal(fit.Sx2, sums.Sx2);
        Assert.Equal(fit.Sy2, sums.Sy2);
        Assert.Equal(fit.Sxy, sums.Sxy);
        Assert.Equal(fit.MinX, sums.MinX);
        Assert.Equal(fit.MaxY, sums.MaxY);
        AssertSameFit(fit, sums, xProbe: 3);
        Assert.Empty(sums.Residuals());
        Assert.Empty(sums.CurveResiduals());
        Assert.Empty(sums.DataPoints);
        Assert.Empty(sums.IdPoints);
        Assert.Equal(0, sums.DataPointsCount());
        Assert.NotEqual(0, sums.N);
    }

    [Fact]
    public void SumsOnly_RssMatchesPoints_AndIsNotAFakeZero()
    {
        var fit = new RegressionPvalue(Tiny5);
        var sums = FromRaw(fit);
        Assert.Equal(2.4, fit.ResidualSumOfSquares, 1e-12);
        Assert.Equal(fit.ResidualSumOfSquares, sums.ResidualSumOfSquares, 1e-12);
        Assert.True(sums.ResidualSumOfSquares > 0);
        Assert.Empty(sums.Residuals());

        // A point-based instance with no rows still sums the empty loop to 0. That must stay.
        var empty = new RegressionPvalue();
        Assert.Equal(0, empty.ResidualSumOfSquares);
        Assert.Empty(empty.Residuals());
        Assert.True(double.IsNaN(empty.PValue));
    }

    [Fact]
    public void OmittedRange_OnVaryingData_MatchesAndLeavesMinMaxNaN()
    {
        var fit = new RegressionPvalue(Tiny5);
        var omitted = RegressionPvalue.FromSums(fit.N, fit.Sx, fit.Sy, fit.Sx2, fit.Sy2, fit.Sxy);
        Assert.True(double.IsNaN(omitted.MinX));
        Assert.True(double.IsNaN(omitted.MaxX));
        Assert.True(double.IsNaN(omitted.MinY));
        Assert.True(double.IsNaN(omitted.MaxY));
        Assert.True(omitted.IsSlopeTestDefined());
        AssertSameFit(fit, omitted, xProbe: 3);
    }

    [Fact]
    public void OmittedRange_ExactConstantX_IsUndefined()
    {
        var points = new List<(double x, double y)> { (2, 1), (2, 2), (2, 3) };
        var fit = new RegressionPvalue(points);
        var sums = RegressionPvalue.FromSums(fit.N, fit.Sx, fit.Sy, fit.Sx2, fit.Sy2, fit.Sxy);
        Assert.Equal(2, sums.MinX);
        Assert.Equal(2, sums.MaxX);
        Assert.False(sums.IsSlopeTestDefined());
        Assert.True(double.IsNaN(sums.Slope));
        Assert.True(double.IsNaN(sums.PValue));
        Assert.True(double.IsNaN(sums.Log10PValue));
        Assert.True(double.IsNaN(fit.Slope));
        Assert.Equal(0, sums.VarianceX);
    }

    [Fact]
    public void OmittedRange_ExactConstantY_PValueIsNaN()
    {
        var points = new List<(double x, double y)> { (1, 4), (2, 4), (3, 4) };
        var fit = new RegressionPvalue(points);
        var sums = RegressionPvalue.FromSums(fit.N, fit.Sx, fit.Sy, fit.Sx2, fit.Sy2, fit.Sxy);
        Assert.Equal(4, sums.MinY);
        Assert.Equal(4, sums.MaxY);
        Assert.Equal(0, sums.Slope, 1e-15);
        Assert.True(double.IsNaN(sums.PValue));
        Assert.True(double.IsNaN(fit.PValue));
        Assert.Equal(0, sums.ResidualStandardError, 1e-15);
    }

    [Fact]
    public void OmittedRange_TinyPositiveSxx_IsDefined_EqualMinMaxForcesUndefined()
    {
        // x = 0.1 five times. The point fit sees min == max. The raw centred sum is a tiny positive,
        // so an omitted range treats x as varying. Equal min and max force the constant-x result.
        var points = Enumerable.Range(0, 5).Select(i => (0.1, (double)i)).ToList();
        var fit = new RegressionPvalue(points);
        var sxx = fit.Sx2 - fit.Sx * fit.Sx / fit.N;
        Assert.True(sxx > 0);
        Assert.False(fit.IsSlopeTestDefined());
        Assert.True(double.IsNaN(fit.Slope));

        var omitted = RegressionPvalue.FromSums(fit.N, fit.Sx, fit.Sy, fit.Sx2, fit.Sy2, fit.Sxy);
        Assert.True(omitted.IsSlopeTestDefined());
        Assert.True(double.IsNaN(omitted.MinX));
        Assert.False(double.IsNaN(omitted.Slope));
        Assert.False(double.IsNaN(omitted.PValue));

        var forced = RegressionPvalue.FromSums(
            fit.N, fit.Sx, fit.Sy, fit.Sx2, fit.Sy2, fit.Sxy,
            minX: 0.1, maxX: 0.1, minY: 0, maxY: 4);
        Assert.False(forced.IsSlopeTestDefined());
        Assert.True(double.IsNaN(forced.Slope));
        Assert.True(double.IsNaN(forced.PValue));
        Assert.True(double.IsNaN(forced.Log10PValue));
        Assert.Equal(0, forced.VarianceX);
    }

    [Theory]
    [InlineData(CurveFit.Exponential)]
    [InlineData(CurveFit.Power)]
    [InlineData(CurveFit.Logarithmic)]
    public void CurveSums_AreAlreadyLinearized_AndMatchPointFit(CurveFit curve)
    {
        var raw = new List<(double x, double y)>
        {
            (1, 2.1), (2, 3.9), (3, 6.2), (4, 7.8), (5, 10.5), (6, 11.9)
        };
        var fit = new RegressionPvalue(raw, curve);
        var sums = FromRaw(fit);
        Assert.Equal(curve, sums.Curve);
        Assert.Empty(sums.DataPoints);
        AssertSameFit(fit, sums, xProbe: 2);
        AssertClose(fit.PredictY(3.5), sums.PredictY(3.5));
        AssertClose(fit.CurveB, sums.CurveB);
        AssertClose(fit.CurveM, sums.CurveM);
        var band = fit.CurveMeanResponseInterval(3.5);
        var sumsBand = sums.CurveMeanResponseInterval(3.5);
        AssertClose(band.Fit, sumsBand.Fit);
        AssertClose(band.Lower, sumsBand.Lower);
        AssertClose(band.Upper, sumsBand.Upper);
    }

    [Fact]
    public void CensusExponential_RawSumsMatchPointFit()
    {
        var census = new List<(double x, double y)>
        {
            (1890, 62947714), (1900, 75994575), (1910, 91972266), (1920, 105710620), (1930, 122775046),
            (1940, 131669275), (1950, 150697361), (1960, 179323175), (1970, 203235298)
        };
        var fit = new RegressionPvalue(census, CurveFit.Exponential);
        var sums = FromRaw(fit);
        AssertSameFit(fit, sums, xProbe: 1930);
        AssertClose(fit.PredictY(2000), sums.PredictY(2000));
        AssertClose(fit.CurveB, sums.CurveB);
    }

    [Fact]
    public void CustomTransform_SumsMatchPointFit()
    {
        var transform = new CurveTransform(x: null, y: Math.Log, inverseY: Math.Exp);
        var raw = new List<(double x, double y)> { (1, 2.1), (2, 3.9), (3, 6.2), (4, 7.8), (5, 10.5) };
        var fit = new RegressionPvalue(raw, transform);
        var sums = RegressionPvalue.FromSums(
            fit.N, fit.Sx, fit.Sy, fit.Sx2, fit.Sy2, fit.Sxy,
            transform, fit.MinX, fit.MaxX, fit.MinY, fit.MaxY);
        Assert.Equal(CurveFit.Custom, sums.Curve);
        AssertSameFit(fit, sums, xProbe: 2);
        AssertClose(fit.PredictY(2.5), sums.PredictY(2.5));
    }

    [Fact]
    public void CenteredSums_NearZero_MatchPointFit()
    {
        var fit = new RegressionPvalue(Tiny5);
        var sums = FromCentered(fit, Tiny5);
        AssertSameFit(fit, sums, xProbe: 3);
        Assert.Empty(sums.Residuals());
    }

    [Fact]
    public void CenteredSums_FarFromZero_MatchPointFit_RawSumsDoNot()
    {
        var fit = new RegressionPvalue(FarX);
        Assert.Equal(42, fit.VarianceX, 12);
        Assert.False(double.IsNaN(fit.Slope));

        var centered = FromCentered(fit, FarX);
        AssertSameFit(fit, centered, xProbe: 1e9 + 10, relTol: 1e-12);
        Assert.Empty(centered.Residuals());
        Assert.True(centered.ResidualSumOfSquares > 0);

        var raw = RegressionPvalue.FromSums(
            fit.N, fit.Sx, fit.Sy, fit.Sx2, fit.Sy2, fit.Sxy,
            minX: fit.MinX, maxX: fit.MaxX, minY: fit.MinY, maxY: fit.MaxY);
        var rawLost = double.IsNaN(raw.Slope)
            || double.IsNaN(raw.VarianceX)
            || Math.Abs(raw.VarianceX - fit.VarianceX) > 1;
        Assert.True(rawLost, $"raw sums unexpectedly kept the fit (slope {raw.Slope:R}, var {raw.VarianceX:R})");
    }

    [Fact]
    public void CenteredSums_FarY_MatchPointFit()
    {
        var shifted = Anscombe.Select(p => (p.x, p.y + 1e9)).ToList();
        var fit = new RegressionPvalue(shifted);
        var centered = FromCentered(fit, shifted);
        AssertSameFit(fit, centered, xProbe: 10, relTol: 1e-9);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    public void SmallN_StatisticsAreNaN(double n)
    {
        var sums = RegressionPvalue.FromSums(n, 1, 2, 3, 4, 5);
        Assert.Equal(n, sums.N);
        Assert.Equal(1, sums.Sx);
        Assert.True(double.IsNaN(sums.Slope));
        Assert.True(double.IsNaN(sums.PValue));
        Assert.True(double.IsNaN(sums.Log10PValue));
        Assert.True(double.IsNaN(sums.ResidualStandardError));
        Assert.True(double.IsNaN(sums.RootMeanSquareError));
        Assert.True(double.IsNaN(sums.AdjustedRSquared));
        Assert.Empty(sums.Residuals());
        if (n == 0)
        {
            Assert.Equal(double.MaxValue, sums.MinX);
            Assert.Equal(double.MinValue, sums.MaxX);
        }
    }

    [Fact]
    public void TwoPoints_MatchPointFit_RmseZero_ResidualSeNaN()
    {
        var points = new List<(double x, double y)> { (1, 2), (3, 5) };
        var fit = new RegressionPvalue(points);
        var sums = FromRaw(fit);
        AssertSameFit(fit, sums, xProbe: 1);
        Assert.Equal(0, sums.RootMeanSquareError, 1e-15);
        Assert.True(double.IsNaN(sums.ResidualStandardError));
        Assert.True(double.IsNaN(sums.PValue));
        Assert.True(double.IsNaN(sums.AdjustedRSquared));
        Assert.False(double.IsNaN(sums.Slope));
    }

    [Fact]
    public void FractionalN_IsAccepted()
    {
        // n is a double. 2.5 is below the slope test's 3 observations, and the line itself is defined.
        var sums = RegressionPvalue.FromSums(2.5, 4, 7, 10, 29, 17);
        Assert.Equal(2.5, sums.N);
        Assert.False(double.IsNaN(sums.Slope));
        Assert.True(double.IsNaN(sums.PValue));
        Assert.True(double.IsNaN(sums.ResidualStandardError));
        Assert.False(double.IsNaN(sums.RootMeanSquareError));
    }

    [Fact]
    public void InvalidCountAndRange_Throw()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => RegressionPvalue.FromSums(-1, 0, 0, 0, 0, 0));
        Assert.Throws<ArgumentOutOfRangeException>(() => RegressionPvalue.FromSums(double.NaN, 0, 0, 0, 0, 0));
        Assert.Throws<ArgumentOutOfRangeException>(() => RegressionPvalue.FromSums(double.PositiveInfinity, 1, 1, 1, 1, 1));
        Assert.Throws<ArgumentOutOfRangeException>(() => RegressionPvalue.FromSums(5, 1, 1, 1, 1, 1, CurveFit.Custom));
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            RegressionPvalue.FromCenteredSums(4, 0, 0, 1, 1, 0, CurveFit.Custom));
        Assert.Throws<ArgumentException>(() =>
            RegressionPvalue.FromSums(5, 1, 1, 1, 1, 1, minX: 0));
        Assert.Throws<ArgumentException>(() =>
            RegressionPvalue.FromSums(5, 1, 1, 1, 1, 1, minY: 0, maxY: null));
        Assert.Throws<ArgumentException>(() =>
            RegressionPvalue.FromSums(5, 1, 1, 1, 1, 1, minX: 3, maxX: 1, minY: 0, maxY: 1));
        Assert.Throws<ArgumentNullException>(() =>
            RegressionPvalue.FromSums(3, 1, 1, 1, 1, 1, (CurveTransform)null!));

        // Equal ends are the constant-x signal, not an error.
        var constant = RegressionPvalue.FromSums(3, 6, 6, 12, 14, 12, minX: 2, maxX: 2, minY: 1, maxY: 3);
        Assert.True(double.IsNaN(constant.Slope));
    }

    [Fact]
    public void NonFiniteSums_DoNotThrow_TestsAreNaN()
    {
        var nan = RegressionPvalue.FromSums(5, double.NaN, 1, 1, 1, 1, minX: 0, maxX: 1, minY: 0, maxY: 1);
        Assert.True(double.IsNaN(nan.Slope));
        Assert.True(double.IsNaN(nan.PValue));
        Assert.True(double.IsNaN(nan.Log10PValue));
        Assert.True(double.IsNaN(nan.ResidualStandardError));
        Assert.True(double.IsNaN(nan.SlopeStandardError));

        var inf = RegressionPvalue.FromSums(
            5, double.PositiveInfinity, 1, 1, 1, 1, minX: 0, maxX: 1, minY: 0, maxY: 1);
        Assert.True(double.IsNaN(inf.PValue));
        Assert.True(double.IsNaN(inf.ResidualStandardError));
        Assert.True(double.IsNaN(inf.MeanResponseInterval(1).Fit));

        var nanMoment = RegressionPvalue.FromCenteredSums(5, double.NaN, 0, 1, 1, 0, minX: 0, maxX: 1, minY: 0, maxY: 1);
        Assert.True(double.IsNaN(nanMoment.Slope));
        Assert.True(double.IsNaN(nanMoment.PValue));
    }

    [Fact]
    public void InconsistentSums_NegativeRss_IsNaN_NotAPerfectFit()
    {
        // n = 5, means 0, Sxx = 1, Syy = 1, Cxy = 2. RSS = 1 - 4 = -3.
        var sums = RegressionPvalue.FromSums(5, 0, 0, 1, 1, 2, minX: -1, maxX: 1, minY: -1, maxY: 1);
        Assert.Equal(2, sums.Slope, 1e-15);
        Assert.True(double.IsNaN(sums.ResidualSumOfSquares));
        Assert.True(double.IsNaN(sums.ResidualStandardError));
        Assert.True(double.IsNaN(sums.RootMeanSquareError));
        Assert.True(double.IsNaN(sums.SlopeStandardError));
        Assert.True(double.IsNaN(sums.PValue));
        Assert.True(double.IsNaN(sums.InterceptStandardError));
        Assert.Empty(sums.Residuals());
    }

    [Fact]
    public void NegativeSumSquaresX_WithAVaryingRange_SlopeTestIsUndefined()
    {
        var sums = RegressionPvalue.FromSums(5, 0, 0, -1, 10, 0, minX: 0, maxX: 1, minY: 0, maxY: 4);
        Assert.False(sums.IsSlopeTestDefined());
        Assert.True(double.IsNaN(sums.PValue));
        Assert.True(double.IsNaN(sums.ResidualStandardError));
    }

    [Fact]
    public void AddAndDec_Throw_AndLeaveTheFitUntouched()
    {
        var fit = new RegressionPvalue(Tiny5);
        var sums = FromRaw(fit);
        var slope = sums.Slope;
        Assert.Throws<InvalidOperationException>(() => sums.Add(9, 9));
        Assert.Throws<InvalidOperationException>(() => sums.Add("id", 9, 9));
        Assert.Throws<InvalidOperationException>(() => sums.Dec(1, 2));
        Assert.Throws<InvalidOperationException>(() => sums.Dec("id", 1, 2));
        Assert.Equal(fit.N, sums.N);
        Assert.Equal(slope, sums.Slope);
        Assert.Empty(sums.DataPoints);
        Assert.Equal(0, sums.DataPointsCount());
    }

    [Fact]
    public void ToJson_DoesNotRestoreASumsOnlyFit_SchemaStays1()
    {
        Assert.Equal(1, RegressionPvalue.CurrentSchemaVersion);
        var fit = new RegressionPvalue(Tiny5);
        var sums = RegressionPvalue.FromSums(
            fit.N, fit.Sx, fit.Sy, fit.Sx2, fit.Sy2, fit.Sxy, CurveFit.Exponential,
            fit.MinX, fit.MaxX, fit.MinY, fit.MaxY);
        var json = sums.ToJson();
        Assert.Contains("\"schemaVersion\": 1", json, StringComparison.Ordinal);
        Assert.Contains("\"points\": []", json, StringComparison.Ordinal);
        Assert.DoesNotContain("sumX", json, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("sumSquares", json, StringComparison.OrdinalIgnoreCase);

        var again = RegressionPvalue.FromJson(json);
        Assert.Equal(CurveFit.Exponential, again.Curve);
        Assert.Equal(0, again.N);
        Assert.Empty(again.DataPoints);
        Assert.True(double.IsNaN(again.Slope));
        Assert.True(double.IsNaN(again.PValue));
        Assert.NotEqual(sums.Slope, again.Slope);
    }
}

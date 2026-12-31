using LinearRegression;

namespace RegressionTest;

/// <summary>
///     Offset-profile report on the n = 8 worked set. Numbers from docs/spec-fit-likelihood-followon.md §2.8.
/// </summary>
public class OffsetProfileTests
{
    private static readonly List<(double x, double y)> Worked =
    [
        (1, 2.0), (2, 2.4), (3, 3.5), (4, 4.1), (5, 6.8), (6, 8.2), (7, 11.5), (8, 15.0)
    ];

    private const double Tol = 1e-9;

    public static TheoryData<double, double> ProfileRows => new()
    {
        { 0.1, -2.55821768075 },
        { 0.2, -2.70491060809 },
        { 0.5, -3.18561977804 },
        { 1.0, -3.99800955628 },
        { 1.22799291575, -4.34505544137 },
        { 2.0, -5.36911855914 },
        { 5.0, -7.75891724584 },
        { 10.0, -9.49341013572 },
        { 30.0, -11.4281112586 },
        { 100.0, -12.4205090255 }
    };

    [Theory]
    [MemberData(nameof(ProfileRows))]
    public void SignedLogY_ProfileTable_MatchesWorkedLikelihood(double a, double ell)
    {
        var r = new RegressionPvalue(Worked, CurveTransform.SignedLogY(a));
        Assert.Equal(ell, r.LogLikelihood, Tol);
        var unsigned = new RegressionPvalue(Worked, CurveTransform.UnsignedLogY(a));
        Assert.Equal(r.LogLikelihood, unsigned.LogLikelihood, 1e-8);
    }

    [Fact]
    public void Profile_BestAtPlainLog_IntervalUpperMatchesCutoff()
    {
        var report = FitLikelihood.ProfileLogOffset(Worked, LogOffsetMode.Signed, LogOffsetProfileAxis.Y, 0.1, 100);
        Assert.Equal(0.0, report.BestOffset, Tol);
        Assert.Equal(-2.42432603103, report.BestLogLikelihood, Tol);
        Assert.Equal(0.0, report.IntervalLower, Tol);
        Assert.Equal(1.22799291575, report.IntervalUpper, 1e-9);
        Assert.Equal(-12.9340090169, report.LinearLimitLogLikelihood, Tol);
        Assert.Equal(-2.42432603103, report.PlainLogLogLikelihood, Tol);
        Assert.False(report.IntervalReachesLinearLimit);
        Assert.True(report.IntervalReachesPlainLogLimit);
        Assert.Equal(41, report.Points.Count);
        Assert.True(report.Points[0].Offset < report.Points[^1].Offset);
    }

    [Fact]
    public void PairwiseTwiceAbsDeltaLogLikelihood()
    {
        double Ell(double a) => new RegressionPvalue(Worked, CurveTransform.SignedLogY(a)).LogLikelihood;
        var linear = new RegressionPvalue(Worked).LogLikelihood;
        Assert.Equal(1.984796, 2 * Math.Abs(Ell(30) - Ell(100)), 5e-7);
        Assert.Equal(1.027000, 2 * Math.Abs(Ell(100) - linear), 5e-7);
        Assert.Equal(3.011796, 2 * Math.Abs(Ell(30) - linear), 5e-7);
    }

    [Fact]
    public void UnsignedZeroCoordinate_DropChangesSet_ReturnsNaN()
    {
        var pts = new List<(double x, double y)>
        {
            (1, 0.0), (2, 2.4), (3, 3.5), (4, 4.1), (5, 6.8), (6, 8.2), (7, 11.5), (8, 15.0)
        };
        var report = FitLikelihood.ProfileLogOffset(pts, LogOffsetMode.Unsigned, LogOffsetProfileAxis.Y,
            0.1, 10, outOfDomain: OutOfDomainPoints.Drop);
        Assert.True(double.IsNaN(report.BestLogLikelihood));
        Assert.True(double.IsNaN(report.IntervalLower));
    }

    [Fact]
    public void UnsignedNegativeY_Include_ReturnsNaN()
    {
        var pts = new List<(double x, double y)> { (1, -1), (2, 2), (3, 3), (4, 4) };
        var report = FitLikelihood.ProfileLogOffset(pts, LogOffsetMode.Unsigned, LogOffsetProfileAxis.Y, 0.1, 10);
        Assert.True(double.IsNaN(report.BestLogLikelihood));
    }

    [Fact]
    public void InvalidRange_Throws()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            FitLikelihood.ProfileLogOffset(Worked, LogOffsetMode.Signed, LogOffsetProfileAxis.Y, 0, 10));
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            FitLikelihood.ProfileLogOffset(Worked, LogOffsetMode.Unsigned, LogOffsetProfileAxis.Y, -1, 10));
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            FitLikelihood.ProfileLogOffset(Worked, LogOffsetMode.Signed, LogOffsetProfileAxis.Y, 1, 1));
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            FitLikelihood.ProfileLogOffset(Worked, LogOffsetMode.Signed, LogOffsetProfileAxis.Y, 0.1, 10, gridCount: 1));
    }

    [Fact]
    public void EmptyPoints_NaNFields_DoNotThrow()
    {
        var report = FitLikelihood.ProfileLogOffset(new List<(double x, double y)>(),
            LogOffsetMode.Signed, LogOffsetProfileAxis.Y, 0.1, 10);
        Assert.True(double.IsNaN(report.BestOffset));
        Assert.True(double.IsNaN(report.BestLogLikelihood));
    }

    [Fact]
    public void StackedProfile_UsesSharedOffsetAndStackedLikelihood()
    {
        var levels = new[]
        {
            new StackedLevelInput(1, "lo", Worked.Take(4).ToList()),
            new StackedLevelInput(2, "hi", Worked.Skip(4).ToList())
        };
        var report = FitLikelihood.ProfileLogOffset(levels, LogOffsetMode.Signed, LogOffsetProfileAxis.Y, 0.1, 100);
        var a = report.Points[10].Offset;
        var stackedEll =
            new RegressionPvalue(Worked.Take(4).ToList(), CurveTransform.SignedLogY(a)).LogLikelihood
            + new RegressionPvalue(Worked.Skip(4).ToList(), CurveTransform.SignedLogY(a)).LogLikelihood;
        Assert.Equal(stackedEll, report.Points[10].LogLikelihood, Tol);
        Assert.False(double.IsNaN(report.BestLogLikelihood));
        Assert.Equal(41, report.Points.Count);
    }
}

using LinearRegression;

namespace RegressionTest;

/// <summary>
///     Original-units log-likelihood, AIC, AICc, BIC, Jacobian streaming, and sample-match helpers.
///     Worked numbers are the n = 8 set in docs/spec-fit-likelihood-comparison.md and the follow-on BIC table.
/// </summary>
public class FitLikelihoodTests
{
    private static readonly List<(double x, double y)> Worked =
    [
        (1, 2.0), (2, 2.4), (3, 3.5), (4, 4.1), (5, 6.8), (6, 8.2), (7, 11.5), (8, 15.0)
    ];

    private const double Tol = 1e-9;

    public static TheoryData<string, double, double, double, double> WorkedFits => new()
    {
        { "linear", -12.9340090169, 31.8680180339, 37.8680180339, 32.1063426589 },
        { "logarithmic", -18.0031013839, 42.0062027678, 48.0062027678, 42.2445273928 },
        { "exponential", -2.42432603103, 10.8486520621, 16.8486520621, 11.0869766871 },
        { "power", -12.6867976050, 31.3735952100, 37.3735952100, 31.6119198350 },
        { "signed2", -5.36911855914, 16.7382371183, 22.7382371183, 16.9765617433 },
        { "unsigned2", -5.36911855914, 16.7382371183, 22.7382371183, 16.9765617433 },
        { "signedxy", -12.7332795987, 31.4665591974, 37.4665591974, 31.7048838224 }
    };

    [Theory]
    [MemberData(nameof(WorkedFits))]
    public void WorkedExample_LogLikelihoodAicAiccBic(string fit, double ell, double aic, double aicc, double bic)
    {
        var r = Fit(fit);
        Assert.Equal(ell, r.LogLikelihood, Tol);
        Assert.Equal(aic, r.Aic(), Tol);
        Assert.Equal(aicc, r.Aicc(), Tol);
        Assert.Equal(bic, r.Bic(), Tol);
    }

    [Fact]
    public void TunedSignedLogY_K4_AicAndBic()
    {
        var r = Fit("signed2");
        Assert.Equal(18.7382371183, r.Aic(1), Tol);
        Assert.Equal(19.0560032850, r.Bic(1), Tol);
    }

    [Fact]
    public void SignedAndUnsigned_MatchOnNonNegativeY()
    {
        var signed = Fit("signed2");
        var unsigned = Fit("unsigned2");
        Assert.Equal(signed.LogLikelihood, unsigned.LogLikelihood, Tol);
        Assert.Equal(Rss(signed), Rss(unsigned), Tol);
        Assert.Equal(signed.JacobianSum, unsigned.JacobianSum, Tol);
    }

    [Fact]
    public void JacobianSum_LnY_And_SignedOffset()
    {
        Assert.Equal(0.0, Fit("linear").JacobianSum, Tol);
        Assert.Equal(-13.4038198630, Fit("exponential").JacobianSum, Tol);
        Assert.Equal(-16.3139782367, Fit("signed2").JacobianSum, Tol);
    }

    [Fact]
    public void JacobianSum_SurvivesAddDecMergeAndJson()
    {
        var exp = Fit("exponential");
        var expected = exp.JacobianSum;
        var streamed = new RegressionPvalue(CurveFit.Exponential);
        foreach (var (x, y) in Worked)
            streamed.Add(x, y);
        Assert.Equal(expected, streamed.JacobianSum, Tol);

        streamed.Add(9, 18);
        streamed.Dec(9, 18);
        Assert.Equal(expected, streamed.JacobianSum, Tol);
        Assert.Equal(exp.LogLikelihood, streamed.LogLikelihood, Tol);

        var left = new Regression(Worked.Take(4).ToList(), CurveFit.Exponential);
        var right = new Regression(Worked.Skip(4).ToList(), CurveFit.Exponential);
        var merged = left.Merge(right);
        Assert.Equal(expected, merged.JacobianSum, Tol);

        var roundTrip = RegressionPvalue.FromJson(exp.ToJson());
        Assert.Equal(expected, roundTrip.JacobianSum, Tol);
        Assert.Equal(exp.LogLikelihood, roundTrip.LogLikelihood, Tol);
        Assert.DoesNotContain("jacobian", exp.ToJson(), StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void CustomWithoutDerivY_LogLikelihoodIsNaN_AndDoesNotThrow()
    {
        var custom = new CurveTransform(null, Math.Log, inverseY: Math.Exp);
        Assert.Null(custom.DerivY);
        var r = new RegressionPvalue(Worked, custom);
        Assert.True(double.IsNaN(r.LogLikelihood));
        Assert.True(double.IsNaN(r.Aic()));
        Assert.True(double.IsNaN(r.Aicc()));
        Assert.True(double.IsNaN(r.Bic()));
    }

    [Fact]
    public void CustomWithDerivY_MatchesExponential()
    {
        var custom = new CurveTransform(x: null, y: v => v > 0 ? Math.Log(v) : double.NaN, inverseX: null,
            inverseY: Math.Exp, derivY: v => v > 0 ? 1.0 / v : double.NaN);
        var r = new RegressionPvalue(Worked, custom);
        Assert.Equal(Fit("exponential").LogLikelihood, r.LogLikelihood, Tol);
    }

    [Fact]
    public void Aicc_NaN_WhenNLessOrEqualKPlusOne()
    {
        var r = new RegressionPvalue([(1, 2), (2, 3), (3, 5), (4, 4)]);
        Assert.True(double.IsNaN(r.Aicc()));
        Assert.False(double.IsNaN(r.Aic()));
        Assert.True(double.IsNaN(r.Aic(-1)));
    }

    [Fact]
    public void PerfectFit_LogLikelihoodPositiveInfinity_AicNegativeInfinity()
    {
        var r = new RegressionPvalue([(1, 3), (2, 5), (3, 7), (4, 9)]);
        Assert.True(double.IsPositiveInfinity(r.LogLikelihood));
        Assert.True(double.IsNegativeInfinity(r.Aic()));
        Assert.True(double.IsNegativeInfinity(r.Bic()));
    }

    [Fact]
    public void FromSums_LinearDefined_ExponentialNaN()
    {
        var linear = Fit("linear");
        var fromSums = RegressionPvalue.FromSums(linear.N, linear.Sx, linear.Sy, linear.Sx2, linear.Sy2, linear.Sxy,
            minX: linear.MinX, maxX: linear.MaxX, minY: linear.MinY, maxY: linear.MaxY);
        Assert.Equal(linear.LogLikelihood, fromSums.LogLikelihood, 1e-8);

        var exp = Fit("exponential");
        var expSums = RegressionPvalue.FromSums(exp.N, exp.Sx, exp.Sy, exp.Sx2, exp.Sy2, exp.Sxy, CurveFit.Exponential,
            minX: exp.MinX, maxX: exp.MaxX, minY: exp.MinY, maxY: exp.MaxY);
        Assert.True(double.IsNaN(expSums.LogLikelihood));
    }

    [Fact]
    public void DirectRawSumAssignment_PoisonsJacobian()
    {
        var r = new Regression(Worked);
        r.Sx = r.Sx;
        Assert.True(double.IsNaN(r.JacobianSum));
    }

    [Fact]
    public void SignedNegativeY_WorkedNumbers()
    {
        var pts = new List<(double x, double y)>
        {
            (1, -3.0), (2, -0.5), (3, 0.0), (4, 1.2), (5, 2.4), (6, 3.5), (7, 4.1), (8, 6.8)
        };
        var r = new RegressionPvalue(pts, CurveTransform.SignedLogY(1.5));
        Assert.Equal(0.281537287558, Rss(r), 1e-9);
        Assert.Equal(-10.4053780366, r.JacobianSum, Tol);
        Assert.Equal(-8.36915861575, r.LogLikelihood, Tol);
        Assert.Equal(22.7383172315, r.Aic(), Tol);
        Assert.Equal(22.9766418565, r.Bic(), Tol);
    }

    [Fact]
    public void StackedLinear_WorkedNumbers()
    {
        var stacked = StackedRegression.Fit(
        [
            new StackedLevelInput(1, "lo", Worked.Take(4).ToList()),
            new StackedLevelInput(2, "hi", Worked.Skip(4).ToList())
        ]);
        Assert.Equal(2.09890665286, stacked.Levels[0].LogLikelihood, Tol);
        Assert.Equal(-3.34464674397, stacked.Levels[1].LogLikelihood, Tol);
        Assert.Equal(-1.24574009112, stacked.LogLikelihood, Tol);
        Assert.Equal(14.4914801822, stacked.Aic(), Tol);
        Assert.Equal(14.9681294323, stacked.Bic(), Tol);
        Assert.True(double.IsNaN(stacked.Levels[0].Aicc));
        Assert.DoesNotContain("logLikelihood", stacked.ToJson(), StringComparison.OrdinalIgnoreCase);

        var again = StackedRegressionResult.FromJson(stacked.ToJson());
        Assert.Equal(stacked.LogLikelihood, again.LogLikelihood, Tol);
        Assert.Equal(stacked.Aic(), again.Aic(), Tol);
    }

    [Fact]
    public void DeltaHelpers_NaNOnMismatch_ThrowOnNull()
    {
        var a = Fit("linear");
        var b = Fit("exponential");
        Assert.Equal(a.Aic() - b.Aic(), FitLikelihood.DeltaAic(a, b), Tol);
        Assert.Equal(a.Bic() - b.Bic(), FitLikelihood.DeltaBic(a, b), Tol);

        var shorter = new RegressionPvalue(Worked.Take(7).ToList());
        Assert.True(double.IsNaN(FitLikelihood.DeltaAic(a, shorter)));
        Assert.True(double.IsNaN(FitLikelihood.DeltaAicc(a, shorter)));
        Assert.True(double.IsNaN(FitLikelihood.DeltaBic(a, shorter)));

        var dropped = new RegressionPvalue(
            [(1, 2.0), (2, -1), (3, 3.5), (4, 4.1), (5, 6.8), (6, 8.2), (7, 11.5), (8, 15.0)],
            CurveFit.Exponential, OutOfDomainPoints.Drop);
        var kept = new RegressionPvalue(Worked, CurveFit.Exponential);
        Assert.True(double.IsNaN(FitLikelihood.DeltaAic(dropped, kept)));

        Assert.Throws<ArgumentNullException>(() => FitLikelihood.DeltaAic(null!, a));
        Assert.Throws<ArgumentNullException>(() => FitLikelihood.DeltaBic(a, null!));
    }

    [Fact]
    public void LargeA_SignedLogY_ApproachesLinearLikelihood()
    {
        var linear = Fit("linear").LogLikelihood;
        var a6 = new RegressionPvalue(Worked, CurveTransform.SignedLogY(1e6)).LogLikelihood;
        var a9 = new RegressionPvalue(Worked, CurveTransform.SignedLogY(1e9)).LogLikelihood;
        var a12 = new RegressionPvalue(Worked, CurveTransform.SignedLogY(1e12)).LogLikelihood;
        Assert.Equal(-12.9339542770, a6, 1e-9);
        Assert.True(Math.Abs(a9 - linear) < Math.Abs(a6 - linear));
        Assert.True(Math.Abs(a12 - linear) < 1e-3);
        var unsigned0 = new RegressionPvalue(Worked, CurveTransform.UnsignedLogY(0));
        Assert.Equal(Fit("exponential").LogLikelihood, unsigned0.LogLikelihood, Tol);
    }

    [Fact]
    public void SignedLogXY_JacobianIndependentOfAx()
    {
        var a = new RegressionPvalue(Worked, CurveTransform.SignedLogXY(0.5, 2));
        var b = new RegressionPvalue(Worked, CurveTransform.SignedLogXY(1e6, 2));
        Assert.Equal(-16.3139782367, a.JacobianSum, Tol);
        Assert.Equal(a.JacobianSum, b.JacobianSum, Tol);
        Assert.NotEqual(Rss(a), Rss(b));
    }

    [Fact]
    public void DerivY_BuiltInsAndFactories()
    {
        Assert.Equal(1.0, CurveTransform.Linear.DerivY!(3));
        Assert.Equal(1.0, CurveTransform.Logarithmic.DerivY!(3));
        Assert.Equal(0.5, CurveTransform.Exponential.DerivY!(2));
        Assert.True(double.IsNaN(CurveTransform.Power.DerivY!(0)));
        Assert.Equal(1.0 / (2 + 3), CurveTransform.SignedLogY(2).DerivY!(3), Tol);
        Assert.Equal(1.0 / (2 + 3), CurveTransform.SignedLogY(2).DerivY!(-3), Tol);
        Assert.Equal(1.0 / (3 + 2), CurveTransform.UnsignedLogY(2).DerivY!(3), Tol);
        Assert.True(double.IsNaN(CurveTransform.UnsignedLogY(2).DerivY!(-1)));
        Assert.Equal(1.0, CurveTransform.SignedLogX(2).DerivY!(-4));
        Assert.Equal(1.0 / (10 + 3), CurveTransform.SignedLogXY(0.5, 10).DerivY!(3), Tol);
        Assert.Equal(1.0, new CurveTransform(Math.Log, null).DerivY!(2));
    }

    private static RegressionPvalue Fit(string name) => name switch
    {
        "linear" => new RegressionPvalue(Worked),
        "logarithmic" => new RegressionPvalue(Worked, CurveFit.Logarithmic),
        "exponential" => new RegressionPvalue(Worked, CurveFit.Exponential),
        "power" => new RegressionPvalue(Worked, CurveFit.Power),
        "signed2" => new RegressionPvalue(Worked, CurveTransform.SignedLogY(2)),
        "unsigned2" => new RegressionPvalue(Worked, CurveTransform.UnsignedLogY(2)),
        "signedxy" => new RegressionPvalue(Worked, CurveTransform.SignedLogXY(1, 2)),
        _ => throw new ArgumentOutOfRangeException(nameof(name), name, null)
    };

    private static double Rss(RegressionPvalue r)
    {
        double rss = 0;
        foreach (var p in r.Residuals())
            rss += p.Residual * p.Residual;
        return rss;
    }
}

using MathNet.Numerics;

namespace LinearRegression;

// log10 of the two-tailed Student-t slope p-value, on a log scale.
// MathNet.Numerics 5.0.0 StudentT exposes CumulativeDistribution and DensityLn, not a log CDF.
// SpecialFunctions has BetaRegularized and BetaLn (the complete beta), not a log incomplete beta.
// PValue is 2 * CDF(-|t|) = I_x(df/2, 1/2) with x = df/(df + t^2), which is what StudentT.CDF computes.
// When that beta underflows to 0, the series below keeps log10(p) finite.
public partial class RegressionPvalue
{
    // B_{2k} / (2k(2k-1)) for k = 1..8. Stirling's series for ln Γ (DLMF 5.11.1).
    private static readonly double[] StirlingLnGammaCoefficients =
    [
        1.0 / 12.0,
        -1.0 / 360.0,
        1.0 / 1260.0,
        -1.0 / 1680.0,
        1.0 / 1188.0,
        -691.0 / 360360.0,
        1.0 / 156.0,
        -3617.0 / 122400.0
    ];

    /// <summary>
    ///     log10 of the two-tailed Student-t probability <c>2 * CDF(-|t|)</c> with the given degrees of freedom.
    ///     Equals <c>Math.Log10</c> of that probability when it is a normal double, and stays finite below about 1e-308.
    /// </summary>
    internal static double Log10TwoTailedStudentT(double absT, double degreesOfFreedom)
    {
        absT = Math.Abs(absT);
        if (double.IsNaN(absT) || double.IsNaN(degreesOfFreedom) || !(degreesOfFreedom > 0.0))
            return double.NaN;
        if (absT == 0.0)
            return 0.0;
        if (double.IsPositiveInfinity(absT))
            return double.NegativeInfinity;

        // I_x(a, 1/2) = x^a / (a * B(a, 1/2)) * 2F1(a, 1/2; a+1; x), x = df/(df+t^2).
        // DLMF 8.17. The hypergeometric series has positive, eventually decreasing terms for b = 1/2.
        var a = degreesOfFreedom / 2.0;
        var lnX = LnStudentTBetaArgument(degreesOfFreedom, absT);
        var x = Math.Exp(lnX);
        if (x >= 1.0)
            return 0.0;

        var sum = 1.0;
        if (x > 0.0)
        {
            var term = 1.0;
            var n = 0.0;
            for (var iter = 0; iter < 5_000_000; iter++)
            {
                var next = term * x * (n + 0.5) / (n + 1.0) * (a + n) / (a + n + 1.0);
                if (next == 0.0 || next <= sum * 1e-18)
                    break;
                term = next;
                sum += term;
                n += 1.0;
            }
        }

        var lnP = a * lnX - LnBetaHalf(a) - Math.Log(a) + Math.Log(sum);
        return lnP / Math.Log(10.0);
    }

    /// <summary>
    ///     ln(x) for x = df / (df + t^2), as <c>-log1p(t^2/df)</c>. Subtracting ln(df) from ln(df+t^2)
    ///     cancels when t^2 is only a fraction of df (the large-df tail) and loses the logarithm.
    /// </summary>
    private static double LnStudentTBetaArgument(double df, double absT)
    {
        var t2 = absT * absT;
        if (double.IsPositiveInfinity(t2))
            return Math.Log(df) - 2.0 * Math.Log(absT);

        var t2OverDf = t2 / df;
        if (double.IsPositiveInfinity(t2OverDf))
            return Math.Log(df) - 2.0 * Math.Log(absT) - Log1p(df / t2);

        return -Log1p(t2OverDf);
    }

    /// <summary>
    ///     ln B(a, 1/2) = ln Γ(a) + ln Γ(1/2) − ln Γ(a+1/2). For a ≥ 8 the two log-gammas are large and
    ///     nearly equal, so their difference is the Stirling series instead of a subtraction.
    /// </summary>
    private static double LnBetaHalf(double a)
    {
        var halfLnPi = 0.5 * Math.Log(Math.PI); // ln Γ(1/2)
        if (a < 8.0)
            return SpecialFunctions.GammaLn(a) + halfLnPi - SpecialFunctions.GammaLn(a + 0.5);

        var lnRatio = a * Log1p(-0.5 / (a + 0.5)) - 0.5 * Math.Log(a) + 0.5;
        var inv = 1.0 / a;
        var invHalf = 1.0 / (a + 0.5);
        var invSq = inv * inv;
        var invHalfSq = invHalf * invHalf;
        var pow = inv;
        var powHalf = invHalf;
        foreach (var coefficient in StirlingLnGammaCoefficients)
        {
            lnRatio += coefficient * (pow - powHalf);
            pow *= invSq;
            powHalf *= invHalfSq;
        }

        return lnRatio + halfLnPi;
    }

    /// <summary>
    ///     ln(1 + x) for x &gt; -1. <c>Math.Log(1 + x)</c> cancels when x is small; multiplying back by
    ///     x / ((1 + x) - 1) restores those bits. .NET has no Math.Log1p on net8.0.
    /// </summary>
    private static double Log1p(double x)
    {
        if (x == 0.0)
            return 0.0;

        var u = 1.0 + x;
        if (u == 1.0)
            return x;

        return Math.Log(u) * (x / (u - 1.0));
    }
}

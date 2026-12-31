namespace LinearRegression;

// Original-units Gaussian log-likelihood, AIC, AICc and BIC. RSS is the linearized residual
// sum of squares; σ² = RSS/n. k = 3 (slope, intercept, σ) plus extraParameters. See docs/MATH.md.
public partial class RegressionPvalue
{
    private const int BaseParameterCount = 3;

    /// <summary>
    ///     Maximized Gaussian log-likelihood in original y units:
    ///     ℓ = −(n/2)(ln 2π + 1 + ln(RSS/n)) + Σ ln|T′(yᵢ)|, with σ² = RSS/n.
    ///     Jacobian uses the running sum of ln|T′(y)|. Never throws.
    /// </summary>
    /// <value>
    ///     ℓ, <see cref="double.PositiveInfinity" /> on a perfect fit with a finite Jacobian, or
    ///     <see cref="double.NaN" /> when the line is undefined (n &lt; 2, no variation in x, a
    ///     non-finite stored point), RSS is NaN, or the Jacobian sum is NaN (missing
    ///     <see cref="CurveTransform.DerivY" />, a y-transform built from sums, or a point that
    ///     cannot be inverted after JSON reload).
    /// </value>
    public double LogLikelihood
    {
        get
        {
            var n = SampleSize;
            if (n < 2 || IsDataContainsNan || IsDataContainsInf)
                return double.NaN;

            var slope = Slope;
            var intercept = YIntercept;
            if (!double.IsFinite(slope) || !double.IsFinite(intercept))
                return double.NaN;

            var rss = ResidualSumOfSquares;
            if (double.IsNaN(rss) || rss < 0)
                return double.NaN;

            var jacobian = JacobianSum;
            if (double.IsNaN(jacobian))
                return double.NaN;

            if (rss == 0)
                return double.PositiveInfinity;

            var sigma2 = rss / n;
            if (!(sigma2 > 0) || !double.IsFinite(sigma2))
                return double.NaN;

            var ell = -0.5 * n * (Math.Log(2.0 * Math.PI) + 1.0 + Math.Log(sigma2)) + jacobian;
            return double.IsNaN(ell) ? double.NaN : ell;
        }
    }

    /// <summary>
    ///     Akaike information criterion, 2k − 2ℓ, with k = 3 (slope, intercept and σ).
    ///     NaN when <see cref="LogLikelihood" /> is NaN. −∞ when ℓ is +∞.
    /// </summary>
    /// <summary>
    ///     Akaike information criterion, 2k − 2ℓ, with k = 3 + <paramref name="extraParameters" />
    ///     (slope, intercept and σ, plus tuned offsets). Negative extraParameters returns NaN.
    ///     NaN when <see cref="LogLikelihood" /> is NaN. −∞ when ℓ is +∞.
    ///     C# cannot declare a property <c>Aic</c> and a method <c>Aic(int)</c> on the same type, so
    ///     the k = 3 value is <c>Aic()</c> with the default extraParameters of 0.
    /// </summary>
    public double Aic(int extraParameters = 0) => InformationCriterion(LogLikelihood, extraParameters, aicc: false, bic: false);

    /// <summary>
    ///     Corrected AIC, AIC + 2k(k+1)/(n − k − 1), with k = 3 + <paramref name="extraParameters" />.
    ///     NaN when AIC is NaN, n ≤ k + 1, or extraParameters is negative.
    /// </summary>
    public double Aicc(int extraParameters = 0) => InformationCriterion(LogLikelihood, extraParameters, aicc: true, bic: false);

    /// <summary>
    ///     Bayesian information criterion, k ln n − 2ℓ, with k = 3 + <paramref name="extraParameters" />.
    ///     NaN when ℓ is NaN or extraParameters is negative. −∞ when ℓ is +∞.
    ///     No AICc-style n ≤ k + 1 cutoff.
    /// </summary>
    public double Bic(int extraParameters = 0) => InformationCriterion(LogLikelihood, extraParameters, aicc: false, bic: true);

    internal double InformationCriterion(double ell, int extraParameters, bool aicc, bool bic)
    {
        if (extraParameters < 0 || double.IsNaN(ell))
            return double.NaN;

        var k = BaseParameterCount + extraParameters;
        var n = SampleSize;
        if (aicc && n <= k + 1)
            return double.NaN;

        if (double.IsPositiveInfinity(ell))
            return double.NegativeInfinity;

        double ic;
        if (bic)
        {
            if (!(n > 0) || !double.IsFinite(n))
                return double.NaN;
            ic = k * Math.Log(n) - 2.0 * ell;
        }
        else
        {
            ic = 2.0 * k - 2.0 * ell;
            if (aicc)
                ic += 2.0 * k * (k + 1) / (n - k - 1);
        }

        return double.IsNaN(ic) ? double.NaN : ic;
    }

    /// <summary>
    ///     Rebuild Σ ln|T′(y)| from stored linearized y′ and <see cref="CurveTransform.InverseY" />.
    ///     Used after JSON reload and after sums are rebuilt from stored points.
    /// </summary>
    internal void RebuildJacobianFromStoredPoints()
    {
        var deriv = Transform.DerivY;
        var inverse = Transform.InverseY;
        if (deriv is null || inverse is null)
        {
            SetJacobianSum(double.NaN);
            return;
        }

        double sum = 0;
        foreach (var (_, yPrime) in _dataPoints)
        {
            if (!double.IsFinite(yPrime))
            {
                SetJacobianSum(double.NaN);
                return;
            }

            var y = inverse(yPrime);
            if (!double.IsFinite(y))
            {
                SetJacobianSum(double.NaN);
                return;
            }

            var d = deriv(y);
            if (!double.IsFinite(d) || d == 0)
            {
                SetJacobianSum(double.NaN);
                return;
            }

            var term = Math.Log(Math.Abs(d));
            if (!double.IsFinite(term))
            {
                SetJacobianSum(double.NaN);
                return;
            }

            sum += term;
        }

        SetJacobianSum(sum);
    }
}

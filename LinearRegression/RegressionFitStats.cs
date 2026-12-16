namespace LinearRegression;

// Fit-quality statistics: residual standard error, RMSE and adjusted R².
// Same residual sum of squares as the slope standard error. A point fit reads DataPoints; a sums-only
// fit uses N and RSS = Syy − Cxy²/Sxx. The formulas are in docs/MATH.md.
public partial class RegressionPvalue
{
    /// <summary>
    ///     Residual standard error (also called the standard error of the estimate or regression):
    ///     s = sqrt( RSS / (n − 2) ), where RSS = sum of squared residuals and n is the number of observations
    ///     (stored points, or <see cref="Regression.N" /> for a sums-only fit).
    ///     It is the estimated standard deviation of the errors about the fitted line, in y units.
    ///     Equals Excel <c>STEYX</c>, statsmodels <c>sqrt(OLS.mse_resid)</c> and the "residual standard error"
    ///     of R's <c>summary(lm())</c>.
    /// </summary>
    /// <value>
    ///     A value &gt;= 0 (0 for a perfect fit), or <see cref="double.NaN" /> when invalid: fewer than 3 data
    ///     points, any NaN or infinite value, or no variation in x. Never throws.
    ///     With a curve fit this describes the linearized fit, in the same space as <see cref="Regression.Slope" />.
    ///     See <see cref="RootMeanSquareError" /> for the version that divides by n.
    /// </value>
    public double ResidualStandardError
    {
        get
        {
            if (!IsSlopeTestDefined())
                return double.NaN;

            var s = Math.Sqrt(ResidualSumOfSquares / (SampleSize - 2));
            return double.IsFinite(s) ? s : double.NaN;
        }
    }

    /// <summary>
    ///     Root mean square error of the fit: RMSE = sqrt( RSS / n ), where RSS = sum of squared residuals and
    ///     n is the number of observations (stored points, or <see cref="Regression.N" /> for a sums-only fit).
    ///     Unlike <see cref="ResidualStandardError" />, the denominator is n,
    ///     not n − 2 (so RMSE = s · sqrt((n − 2) / n) and RMSE is never larger than the residual standard error).
    ///     RMSE is a descriptive measure of fit; use <see cref="ResidualStandardError" /> for inference.
    /// </summary>
    /// <value>
    ///     A value &gt;= 0 (0 for a perfect fit, including 2 points), or <see cref="double.NaN" /> when the line
    ///     itself is undefined: fewer than 2 data points, any NaN or infinite value, or no variation in x.
    ///     Never throws. With a curve fit this describes the linearized fit.
    /// </value>
    public double RootMeanSquareError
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

            var rmse = Math.Sqrt(ResidualSumOfSquares / n);
            return double.IsFinite(rmse) ? rmse : double.NaN;
        }
    }

    /// <summary>
    ///     Adjusted R² for simple linear regression (one predictor, with intercept):
    ///     1 − (1 − R²) · (n − 1) / (n − 2). Equals statsmodels <c>OLS.rsquared_adj</c> and R's
    ///     <c>summary(lm())$adj.r.squared</c>.
    /// </summary>
    /// <value>
    ///     A value &lt;= 1 (it can be negative), or <see cref="double.NaN" /> when invalid: fewer than 3 data
    ///     points, any NaN or infinite value, no variation in x, or <see cref="Regression.RSquared" /> is NaN
    ///     (for example all y equal). Never throws. With a curve fit this describes the linearized fit.
    /// </value>
    public double AdjustedRSquared
    {
        get
        {
            if (!IsSlopeTestDefined())
                return double.NaN;

            var r2 = RSquared;
            if (double.IsNaN(r2))
                return double.NaN;

            var n = SampleSize;
            var adjusted = 1.0 - (1.0 - r2) * (n - 1) / (n - 2);
            return double.IsFinite(adjusted) ? adjusted : double.NaN;
        }
    }
}

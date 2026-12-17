namespace LinearRegression;

// Curve-fit constructors and back-transformed intervals for RegressionPvalue. See RegressionCurve.cs and
// docs/MATH.md, "Curve fits".
public partial class RegressionPvalue
{
    /// <summary>
    ///     Initialize an empty instance that fits <paramref name="curve" />. Like <see cref="RegressionPvalue()" />,
    ///     it has no stored points, so the tests are NaN until points are added. <see cref="Add(double, double)" />
    ///     takes raw x, y, applies the transform, and updates both the running sums and <see cref="DataPoints" />.
    /// </summary>
    /// <param name="curve">Linear, Exponential, Power or Logarithmic.</param>
    /// <param name="outOfDomain">What later <see cref="Add(double, double)" /> calls do with a point outside
    ///     the transform's domain. The default keeps the point and lets it poison the fit.</param>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="curve" /> is <see cref="CurveFit.Custom" />
    ///     or undefined.</exception>
    public RegressionPvalue(CurveFit curve, OutOfDomainPoints outOfDomain = OutOfDomainPoints.Include)
        : this(CurveTransform.For(curve), outOfDomain)
    {
    }

    /// <summary>
    ///     Initialize an empty instance that applies <paramref name="transform" />. See
    ///     <see cref="RegressionPvalue(CurveFit, OutOfDomainPoints)" />.
    /// </summary>
    /// <param name="transform">The transforms to apply (built-in or custom).</param>
    /// <param name="outOfDomain">What later <see cref="Add(double, double)" /> calls do with a non-finite
    ///     transformed point. The default keeps it.</param>
    public RegressionPvalue(CurveTransform transform, OutOfDomainPoints outOfDomain = OutOfDomainPoints.Include)
        : base(transform)
    {
        SetOutOfDomain(outOfDomain);
    }

    /// <summary>
    ///     Initialize an instance that fits <paramref name="curve" /> to the raw (x, y) points.
    ///     <see cref="DataPoints" /> holds the <b>transformed</b> points (for example (x, ln y) for an exponential
    ///     fit), so the residuals, p-values, standard errors and intervals all describe the same linearized fit.
    /// </summary>
    /// <param name="dataPoints">Raw (x, y) pairs, in original units.</param>
    /// <param name="curve">Linear, Exponential, Power or Logarithmic. Linear gives the same results as
    ///     <see cref="RegressionPvalue(List{ValueTuple{double, double}}, OutOfDomainPoints)" />.</param>
    /// <remarks>A point outside the transform's domain (ln of a value ≤ 0) becomes NaN, so the tests return NaN,
    ///     the same as NaN in the data, unless <paramref name="outOfDomain"/> is
    ///     <see cref="OutOfDomainPoints.Drop"/>, which omits that point and counts it in
    ///     <see cref="ExcludedPointCount"/>.</remarks>
    /// <param name="outOfDomain">What to do with a point outside the transform's domain. The default keeps it.</param>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="curve" /> is <see cref="CurveFit.Custom" />
    ///     or undefined.</exception>
    /// <exception cref="ArgumentNullException"><paramref name="dataPoints"/> is null.</exception>
    public RegressionPvalue(List<(double x, double y)> dataPoints, CurveFit curve,
        OutOfDomainPoints outOfDomain = OutOfDomainPoints.Include)
        : this(dataPoints, CurveTransform.For(curve), outOfDomain)
    {
    }

    /// <summary>
    ///     Initialize an instance that applies <paramref name="transform" /> to each raw (x, y) point. See
    ///     <see cref="RegressionPvalue(List{ValueTuple{double, double}}, CurveFit, OutOfDomainPoints)" />.
    /// </summary>
    /// <param name="dataPoints">Raw (x, y) pairs, in original units.</param>
    /// <param name="transform">The transforms to apply (built-in or custom).</param>
    /// <param name="outOfDomain">What to do with a point outside the transform's domain. The default keeps it.</param>
    /// <exception cref="ArgumentNullException"><paramref name="dataPoints"/> is null.</exception>
    public RegressionPvalue(List<(double x, double y)> dataPoints, CurveTransform transform,
        OutOfDomainPoints outOfDomain = OutOfDomainPoints.Include) : base(transform)
    {
        ArgumentNullException.ThrowIfNull(dataPoints);
        SetOutOfDomain(outOfDomain);
        foreach (var (x, y) in dataPoints) Add(x, y); // Add applies the transform and stores the linearized point
    }

    /// <summary>
    ///     Initialize an instance with ids that fits <paramref name="curve" /> to the raw (x, y) points. See
    ///     <see cref="RegressionPvalue(List{ValueTuple{double, double}}, CurveFit, OutOfDomainPoints)" />.
    /// </summary>
    /// <param name="dataPoints">(id, x, y) triples, x and y in original units. Ids need not be unique.</param>
    /// <param name="curve">Linear, Exponential, Power or Logarithmic.</param>
    /// <param name="outOfDomain">What to do with a point outside the transform's domain. The default keeps it.
    ///     A dropped point's id is omitted with it, so <see cref="IdPoints"/> stays aligned with
    ///     <see cref="DataPoints"/>.</param>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="curve" /> is <see cref="CurveFit.Custom" />
    ///     or undefined.</exception>
    /// <exception cref="ArgumentNullException"><paramref name="dataPoints"/> is null.</exception>
    public RegressionPvalue(List<(string id, double x, double y)> dataPoints, CurveFit curve,
        OutOfDomainPoints outOfDomain = OutOfDomainPoints.Include)
        : this(dataPoints, CurveTransform.For(curve), outOfDomain)
    {
    }

    /// <summary>
    ///     Initialize an instance with ids that applies <paramref name="transform" /> to each raw (x, y) point.
    ///     See <see cref="RegressionPvalue(List{ValueTuple{double, double}}, CurveFit, OutOfDomainPoints)" />.
    /// </summary>
    /// <param name="dataPoints">(id, x, y) triples, x and y in original units. Ids need not be unique.</param>
    /// <param name="transform">The transforms to apply (built-in or custom).</param>
    /// <param name="outOfDomain">What to do with a point outside the transform's domain. The default keeps it.</param>
    /// <exception cref="ArgumentNullException"><paramref name="dataPoints"/> is null.</exception>
    public RegressionPvalue(List<(string id, double x, double y)> dataPoints, CurveTransform transform,
        OutOfDomainPoints outOfDomain = OutOfDomainPoints.Include)
        : base(transform)
    {
        ArgumentNullException.ThrowIfNull(dataPoints);
        SetOutOfDomain(outOfDomain);
        foreach (var (id, x, y) in dataPoints)
            AddWithId(id, x, y);
    }

    /// <summary>
    ///     <see cref="MeanResponseInterval" /> converted back to original units: the band around the fitted
    ///     curve at raw <paramref name="x" />. Computed on the linearized fit at f(x), then each of Fit, Lower and
    ///     Upper is passed through the inverse y transform.
    /// </summary>
    /// <param name="x">Raw x, in original units.</param>
    /// <param name="confidenceLevel">Confidence level, strictly between 0 and 1 (default 0.95).</param>
    /// <returns>
    ///     (Fit, Lower, Upper) in original units; Fit equals <see cref="Regression.PredictY" />. All NaN in the
    ///     same cases as <see cref="MeanResponseInterval" />, when x is outside the transform's domain, or when
    ///     a custom y transform has no inverse. Never throws.
    /// </returns>
    /// <remarks>
    ///     Valid because the inverse transform is monotone: the probability that the linearized band covers the
    ///     true line carries over unchanged. For the exponential and power fits the band is for the median of y
    ///     at x (e^ of the mean of ln y), not the mean, and it is not symmetric around Fit. For a decreasing
    ///     custom inverse, Lower and Upper are swapped so Lower ≤ Upper.
    /// </remarks>
    public (double Fit, double Lower, double Upper) CurveMeanResponseInterval(double x, double confidenceLevel = 0.95) =>
        BackTransform(MeanResponseInterval(Transform.X(x), confidenceLevel));

    /// <summary>
    ///     <see cref="PredictionInterval" /> converted back to original units: the interval for a single new y at
    ///     raw <paramref name="x" />. See <see cref="CurveMeanResponseInterval" /> for how it is computed.
    /// </summary>
    /// <param name="x">Raw x, in original units.</param>
    /// <param name="confidenceLevel">Confidence level, strictly between 0 and 1 (default 0.95).</param>
    /// <returns>
    ///     (Fit, Lower, Upper) in original units. All NaN in the same cases as
    ///     <see cref="CurveMeanResponseInterval" />. Never throws.
    /// </returns>
    /// <remarks>
    ///     A prediction interval back-transforms exactly under a monotone inverse: the chance that a new ln y
    ///     falls in the linearized interval equals the chance that the new y falls in the back-transformed one.
    /// </remarks>
    public (double Fit, double Lower, double Upper) CurvePredictionInterval(double x, double confidenceLevel = 0.95) =>
        BackTransform(PredictionInterval(Transform.X(x), confidenceLevel));

    /// <summary>
    ///     Prediction standard error at a raw x, in original y units.
    ///     <see cref="CurveFit.Linear" /> returns <see cref="PredictionStandardError" /> unchanged.
    ///     Exponential and power scale the linearized SE by the fitted y (the derivative of exp).
    ///     Logarithmic uses the linearized SE directly, evaluated at ln x. A custom inverse is scaled
    ///     by a numerical derivative at the fitted transformed y, or returned unchanged when that inverse
    ///     is the identity. NaN when the linearized SE is NaN, the inverse is missing, or the derivative
    ///     is not finite.
    /// </summary>
    internal double PredictionStandardErrorInOriginalUnits(double rawX)
    {
        if (Transform.IsIdentity)
            return PredictionStandardError(rawX);

        var xPrime = Transform.X(rawX);
        var se = PredictionStandardError(xPrime);
        if (!double.IsFinite(se))
            return double.NaN;
        if (se == 0.0)
            return 0.0;

        switch (Curve)
        {
            case CurveFit.Logarithmic:
                return se;
            case CurveFit.Exponential:
            case CurveFit.Power:
                var yHat = PredictY(rawX);
                return double.IsFinite(yHat) ? Math.Abs(yHat) * se : double.NaN;
            default:
                return ScaleByInverseDerivative(se, xPrime);
        }
    }

    private double ScaleByInverseDerivative(double se, double xPrime)
    {
        var inverse = Transform.InverseY;
        if (inverse is null)
            return double.NaN;

        var (yPrime, _, _) = MeanResponseInterval(xPrime);
        if (!double.IsFinite(yPrime))
            return double.NaN;

        var h = Math.Max(1e-8, Math.Abs(yPrime) * 1e-6);
        var plus = inverse(yPrime + h);
        var minus = inverse(yPrime - h);
        if (plus == yPrime + h && minus == yPrime - h)
            return se;
        if (!double.IsFinite(plus) || !double.IsFinite(minus))
            return double.NaN;

        var deriv = (plus - minus) / (2.0 * h);
        return double.IsFinite(deriv) ? Math.Abs(deriv) * se : double.NaN;
    }

    private (double Fit, double Lower, double Upper) BackTransform((double Fit, double Lower, double Upper) linear)
    {
        var inverse = Transform.InverseY;
        if (inverse is null || double.IsNaN(linear.Fit))
            return (double.NaN, double.NaN, double.NaN);

        var fit = inverse(linear.Fit);
        var a = inverse(linear.Lower);
        var b = inverse(linear.Upper);
        if (!double.IsFinite(fit) || !double.IsFinite(a) || !double.IsFinite(b))
            return (double.NaN, double.NaN, double.NaN);

        return (fit, Math.Min(a, b), Math.Max(a, b));
    }
}

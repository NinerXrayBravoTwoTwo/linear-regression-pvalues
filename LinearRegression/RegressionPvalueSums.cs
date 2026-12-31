namespace LinearRegression;

// Build a RegressionPvalue from summary statistics. The points are not stored.
// Raw sums use the textbook centred formulas (the precision those sums still have).
// Centred moments keep the Welford-quality fit when x or y are far from zero.
// RSS = Syy - Cxy^2/Sxx, and every count is N. See FromSums for the min/max rule.
public partial class RegressionPvalue
{
    /// <summary>
    ///     Build a regression from the raw sums, with no stored points.
    ///     <paramref name="sumX" />, <paramref name="sumY" />, <paramref name="sumXX" />,
    ///     <paramref name="sumYY" /> and <paramref name="sumXY" /> are the registers
    ///     <see cref="Regression.Sx" />, <see cref="Regression.Sy" />, <see cref="Regression.Sx2" />,
    ///     <see cref="Regression.Sy2" /> and <see cref="Regression.Sxy" />.
    /// </summary>
    /// <param name="n">Number of observations. Finite and ≥ 0. The same type as <see cref="Regression.N" />;
    ///     it does not have to be an integer. Degrees of freedom are n − 2.</param>
    /// <param name="sumX">Σx.</param>
    /// <param name="sumY">Σy.</param>
    /// <param name="sumXX">Σx².</param>
    /// <param name="sumYY">Σy².</param>
    /// <param name="sumXY">Σxy.</param>
    /// <param name="curve">
    ///     Curve whose linearized coordinates these sums already describe.
    ///     <see cref="CurveFit.Linear" /> by default. The sums are not transformed again: for an exponential
    ///     fit pass Σx, Σ ln y, and so on, the same coordinates <see cref="DataPoints" /> would hold.
    /// </param>
    /// <param name="minX">Smallest x, or null to omit the x range. Must be paired with <paramref name="maxX" />.</param>
    /// <param name="maxX">Largest x, or null. Must be paired with <paramref name="minX" />.</param>
    /// <param name="minY">Smallest y, or null to omit the y range. Must be paired with <paramref name="maxY" />.</param>
    /// <param name="maxY">Largest y, or null. Must be paired with <paramref name="minY" />.</param>
    /// <returns>A sums-only <see cref="RegressionPvalue" />. <see cref="DataPoints" /> and <see cref="IdPoints" /> are empty.</returns>
    /// <remarks>
    ///     <para>
    ///     Slope, intercept, correlation, R², slope and intercept standard errors, <see cref="PValue" />,
    ///     <see cref="Log10PValue" />, confidence intervals, mean-response and prediction intervals,
    ///     <see cref="ResidualStandardError" />, <see cref="RootMeanSquareError" /> and <see cref="AdjustedRSquared" />
    ///     use <paramref name="n" /> and a residual sum of squares computed from the sums,
    ///     RSS = Syy − Cxy²/Sxx. They match a point fit of the same sums within the precision those sums still hold.
    ///     Raw Σx² − (Σx)²/n cancels when x is far from zero (the same fallback as assigning <see cref="Regression.Sx2" />).
    ///     Pass the centred moments to
    ///     <see cref="FromCenteredSums(double, double, double, double, double, double, CurveFit, System.Nullable{System.Double}, System.Nullable{System.Double}, System.Nullable{System.Double}, System.Nullable{System.Double})" />
    ///     when that precision matters.
    ///     </para>
    ///     <para>
    ///     <b>Min and max, when omitted.</b> Constant x is <see cref="Regression.MinX" /> == <see cref="Regression.MaxX" />
    ///     and constant y is <see cref="Regression.MinY" /> == <see cref="Regression.MaxY" />. The sums do not contain
    ///     the range, so each omitted axis is filled as follows. When its centred sum of squares is finite and not
    ///     strictly positive (Sxx ≤ 0 or Syy ≤ 0), the axis is constant: min and max are both set to the mean.
    ///     The slope is then NaN and <see cref="IsSlopeTestDefined" /> is false for constant x, and <see cref="PValue" />
    ///     is NaN for constant y. Otherwise min and max are NaN. NaN is not equal to NaN, so the constant shortcut
    ///     does not run, and a tiny positive centred sum counts as variation. The slope test is then defined when
    ///     n ≥ 3, the values are finite, and Sxx &gt; 0. Repeated values such as x = 0.1 can leave a raw Sxx around
    ///     1e-18. A point fit sees min == max and reports the slope test undefined; this method, with the range
    ///     omitted, reports it defined. Pass equal <paramref name="minX" /> and <paramref name="maxX" /> (and the
    ///     y pair) to force that undefined result.
    ///     </para>
    ///     <para>
    ///     A supplied range is stored as given. min &gt; max, with both ends finite, throws. A non-positive Sxx
    ///     still leaves the slope test undefined: a range with min ≠ max cannot put back variation the sums lost.
    ///     Raw sums of data far from zero often round Sxx to 0 or below, and the slope test is then undefined.
    ///     That is the sums' own information. <see cref="FromCenteredSums(double, double, double, double, double, double, CurveFit, System.Nullable{System.Double}, System.Nullable{System.Double}, System.Nullable{System.Double}, System.Nullable{System.Double})" />
    ///     with a positive Sxx is the path that keeps it.
    ///     </para>
    ///     <para>
    ///     Non-finite sums, and non-finite supplied endpoints, do not throw. They set the same NaN or infinity
    ///     flags as a non-finite point, and the tests return NaN. Inconsistent sums are not rejected up front.
    ///     <see cref="Regression.Slope" /> is the usual quotient. A negative RSS larger than about 1e-8 of the
    ///     terms being subtracted is NaN (real points cannot produce it), so the residual-based statistics are NaN.
    ///     A smaller negative RSS is rounding and becomes 0.
    ///     </para>
    ///     <para>
    ///     <see cref="Residuals" /> and <see cref="CurveResiduals" /> are empty. <see cref="DataPointsCount" /> is 0.
    ///     There is no per-point leverage, studentized residual or Cook's distance.
    ///     <see cref="Add(double, double)" /> and <see cref="Dec(double, double)" /> throw
    ///     <see cref="InvalidOperationException" />. <see cref="ToJson" /> still writes schema version
    ///     <see cref="CurrentSchemaVersion" /> with an empty <c>points</c> array, so <see cref="FromJson" /> does
    ///     not restore this fit. Keep the sums, or serialize a point-based instance when the points are required.
    ///     </para>
    ///     <para>
    ///     Assigning <see cref="Regression.Sx" /> or the other raw sums afterwards turns streaming off, as on any
    ///     other instance. With a raw-sum fit, streaming is already off.
    ///     </para>
    /// </remarks>
    /// <exception cref="ArgumentOutOfRangeException">
    ///     <paramref name="n" /> is NaN, infinite, or negative, or <paramref name="curve" /> is
    ///     <see cref="CurveFit.Custom" /> or not a defined value (use the <see cref="CurveTransform" /> overload).
    /// </exception>
    /// <exception cref="ArgumentException">
    ///     Only one end of an axis was supplied, or a finite min is greater than the matching finite max.
    /// </exception>
    public static RegressionPvalue FromSums(
        double n,
        double sumX,
        double sumY,
        double sumXX,
        double sumYY,
        double sumXY,
        CurveFit curve = CurveFit.Linear,
        double? minX = null,
        double? maxX = null,
        double? minY = null,
        double? maxY = null)
    {
        // Count and range first, so a bad n is not hidden by CurveFit.Custom.
        RequireCount(n);
        RequirePair(minX, maxX, nameof(minX), nameof(maxX));
        RequirePair(minY, maxY, nameof(minY), nameof(maxY));
        return FromSums(n, sumX, sumY, sumXX, sumYY, sumXY, CurveTransform.For(curve), minX, maxX, minY, maxY);
    }

    /// <summary>
    ///     <see cref="FromSums(double, double, double, double, double, double, CurveFit, System.Nullable{System.Double}, System.Nullable{System.Double}, System.Nullable{System.Double}, System.Nullable{System.Double})" />
    ///     for a transform you already have, including a custom one.
    ///     The sums are of the already transformed coordinates. <paramref name="transform" /> is installed for
    ///     <see cref="Regression.PredictY" />, <see cref="Regression.PredictX" />, <see cref="Regression.CurveB" />
    ///     and the curve intervals; it is not applied to the sums.
    /// </summary>
    /// <param name="n">Number of observations. Finite and ≥ 0.</param>
    /// <param name="sumX">Σx′ of the linearized x.</param>
    /// <param name="sumY">Σy′ of the linearized y.</param>
    /// <param name="sumXX">Σx′².</param>
    /// <param name="sumYY">Σy′².</param>
    /// <param name="sumXY">Σx′y′.</param>
    /// <param name="transform">The curve. Not applied to the sums.</param>
    /// <param name="minX">Smallest linearized x, or null. Paired with <paramref name="maxX" />.</param>
    /// <param name="maxX">Largest linearized x, or null. Paired with <paramref name="minX" />.</param>
    /// <param name="minY">Smallest linearized y, or null. Paired with <paramref name="maxY" />.</param>
    /// <param name="maxY">Largest linearized y, or null. Paired with <paramref name="minY" />.</param>
    /// <returns>A sums-only fit. See the <see cref="CurveFit" /> overload for the range rule and for what is empty.</returns>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="n" /> is NaN, infinite, or negative.</exception>
    /// <exception cref="ArgumentNullException"><paramref name="transform" /> is null.</exception>
    /// <exception cref="ArgumentException">
    ///     Only one end of an axis was supplied, or a finite min is greater than the matching finite max.
    /// </exception>
    public static RegressionPvalue FromSums(
        double n,
        double sumX,
        double sumY,
        double sumXX,
        double sumYY,
        double sumXY,
        CurveTransform transform,
        double? minX = null,
        double? maxX = null,
        double? minY = null,
        double? maxY = null)
    {
        var result = CreateShell(n, transform, minX, maxX, minY, maxY);
        result.LoadRawSums(n, sumX, sumY, sumXX, sumYY, sumXY);
        result.SetJacobianForSumsOnly();
        result.FinishSumsOnly(minX, maxX, minY, maxY, sumX, sumY, sumXX, sumYY, sumXY);
        return result;
    }

    /// <summary>
    ///     Build a regression from the centred moments, with no stored points.
    ///     Use this when x or y are far from zero: <paramref name="sumSquaresX" /> is Sxx = Σ(x − mean x)²,
    ///     <paramref name="sumSquaresY" /> is Syy, and <paramref name="sumProducts" /> is Cxy = Σ(x − mean x)(y − mean y).
    ///     Those are the moments Welford accumulates. They are not Σx², Σy² and Σxy.
    /// </summary>
    /// <param name="n">Number of observations. Finite and ≥ 0. Degrees of freedom are n − 2.</param>
    /// <param name="meanX">Mean of x. This becomes the centre used by the intercept and the intervals.</param>
    /// <param name="meanY">Mean of y.</param>
    /// <param name="sumSquaresX">Sxx = Σ(x − mean x)². A positive value is what makes the slope test defined.</param>
    /// <param name="sumSquaresY">Syy = Σ(y − mean y)².</param>
    /// <param name="sumProducts">Cxy = Σ(x − mean x)(y − mean y).</param>
    /// <param name="curve">Curve these moments already describe. They are not transformed again.</param>
    /// <param name="minX">Smallest x, or null. Paired with <paramref name="maxX" />. Same rule as <see cref="FromSums(double, double, double, double, double, double, CurveFit, System.Nullable{System.Double}, System.Nullable{System.Double}, System.Nullable{System.Double}, System.Nullable{System.Double})" />.</param>
    /// <param name="maxX">Largest x, or null.</param>
    /// <param name="minY">Smallest y, or null.</param>
    /// <param name="maxY">Largest y, or null.</param>
    /// <returns>A sums-only fit. <see cref="DataPoints" /> is empty. The slope, standard errors, p-values and intervals match these moments.</returns>
    /// <remarks>
    ///     <para>
    ///     The public raw sums are the double reconstruction n·mean, Sxx + n·mean² and Cxy + n·meanX·meanY.
    ///     When the mean is large that reconstruction drops Sxx, so <see cref="Regression.Sx2" /> can disagree
    ///     with a point fit's Σx² while <see cref="Regression.Slope" /> and <see cref="Regression.VarianceX" />
    ///     still match. <see cref="Regression.MeanX" /> is Sx/n from that reconstruction and can differ by a
    ///     rounding unit from <paramref name="meanX" />. The intercept and the intervals use <paramref name="meanX" />
    ///     and <paramref name="meanY" />.
    ///     </para>
    ///     <para>
    ///     The omitted-range rule, the NaN results for non-finite moments, the empty residuals, and
    ///     <see cref="ToJson" /> are the same as for
    ///     <see cref="FromSums(double, double, double, double, double, double, CurveFit, System.Nullable{System.Double}, System.Nullable{System.Double}, System.Nullable{System.Double}, System.Nullable{System.Double})" />.
    ///     Assigning a raw sum afterwards disables these centred moments and falls back to the textbook formulas.
    ///     </para>
    /// </remarks>
    /// <exception cref="ArgumentOutOfRangeException">
    ///     <paramref name="n" /> is NaN, infinite, or negative, or <paramref name="curve" /> is
    ///     <see cref="CurveFit.Custom" /> or not a defined value.
    /// </exception>
    /// <exception cref="ArgumentException">
    ///     Only one end of an axis was supplied, or a finite min is greater than the matching finite max.
    /// </exception>
    public static RegressionPvalue FromCenteredSums(
        double n,
        double meanX,
        double meanY,
        double sumSquaresX,
        double sumSquaresY,
        double sumProducts,
        CurveFit curve = CurveFit.Linear,
        double? minX = null,
        double? maxX = null,
        double? minY = null,
        double? maxY = null)
    {
        RequireCount(n);
        RequirePair(minX, maxX, nameof(minX), nameof(maxX));
        RequirePair(minY, maxY, nameof(minY), nameof(maxY));
        return FromCenteredSums(n, meanX, meanY, sumSquaresX, sumSquaresY, sumProducts, CurveTransform.For(curve), minX, maxX, minY, maxY);
    }

    /// <summary>
    ///     <see cref="FromCenteredSums(double, double, double, double, double, double, CurveFit, System.Nullable{System.Double}, System.Nullable{System.Double}, System.Nullable{System.Double}, System.Nullable{System.Double})" />
    ///     for a transform you already have. The moments are of the already transformed coordinates.
    /// </summary>
    /// <param name="n">Number of observations. Finite and ≥ 0.</param>
    /// <param name="meanX">Mean of the linearized x.</param>
    /// <param name="meanY">Mean of the linearized y.</param>
    /// <param name="sumSquaresX">Sxx of the linearized x.</param>
    /// <param name="sumSquaresY">Syy of the linearized y.</param>
    /// <param name="sumProducts">Cxy of the linearized coordinates.</param>
    /// <param name="transform">The curve. Not applied to the moments.</param>
    /// <param name="minX">Smallest linearized x, or null. Paired with <paramref name="maxX" />.</param>
    /// <param name="maxX">Largest linearized x, or null.</param>
    /// <param name="minY">Smallest linearized y, or null.</param>
    /// <param name="maxY">Largest linearized y, or null.</param>
    /// <returns>A sums-only fit.</returns>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="n" /> is NaN, infinite, or negative.</exception>
    /// <exception cref="ArgumentNullException"><paramref name="transform" /> is null.</exception>
    /// <exception cref="ArgumentException">
    ///     Only one end of an axis was supplied, or a finite min is greater than the matching finite max.
    /// </exception>
    public static RegressionPvalue FromCenteredSums(
        double n,
        double meanX,
        double meanY,
        double sumSquaresX,
        double sumSquaresY,
        double sumProducts,
        CurveTransform transform,
        double? minX = null,
        double? maxX = null,
        double? minY = null,
        double? maxY = null)
    {
        var result = CreateShell(n, transform, minX, maxX, minY, maxY);
        result.LoadCenteredSums(n, meanX, meanY, sumSquaresX, sumSquaresY, sumProducts);
        result.SetJacobianForSumsOnly();
        result.FinishSumsOnly(minX, maxX, minY, maxY, meanX, meanY, sumSquaresX, sumSquaresY, sumProducts);
        return result;
    }

    private static RegressionPvalue CreateShell(
        double n, CurveTransform transform, double? minX, double? maxX, double? minY, double? maxY)
    {
        RequireCount(n);
        RequirePair(minX, maxX, nameof(minX), nameof(maxX));
        RequirePair(minY, maxY, nameof(minY), nameof(maxY));
        ArgumentNullException.ThrowIfNull(transform);
        return new RegressionPvalue(transform);
    }

    private void FinishSumsOnly(
        double? minX, double? maxX, double? minY, double? maxY, params double[] watched)
    {
        _sumsOnly = true;
        ApplyAxis(xAxis: true, minX, maxX);
        ApplyAxis(xAxis: false, minY, maxY);
        AbsorbNonFinite(watched);
        if (minX.HasValue) AbsorbNonFinite(minX.Value, maxX!.Value);
        if (minY.HasValue) AbsorbNonFinite(minY.Value, maxY!.Value);
    }

    private void ApplyAxis(bool xAxis, double? min, double? max)
    {
        if (min.HasValue)
        {
            if (xAxis) { MinX = min.Value; MaxX = max!.Value; }
            else { MinY = min.Value; MaxY = max!.Value; }
            return;
        }

        // n = 0 keeps the empty sentinels (Min = MaxValue, Max = MinValue), same as new Regression().
        if (!(N > 0))
            return;

        var ss = xAxis ? CenteredSumSquaresX : CenteredSumSquaresY;
        if (double.IsFinite(ss) && !(ss > 0))
        {
            var mean = xAxis ? CenterX : CenterY;
            if (xAxis) { MinX = mean; MaxX = mean; }
            else { MinY = mean; MaxY = mean; }
            return;
        }

        if (xAxis) { MinX = double.NaN; MaxX = double.NaN; }
        else { MinY = double.NaN; MaxY = double.NaN; }
    }

    private void AbsorbNonFinite(params double[] values)
    {
        foreach (var v in values)
        {
            if (double.IsNaN(v))
                IsDataContainsNan = true;
            else if (double.IsInfinity(v))
                IsDataContainsInf = true;
        }
    }

    private static void RequireCount(double n)
    {
        if (!double.IsFinite(n) || n < 0)
            throw new ArgumentOutOfRangeException(nameof(n), n, "n must be finite and greater than or equal to 0.");
    }

    private static void RequirePair(double? min, double? max, string minName, string maxName)
    {
        if (min.HasValue != max.HasValue)
            throw new ArgumentException($"{minName} and {maxName} must both be supplied, or both omitted.");
        if (min.HasValue && max.HasValue
            && double.IsFinite(min.Value) && double.IsFinite(max.Value)
            && min.Value > max.Value)
            throw new ArgumentException($"{minName} ({min.Value}) must be less than or equal to {maxName} ({max.Value}).");
    }
}

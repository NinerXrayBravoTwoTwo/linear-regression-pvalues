using System.Text.Json;
using System.Text.Json.Serialization;

namespace LinearRegression;

/// <summary>
///     A closed interval (lower, upper), used for slope, intercept and mean-response confidence
///     intervals in <see cref="StackedRegressionResult" />. Either bound may be
///     <see cref="double.NaN" /> when the interval is undefined.
/// </summary>
/// <param name="Lower">The lower bound.</param>
/// <param name="Upper">The upper bound.</param>
public readonly record struct StackedInterval(
    [property: JsonPropertyOrder(0)] double Lower,
    [property: JsonPropertyOrder(1)] double Upper);

/// <summary>
///     One point on a fitted line, evaluated at a shared-grid x. <see cref="InRange" /> is true
///     when <see cref="X" /> lies inside that level's data range [<c>XMin</c>, <c>XMax</c>];
///     false means the point is an extrapolation (or the range is undefined) and a renderer may
///     fade or clip it.
/// </summary>
/// <param name="X">The shared-grid x (the same value as the parent result's <c>XGrid</c> at this index).</param>
/// <param name="YHat">The fitted ŷ = intercept + slope · x. NaN when the slope or intercept is undefined,
///     or when <paramref name="X" /> is not finite.</param>
/// <param name="MeanLower">Lower bound of the mean-response interval at x (see
///     <see cref="RegressionPvalue.MeanResponseInterval" />).</param>
/// <param name="MeanUpper">Upper bound of the mean-response interval at x.</param>
/// <param name="InRange">True when x is inside this level's observed x-range.</param>
public readonly record struct StackedLinePoint(
    [property: JsonPropertyOrder(0)] double X,
    [property: JsonPropertyOrder(1)] double YHat,
    [property: JsonPropertyOrder(2)] double MeanLower,
    [property: JsonPropertyOrder(3)] double MeanUpper,
    [property: JsonPropertyOrder(4)] bool InRange)
{
    /// <summary>
    ///     Lower bound of the <b>prediction</b> interval for a single new observation at <see cref="X" />
    ///     (<see cref="RegressionPvalue.PredictionInterval" /> at the result's confidence level). Wider than
    ///     <see cref="MeanLower" />. NaN when the fit or the confidence level is invalid.
    /// </summary>
    [JsonPropertyOrder(5)]
    public double PredictionLower { get; init; } = double.NaN;

    /// <summary>Upper bound of the prediction interval at <see cref="X" />. See <see cref="PredictionLower" />.</summary>
    [JsonPropertyOrder(6)]
    public double PredictionUpper { get; init; } = double.NaN;
}

/// <summary>
///     The fitted line and inference for one Z level in a <see cref="StackedRegressionResult" />.
///     Numeric fields follow the same NaN-never-throw rules as <see cref="RegressionPvalue" />.
/// </summary>
/// <param name="Z">The stacking-axis coordinate of this level.</param>
/// <param name="Label">The optional label supplied at fit time; may be null.</param>
/// <param name="N">The number of points, as <see cref="Regression.N" />.</param>
/// <param name="Slope">The fitted slope (same as <see cref="Regression.Slope" />).</param>
/// <param name="Intercept">The fitted y-intercept (same as <see cref="Regression.YIntercept" />).</param>
/// <param name="SlopeStandardError">Same as <see cref="RegressionPvalue.SlopeStandardError" />.</param>
/// <param name="InterceptStandardError">Same as <see cref="RegressionPvalue.InterceptStandardError" />.</param>
/// <param name="SlopePValue">Same as <see cref="RegressionPvalue.PValue" />.</param>
/// <param name="InterceptPValue">Same as <see cref="RegressionPvalue.InterceptPValue" />.</param>
/// <param name="RSquared">Same as <see cref="Regression.RSquared" />.</param>
/// <param name="SlopeCI">Slope confidence interval at the result's confidence level.</param>
/// <param name="InterceptCI">Intercept confidence interval at the result's confidence level.</param>
/// <param name="XMin">The smallest finite x in this level's data, or NaN if there is none.</param>
/// <param name="XMax">The largest finite x in this level's data, or NaN if there is none.</param>
/// <param name="Line">Fitted points on the shared x-grid, in grid order, one entry per grid x.</param>
public readonly record struct StackedLevelFit(
    [property: JsonPropertyOrder(0)] double Z,
    [property: JsonPropertyOrder(1)] string? Label,
    [property: JsonPropertyOrder(2)] double N,
    [property: JsonPropertyOrder(3)] double Slope,
    [property: JsonPropertyOrder(4)] double Intercept,
    [property: JsonPropertyOrder(5)] double SlopeStandardError,
    [property: JsonPropertyOrder(6)] double InterceptStandardError,
    [property: JsonPropertyOrder(7)] double SlopePValue,
    [property: JsonPropertyOrder(8)] double InterceptPValue,
    [property: JsonPropertyOrder(9)] double RSquared,
    [property: JsonPropertyOrder(10)] StackedInterval SlopeCI,
    [property: JsonPropertyOrder(11)] StackedInterval InterceptCI,
    [property: JsonPropertyOrder(12)] double XMin,
    [property: JsonPropertyOrder(13)] double XMax,
    [property: JsonPropertyOrder(14)] IReadOnlyList<StackedLinePoint> Line)
{
    /// <summary>
    ///     This level's input points, in input order, each with its id (null when the level was constructed
    ///     without ids, or the id was null or empty), x, y, fitted ŷ and residual y − ŷ from
    ///     <see cref="RegressionPvalue.Residuals" />. Ŷ and Residual are NaN when the fit is invalid.
    /// </summary>
    [JsonPropertyOrder(15)]
    public IReadOnlyList<StackedObservedPoint> Points
    {
        get => _points ?? Array.Empty<StackedObservedPoint>();
        init => _points = value;
    }

    private readonly IReadOnlyList<StackedObservedPoint>? _points;

    /// <summary>
    ///     Residual standard error of this level's fit, sqrt(RSS / (n − 2)); same as
    ///     <see cref="RegressionPvalue.ResidualStandardError" />. NaN when the fit is invalid
    ///     (fewer than 3 points, non-finite data, or no variation in x).
    /// </summary>
    [JsonPropertyOrder(16)]
    public double ResidualStandardError { get; init; } = double.NaN;

    /// <summary>
    ///     Root mean square error of this level's fit, sqrt(RSS / n) (denominator n, not n − 2); same as
    ///     <see cref="RegressionPvalue.RootMeanSquareError" />. NaN when the line is undefined
    ///     (fewer than 2 points, non-finite data, or no variation in x).
    /// </summary>
    [JsonPropertyOrder(17)]
    public double RootMeanSquareError { get; init; } = double.NaN;

    /// <summary>
    ///     Adjusted R² of this level's fit, 1 − (1 − R²)(n − 1)/(n − 2); same as
    ///     <see cref="RegressionPvalue.AdjustedRSquared" />. NaN when the fit is invalid or
    ///     <see cref="RSquared" /> is NaN.
    /// </summary>
    [JsonPropertyOrder(18)]
    public double AdjustedRSquared { get; init; } = double.NaN;

    /// <summary>
    ///     Points omitted from this level because they were outside the curve's domain and
    ///     <see cref="StackedRegression.Fit(IEnumerable{StackedLevelInput}, double, int, StackedAxes?, CurveFit, OutOfDomainPoints)" />
    ///     was asked to drop them. <see cref="N" /> does not include them. 0 for a linear fit and whenever
    ///     out-of-domain points are kept. A missing JSON field reads back as 0.
    /// </summary>
    [JsonPropertyOrder(19)]
    public int ExcludedPointCount { get; init; }

    /// <summary>
    ///     Original-units log-likelihood of this level, k = 3. Not written to JSON; rebuilt from the
    ///     stored level fit. NaN when that fit's <see cref="RegressionPvalue.LogLikelihood" /> is NaN.
    /// </summary>
    [JsonIgnore]
    public double LogLikelihood { get; init; } = double.NaN;

    /// <summary>AIC of this level, k = 3. Not written to JSON.</summary>
    [JsonIgnore]
    public double Aic { get; init; } = double.NaN;

    /// <summary>AICc of this level, k = 3. NaN when n ≤ 4. Not written to JSON.</summary>
    [JsonIgnore]
    public double Aicc { get; init; } = double.NaN;

    /// <summary>BIC of this level, k = 3. Not written to JSON.</summary>
    [JsonIgnore]
    public double Bic { get; init; } = double.NaN;
}

/// <summary>
///     The displacement of one identified point between two consecutive Z levels.
///     Components and rates are kept separate; there is no Euclidean magnitude, because x, y and z
///     need not share units. The sign of change is <see cref="DeltaY" /> (and <see cref="Direction" />);
///     <see cref="DeltaZ" /> is always positive because levels are sorted by increasing Z.
/// </summary>
/// <param name="Id">The point id used to pair the two observations.</param>
/// <param name="FromZ">Z of the earlier level.</param>
/// <param name="ToZ">Z of the later level.</param>
/// <param name="X0">Observed x at <paramref name="FromZ" />.</param>
/// <param name="Y0">Observed y at <paramref name="FromZ" />.</param>
/// <param name="X1">Observed x at <paramref name="ToZ" />.</param>
/// <param name="Y1">Observed y at <paramref name="ToZ" />.</param>
/// <param name="DeltaX"><paramref name="X1" /> − <paramref name="X0" />.</param>
/// <param name="DeltaY"><paramref name="Y1" /> − <paramref name="Y0" />. Positive is progressing, negative is regressing.</param>
/// <param name="DeltaZ"><paramref name="ToZ" /> − <paramref name="FromZ" />, always positive for a valid fit.</param>
/// <param name="RateX"><paramref name="DeltaX" /> / <paramref name="DeltaZ" />.</param>
/// <param name="RateY"><paramref name="DeltaY" /> / <paramref name="DeltaZ" />.</param>
/// <param name="RateYStandardDeviation">
///     Propagated standard error of <paramref name="RateY" />:
///     √(s₀(x₀)² + s₁(x₁)²) / Δz, where s_k(x) is
///     <see cref="RegressionPvalue.PredictionStandardError" /> at that level and x.
///     NaN when either level is degenerate or a coordinate is not finite.
/// </param>
/// <param name="Direction">+1 if <paramref name="DeltaY" /> &gt; 0 (progressing), −1 if
///     <paramref name="DeltaY" /> &lt; 0 (regressing), 0 if <paramref name="DeltaY" /> is zero or not finite.</param>
public readonly record struct StackedDisplacement(
    [property: JsonPropertyOrder(0)] string Id,
    [property: JsonPropertyOrder(1)] double FromZ,
    [property: JsonPropertyOrder(2)] double ToZ,
    [property: JsonPropertyOrder(3)] double X0,
    [property: JsonPropertyOrder(4)] double Y0,
    [property: JsonPropertyOrder(5)] double X1,
    [property: JsonPropertyOrder(6)] double Y1,
    [property: JsonPropertyOrder(7)] double DeltaX,
    [property: JsonPropertyOrder(8)] double DeltaY,
    [property: JsonPropertyOrder(9)] double DeltaZ,
    [property: JsonPropertyOrder(10)] double RateX,
    [property: JsonPropertyOrder(11)] double RateY,
    [property: JsonPropertyOrder(12)] double RateYStandardDeviation,
    [property: JsonPropertyOrder(13)] int Direction);

/// <summary>
///     How many identified points at one end of an interval had no match at the other end
///     (including points with a null or empty id).
/// </summary>
/// <param name="FromZ">Z of the earlier level.</param>
/// <param name="ToZ">Z of the later level.</param>
/// <param name="UnpairedFrom">Count of points on the earlier level that were not paired.</param>
/// <param name="UnpairedTo">Count of points on the later level that were not paired.</param>
public readonly record struct StackedUnpairedCount(
    [property: JsonPropertyOrder(0)] double FromZ,
    [property: JsonPropertyOrder(1)] double ToZ,
    [property: JsonPropertyOrder(2)] int UnpairedFrom,
    [property: JsonPropertyOrder(3)] int UnpairedTo);

/// <summary>
///     One input point of a stacked level, with its fitted value and residual. Returned in
///     <see cref="StackedLevelFit.Points" />, in input order.
/// </summary>
/// <param name="Id">The point id when the level was constructed with <see cref="StackedLevelInput.WithIds" />
///     and the id is non-empty; otherwise null.</param>
/// <param name="X">The observed x.</param>
/// <param name="Y">The observed y.</param>
/// <param name="YHat">The fitted ŷ on this level's line at <paramref name="X" /> (same as
///     <see cref="ResidualPoint.Fit" />). NaN when the fit is invalid (fewer than 3 points, non-finite data,
///     or no variation in x).</param>
/// <param name="Residual"><paramref name="Y" /> − <paramref name="YHat" />. NaN when the fit is invalid.</param>
public readonly record struct StackedObservedPoint(
    [property: JsonPropertyOrder(0)] string? Id,
    [property: JsonPropertyOrder(1)] double X,
    [property: JsonPropertyOrder(2)] double Y,
    [property: JsonPropertyOrder(3)] double YHat,
    [property: JsonPropertyOrder(4)] double Residual);

/// <summary>
///     Two-sample t-test that two adjacent levels have the same slope, using the pooled residual variance
///     of the two independent fits. <see cref="SlopeDifference" /> is the later level's slope minus the
///     earlier level's slope (increasing Z).
/// </summary>
/// <param name="FromZ">Z of the earlier level.</param>
/// <param name="ToZ">Z of the later level.</param>
/// <param name="SlopeDifference">Slope at <paramref name="ToZ" /> minus slope at <paramref name="FromZ" />.</param>
/// <param name="StandardError">
///     √(s_p² (1/Sxx_from + 1/Sxx_to)), where s_p² = (RSS_from + RSS_to) / (n_from + n_to − 4) is the
///     pooled residual variance. NaN when either level's slope is undefined.
/// </param>
/// <param name="T"><see cref="SlopeDifference" /> / <see cref="StandardError" />.</param>
/// <param name="DegreesOfFreedom">n_from + n_to − 4.</param>
/// <param name="PValue">Two-tailed Student t p-value. NaN when the statistic is undefined (including a
///     zero standard error with a zero difference).</param>
public readonly record struct StackedSlopeComparison(
    [property: JsonPropertyOrder(0)] double FromZ,
    [property: JsonPropertyOrder(1)] double ToZ,
    [property: JsonPropertyOrder(2)] double SlopeDifference,
    [property: JsonPropertyOrder(3)] double StandardError,
    [property: JsonPropertyOrder(4)] double T,
    [property: JsonPropertyOrder(5)] double DegreesOfFreedom,
    [property: JsonPropertyOrder(6)] double PValue);

/// <summary>
///     Overall homogeneity-of-slopes F test (ANCOVA parallel-slopes test): separate lines (one intercept
///     and one slope per level) versus one common slope with a separate intercept per level. Levels whose
///     slope is undefined are excluded.
/// </summary>
/// <param name="F">[(RSS_common − RSS_separate) / df1] / [RSS_separate / df2].</param>
/// <param name="Df1">K − 1, where K is the number of valid levels.</param>
/// <param name="Df2">N − 2K, where N is the number of points in the valid levels.</param>
/// <param name="PValue">Upper-tail F p-value. NaN when fewer than 2 valid levels, df2 ≤ 0, or the
///     statistic is 0/0.</param>
public readonly record struct StackedSlopeHomogeneity(
    [property: JsonPropertyOrder(0)] double F,
    [property: JsonPropertyOrder(1)] double Df1,
    [property: JsonPropertyOrder(2)] double Df2,
    [property: JsonPropertyOrder(3)] double PValue);

/// <summary>
///     Optional labels and units for the x, y and z axes. Metadata only: it does not change the fit, and
///     there are no axis bounds. Null fields mean "not supplied".
/// </summary>
/// <param name="XLabel">Label for the x axis.</param>
/// <param name="XUnit">Unit for the x axis.</param>
/// <param name="YLabel">Label for the y axis.</param>
/// <param name="YUnit">Unit for the y axis.</param>
/// <param name="ZLabel">Label for the stacking (z) axis.</param>
/// <param name="ZUnit">Unit for the stacking (z) axis.</param>
public sealed record StackedAxes(
    [property: JsonPropertyOrder(0)] string? XLabel = null,
    [property: JsonPropertyOrder(1)] string? XUnit = null,
    [property: JsonPropertyOrder(2)] string? YLabel = null,
    [property: JsonPropertyOrder(3)] string? YUnit = null,
    [property: JsonPropertyOrder(4)] string? ZLabel = null,
    [property: JsonPropertyOrder(5)] string? ZUnit = null);

/// <summary>
///     The serializable result of <see cref="StackedRegression.Fit(System.Collections.Generic.IEnumerable{StackedLevelInput}, double, int, StackedAxes?, CurveFit, OutOfDomainPoints)" />:
///     a schema version, the confidence level used, a shared x-grid, and one fitted level per input
///     dataset, sorted by Z. Use <see cref="ToJson" /> to hand the result to a consumer such as
///     PythonMathPlot. The JSON shape is documented in docs/stacked-regression-contract.md.
/// </summary>
public sealed class StackedRegressionResult
{
    /// <summary>The schema version written by the current library. This release writes 1.</summary>
    public const int CurrentSchemaVersion = 1;

    /// <summary>
    ///     Creates a result. Prefer <see cref="StackedRegression.Fit(System.Collections.Generic.IEnumerable{StackedLevelInput}, double, int, StackedAxes?, CurveFit, OutOfDomainPoints)" />;
    ///     this constructor exists so <see cref="FromJson" /> can rebuild a result.
    /// </summary>
    [JsonConstructor]
    public StackedRegressionResult(
        int schemaVersion,
        double confidenceLevel,
        IReadOnlyList<double> xGrid,
        IReadOnlyList<StackedLevelFit> levels,
        IReadOnlyList<StackedDisplacement>? displacements = null,
        IReadOnlyList<StackedUnpairedCount>? unpairedCounts = null,
        IReadOnlyList<StackedSlopeComparison>? slopeComparisons = null)
    {
        SchemaVersion = schemaVersion;
        ConfidenceLevel = confidenceLevel;
        XGrid = xGrid ?? Array.Empty<double>();
        Levels = levels ?? Array.Empty<StackedLevelFit>();
        Displacements = displacements ?? Array.Empty<StackedDisplacement>();
        UnpairedCounts = unpairedCounts ?? Array.Empty<StackedUnpairedCount>();
        SlopeComparisons = slopeComparisons ?? Array.Empty<StackedSlopeComparison>();
    }

    /// <summary>Schema version of this result. The current library writes <see cref="CurrentSchemaVersion" />.</summary>
    [JsonPropertyOrder(0)]
    public int SchemaVersion { get; }

    /// <summary>The confidence level passed to <c>Fit</c>, stored even when it is outside (0, 1).</summary>
    [JsonPropertyOrder(1)]
    public double ConfidenceLevel { get; }

    /// <summary>
    ///     The shared x-grid. Every level's <see cref="StackedLevelFit.Line" /> has the same length,
    ///     and <c>Line[i].X</c> equals <c>XGrid[i]</c>. A consumer meshes by connecting the same index
    ///     across adjacent levels.
    /// </summary>
    [JsonPropertyOrder(2)]
    public IReadOnlyList<double> XGrid { get; }

    /// <summary>Fitted levels, sorted by increasing <see cref="StackedLevelFit.Z" />.</summary>
    [JsonPropertyOrder(3)]
    public IReadOnlyList<StackedLevelFit> Levels { get; }

    /// <summary>
    ///     Per-point displacements between consecutive identified levels, sorted by FromZ, then ToZ,
    ///     then Id. Empty when no two consecutive levels were constructed with point ids.
    /// </summary>
    [JsonPropertyOrder(4)]
    public IReadOnlyList<StackedDisplacement> Displacements { get; }

    /// <summary>
    ///     Unpaired-id counts for each interval that was eligible for pairing (both levels had ids).
    ///     Empty when no such interval exists.
    /// </summary>
    [JsonPropertyOrder(5)]
    public IReadOnlyList<StackedUnpairedCount> UnpairedCounts { get; }

    /// <summary>
    ///     Pooled two-sample t-test of equal slopes for each pair of adjacent levels (sorted by Z), in
    ///     increasing-Z order. Empty when there is only one level. A pair with an invalid level has NaN
    ///     statistics.
    /// </summary>
    [JsonPropertyOrder(6)]
    public IReadOnlyList<StackedSlopeComparison> SlopeComparisons { get; }

    /// <summary>
    ///     Overall homogeneity-of-slopes F test across the valid levels. All fields NaN when it cannot be
    ///     computed (fewer than 2 valid levels, or df2 ≤ 0).
    /// </summary>
    [JsonPropertyOrder(7)]
    public StackedSlopeHomogeneity SlopeHomogeneity { get; init; } = new(double.NaN, double.NaN, double.NaN, double.NaN);

    /// <summary>
    ///     Optional axis labels and units. All fields null when <c>Fit</c> was called without axes.
    /// </summary>
    [JsonPropertyOrder(8)]
    public StackedAxes Axes { get; init; } = new();

    /// <summary>
    ///     The curve fitted at every level. <see cref="CurveFit.Linear" /> when <c>Fit</c> was called
    ///     without a curve, and when JSON written before curve support is read back (the field is absent).
    ///     Slope, intercept, standard errors and p-values on each level are the linearized fit.
    ///     <see cref="StackedLevelFit.Line" /> is in original (x, y) units.
    /// </summary>
    [JsonPropertyOrder(9)]
    public CurveFit Curve { get; init; } = CurveFit.Linear;

    /// <summary>
    ///     <see cref="CurveTransform.Name" /> of the transform used to fit, or null when this result was
    ///     read from JSON that has no <c>curveName</c>. Built-in curves use <c>Linear</c>, <c>Exponential</c>,
    ///     <c>Power</c> and <c>Logarithmic</c>. A custom transform that cannot be re-applied is still named
    ///     here; the evaluated line is what round-trips.
    /// </summary>
    [JsonPropertyOrder(10)]
    public string? CurveName { get; init; }

    /// <summary>
    ///     Joint original-units log-likelihood, Σ ℓⱼ. NaN when any level has NaN ℓ. Not written to JSON.
    /// </summary>
    [JsonIgnore]
    public double LogLikelihood { get; init; } = double.NaN;

    /// <summary>
    ///     AIC of the stack, k = 3L + extraParameters. A tuned offset shared by the stack adds 1 per
    ///     tuned axis, once. Not written to JSON. C# cannot pair a property and a same-name method,
    ///     so the k = 3L value is <c>Aic()</c>.
    /// </summary>
    public double Aic(int extraParameters = 0) => StackedCriterion(extraParameters, aicc: false, bic: false);

    /// <summary>AICc of the stack, k = 3L + extraParameters, n = Σ nⱼ. NaN when n ≤ k + 1.</summary>
    public double Aicc(int extraParameters = 0) => StackedCriterion(extraParameters, aicc: true, bic: false);

    /// <summary>BIC of the stack, k = 3L + extraParameters, n = Σ nⱼ.</summary>
    public double Bic(int extraParameters = 0) => StackedCriterion(extraParameters, aicc: false, bic: true);

    private double StackedCriterion(int extraParameters, bool aicc, bool bic)
    {
        if (extraParameters < 0 || double.IsNaN(LogLikelihood))
            return double.NaN;
        var levels = Levels.Count;
        if (levels == 0)
            return double.NaN;
        var k = 3 * levels + extraParameters;
        double n = 0;
        foreach (var level in Levels)
            n += level.N;
        if (aicc && n <= k + 1)
            return double.NaN;
        if (double.IsPositiveInfinity(LogLikelihood))
            return double.NegativeInfinity;
        double ic = bic ? k * Math.Log(n) - 2.0 * LogLikelihood : 2.0 * k - 2.0 * LogLikelihood;
        if (aicc)
            ic += 2.0 * k * (k + 1) / (n - k - 1);
        return double.IsNaN(ic) ? double.NaN : ic;
    }

    /// <summary>
    ///     Serialize this result to JSON: camelCase names, stable property order, indented.
    ///     Non-finite numbers (NaN, ±∞) are written as <c>null</c> (see
    ///     docs/stacked-regression-contract.md). Never throws for ordinary NaN data.
    /// </summary>
    public string ToJson() => JsonSerializer.Serialize(this, JsonOptions);

    /// <summary>
    ///     Rebuild a result from JSON produced by <see cref="ToJson" />. JSON <c>null</c> in a numeric
    ///     field becomes <see cref="double.NaN" />. Does not require <see cref="SchemaVersion" /> to
    ///     equal <see cref="CurrentSchemaVersion" />.
    /// </summary>
    /// <exception cref="ArgumentNullException"><paramref name="json" /> is null.</exception>
    /// <exception cref="JsonException">The text is not valid JSON or does not match this shape.</exception>
    public static StackedRegressionResult FromJson(string json)
    {
        ArgumentNullException.ThrowIfNull(json);
        var result = JsonSerializer.Deserialize<StackedRegressionResult>(json, JsonOptions)
                     ?? throw new JsonException("JSON deserialized to null.");
        return result.RebuildLikelihood();
    }

    /// <summary>
    ///     Rebuild in-memory ℓ, AIC, AICc and BIC from stored level points and the curve name.
    ///     JSON does not carry those fields.
    /// </summary>
    internal StackedRegressionResult RebuildLikelihood()
    {
        var transform = ResolveTransform();
        var levels = new StackedLevelFit[Levels.Count];
        double stackEll = 0;
        var stackOk = transform is not null;
        for (var i = 0; i < Levels.Count; i++)
        {
            var level = Levels[i];
            double ell = double.NaN, aic = double.NaN, aicc = double.NaN, bic = double.NaN;
            if (transform is not null)
            {
                var points = new List<(double x, double y)>(level.Points.Count);
                foreach (var p in level.Points)
                    points.Add((p.X, p.Y));
                var fit = new RegressionPvalue(points, transform);
                ell = fit.LogLikelihood;
                aic = fit.Aic();
                aicc = fit.Aicc();
                bic = fit.Bic();
            }

            levels[i] = level with
            {
                LogLikelihood = ell,
                Aic = aic,
                Aicc = aicc,
                Bic = bic
            };
            if (double.IsNaN(ell))
                stackOk = false;
            else
                stackEll += ell;
        }

        return new StackedRegressionResult(SchemaVersion, ConfidenceLevel, XGrid, levels, Displacements,
            UnpairedCounts, SlopeComparisons)
        {
            SlopeHomogeneity = SlopeHomogeneity,
            Axes = Axes,
            Curve = Curve,
            CurveName = CurveName,
            LogLikelihood = stackOk ? stackEll : double.NaN
        };
    }

    private CurveTransform? ResolveTransform()
    {
        if (Curve != CurveFit.Custom)
        {
            try { return CurveTransform.For(Curve); }
            catch (ArgumentOutOfRangeException) { return null; }
        }

        return CurveTransform.TryFromLogOffsetName(CurveName);
    }

    internal static readonly JsonSerializerOptions JsonOptions = CreateOptions();

    private static JsonSerializerOptions CreateOptions()
    {
        var options = new JsonSerializerOptions
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
            PropertyNameCaseInsensitive = true,
            WriteIndented = true,
        };
        options.Converters.Add(new NonFiniteAsNullConverter());
        options.Converters.Add(new RegressionPvalue.CurveFitJsonConverter());
        return options;
    }
}

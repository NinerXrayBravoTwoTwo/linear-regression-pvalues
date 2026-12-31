namespace LinearRegression;

/// <summary>
///     One dataset in a stacked regression: a Z level, an optional label, and the (x, y) points
///     to fit. The fit itself is a <see cref="RegressionPvalue" />. Pass a curve to
///     <see cref="StackedRegression.Fit(IEnumerable{StackedLevelInput}, double, int, StackedAxes?, CurveFit, OutOfDomainPoints)" />
///     when the level should be an exponential, power, logarithmic or custom curve; the default is a
///     straight line, and existing linear JSON still reads.
///     To pair the same subject across levels (displacement vectors), use
///     <see cref="WithIds" />, which takes <c>(id, x, y)</c> points. The (x, y)-only constructor leaves
///     <see cref="IdentifiedPoints" /> null, and the result has no displacements.
/// </summary>
public readonly record struct StackedLevelInput
{
    /// <summary>
    ///     A level without point ids. The result will not include displacements involving this level.
    /// </summary>
    /// <param name="z">The level on the stacking axis. Must be finite and distinct from every other
    ///     level in the same call to <see cref="StackedRegression.Fit(System.Collections.Generic.IEnumerable{StackedLevelInput}, double, int, StackedAxes?, CurveFit, OutOfDomainPoints)" />.</param>
    /// <param name="label">An optional name for the level. May be null.</param>
    /// <param name="points">The (x, y) pairs for this level. Must not be null; an empty sequence or
    ///     degenerate data yields NaN fit fields rather than an exception.</param>
    public StackedLevelInput(double z, string? label, IEnumerable<(double x, double y)> points)
    {
        ArgumentNullException.ThrowIfNull(points);
        Z = z;
        Label = label;
        Points = points;
        IdentifiedPoints = null;
    }

    /// <summary>
    ///     A level with a point id on each observation, so the same subject can be paired across
    ///     consecutive Z levels. A non-empty id must be unique within the level
    ///     (<see cref="ArgumentException" /> at fit time). Empty or null ids are included in the
    ///     fit but are not paired. This is a factory rather than a constructor overload so that
    ///     <c>new StackedLevelInput(z, label, points)</c> stays unambiguous when <c>points</c> is null.
    /// </summary>
    public static StackedLevelInput WithIds(
        double z, string? label, IEnumerable<(string id, double x, double y)> identifiedPoints)
    {
        ArgumentNullException.ThrowIfNull(identifiedPoints);
        var list = identifiedPoints.Select(p => (Id: p.id ?? "", p.x, p.y)).ToList();
        return new StackedLevelInput(z, label, list.Select(p => (p.x, p.y)).ToList())
        {
            IdentifiedPoints = list
        };
    }

    /// <summary>The level on the stacking axis (time, titration, and so on).</summary>
    public double Z { get; init; }

    /// <summary>An optional name for the level, such as a date or condition. May be null.</summary>
    public string? Label { get; init; }

    /// <summary>The (x, y) pairs used to fit this level's line.</summary>
    public IEnumerable<(double x, double y)> Points { get; init; }

    /// <summary>
    ///     The identified observations, or null when this level was constructed without ids.
    ///     Pairing runs only between consecutive levels that both have this list.
    /// </summary>
    public IReadOnlyList<(string Id, double X, double Y)>? IdentifiedPoints { get; init; }
}

/// <summary>
///     Fits an independent bivariate linear regression at each of several Z levels and evaluates
///     every fitted line on one shared x-grid. The consumer (for example a Python mesh builder)
///     can connect the same grid index across adjacent levels without re-fitting. See
///     docs/stacked-regression-contract.md.
/// </summary>
public static partial class StackedRegression
{
    /// <summary>Default number of evenly spaced points on the shared x-grid (union of the levels' x-ranges).</summary>
    public const int DefaultGridCount = 50;

    /// <summary>
    ///     Fit one regression per level and evaluate each curve on a shared grid of
    ///     <paramref name="gridCount" /> evenly spaced x values covering the union of the levels'
    ///     finite x-ranges. The grid and the drawn curve are in original (x, y) units. Slope comparisons
    ///     use the linearized slope.
    /// </summary>
    /// <param name="levels">The datasets to fit, one per Z level.</param>
    /// <param name="confidenceLevel">Confidence level for slope, intercept and mean-response
    ///     intervals, strictly between 0 and 1 (default 0.95). The same rule as
    ///     <see cref="RegressionPvalue.ConfidenceInterval" />: a value outside (0, 1) makes the
    ///     interval fields NaN and does not throw.</param>
    /// <param name="gridCount">Number of shared grid points, at least 2 (default
    ///     <see cref="DefaultGridCount" />).</param>
    /// <param name="axes">Optional labels and units for x, y and z. Metadata only; does not change the fit.
    ///     Null (default) leaves every axis field null.</param>
    /// <param name="curve">Curve fitted at every level. <see cref="CurveFit.Linear" /> is the default and
    ///     matches a call that does not pass a curve. <see cref="CurveFit.Custom" /> is rejected; pass a
    ///     <see cref="CurveTransform" /> to the overload that takes one.</param>
    /// <param name="outOfDomain">What to do with a point outside the curve's domain.
    ///     <see cref="OutOfDomainPoints.Include" /> (default) keeps it and lets it poison that level.
    ///     <see cref="OutOfDomainPoints.Drop" /> omits it and records
    ///     <see cref="StackedLevelFit.ExcludedPointCount" />.</param>
    /// <returns>An immutable result with levels sorted by increasing Z.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="levels" /> is null, or a level's
    ///     <see cref="StackedLevelInput.Points" /> is null.</exception>
    /// <exception cref="ArgumentException"><paramref name="levels" /> is empty, two levels share
    ///     the same Z, a Z is not finite, or <paramref name="gridCount" /> is less than 2.</exception>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="curve" /> is <see cref="CurveFit.Custom" />
    ///     or not a defined value.</exception>
    public static StackedRegressionResult Fit(
        IEnumerable<StackedLevelInput> levels,
        double confidenceLevel = 0.95,
        int gridCount = DefaultGridCount,
        StackedAxes? axes = null,
        CurveFit curve = CurveFit.Linear,
        OutOfDomainPoints outOfDomain = OutOfDomainPoints.Include)
        => Fit(levels, CurveTransform.For(curve), confidenceLevel, gridCount, axes, outOfDomain);

    /// <summary>
    ///     Fit one curve per level, using a caller-supplied transform (built-in or custom), and evaluate
    ///     each curve on a generated shared grid. See
    ///     <see cref="Fit(IEnumerable{StackedLevelInput}, double, int, StackedAxes?, CurveFit, OutOfDomainPoints)" />.
    /// </summary>
    /// <param name="levels">The datasets to fit, one per Z level. Points are raw (x, y).</param>
    /// <param name="transform">The transform applied to every level. All levels share it, so their linearized
    ///     slopes are comparable.</param>
    /// <param name="confidenceLevel">Confidence level for the intervals (default 0.95).</param>
    /// <param name="gridCount">Number of shared grid points, at least 2.</param>
    /// <param name="axes">Optional axis labels and units.</param>
    /// <param name="outOfDomain">Whether a non-finite transformed point is kept or dropped.</param>
    /// <exception cref="ArgumentNullException"><paramref name="levels" /> or <paramref name="transform" /> is null.</exception>
    public static StackedRegressionResult Fit(
        IEnumerable<StackedLevelInput> levels,
        CurveTransform transform,
        double confidenceLevel = 0.95,
        int gridCount = DefaultGridCount,
        StackedAxes? axes = null,
        OutOfDomainPoints outOfDomain = OutOfDomainPoints.Include)
    {
        ArgumentNullException.ThrowIfNull(levels);
        ArgumentNullException.ThrowIfNull(transform);
        if (gridCount < 2)
            throw new ArgumentException("gridCount must be at least 2.", nameof(gridCount));

        var fitted = FitLevels(levels, confidenceLevel, transform, outOfDomain);
        var (xMin, xMax) = UnionXRange(fitted);
        var grid = BuildGrid(xMin, xMax, gridCount);
        return BuildResult(fitted, grid, confidenceLevel, axes, transform);
    }

    /// <summary>
    ///     Fit one linear regression per level and evaluate each line on a caller-supplied shared
    ///     x-grid. The grid is copied; later changes to <paramref name="xGrid" /> are ignored.
    /// </summary>
    /// <param name="levels">The datasets to fit, one per Z level.</param>
    /// <param name="xGrid">The shared x values, in the order the consumer will mesh them. Must
    ///     contain at least one point.</param>
    /// <param name="confidenceLevel">Confidence level for the intervals (default 0.95). See
    ///     <see cref="Fit(IEnumerable{StackedLevelInput}, double, int, StackedAxes?, CurveFit, OutOfDomainPoints)" />.</param>
    /// <param name="axes">Optional labels and units for x, y and z. Metadata only; does not change the fit.
    ///     Null (default) leaves every axis field null.</param>
    /// <param name="curve">Curve fitted at every level. Default <see cref="CurveFit.Linear" />.</param>
    /// <param name="outOfDomain">Whether a point outside the curve's domain is kept or dropped.</param>
    /// <returns>An immutable result with levels sorted by increasing Z.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="levels" /> or
    ///     <paramref name="xGrid" /> is null, or a level's points are null.</exception>
    /// <exception cref="ArgumentException"><paramref name="levels" /> is empty, two levels share
    ///     the same Z, a Z is not finite, or <paramref name="xGrid" /> is empty.</exception>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="curve" /> is <see cref="CurveFit.Custom" />
    ///     or not a defined value.</exception>
    public static StackedRegressionResult Fit(
        IEnumerable<StackedLevelInput> levels,
        IReadOnlyList<double> xGrid,
        double confidenceLevel = 0.95,
        StackedAxes? axes = null,
        CurveFit curve = CurveFit.Linear,
        OutOfDomainPoints outOfDomain = OutOfDomainPoints.Include)
        => Fit(levels, xGrid, CurveTransform.For(curve), confidenceLevel, axes, outOfDomain);

    /// <summary>
    ///     Fit one curve per level on a caller-supplied shared x-grid (original x units). A grid x outside
    ///     the transform's domain (for example x ≤ 0 for a logarithmic fit) evaluates to NaN rather than
    ///     throwing.
    /// </summary>
    /// <param name="levels">The datasets to fit.</param>
    /// <param name="xGrid">Shared x values in original units. Copied.</param>
    /// <param name="transform">The transform applied to every level.</param>
    /// <param name="confidenceLevel">Confidence level for the intervals (default 0.95).</param>
    /// <param name="axes">Optional axis labels and units.</param>
    /// <param name="outOfDomain">Whether a non-finite transformed point is kept or dropped.</param>
    /// <exception cref="ArgumentNullException"><paramref name="levels" />, <paramref name="xGrid" /> or
    ///     <paramref name="transform" /> is null.</exception>
    public static StackedRegressionResult Fit(
        IEnumerable<StackedLevelInput> levels,
        IReadOnlyList<double> xGrid,
        CurveTransform transform,
        double confidenceLevel = 0.95,
        StackedAxes? axes = null,
        OutOfDomainPoints outOfDomain = OutOfDomainPoints.Include)
    {
        ArgumentNullException.ThrowIfNull(levels);
        ArgumentNullException.ThrowIfNull(xGrid);
        ArgumentNullException.ThrowIfNull(transform);
        if (xGrid.Count == 0)
            throw new ArgumentException("xGrid must contain at least one point.", nameof(xGrid));

        var fitted = FitLevels(levels, confidenceLevel, transform, outOfDomain);
        return BuildResult(fitted, [.. xGrid], confidenceLevel, axes, transform);
    }

    private static List<FittedLevel> FitLevels(
        IEnumerable<StackedLevelInput> levels,
        double confidenceLevel,
        CurveTransform transform,
        OutOfDomainPoints outOfDomain)
    {
        var seen = new HashSet<double>();
        var fitted = new List<FittedLevel>();
        var index = 0;
        foreach (var level in levels)
        {
            if (!double.IsFinite(level.Z))
                throw new ArgumentException($"Level Z must be finite (level {index}: {level.Z}).", nameof(levels));
            if (!seen.Add(level.Z))
                throw new ArgumentException($"Level Z values must be distinct (duplicate Z = {level.Z}).", nameof(levels));
            ArgumentNullException.ThrowIfNull(level.Points, nameof(levels));

            IReadOnlyList<(string Id, double X, double Y)>? identified = null;
            if (level.IdentifiedPoints is not null)
            {
                identified = level.IdentifiedPoints;
                var seenIds = new HashSet<string>(StringComparer.Ordinal);
                foreach (var (id, _, _) in identified)
                {
                    if (string.IsNullOrEmpty(id))
                        continue;
                    if (!seenIds.Add(id))
                        throw new ArgumentException(
                            $"Point ids must be unique within a level (duplicate id '{id}' at Z = {level.Z}).",
                            nameof(levels));
                }
            }

            RegressionPvalue regression = identified is not null
                ? new RegressionPvalue(identified.Select(p => (p.Id, p.X, p.Y)).ToList(), transform, outOfDomain)
                : new RegressionPvalue(level.Points.ToList(), transform, outOfDomain);

            double? rawMin = null;
            double? rawMax = null;
            if (transform.Curve != CurveFit.Linear)
            {
                var (mn, mx) = OriginalXRange(level.Points, transform);
                rawMin = mn;
                rawMax = mx;
            }

            fitted.Add(new FittedLevel(level.Z, level.Label, regression, confidenceLevel, identified, rawMin, rawMax));
            index++;
        }

        if (fitted.Count == 0)
            throw new ArgumentException("At least one level is required.", nameof(levels));

        fitted.Sort((a, b) => a.Z.CompareTo(b.Z));
        return fitted;
    }

    private static (double xMin, double xMax) UnionXRange(List<FittedLevel> fitted)
    {
        var xMin = double.PositiveInfinity;
        var xMax = double.NegativeInfinity;
        foreach (var level in fitted)
        {
            if (!double.IsFinite(level.XMin) || !double.IsFinite(level.XMax) || level.XMin > level.XMax)
                continue;
            if (level.XMin < xMin) xMin = level.XMin;
            if (level.XMax > xMax) xMax = level.XMax;
        }

        return (xMin, xMax);
    }

    private static double[] BuildGrid(double xMin, double xMax, int gridCount)
    {
        if (!(xMin <= xMax) || !double.IsFinite(xMin) || !double.IsFinite(xMax))
            return [];

        var grid = new double[gridCount];
        if (xMin == xMax)
        {
            Array.Fill(grid, xMin);
            return grid;
        }

        var span = xMax - xMin;
        for (var i = 0; i < gridCount; i++)
            grid[i] = xMin + span * i / (gridCount - 1);
        grid[0] = xMin;
        grid[^1] = xMax;
        return grid;
    }

    private static (double xMin, double xMax) OriginalXRange(
        IEnumerable<(double x, double y)> points, CurveTransform transform)
    {
        var xMin = double.PositiveInfinity;
        var xMax = double.NegativeInfinity;
        var any = false;
        foreach (var (x, y) in points)
        {
            var (tx, ty) = transform.Apply(x, y);
            if (!double.IsFinite(tx) || !double.IsFinite(ty) || !double.IsFinite(x))
                continue;
            any = true;
            if (x < xMin) xMin = x;
            if (x > xMax) xMax = x;
        }

        return any ? (xMin, xMax) : (double.NaN, double.NaN);
    }

    private static StackedRegressionResult BuildResult(
        List<FittedLevel> fitted, double[] grid, double confidenceLevel, StackedAxes? axes, CurveTransform transform)
    {
        var levels = new StackedLevelFit[fitted.Count];
        for (var i = 0; i < fitted.Count; i++)
            levels[i] = fitted[i].ToFit(grid);
        var (displacements, unpaired) = BuildDisplacements(fitted);
        var comparisons = BuildSlopeComparisons(fitted);
        var homogeneity = BuildSlopeHomogeneity(fitted);
        double stackEll = 0;
        var stackOk = true;
        foreach (var level in levels)
        {
            if (double.IsNaN(level.LogLikelihood))
                stackOk = false;
            else
                stackEll += level.LogLikelihood;
        }

        return new StackedRegressionResult(
            StackedRegressionResult.CurrentSchemaVersion, confidenceLevel, grid, levels, displacements, unpaired,
            comparisons)
        {
            SlopeHomogeneity = homogeneity,
            Axes = axes ?? new StackedAxes(),
            Curve = transform.Curve,
            CurveName = transform.Name,
            LogLikelihood = stackOk ? stackEll : double.NaN
        };
    }

    private static (StackedDisplacement[] Displacements, StackedUnpairedCount[] Unpaired) BuildDisplacements(
        List<FittedLevel> fitted)
    {
        var displacements = new List<StackedDisplacement>();
        var unpaired = new List<StackedUnpairedCount>();

        for (var i = 0; i < fitted.Count - 1; i++)
        {
            var from = fitted[i];
            var to = fitted[i + 1];
            if (from.IdentifiedPoints is null || to.IdentifiedPoints is null)
                continue;

            var fromMap = MapById(from.IdentifiedPoints);
            var toMap = MapById(to.IdentifiedPoints);
            var deltaZ = to.Z - from.Z;

            var unpairedFrom = from.IdentifiedPoints.Count(p => string.IsNullOrEmpty(p.Id) || !toMap.ContainsKey(p.Id));
            var unpairedTo = to.IdentifiedPoints.Count(p => string.IsNullOrEmpty(p.Id) || !fromMap.ContainsKey(p.Id));
            unpaired.Add(new StackedUnpairedCount(from.Z, to.Z, unpairedFrom, unpairedTo));

            foreach (var id in fromMap.Keys.OrderBy(k => k, StringComparer.Ordinal))
            {
                if (!toMap.TryGetValue(id, out var p1))
                    continue;
                var p0 = fromMap[id];
                var dx = p1.X - p0.X;
                var dy = p1.Y - p0.Y;
                var rateX = dx / deltaZ;
                var rateY = dy / deltaZ;
                var s0 = from.Regression.PredictionStandardErrorInOriginalUnits(p0.X);
                var s1 = to.Regression.PredictionStandardErrorInOriginalUnits(p1.X);
                var sd = double.IsFinite(s0) && double.IsFinite(s1) && deltaZ != 0
                    ? Math.Sqrt(s0 * s0 + s1 * s1) / deltaZ
                    : double.NaN;
                if (!double.IsFinite(sd))
                    sd = double.NaN;
                var direction = !double.IsFinite(dy) || dy == 0.0 ? 0 : dy > 0.0 ? 1 : -1;
                displacements.Add(new StackedDisplacement(
                    id, from.Z, to.Z, p0.X, p0.Y, p1.X, p1.Y,
                    dx, dy, deltaZ, rateX, rateY, sd, direction));
            }
        }

        return (displacements.ToArray(), unpaired.ToArray());
    }

    private static Dictionary<string, (double X, double Y)> MapById(
        IReadOnlyList<(string Id, double X, double Y)> points)
    {
        var map = new Dictionary<string, (double X, double Y)>(StringComparer.Ordinal);
        foreach (var (id, x, y) in points)
        {
            if (!string.IsNullOrEmpty(id))
                map[id] = (x, y);
        }
        return map;
    }

    private readonly struct FittedLevel
    {
        public FittedLevel(
            double z, string? label, RegressionPvalue regression, double confidenceLevel,
            IReadOnlyList<(string Id, double X, double Y)>? identifiedPoints,
            double? originalXMin = null, double? originalXMax = null)
        {
            Z = z;
            Label = label;
            Regression = regression;
            ConfidenceLevel = confidenceLevel;
            IdentifiedPoints = identifiedPoints;
            if (originalXMin is double rawMin && originalXMax is double rawMax)
            {
                // Curve fits report the observed range in original x, not the transformed coordinate.
                if (double.IsFinite(rawMin) && double.IsFinite(rawMax) && rawMin <= rawMax)
                {
                    XMin = rawMin;
                    XMax = rawMax;
                }
                else
                {
                    XMin = double.NaN;
                    XMax = double.NaN;
                }
            }
            else
            {
                var n = regression.N;
                var minX = regression.MinX;
                var maxX = regression.MaxX;
                // Empty instances use MaxValue/MinValue sentinels; do not export those as a data range.
                if (n > 0 && double.IsFinite(minX) && double.IsFinite(maxX) && minX <= maxX)
                {
                    XMin = minX;
                    XMax = maxX;
                }
                else
                {
                    XMin = double.NaN;
                    XMax = double.NaN;
                }
            }
        }

        public double Z { get; }
        public string? Label { get; }
        public IReadOnlyList<(string Id, double X, double Y)>? IdentifiedPoints { get; }
        public RegressionPvalue Regression { get; }
        public double ConfidenceLevel { get; }
        public double XMin { get; }
        public double XMax { get; }

        public StackedLevelFit ToFit(double[] grid)
        {
            var r = Regression;
            var (slopeLo, slopeHi) = r.ConfidenceInterval(ConfidenceLevel);
            var (interceptLo, interceptHi) = r.InterceptConfidenceInterval(ConfidenceLevel);
            var line = new StackedLinePoint[grid.Length];
            var linear = r.Curve == CurveFit.Linear;
            for (var i = 0; i < grid.Length; i++)
            {
                var x = grid[i];
                double yHat, meanLo, meanHi, predLo, predHi;
                if (linear)
                {
                    // Keep the historical linear evaluation (intercept + slope · x) so existing
                    // results do not move by a centering rearrangement.
                    yHat = double.IsFinite(x) && double.IsFinite(r.Slope) && double.IsFinite(r.YIntercept)
                        ? r.YIntercept + r.Slope * x
                        : double.NaN;
                    (_, meanLo, meanHi) = r.MeanResponseInterval(x, ConfidenceLevel);
                    (_, predLo, predHi) = r.PredictionInterval(x, ConfidenceLevel);
                }
                else
                {
                    (yHat, meanLo, meanHi) = r.CurveMeanResponseInterval(x, ConfidenceLevel);
                    (_, predLo, predHi) = r.CurvePredictionInterval(x, ConfidenceLevel);
                }

                var inRange = double.IsFinite(x) && double.IsFinite(XMin) && double.IsFinite(XMax)
                              && x >= XMin && x <= XMax;
                line[i] = new StackedLinePoint(x, yHat, meanLo, meanHi, inRange)
                {
                    PredictionLower = predLo,
                    PredictionUpper = predHi
                };
            }

            return new StackedLevelFit(
                Z,
                Label,
                r.N,
                r.Slope,
                r.YIntercept,
                r.SlopeStandardError,
                r.InterceptStandardError,
                r.PValue,
                r.InterceptPValue,
                r.RSquared,
                new StackedInterval(slopeLo, slopeHi),
                new StackedInterval(interceptLo, interceptHi),
                XMin,
                XMax,
                line)
            {
                Points = BuildObservedPoints(),
                ResidualStandardError = r.ResidualStandardError,
                RootMeanSquareError = r.RootMeanSquareError,
                AdjustedRSquared = r.AdjustedRSquared,
                ExcludedPointCount = r.ExcludedPointCount,
                LogLikelihood = r.LogLikelihood,
                Aic = r.Aic(),
                Aicc = r.Aicc(),
                Bic = r.Bic()
            };
        }

        private StackedObservedPoint[] BuildObservedPoints()
        {
            // Linear CurveResiduals() is Residuals(). A curve returns X, Y, Fit and Residual in original units.
            var residuals = Regression.CurveResiduals();
            var ids = Regression.IdPoints.ToArray();
            var points = new StackedObservedPoint[residuals.Count];
            for (var i = 0; i < residuals.Count; i++)
            {
                string? id = null;
                if (i < ids.Length && !string.IsNullOrEmpty(ids[i]))
                    id = ids[i];
                var rp = residuals[i];
                points[i] = new StackedObservedPoint(id, rp.X, rp.Y, rp.Fit, rp.Residual);
            }
            return points;
        }
    }
}

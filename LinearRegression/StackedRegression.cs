namespace LinearRegression;

/// <summary>
///     One dataset in a stacked regression: a Z level, an optional label, and the (x, y) points
///     to fit. The fit itself is ordinary bivariate linear regression
///     (<see cref="RegressionPvalue" />). Curve fits are not applied in schema version 1.
/// </summary>
/// <param name="Z">The level on the stacking axis (time, titration, and so on). Must be finite and
///     distinct from every other level in the same call to <see cref="StackedRegression.Fit(System.Collections.Generic.IEnumerable{StackedLevelInput}, double, int)" />.</param>
/// <param name="Label">An optional name for the level, such as a date or condition. May be null.</param>
/// <param name="Points">The (x, y) pairs for this level. Must not be null; an empty sequence or
///     degenerate data yields NaN fit fields rather than an exception.</param>
public readonly record struct StackedLevelInput(
    double Z,
    string? Label,
    IEnumerable<(double x, double y)> Points);

/// <summary>
///     Fits an independent bivariate linear regression at each of several Z levels and evaluates
///     every fitted line on one shared x-grid. The consumer (for example a Python mesh builder)
///     can connect the same grid index across adjacent levels without re-fitting. See
///     docs/stacked-regression-contract.md.
/// </summary>
public static class StackedRegression
{
    /// <summary>Default number of evenly spaced points on the shared x-grid (union of the levels' x-ranges).</summary>
    public const int DefaultGridCount = 50;

    /// <summary>
    ///     Fit one linear regression per level and evaluate each line on a shared grid of
    ///     <paramref name="gridCount" /> evenly spaced x values covering the union of the levels'
    ///     finite x-ranges.
    /// </summary>
    /// <param name="levels">The datasets to fit, one per Z level.</param>
    /// <param name="confidenceLevel">Confidence level for slope, intercept and mean-response
    ///     intervals, strictly between 0 and 1 (default 0.95). The same rule as
    ///     <see cref="RegressionPvalue.ConfidenceInterval" />: a value outside (0, 1) makes the
    ///     interval fields NaN and does not throw.</param>
    /// <param name="gridCount">Number of shared grid points, at least 2 (default
    ///     <see cref="DefaultGridCount" />).</param>
    /// <returns>An immutable result with levels sorted by increasing Z.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="levels" /> is null, or a level's
    ///     <see cref="StackedLevelInput.Points" /> is null.</exception>
    /// <exception cref="ArgumentException"><paramref name="levels" /> is empty, two levels share
    ///     the same Z, a Z is not finite, or <paramref name="gridCount" /> is less than 2.</exception>
    public static StackedRegressionResult Fit(
        IEnumerable<StackedLevelInput> levels,
        double confidenceLevel = 0.95,
        int gridCount = DefaultGridCount)
    {
        ArgumentNullException.ThrowIfNull(levels);
        if (gridCount < 2)
            throw new ArgumentException("gridCount must be at least 2.", nameof(gridCount));

        var fitted = FitLevels(levels, confidenceLevel);
        var (xMin, xMax) = UnionXRange(fitted);
        var grid = BuildGrid(xMin, xMax, gridCount);
        return BuildResult(fitted, grid, confidenceLevel);
    }

    /// <summary>
    ///     Fit one linear regression per level and evaluate each line on a caller-supplied shared
    ///     x-grid. The grid is copied; later changes to <paramref name="xGrid" /> are ignored.
    /// </summary>
    /// <param name="levels">The datasets to fit, one per Z level.</param>
    /// <param name="xGrid">The shared x values, in the order the consumer will mesh them. Must
    ///     contain at least one point.</param>
    /// <param name="confidenceLevel">Confidence level for the intervals (default 0.95). See
    ///     <see cref="Fit(IEnumerable{StackedLevelInput}, double, int)" />.</param>
    /// <returns>An immutable result with levels sorted by increasing Z.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="levels" /> or
    ///     <paramref name="xGrid" /> is null, or a level's points are null.</exception>
    /// <exception cref="ArgumentException"><paramref name="levels" /> is empty, two levels share
    ///     the same Z, a Z is not finite, or <paramref name="xGrid" /> is empty.</exception>
    public static StackedRegressionResult Fit(
        IEnumerable<StackedLevelInput> levels,
        IReadOnlyList<double> xGrid,
        double confidenceLevel = 0.95)
    {
        ArgumentNullException.ThrowIfNull(levels);
        ArgumentNullException.ThrowIfNull(xGrid);
        if (xGrid.Count == 0)
            throw new ArgumentException("xGrid must contain at least one point.", nameof(xGrid));

        var fitted = FitLevels(levels, confidenceLevel);
        return BuildResult(fitted, [.. xGrid], confidenceLevel);
    }

    private static List<FittedLevel> FitLevels(IEnumerable<StackedLevelInput> levels, double confidenceLevel)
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

            var regression = new RegressionPvalue(level.Points.ToList());
            fitted.Add(new FittedLevel(level.Z, level.Label, regression, confidenceLevel));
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

    private static StackedRegressionResult BuildResult(
        List<FittedLevel> fitted, double[] grid, double confidenceLevel)
    {
        var levels = new StackedLevelFit[fitted.Count];
        for (var i = 0; i < fitted.Count; i++)
            levels[i] = fitted[i].ToFit(grid);
        return new StackedRegressionResult(StackedRegressionResult.CurrentSchemaVersion, confidenceLevel, grid, levels);
    }

    private readonly struct FittedLevel
    {
        public FittedLevel(double z, string? label, RegressionPvalue regression, double confidenceLevel)
        {
            Z = z;
            Label = label;
            Regression = regression;
            ConfidenceLevel = confidenceLevel;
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

        public double Z { get; }
        public string? Label { get; }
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
            for (var i = 0; i < grid.Length; i++)
            {
                var x = grid[i];
                var yHat = double.IsFinite(x) && double.IsFinite(r.Slope) && double.IsFinite(r.YIntercept)
                    ? r.YIntercept + r.Slope * x
                    : double.NaN;
                var (_, meanLo, meanHi) = r.MeanResponseInterval(x, ConfidenceLevel);
                var inRange = double.IsFinite(x) && double.IsFinite(XMin) && double.IsFinite(XMax)
                              && x >= XMin && x <= XMax;
                line[i] = new StackedLinePoint(x, yHat, meanLo, meanHi, inRange);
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
                line);
        }
    }
}

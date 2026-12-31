using MathNet.Numerics.Distributions;

namespace LinearRegression;

/// <summary>Signed or unsigned log-offset map used by the offset-profile helper.</summary>
public enum LogOffsetMode
{
    /// <summary>sign(w)·ln(1 + |w|/a), a &gt; 0.</summary>
    Signed = 0,

    /// <summary>ln(w + a) on w ≥ 0, a ≥ 0.</summary>
    Unsigned = 1
}

/// <summary>Which offset the profile helper reports.</summary>
public enum LogOffsetProfileAxis
{
    /// <summary>Profile aₓ. y stays identity unless a fixed y offset is supplied.</summary>
    X = 0,

    /// <summary>Profile aᵧ. x stays identity unless a fixed x offset is supplied.</summary>
    Y = 1,

    /// <summary>Joint (aₓ, aᵧ) profile, with each 1-D profile also reported.</summary>
    Joint = 2
}

/// <summary>One row of an offset-profile table: offset, RSS, Jacobian and original-units ℓ.</summary>
/// <param name="Offset">The profiled offset. For a joint row this is <see cref="OffsetY" />.</param>
/// <param name="Rss">Linearized residual sum of squares.</param>
/// <param name="Jacobian">Σ ln|T′(yᵢ)|.</param>
/// <param name="LogLikelihood">Original-units ℓ.</param>
public readonly record struct OffsetProfilePoint(
    double Offset,
    double Rss,
    double Jacobian,
    double LogLikelihood)
{
    /// <summary>aₓ on a joint row; NaN on a 1-D row.</summary>
    public double OffsetX { get; init; } = double.NaN;

    /// <summary>aᵧ on a joint row; NaN on a 1-D row.</summary>
    public double OffsetY { get; init; } = double.NaN;
}

/// <summary>
///     Report of ℓ over log offsets. Does not install a transform on a fit. Chart titles stay a
///     caller concern.
/// </summary>
public sealed class OffsetProfileReport
{
    /// <summary>Grid table of (a, RSS, Jacobian, ℓ). Joint rows also fill OffsetX and OffsetY.</summary>
    public IReadOnlyList<OffsetProfilePoint> Points { get; init; } = [];

    /// <summary>Refined maximizer of a 1-D profile. NaN when every ℓ is NaN or the profile is joint.</summary>
    public double BestOffset { get; init; } = double.NaN;

    /// <summary>Refined aₓ maximizer of a joint profile. NaN otherwise.</summary>
    public double BestOffsetX { get; init; } = double.NaN;

    /// <summary>Refined aᵧ maximizer of a joint profile. NaN otherwise.</summary>
    public double BestOffsetY { get; init; } = double.NaN;

    /// <summary>ℓ at the maximizer.</summary>
    public double BestLogLikelihood { get; init; } = double.NaN;

    /// <summary>Lower end of the profile interval. 0 when the plain-log edge is inside.</summary>
    public double IntervalLower { get; init; } = double.NaN;

    /// <summary>Upper end of the profile interval. +∞ when the linear limit stays inside the interior cutoff.</summary>
    public double IntervalUpper { get; init; } = double.NaN;

    /// <summary>
    ///     ℓ of the identity fit, or of the fit that leaves the profiled axis untransformed. NaN when
    ///     that fit would keep a different original point set than the profiled candidates.
    /// </summary>
    public double LinearLimitLogLikelihood { get; init; } = double.NaN;

    /// <summary>
    ///     Unsigned a = 0 ℓ, or the signed a → 0⁺ plain-log ℓ on same-sign data. The other axis keeps
    ///     the same map as the profiled fits (signed stays signed, including a held offset). NaN when
    ///     that fit is out of domain or would keep a different original point set.
    /// </summary>
    public double PlainLogLogLikelihood { get; init; } = double.NaN;

    /// <summary>True when 2(ℓ_max − ℓ_linear) is at most the 50:50 χ² boundary cutoff (2.71 at 95%).</summary>
    public bool IntervalReachesLinearLimit { get; init; }

    /// <summary>True when the interval reaches unsigned a = 0, or signed a → 0⁺ on same-sign data.</summary>
    public bool IntervalReachesPlainLogLimit { get; init; }

    /// <summary>1-D profile of aₓ when the request is joint; otherwise null.</summary>
    public OffsetProfileReport? ProfileX { get; init; }

    /// <summary>1-D profile of aᵧ when the request is joint; otherwise null.</summary>
    public OffsetProfileReport? ProfileY { get; init; }
}

public static partial class FitLikelihood
{
    /// <summary>Default number of log-spaced offsets in a profile grid.</summary>
    public const int DefaultOffsetGridCount = 41;

    /// <summary>
    ///     Profile original-units ℓ over a log offset. Report only: the winning transform is not
    ///     installed on a fit. Invalid range throws. Ordinary bad data returns NaN fields.
    ///     Every candidate that is compared or selected, including the linear and plain-log limits,
    ///     uses the same retained original points. A limit whose retained set would differ is reported
    ///     as NaN and is not selected. Unsigned sweeps still return NaN when Drop would change the
    ///     retained set across the offset grid.
    /// </summary>
    /// <param name="points">Raw (x, y) points.</param>
    /// <param name="mode">Signed or unsigned.</param>
    /// <param name="axis">Which offset to profile.</param>
    /// <param name="minOffset">Smallest offset on the grid. Signed: &gt; 0. Unsigned: ≥ 0.</param>
    /// <param name="maxOffset">Largest offset on the grid. Must be greater than <paramref name="minOffset" />.</param>
    /// <param name="gridCount">Log-spaced grid size, at least 2. Default 41.</param>
    /// <param name="confidenceLevel">Interval level in (0, 1). Default 0.95. Outside (0, 1) the interval is NaN.</param>
    /// <param name="fixedOtherOffset">Hold the other axis at this offset. Null leaves that axis as
    ///     <paramref name="otherAxisIdentity" /> says.</param>
    /// <param name="otherAxisIdentity">When true and <paramref name="fixedOtherOffset" /> is null, the
    ///     other axis is untransformed. Ignored for a joint profile.</param>
    /// <param name="outOfDomain">Drop or include out-of-domain points. Default Include.</param>
    public static OffsetProfileReport ProfileLogOffset(
        IEnumerable<(double x, double y)> points,
        LogOffsetMode mode,
        LogOffsetProfileAxis axis,
        double minOffset,
        double maxOffset,
        int gridCount = DefaultOffsetGridCount,
        double confidenceLevel = 0.95,
        double? fixedOtherOffset = null,
        bool otherAxisIdentity = true,
        OutOfDomainPoints outOfDomain = OutOfDomainPoints.Include)
    {
        ArgumentNullException.ThrowIfNull(points);
        RequireProfileArgs(mode, minOffset, maxOffset, gridCount, fixedOtherOffset);
        var data = points as IReadOnlyList<(double x, double y)> ?? [.. points];
        return ProfileCore([data], mode, axis, minOffset, maxOffset, gridCount, confidenceLevel,
            fixedOtherOffset, otherAxisIdentity, outOfDomain);
    }

    /// <summary>
    ///     Stacked profile: one shared offset (or one shared pair) and stacked ℓ = Σ ℓⱼ.
    ///     Jill's rule still holds: every level uses the same transform. Limit candidates use the
    ///     same retained original points as the profiled fits, at every level.
    /// </summary>
    public static OffsetProfileReport ProfileLogOffset(
        IEnumerable<StackedLevelInput> levels,
        LogOffsetMode mode,
        LogOffsetProfileAxis axis,
        double minOffset,
        double maxOffset,
        int gridCount = DefaultOffsetGridCount,
        double confidenceLevel = 0.95,
        double? fixedOtherOffset = null,
        bool otherAxisIdentity = true,
        OutOfDomainPoints outOfDomain = OutOfDomainPoints.Include)
    {
        ArgumentNullException.ThrowIfNull(levels);
        RequireProfileArgs(mode, minOffset, maxOffset, gridCount, fixedOtherOffset);
        var groups = new List<IReadOnlyList<(double x, double y)>>();
        foreach (var level in levels)
        {
            ArgumentNullException.ThrowIfNull(level.Points);
            groups.Add(level.Points as IReadOnlyList<(double x, double y)> ?? [.. level.Points]);
        }

        if (groups.Count == 0)
            return NanReport();

        return ProfileCore(groups, mode, axis, minOffset, maxOffset, gridCount, confidenceLevel,
            fixedOtherOffset, otherAxisIdentity, outOfDomain);
    }

    private static void RequireProfileArgs(LogOffsetMode mode, double minOffset, double maxOffset,
        int gridCount, double? fixedOtherOffset)
    {
        if (!Enum.IsDefined(mode))
            throw new ArgumentOutOfRangeException(nameof(mode), mode, "Unknown log-offset mode.");
        if (!double.IsFinite(minOffset) || !double.IsFinite(maxOffset))
            throw new ArgumentOutOfRangeException(nameof(minOffset), "Offset range must be finite.");
        if (mode == LogOffsetMode.Signed && !(minOffset > 0))
            throw new ArgumentOutOfRangeException(nameof(minOffset), minOffset,
                "Signed log offset minOffset must be a finite value strictly greater than 0.");
        if (mode == LogOffsetMode.Unsigned && minOffset < 0)
            throw new ArgumentOutOfRangeException(nameof(minOffset), minOffset,
                "Unsigned log offset minOffset must be a finite value greater than or equal to 0.");
        if (!(maxOffset > minOffset))
            throw new ArgumentOutOfRangeException(nameof(maxOffset), maxOffset,
                "maxOffset must be greater than minOffset.");
        if (gridCount < 2)
            throw new ArgumentOutOfRangeException(nameof(gridCount), gridCount, "gridCount must be at least 2.");
        if (fixedOtherOffset is double other)
        {
            if (mode == LogOffsetMode.Signed && !(other > 0 && double.IsFinite(other)))
                throw new ArgumentOutOfRangeException(nameof(fixedOtherOffset), other,
                    "Signed log offset must be a finite value strictly greater than 0.");
            if (mode == LogOffsetMode.Unsigned && !(other >= 0 && double.IsFinite(other)))
                throw new ArgumentOutOfRangeException(nameof(fixedOtherOffset), other,
                    "Unsigned log offset must be a finite value greater than or equal to 0.");
        }
    }

    private static OffsetProfileReport ProfileCore(
        List<IReadOnlyList<(double x, double y)>> groups,
        LogOffsetMode mode,
        LogOffsetProfileAxis axis,
        double minOffset,
        double maxOffset,
        int gridCount,
        double confidenceLevel,
        double? fixedOtherOffset,
        bool otherAxisIdentity,
        OutOfDomainPoints outOfDomain)
    {
        if (axis == LogOffsetProfileAxis.Joint)
            return ProfileJoint(groups, mode, minOffset, maxOffset, gridCount, confidenceLevel, outOfDomain);

        return ProfileOneAxis(groups, mode, axis, minOffset, maxOffset, gridCount, confidenceLevel,
            fixedOtherOffset, otherAxisIdentity, outOfDomain, profileOther: false);
    }

    private static OffsetProfileReport ProfileJoint(
        List<IReadOnlyList<(double x, double y)>> groups,
        LogOffsetMode mode,
        double minOffset,
        double maxOffset,
        int gridCount,
        double confidenceLevel,
        OutOfDomainPoints outOfDomain)
    {
        if (mode == LogOffsetMode.Unsigned && JointDropWouldChangeSet(groups, minOffset, maxOffset, gridCount, outOfDomain))
            return NanReport();

        var grid = LogGrid(mode, minOffset, maxOffset, gridCount);
        var table = new List<OffsetProfilePoint>(grid.Length * grid.Length);
        var bestEll = double.NegativeInfinity;
        var bestAx = double.NaN;
        var bestAy = double.NaN;
        var anyFinite = false;

        foreach (var ay in grid)
        {
            foreach (var ax in grid)
            {
                var eval = Evaluate(groups, mode, LogOffsetProfileAxis.Joint, ax, ay, outOfDomain);
                table.Add(new OffsetProfilePoint(ay, eval.Rss, eval.Jacobian, eval.LogLikelihood)
                {
                    OffsetX = ax,
                    OffsetY = ay
                });
                if (double.IsFinite(eval.LogLikelihood) && eval.LogLikelihood > bestEll)
                {
                    bestEll = eval.LogLikelihood;
                    bestAx = ax;
                    bestAy = ay;
                    anyFinite = true;
                }
            }
        }

        if (anyFinite)
        {
            (bestAx, bestAy, bestEll) = RefineJoint(groups, mode, bestAx, bestAy, minOffset, maxOffset, outOfDomain);
        }

        var reference = JointTransform(mode, minOffset, minOffset);
        var linear = CompatibleLimit(groups, EvaluateLinearLimit(groups, mode, LogOffsetProfileAxis.Joint, null, true, outOfDomain),
            LinearLimitTransform(mode, LogOffsetProfileAxis.Joint, null, true), reference, outOfDomain);
        var plain = CompatibleLimit(groups, EvaluatePlainLog(groups, mode, LogOffsetProfileAxis.Joint, outOfDomain),
            PlainLogTransform(mode, LogOffsetProfileAxis.Joint, null, true), reference, outOfDomain);
        if (double.IsFinite(plain.LogLikelihood) && plain.LogLikelihood > bestEll)
        {
            bestEll = plain.LogLikelihood;
            bestAx = 0;
            bestAy = 0;
            anyFinite = true;
        }

        if (double.IsFinite(linear.LogLikelihood) && linear.LogLikelihood > bestEll)
        {
            bestEll = linear.LogLikelihood;
            anyFinite = true;
        }

        var profileX = ProfileOneAxis(groups, mode, LogOffsetProfileAxis.X, minOffset, maxOffset, gridCount,
            confidenceLevel, null, true, outOfDomain, profileOther: true);
        var profileY = ProfileOneAxis(groups, mode, LogOffsetProfileAxis.Y, minOffset, maxOffset, gridCount,
            confidenceLevel, null, true, outOfDomain, profileOther: true);

        if (!anyFinite)
        {
            return new OffsetProfileReport
            {
                Points = table,
                LinearLimitLogLikelihood = linear.LogLikelihood,
                PlainLogLogLikelihood = plain.LogLikelihood,
                ProfileX = profileX,
                ProfileY = profileY
            };
        }

        return new OffsetProfileReport
        {
            Points = table,
            BestOffsetX = bestAx,
            BestOffsetY = bestAy,
            BestLogLikelihood = bestEll,
            LinearLimitLogLikelihood = linear.LogLikelihood,
            PlainLogLogLikelihood = plain.LogLikelihood,
            IntervalReachesLinearLimit = ReachesBoundary(bestEll, linear.LogLikelihood, confidenceLevel),
            IntervalReachesPlainLogLimit = ReachesBoundary(bestEll, plain.LogLikelihood, confidenceLevel),
            ProfileX = profileX,
            ProfileY = profileY
        };
    }

    private static OffsetProfileReport ProfileOneAxis(
        List<IReadOnlyList<(double x, double y)>> groups,
        LogOffsetMode mode,
        LogOffsetProfileAxis axis,
        double minOffset,
        double maxOffset,
        int gridCount,
        double confidenceLevel,
        double? fixedOtherOffset,
        bool otherAxisIdentity,
        OutOfDomainPoints outOfDomain,
        bool profileOther)
    {
        if (mode == LogOffsetMode.Unsigned && DropWouldChangeSet(groups, mode, axis, minOffset, maxOffset,
                gridCount, fixedOtherOffset, otherAxisIdentity, outOfDomain, profileOther))
            return NanReport();

        var grid = LogGrid(mode, minOffset, maxOffset, gridCount);
        var table = new OffsetProfilePoint[grid.Length];
        var bestEll = double.NegativeInfinity;
        var bestA = double.NaN;
        var anyFinite = false;

        for (var i = 0; i < grid.Length; i++)
        {
            var a = grid[i];
            var eval = EvaluateProfiled(groups, mode, axis, a, fixedOtherOffset, otherAxisIdentity,
                outOfDomain, profileOther, minOffset, maxOffset);
            table[i] = new OffsetProfilePoint(a, eval.Rss, eval.Jacobian, eval.LogLikelihood);
            if (double.IsFinite(eval.LogLikelihood) && eval.LogLikelihood > bestEll)
            {
                bestEll = eval.LogLikelihood;
                bestA = a;
                anyFinite = true;
            }
        }

        var reference = profileOther
            ? JointTransform(mode, minOffset, minOffset)
            : MakeTransform(mode, axis, minOffset, fixedOtherOffset, otherAxisIdentity);
        var linear = CompatibleLimit(groups,
            EvaluateLinearLimit(groups, mode, axis, fixedOtherOffset, otherAxisIdentity, outOfDomain),
            LinearLimitTransform(mode, axis, fixedOtherOffset, otherAxisIdentity), reference, outOfDomain);
        var plain = CompatibleLimit(groups,
            EvaluatePlainLog(groups, mode, axis, outOfDomain, fixedOtherOffset, otherAxisIdentity),
            PlainLogTransform(mode, axis, fixedOtherOffset, otherAxisIdentity), reference, outOfDomain);

        if (anyFinite)
            (bestA, bestEll) = RefineOneAxis(groups, mode, axis, bestA, minOffset, maxOffset,
                fixedOtherOffset, otherAxisIdentity, outOfDomain, profileOther);

        if (double.IsFinite(plain.LogLikelihood) && (!anyFinite || plain.LogLikelihood >= bestEll - 1e-15))
        {
            bestEll = plain.LogLikelihood;
            bestA = 0;
            anyFinite = true;
        }

        if (!anyFinite)
        {
            return new OffsetProfileReport
            {
                Points = table,
                LinearLimitLogLikelihood = linear.LogLikelihood,
                PlainLogLogLikelihood = plain.LogLikelihood
            };
        }

        var (lower, upper, reachesLinear, reachesPlain) = Interval(groups, mode, axis, bestA, bestEll,
            minOffset, maxOffset, confidenceLevel, linear.LogLikelihood, plain.LogLikelihood,
            fixedOtherOffset, otherAxisIdentity, outOfDomain, profileOther);

        return new OffsetProfileReport
        {
            Points = table,
            BestOffset = bestA,
            BestLogLikelihood = bestEll,
            IntervalLower = lower,
            IntervalUpper = upper,
            LinearLimitLogLikelihood = linear.LogLikelihood,
            PlainLogLogLikelihood = plain.LogLikelihood,
            IntervalReachesLinearLimit = reachesLinear,
            IntervalReachesPlainLogLimit = reachesPlain
        };
    }

    private static bool DropWouldChangeSet(
        List<IReadOnlyList<(double x, double y)>> groups,
        LogOffsetMode mode,
        LogOffsetProfileAxis axis,
        double minOffset,
        double maxOffset,
        int gridCount,
        double? fixedOtherOffset,
        bool otherAxisIdentity,
        OutOfDomainPoints outOfDomain,
        bool profileOther)
    {
        if (outOfDomain != OutOfDomainPoints.Drop)
        {
            // Unsigned Include still requires a common point set when a = 0 is in play: a zero
            // coordinate is valid at a = 2 and invalid at a = 0.
            if (!HasZeroOnTransformedAxis(groups, axis, otherAxisIdentity, fixedOtherOffset))
                return false;
        }

        int? retained = null;
        foreach (var a in CandidateOffsets(mode, minOffset, maxOffset, gridCount))
        {
            var count = RetainedCount(groups, mode, axis, a, fixedOtherOffset, otherAxisIdentity, profileOther);
            if (retained is null)
                retained = count;
            else if (retained != count)
                return true;
        }

        return false;
    }

    private static bool JointDropWouldChangeSet(
        List<IReadOnlyList<(double x, double y)>> groups,
        double minOffset,
        double maxOffset,
        int gridCount,
        OutOfDomainPoints outOfDomain)
    {
        if (outOfDomain != OutOfDomainPoints.Drop && !HasZeroCoordinate(groups))
            return false;

        int? retained = null;
        foreach (var a in CandidateOffsets(LogOffsetMode.Unsigned, minOffset, maxOffset, gridCount))
        {
            var count = 0;
            var transform = JointTransform(LogOffsetMode.Unsigned, a, a);
            foreach (var group in groups)
            {
                foreach (var (x, y) in group)
                {
                    var (tx, ty) = transform.Apply(x, y);
                    if (double.IsFinite(tx) && double.IsFinite(ty))
                        count++;
                }
            }

            if (retained is null)
                retained = count;
            else if (retained != count)
                return true;
        }

        return false;
    }

    private static bool HasZeroCoordinate(List<IReadOnlyList<(double x, double y)>> groups)
    {
        foreach (var group in groups)
        {
            foreach (var (x, y) in group)
            {
                if (x == 0 || y == 0)
                    return true;
            }
        }

        return false;
    }

    private static IEnumerable<double> CandidateOffsets(LogOffsetMode mode, double min, double max, int gridCount)
    {
        if (mode == LogOffsetMode.Unsigned)
            yield return 0;
        foreach (var a in LogGrid(mode, min, max, gridCount))
            yield return a;
    }

    private static bool HasZeroOnTransformedAxis(
        List<IReadOnlyList<(double x, double y)>> groups,
        LogOffsetProfileAxis axis,
        bool otherAxisIdentity,
        double? fixedOtherOffset)
    {
        foreach (var group in groups)
        {
            foreach (var (x, y) in group)
            {
                if (axis != LogOffsetProfileAxis.X && y == 0)
                    return true;
                if (axis != LogOffsetProfileAxis.Y && x == 0 && (!otherAxisIdentity || fixedOtherOffset is not null || axis == LogOffsetProfileAxis.X))
                    return true;
                if (axis == LogOffsetProfileAxis.X && x == 0)
                    return true;
            }
        }

        return false;
    }

    private static int RetainedCount(
        List<IReadOnlyList<(double x, double y)>> groups,
        LogOffsetMode mode,
        LogOffsetProfileAxis axis,
        double a,
        double? fixedOtherOffset,
        bool otherAxisIdentity,
        bool profileOther)
    {
        var transform = MakeTransform(mode, axis, a, fixedOtherOffset, otherAxisIdentity);
        var count = 0;
        foreach (var group in groups)
        {
            foreach (var (x, y) in group)
            {
                var (tx, ty) = transform.Apply(x, y);
                if (double.IsFinite(tx) && double.IsFinite(ty))
                    count++;
            }
        }

        _ = profileOther;
        return count;
    }

    private readonly record struct Eval(double Rss, double Jacobian, double LogLikelihood);

    private static Eval EvaluateProfiled(
        List<IReadOnlyList<(double x, double y)>> groups,
        LogOffsetMode mode,
        LogOffsetProfileAxis axis,
        double a,
        double? fixedOtherOffset,
        bool otherAxisIdentity,
        OutOfDomainPoints outOfDomain,
        bool profileOther,
        double minOffset,
        double maxOffset)
    {
        if (!profileOther)
            return Evaluate(groups, mode, axis, a, fixedOtherOffset, otherAxisIdentity, outOfDomain);

        // Profile likelihood: maximise ℓ over the other offset at this a.
        var grid = LogGrid(mode, minOffset, maxOffset, DefaultOffsetGridCount);
        var best = new Eval(double.NaN, double.NaN, double.NegativeInfinity);
        foreach (var other in grid)
        {
            var eval = axis == LogOffsetProfileAxis.Y
                ? Evaluate(groups, mode, LogOffsetProfileAxis.Joint, other, a, outOfDomain)
                : Evaluate(groups, mode, LogOffsetProfileAxis.Joint, a, other, outOfDomain);
            if (double.IsFinite(eval.LogLikelihood) && eval.LogLikelihood > best.LogLikelihood)
                best = eval;
        }

        if (mode == LogOffsetMode.Unsigned)
        {
            var edge = axis == LogOffsetProfileAxis.Y
                ? Evaluate(groups, mode, LogOffsetProfileAxis.Joint, 0, a, outOfDomain)
                : Evaluate(groups, mode, LogOffsetProfileAxis.Joint, a, 0, outOfDomain);
            if (double.IsFinite(edge.LogLikelihood) && edge.LogLikelihood > best.LogLikelihood)
                best = edge;
        }

        return double.IsFinite(best.LogLikelihood) ? best : new Eval(double.NaN, double.NaN, double.NaN);
    }

    private static Eval Evaluate(
        List<IReadOnlyList<(double x, double y)>> groups,
        LogOffsetMode mode,
        LogOffsetProfileAxis axis,
        double a,
        double? fixedOtherOffset,
        bool otherAxisIdentity,
        OutOfDomainPoints outOfDomain)
    {
        double rss = 0, jac = 0, ell = 0;
        foreach (var group in groups)
        {
            var transform = MakeTransform(mode, axis, a, fixedOtherOffset, otherAxisIdentity);
            var fit = new RegressionPvalue(group.ToList(), transform, outOfDomain);
            if (double.IsNaN(fit.LogLikelihood))
                return new Eval(double.NaN, double.NaN, double.NaN);
            rss += fit.ResidualSumOfSquares;
            jac += fit.JacobianSum;
            ell += fit.LogLikelihood;
        }

        return new Eval(rss, jac, ell);
    }

    private static Eval Evaluate(
        List<IReadOnlyList<(double x, double y)>> groups,
        LogOffsetMode mode,
        LogOffsetProfileAxis axis,
        double ax,
        double ay,
        OutOfDomainPoints outOfDomain)
    {
        _ = axis;
        double rss = 0, jac = 0, ell = 0;
        var transform = mode == LogOffsetMode.Signed
            ? CurveTransform.SignedLogXY(ax, ay)
            : CurveTransform.UnsignedLogXY(ax, ay);
        foreach (var group in groups)
        {
            var fit = new RegressionPvalue(group.ToList(), transform, outOfDomain);
            if (double.IsNaN(fit.LogLikelihood))
                return new Eval(double.NaN, double.NaN, double.NaN);
            rss += fit.ResidualSumOfSquares;
            jac += fit.JacobianSum;
            ell += fit.LogLikelihood;
        }

        return new Eval(rss, jac, ell);
    }

    private static Eval EvaluateLinearLimit(
        List<IReadOnlyList<(double x, double y)>> groups,
        LogOffsetMode mode,
        LogOffsetProfileAxis axis,
        double? fixedOtherOffset,
        bool otherAxisIdentity,
        OutOfDomainPoints outOfDomain)
        => EvaluateTransform(groups, LinearLimitTransform(mode, axis, fixedOtherOffset, otherAxisIdentity), outOfDomain);

    private static CurveTransform LinearLimitTransform(
        LogOffsetMode mode,
        LogOffsetProfileAxis axis,
        double? fixedOtherOffset,
        bool otherAxisIdentity)
    {
        _ = otherAxisIdentity;
        if (axis == LogOffsetProfileAxis.Joint)
            return CurveTransform.Linear;
        if (axis == LogOffsetProfileAxis.Y)
        {
            if (fixedOtherOffset is double ax)
                return mode == LogOffsetMode.Signed ? CurveTransform.SignedLogX(ax) : CurveTransform.UnsignedLogX(ax);
            return CurveTransform.Linear;
        }

        if (fixedOtherOffset is double ay)
            return mode == LogOffsetMode.Signed ? CurveTransform.SignedLogY(ay) : CurveTransform.UnsignedLogY(ay);
        return CurveTransform.Linear;
    }

    private static Eval EvaluatePlainLog(
        List<IReadOnlyList<(double x, double y)>> groups,
        LogOffsetMode mode,
        LogOffsetProfileAxis axis,
        OutOfDomainPoints outOfDomain,
        double? fixedOtherOffset = null,
        bool otherAxisIdentity = true)
    {
        if (!PlainLogAxesPositive(groups, axis, fixedOtherOffset, otherAxisIdentity))
            return new Eval(double.NaN, double.NaN, double.NaN);

        return EvaluateTransform(groups, PlainLogTransform(mode, axis, fixedOtherOffset, otherAxisIdentity), outOfDomain);
    }

    /// <summary>
    ///     Plain ln is defined only for w &gt; 0. Check every axis that takes the a → 0 edge.
    ///     A held signed offset keeps negatives; a held unsigned offset is left to the transform.
    /// </summary>
    private static bool PlainLogAxesPositive(
        List<IReadOnlyList<(double x, double y)>> groups,
        LogOffsetProfileAxis axis,
        double? fixedOtherOffset,
        bool otherAxisIdentity)
    {
        var plainX = axis != LogOffsetProfileAxis.Y
                     || (fixedOtherOffset is null && !otherAxisIdentity);
        var plainY = axis != LogOffsetProfileAxis.X
                     || (fixedOtherOffset is null && !otherAxisIdentity);

        foreach (var group in groups)
        {
            foreach (var (x, y) in group)
            {
                if (plainX && !(x > 0))
                    return false;
                if (plainY && !(y > 0))
                    return false;
            }
        }

        return true;
    }

    private static CurveTransform PlainLogTransform(
        LogOffsetMode mode,
        LogOffsetProfileAxis axis,
        double? fixedOtherOffset,
        bool otherAxisIdentity)
    {
        var signed = mode == LogOffsetMode.Signed;
        if (axis == LogOffsetProfileAxis.Joint
            || (fixedOtherOffset is null && !otherAxisIdentity))
            return CurveTransform.UnsignedLogXY(0, 0);

        if (axis == LogOffsetProfileAxis.Y)
        {
            if (fixedOtherOffset is double ax)
                return signed ? SignedXPlusPlainLnY(ax) : CurveTransform.UnsignedLogXY(ax, 0);
            return CurveTransform.UnsignedLogY(0);
        }

        if (fixedOtherOffset is double ay)
            return signed ? PlainLnXPlusSignedY(ay) : CurveTransform.UnsignedLogXY(0, ay);
        return CurveTransform.UnsignedLogX(0);
    }

    private static CurveTransform SignedXPlusPlainLnY(double ax)
    {
        var sx = CurveTransform.SignedLogX(ax);
        return new CurveTransform(
            sx.Name + "+plain-log-y",
            w => sx.Apply(w, 1.0).x,
            PlainLn,
            sx.InverseX,
            Math.Exp,
            ReciprocalPositive);
    }

    private static CurveTransform PlainLnXPlusSignedY(double ay)
    {
        var sy = CurveTransform.SignedLogY(ay);
        return new CurveTransform(
            "plain-log-x+" + sy.Name,
            PlainLn,
            w => sy.Apply(1.0, w).y,
            Math.Exp,
            sy.InverseY,
            sy.DerivY);
    }

    private static double PlainLn(double w) => w > 0 ? Math.Log(w) : double.NaN;

    private static double ReciprocalPositive(double w) => w > 0 ? 1.0 / w : double.NaN;

    private static CurveTransform JointTransform(LogOffsetMode mode, double ax, double ay)
        => mode == LogOffsetMode.Signed ? CurveTransform.SignedLogXY(ax, ay) : CurveTransform.UnsignedLogXY(ax, ay);

    /// <summary>
    ///     ℓ may be ranked only on the same original points. A limit that would keep a different
    ///     retained set is reported as NaN and is not selected.
    /// </summary>
    private static Eval CompatibleLimit(
        List<IReadOnlyList<(double x, double y)>> groups,
        Eval eval,
        CurveTransform candidate,
        CurveTransform reference,
        OutOfDomainPoints outOfDomain)
    {
        if (double.IsNaN(eval.LogLikelihood))
            return eval;
        return SameRetainedPoints(groups, candidate, reference, outOfDomain)
            ? eval
            : new Eval(double.NaN, double.NaN, double.NaN);
    }

    private static bool SameRetainedPoints(
        List<IReadOnlyList<(double x, double y)>> groups,
        CurveTransform candidate,
        CurveTransform reference,
        OutOfDomainPoints outOfDomain)
    {
        if (outOfDomain != OutOfDomainPoints.Drop)
            return true;

        for (var g = 0; g < groups.Count; g++)
        {
            var left = RetainedOriginalPoints(groups[g], candidate);
            var right = RetainedOriginalPoints(groups[g], reference);
            if (left.Count != right.Count)
                return false;
            for (var i = 0; i < left.Count; i++)
            {
                if (left[i].x != right[i].x || left[i].y != right[i].y)
                    return false;
            }
        }

        return true;
    }

    private static List<(double x, double y)> RetainedOriginalPoints(
        IReadOnlyList<(double x, double y)> group, CurveTransform transform)
    {
        var kept = new List<(double x, double y)>(group.Count);
        foreach (var (x, y) in group)
        {
            var (tx, ty) = transform.Apply(x, y);
            if (double.IsFinite(tx) && double.IsFinite(ty))
                kept.Add((x, y));
        }

        return kept;
    }

    private static Eval EvaluateTransform(
        List<IReadOnlyList<(double x, double y)>> groups, CurveTransform transform, OutOfDomainPoints outOfDomain)
    {
        double rss = 0, jac = 0, ell = 0;
        foreach (var group in groups)
        {
            var fit = new RegressionPvalue(group.ToList(), transform, outOfDomain);
            if (double.IsNaN(fit.LogLikelihood))
                return new Eval(double.NaN, double.NaN, double.NaN);
            rss += fit.ResidualSumOfSquares;
            jac += fit.JacobianSum;
            ell += fit.LogLikelihood;
        }

        return new Eval(rss, jac, ell);
    }

    private static CurveTransform MakeTransform(
        LogOffsetMode mode, LogOffsetProfileAxis axis, double a,
        double? fixedOtherOffset, bool otherAxisIdentity)
    {
        var signed = mode == LogOffsetMode.Signed;
        if (axis == LogOffsetProfileAxis.Y)
        {
            if (fixedOtherOffset is double ax)
                return signed ? CurveTransform.SignedLogXY(ax, a) : CurveTransform.UnsignedLogXY(ax, a);
            if (!otherAxisIdentity)
                return signed ? CurveTransform.SignedLogXY(a) : CurveTransform.UnsignedLogXY(a);
            return signed ? CurveTransform.SignedLogY(a) : CurveTransform.UnsignedLogY(a);
        }

        if (axis == LogOffsetProfileAxis.X)
        {
            if (fixedOtherOffset is double ay)
                return signed ? CurveTransform.SignedLogXY(a, ay) : CurveTransform.UnsignedLogXY(a, ay);
            if (!otherAxisIdentity)
                return signed ? CurveTransform.SignedLogXY(a) : CurveTransform.UnsignedLogXY(a);
            return signed ? CurveTransform.SignedLogX(a) : CurveTransform.UnsignedLogX(a);
        }

        return signed ? CurveTransform.SignedLogXY(a, a) : CurveTransform.UnsignedLogXY(a, a);
    }

    private static double[] LogGrid(LogOffsetMode mode, double minOffset, double maxOffset, int gridCount)
    {
        var grid = new double[gridCount];
        var lo = minOffset;
        if (mode == LogOffsetMode.Unsigned && lo == 0)
            lo = Math.Min(maxOffset, 1e-8);
        if (!(lo > 0))
            lo = maxOffset / Math.Pow(10, gridCount);

        var logLo = Math.Log(lo);
        var logHi = Math.Log(maxOffset);
        for (var i = 0; i < gridCount; i++)
            grid[i] = Math.Exp(logLo + (logHi - logLo) * i / (gridCount - 1));
        grid[0] = minOffset == 0 ? lo : minOffset;
        grid[^1] = maxOffset;
        return grid;
    }

    private static (double a, double ell) RefineOneAxis(
        List<IReadOnlyList<(double x, double y)>> groups,
        LogOffsetMode mode,
        LogOffsetProfileAxis axis,
        double start,
        double minOffset,
        double maxOffset,
        double? fixedOtherOffset,
        bool otherAxisIdentity,
        OutOfDomainPoints outOfDomain,
        bool profileOther)
    {
        double F(double a) => EvaluateProfiled(groups, mode, axis, a, fixedOtherOffset, otherAxisIdentity,
            outOfDomain, profileOther, minOffset, maxOffset).LogLikelihood;

        var lo = minOffset;
        if (mode == LogOffsetMode.Unsigned && lo == 0)
            lo = Math.Min(maxOffset, 1e-12);
        if (!(start > 0))
            start = lo;

        var bestA = start;
        var bestEll = F(start);
        // Golden section on ln a.
        var left = Math.Log(lo);
        var right = Math.Log(maxOffset);
        const double phi = 0.6180339887498949;
        var x1 = right - phi * (right - left);
        var x2 = left + phi * (right - left);
        var f1 = F(Math.Exp(x1));
        var f2 = F(Math.Exp(x2));
        for (var i = 0; i < 80; i++)
        {
            if (f1 < f2)
            {
                left = x1;
                x1 = x2;
                f1 = f2;
                x2 = left + phi * (right - left);
                f2 = F(Math.Exp(x2));
            }
            else
            {
                right = x2;
                x2 = x1;
                f2 = f1;
                x1 = right - phi * (right - left);
                f1 = F(Math.Exp(x1));
            }
        }

        var mid = Math.Exp(0.5 * (left + right));
        var midEll = F(mid);
        if (double.IsFinite(midEll) && midEll > bestEll)
        {
            bestA = mid;
            bestEll = midEll;
        }

        var loEll = F(lo);
        if (double.IsFinite(loEll) && loEll > bestEll)
        {
            bestA = minOffset == 0 ? 0 : lo;
            bestEll = loEll;
        }

        var hiEll = F(maxOffset);
        if (double.IsFinite(hiEll) && hiEll > bestEll)
        {
            bestA = maxOffset;
            bestEll = hiEll;
        }

        return (bestA, bestEll);
    }

    private static (double ax, double ay, double ell) RefineJoint(
        List<IReadOnlyList<(double x, double y)>> groups,
        LogOffsetMode mode,
        double ax,
        double ay,
        double minOffset,
        double maxOffset,
        OutOfDomainPoints outOfDomain)
    {
        var bestEll = Evaluate(groups, mode, LogOffsetProfileAxis.Joint, ax, ay, outOfDomain).LogLikelihood;
        for (var pass = 0; pass < 4; pass++)
        {
            var holdY = ay;
            (ax, _) = RefineOneAxis(groups, mode, LogOffsetProfileAxis.X, ax, minOffset, maxOffset,
                holdY, false, outOfDomain, false);
            var holdX = ax;
            (ay, bestEll) = RefineOneAxis(groups, mode, LogOffsetProfileAxis.Y, ay, minOffset, maxOffset,
                holdX, false, outOfDomain, false);
        }

        return (ax, ay, bestEll);
    }

    private static (double lower, double upper, bool reachesLinear, bool reachesPlain) Interval(
        List<IReadOnlyList<(double x, double y)>> groups,
        LogOffsetMode mode,
        LogOffsetProfileAxis axis,
        double bestA,
        double bestEll,
        double minOffset,
        double maxOffset,
        double confidenceLevel,
        double linearEll,
        double plainEll,
        double? fixedOtherOffset,
        bool otherAxisIdentity,
        OutOfDomainPoints outOfDomain,
        bool profileOther)
    {
        if (!(confidenceLevel > 0 && confidenceLevel < 1))
            return (double.NaN, double.NaN, false, false);

        var interior = ChiSquared.InvCDF(1, confidenceLevel);
        var twiceLinear = TwiceDelta(bestEll, linearEll);
        var twicePlain = TwiceDelta(bestEll, plainEll);
        var reachesLinear = twiceLinear <= BoundaryCutoff(confidenceLevel);
        var reachesPlain = twicePlain <= BoundaryCutoff(confidenceLevel);

        double Ell(double a) => EvaluateProfiled(groups, mode, axis, a, fixedOtherOffset, otherAxisIdentity,
            outOfDomain, profileOther, minOffset, maxOffset).LogLikelihood;

        double lower;
        if (reachesPlain || twicePlain <= interior)
            lower = 0;
        else
            lower = FindCrossing(Ell, bestA, bestEll, interior, towardZero: true, minOffset, maxOffset);

        double upper;
        if (twiceLinear <= interior)
            upper = double.PositiveInfinity;
        else
            upper = FindCrossing(Ell, bestA, bestEll, interior, towardZero: false, minOffset, maxOffset);

        return (lower, upper, reachesLinear, reachesPlain);
    }

    private static double FindCrossing(Func<double, double> ell, double bestA, double bestEll, double cutoff,
        bool towardZero, double minOffset, double maxOffset)
    {
        var start = bestA > 0 ? bestA : Math.Max(minOffset, 1e-12);
        var end = towardZero ? Math.Max(minOffset, 1e-16) : Math.Max(maxOffset, start * 1e6);
        if (!towardZero && TwiceDelta(bestEll, ell(end)) <= cutoff)
        {
            // Still inside at maxOffset: expand until the interior cutoff is crossed or we are huge.
            for (var i = 0; i < 40 && TwiceDelta(bestEll, ell(end)) <= cutoff; i++)
                end *= 10;
            if (TwiceDelta(bestEll, ell(end)) <= cutoff)
                return end;
        }

        var lo = Math.Min(start, end);
        var hi = Math.Max(start, end);
        for (var i = 0; i < 80; i++)
        {
            var mid = Math.Exp(0.5 * (Math.Log(lo) + Math.Log(hi)));
            var inside = TwiceDelta(bestEll, ell(mid)) <= cutoff;
            if (towardZero)
            {
                if (inside) hi = mid;
                else lo = mid;
            }
            else
            {
                if (inside) lo = mid;
                else hi = mid;
            }
        }

        return towardZero ? hi : lo;
    }

    private static double TwiceDelta(double best, double other)
    {
        if (!double.IsFinite(best) || !double.IsFinite(other))
            return double.PositiveInfinity;
        return 2.0 * (best - other);
    }

    private static bool ReachesBoundary(double best, double limit, double confidenceLevel)
    {
        if (!(confidenceLevel > 0 && confidenceLevel < 1))
            return false;
        return TwiceDelta(best, limit) <= BoundaryCutoff(confidenceLevel);
    }

    /// <summary>
    ///     50:50 mixture of χ²₀ and χ²₁: the level-α cutoff is the χ²₁ quantile at 2α − 1.
    ///     At 95% that is the 90% point, 2.70554345 ≈ 2.71.
    /// </summary>
    private static double BoundaryCutoff(double confidenceLevel)
    {
        var q = 2.0 * confidenceLevel - 1.0;
        if (!(q > 0 && q < 1))
            return double.NaN;
        return ChiSquared.InvCDF(1, q);
    }

    private static OffsetProfileReport NanReport() => new();
}

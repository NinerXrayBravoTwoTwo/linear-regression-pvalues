namespace LinearRegression;

/// <summary>
///     The curve a regression fits, after the TI-58/59 <i>Applied Statistics</i> (1977) program ST-12 Bivariate
///     Data Transforms. Each built-in curve becomes a straight line after transforming x, y or both, and the usual
///     least-squares line is then fitted to the transformed points. See docs/MATH.md, "Curve fits".
/// </summary>
public enum CurveFit
{
    /// <summary>Straight line y = b + m·x. No transform; this is the default and the behavior of every
    ///     constructor that takes no curve.</summary>
    Linear = 0,

    /// <summary>Exponential y = b·e^(m·x), fitted as ln y = ln b + m·x on the points (x, ln y).
    ///     Needs y &gt; 0.</summary>
    Exponential = 1,

    /// <summary>Power y = b·x^m, fitted as ln y = ln b + m·ln x on the points (ln x, ln y).
    ///     Needs x &gt; 0 and y &gt; 0.</summary>
    Power = 2,

    /// <summary>Logarithmic y = b + m·ln x, fitted on the points (ln x, y). Needs x &gt; 0.</summary>
    Logarithmic = 3,

    /// <summary>Caller-supplied transforms (a <see cref="CurveTransform" /> built with its public
    ///     constructor), like TI's user-defined f(x) and g(y) under labels A′ and B′. Reported by
    ///     <see cref="Regression.Curve" />; not accepted by the constructors that take a <see cref="CurveFit" />.</summary>
    Custom = 4
}

/// <summary>
///     The pair of transforms x′ = f(x), y′ = g(y) applied to every point before it reaches the running sums,
///     with optional inverses used to convert predictions back to original units. Use the built-in
///     <see cref="Exponential" />, <see cref="Power" /> and <see cref="Logarithmic" /> instances (or
///     <see cref="For" />), the named log-offset factories (<see cref="SignedLogX" />,
///     <see cref="SignedLogY" />, <see cref="SignedLogXY(double)" />, <see cref="SignedLogXY(double, double)" />,
///     <see cref="UnsignedLogX" />, <see cref="UnsignedLogY" />, <see cref="UnsignedLogXY(double)" />,
///     <see cref="UnsignedLogXY(double, double)" />), or the public constructor for your
///     own transforms.
/// </summary>
/// <remarks>
///     <para>
///     Domain: the built-in curves use ln, which is only defined for values &gt; 0. A value ≤ 0 (or NaN)
///     transforms to <see cref="double.NaN" />. On <see cref="Regression" /> that point makes the affected
///     statistics NaN. On <see cref="RegressionPvalue" /> the same is the default
///     (<see cref="OutOfDomainPoints.Include" />); <see cref="OutOfDomainPoints.Drop" /> leaves the point
///     out of the fit instead. Nothing throws.
///     </para>
///     <para>
///     <see cref="IsCompatibleWith" /> is the rule slope comparison uses. It is not
///     <see cref="object.Equals(object)" />: <c>==</c> stays reference equality. Two built-in transforms
///     match when <see cref="Curve" /> is the same value. Two <see cref="CurveFit.Custom" /> transforms
///     match when both <see cref="Name" /> values are non-empty and ordinally equal (case-sensitive, not
///     trimmed). If either custom name is empty, they match only when they are the same instance.
///     A custom transform never matches a built-in curve, even when its name is that curve's
///     <see cref="Name" />.
///     </para>
/// </remarks>
public sealed partial class CurveTransform
{
    private static double Identity(double v) => v;

    private static double One(double _) => 1.0;

    /// <summary>Natural log that returns NaN (not −∞) for 0 and NaN for negative values.</summary>
    private static double Ln(double v) => v > 0 ? Math.Log(v) : double.NaN;

    private static double ReciprocalY(double y) => y > 0 ? 1.0 / y : double.NaN;

    private CurveTransform(CurveFit curve, string name, Func<double, double> x, Func<double, double> y,
        Func<double, double> inverseX, Func<double, double> inverseY, Func<double, double> derivY)
    {
        Curve = curve;
        Name = name;
        X = x;
        Y = y;
        InverseX = inverseX;
        InverseY = inverseY;
        DerivY = derivY;
        IsIdentity = curve == CurveFit.Linear;
        TransformsY = curve is CurveFit.Exponential or CurveFit.Power;
    }

    /// <summary>
    ///     Custom transforms, like TI's user-defined f(x) and g(y). Each point (x, y) is entered as
    ///     (<paramref name="x" />(x), <paramref name="y" />(y)). <see cref="Name" /> is empty, so slope
    ///     comparison treats this instance as compatible only with itself
    ///     (<see cref="IsCompatibleWith" />).
    /// </summary>
    /// <param name="x">Transform for x, f(x). Null means no transform (identity, with identity inverse).</param>
    /// <param name="y">Transform for y, g(y). Null means no transform (identity, with identity inverse).</param>
    /// <param name="inverseX">Inverse of <paramref name="x" />, used by <see cref="Regression.PredictX" />.
    ///     When null (and <paramref name="x" /> is not null), <see cref="Regression.PredictX" /> returns NaN.</param>
    /// <param name="inverseY">Inverse of <paramref name="y" />, used by <see cref="Regression.PredictY" /> and
    ///     the curve intervals. When null (and <paramref name="y" /> is not null), those return NaN. It must be
    ///     monotone for the back-transformed intervals to be valid.</param>
    /// <remarks>
    ///     A transform may return NaN or ±∞ for values outside its domain. With
    ///     <see cref="OutOfDomainPoints.Include" /> (the default) that point makes the statistics NaN; with
    ///     <see cref="OutOfDomainPoints.Drop" /> it is left out of the fit. The functions should be pure
    ///     (same output for the same input), because <see cref="Regression.Dec(double, double)" />
    ///     re-applies them to remove a point.
    ///     When <paramref name="y" /> is null, y is the identity and <see cref="DerivY" /> is y ↦ 1.
    ///     When <paramref name="y" /> is supplied, <see cref="DerivY" /> is null unless the overload that
    ///     takes <c>derivY</c> is used.
    /// </remarks>
    public CurveTransform(Func<double, double>? x, Func<double, double>? y,
        Func<double, double>? inverseX = null, Func<double, double>? inverseY = null)
        : this(null, x, y, inverseX, inverseY, null)
    {
    }

    /// <summary>
    ///     Custom transforms with the derivative of y, T′(y) in original units, used by
    ///     <see cref="RegressionPvalue.LogLikelihood" />.
    /// </summary>
    /// <param name="x">Transform for x, f(x). Null means identity.</param>
    /// <param name="y">Transform for y, g(y). Null means identity.</param>
    /// <param name="inverseX">Inverse of <paramref name="x" />.</param>
    /// <param name="inverseY">Inverse of <paramref name="y" />.</param>
    /// <param name="derivY">T′(y). Null leaves <see cref="DerivY" /> null when y is supplied.</param>
    public CurveTransform(Func<double, double>? x, Func<double, double>? y,
        Func<double, double>? inverseX, Func<double, double>? inverseY, Func<double, double>? derivY)
        : this(null, x, y, inverseX, inverseY, derivY)
    {
    }

    /// <summary>
    ///     Custom transforms with a name, so two separately built instances can be compared as the same
    ///     curve. See <see cref="IsCompatibleWith" />. An empty or null <paramref name="name" /> is unnamed
    ///     and matches only by reference, the same as the unnamed constructor.
    /// </summary>
    /// <param name="name">Ordinal name used to match another custom transform. Not trimmed.</param>
    /// <param name="x">Transform for x, f(x). Null means identity.</param>
    /// <param name="y">Transform for y, g(y). Null means identity.</param>
    /// <param name="inverseX">Inverse of <paramref name="x" />. See the unnamed constructor.</param>
    /// <param name="inverseY">Inverse of <paramref name="y" />. See the unnamed constructor.</param>
    public CurveTransform(string? name, Func<double, double>? x, Func<double, double>? y,
        Func<double, double>? inverseX = null, Func<double, double>? inverseY = null)
        : this(name, x, y, inverseX, inverseY, null)
    {
    }

    /// <summary>
    ///     Named custom transforms with the derivative of y. See
    ///     <see cref="CurveTransform(Func{double, double}?, Func{double, double}?, Func{double, double}?, Func{double, double}?, Func{double, double}?)" />.
    /// </summary>
    public CurveTransform(string? name, Func<double, double>? x, Func<double, double>? y,
        Func<double, double>? inverseX, Func<double, double>? inverseY, Func<double, double>? derivY)
    {
        Curve = CurveFit.Custom;
        Name = string.IsNullOrEmpty(name) ? "" : name;
        X = x ?? Identity;
        Y = y ?? Identity;
        InverseX = x is null ? Identity : inverseX;
        InverseY = y is null ? Identity : inverseY;
        DerivY = y is null ? One : derivY;
        IsIdentity = false;
        TransformsY = y is not null;
    }

    /// <summary>No transform: y = b + m·x. <see cref="Name" /> is <c>Linear</c>.</summary>
    public static CurveTransform Linear { get; } = new(CurveFit.Linear, "Linear", Identity, Identity, Identity, Identity, One);

    /// <summary>y = b·e^(m·x): points (x, ln y); predictions back-transformed with exp.
    ///     <see cref="Name" /> is <c>Exponential</c>.</summary>
    public static CurveTransform Exponential { get; } = new(CurveFit.Exponential, "Exponential", Identity, Ln, Identity, Math.Exp, ReciprocalY);

    /// <summary>y = b·x^m: points (ln x, ln y); predictions back-transformed with exp.
    ///     <see cref="Name" /> is <c>Power</c>.</summary>
    public static CurveTransform Power { get; } = new(CurveFit.Power, "Power", Ln, Ln, Math.Exp, Math.Exp, ReciprocalY);

    /// <summary>y = b + m·ln x: points (ln x, y); x predictions back-transformed with exp.
    ///     <see cref="Name" /> is <c>Logarithmic</c>.</summary>
    public static CurveTransform Logarithmic { get; } = new(CurveFit.Logarithmic, "Logarithmic", Ln, Identity, Math.Exp, Identity, One);

    /// <summary>The built-in transform for a <see cref="CurveFit" />.</summary>
    /// <param name="curve">Linear, Exponential, Power or Logarithmic.</param>
    /// <returns>The shared built-in instance.</returns>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="curve" /> is <see cref="CurveFit.Custom" />
    ///     or not a defined value; use the public constructor for custom transforms.</exception>
    public static CurveTransform For(CurveFit curve) => curve switch
    {
        CurveFit.Linear => Linear,
        CurveFit.Exponential => Exponential,
        CurveFit.Power => Power,
        CurveFit.Logarithmic => Logarithmic,
        _ => throw new ArgumentOutOfRangeException(nameof(curve), curve,
            "Use the CurveTransform constructor for custom transforms.")
    };

    /// <summary>Which curve this is; <see cref="CurveFit.Custom" /> for caller-supplied transforms.</summary>
    public CurveFit Curve { get; }

    /// <summary>
    ///     Canonical name of a built-in transform (<c>Linear</c>, <c>Exponential</c>, <c>Power</c>,
    ///     <c>Logarithmic</c>), the name passed to the named custom constructor, or <c>""</c> when the
    ///     custom transform was built without a name. Slope comparison matches custom transforms by this
    ///     string when it is non-empty (<see cref="IsCompatibleWith" />).
    /// </summary>
    public string Name { get; }

    /// <summary>
    ///     True when two transforms are the same curve for a slope comparison.
    ///     Built-in curves match on <see cref="Curve"/>. Custom curves match on a shared non-empty
    ///     <see cref="Name"/> (ordinal, case-sensitive), or on reference equality when either name is empty.
    ///     A null <paramref name="other"/> is not compatible. Never throws.
    /// </summary>
    public bool IsCompatibleWith(CurveTransform? other)
    {
        if (other is null || Curve != other.Curve)
            return false;
        if (Curve != CurveFit.Custom)
            return true;
        if (!string.IsNullOrEmpty(Name) && !string.IsNullOrEmpty(other.Name))
            return string.Equals(Name, other.Name, StringComparison.Ordinal);
        return ReferenceEquals(this, other);
    }

    /// <summary>Transform applied to x before fitting, f(x).</summary>
    public Func<double, double> X { get; }

    /// <summary>Transform applied to y before fitting, g(y).</summary>
    public Func<double, double> Y { get; }

    /// <summary>Inverse of <see cref="X" />, or null when not supplied.</summary>
    public Func<double, double>? InverseX { get; }

    /// <summary>Inverse of <see cref="Y" />, or null when not supplied.</summary>
    public Func<double, double>? InverseY { get; }

    /// <summary>
    ///     Derivative of <see cref="Y" />, T′(y) in original units, or null when a custom y map was
    ///     supplied without a derivative. The fit uses ln|T′(y)|. Built-in curves and the named
    ///     log-offset factories fill this. A custom transform with y identity has DerivY y ↦ 1.
    /// </summary>
    public Func<double, double>? DerivY { get; }

    /// <summary>True only for <see cref="Linear" />; Add and Dec then skip the transform entirely.</summary>
    internal bool IsIdentity { get; }

    /// <summary>True when y is transformed. A sums-only fit then has no original y and a NaN Jacobian.</summary>
    internal bool TransformsY { get; }

    /// <summary>Transform one raw point.</summary>
    /// <param name="x">Raw x.</param>
    /// <param name="y">Raw y.</param>
    /// <returns>(f(x), g(y)).</returns>
    public (double x, double y) Apply(double x, double y) => (X(x), Y(y));
}

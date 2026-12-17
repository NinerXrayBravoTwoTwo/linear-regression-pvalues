// Span overloads: build a regression from two parallel arrays or spans (xs[i], ys[i]) without allocating a tuple
// list first. Results equal the table-based constructors exactly: the same Add path processes the same values in order.
namespace LinearRegression;

public partial class Regression
{
    /// <summary>
    ///     Initialize a regression from parallel spans: the points are (<paramref name="xs" />[i],
    ///     <paramref name="ys" />[i]), added in order with <see cref="Add(double, double)" />. The result equals
    ///     <c>new Regression(list)</c> built from the same pairs. Only the running sums are kept.
    /// </summary>
    /// <param name="xs">The x values.</param>
    /// <param name="ys">The y values, the same length as <paramref name="xs" />.</param>
    /// <exception cref="ArgumentException"><paramref name="xs" /> and <paramref name="ys" /> differ in length.</exception>
    public Regression(ReadOnlySpan<double> xs, ReadOnlySpan<double> ys) : this()
    {
        AddRange(xs, ys);
    }

    /// <summary>
    ///     Initialize a regression that fits <paramref name="curve" /> to the raw points
    ///     (<paramref name="xs" />[i], <paramref name="ys" />[i]), in original units.
    /// </summary>
    /// <param name="xs">The raw x values.</param>
    /// <param name="ys">The raw y values, the same length as <paramref name="xs" />.</param>
    /// <param name="curve">Linear, Exponential, Power or Logarithmic.</param>
    /// <exception cref="ArgumentException"><paramref name="xs" /> and <paramref name="ys" /> differ in length.</exception>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="curve" /> is <see cref="CurveFit.Custom" />
    ///     or undefined.</exception>
    public Regression(ReadOnlySpan<double> xs, ReadOnlySpan<double> ys, CurveFit curve)
        : this(CurveTransform.For(curve))
    {
        AddRange(xs, ys);
    }

    /// <summary>
    ///     Initialize a regression that applies <paramref name="transform" /> to each raw point
    ///     (<paramref name="xs" />[i], <paramref name="ys" />[i]).
    /// </summary>
    /// <param name="xs">The raw x values.</param>
    /// <param name="ys">The raw y values, the same length as <paramref name="xs" />.</param>
    /// <param name="transform">The transforms to apply (built-in or custom).</param>
    /// <exception cref="ArgumentException"><paramref name="xs" /> and <paramref name="ys" /> differ in length.</exception>
    public Regression(ReadOnlySpan<double> xs, ReadOnlySpan<double> ys, CurveTransform transform) : this(transform)
    {
        AddRange(xs, ys);
    }

    /// <summary>
    ///     Add the points (<paramref name="xs" />[i], <paramref name="ys" />[i]) in order, the same as calling
    ///     <see cref="Add(double, double)" /> for each pair. On a <see cref="RegressionPvalue" /> the points are also
    ///     stored, in the same form as <see cref="Add(double, double)" /> stores them.
    /// </summary>
    /// <param name="xs">The x values (raw, when a curve is in use).</param>
    /// <param name="ys">The y values, the same length as <paramref name="xs" />.</param>
    /// <exception cref="ArgumentException"><paramref name="xs" /> and <paramref name="ys" /> differ in length. Nothing
    ///     is added in that case.</exception>
    public void AddRange(ReadOnlySpan<double> xs, ReadOnlySpan<double> ys)
    {
        if (xs.Length != ys.Length)
            throw new ArgumentException($"xs and ys must have the same length (xs: {xs.Length}, ys: {ys.Length}).", nameof(ys));

        for (var i = 0; i < xs.Length; i++) Add(xs[i], ys[i]);
    }
}

public partial class RegressionPvalue
{
    /// <summary>
    ///     Initialize an instance from parallel spans: the points are (<paramref name="xs" />[i],
    ///     <paramref name="ys" />[i]). Every result equals <c>new RegressionPvalue(list)</c> built from the same pairs.
    /// </summary>
    /// <param name="xs">The x values.</param>
    /// <param name="ys">The y values, the same length as <paramref name="xs" />.</param>
    /// <param name="outOfDomain">What to do with a point whose coordinates are not both finite. The default keeps it.</param>
    /// <exception cref="ArgumentException"><paramref name="xs" /> and <paramref name="ys" /> differ in length.</exception>
    public RegressionPvalue(ReadOnlySpan<double> xs, ReadOnlySpan<double> ys,
        OutOfDomainPoints outOfDomain = OutOfDomainPoints.Include)
    {
        SetOutOfDomain(outOfDomain);
        AddPoints(xs, ys);
    }

    /// <summary>
    ///     Initialize an instance with ids from parallel spans: the points are (<paramref name="xs" />[i],
    ///     <paramref name="ys" />[i]) with id <paramref name="ids" />[i]. Equals the (id, x, y) list constructor.
    /// </summary>
    /// <param name="ids">One id per point. Ids need not be unique.</param>
    /// <param name="xs">The x values, the same length as <paramref name="ids" />.</param>
    /// <param name="ys">The y values, the same length as <paramref name="xs" />.</param>
    /// <param name="outOfDomain">What to do with a point whose coordinates are not both finite. The default keeps it.</param>
    /// <exception cref="ArgumentException">The three spans differ in length.</exception>
    public RegressionPvalue(ReadOnlySpan<string> ids, ReadOnlySpan<double> xs, ReadOnlySpan<double> ys,
        OutOfDomainPoints outOfDomain = OutOfDomainPoints.Include)
    {
        SetOutOfDomain(outOfDomain);
        AddPoints(ids, xs, ys);
    }

    /// <summary>
    ///     Initialize an instance that fits <paramref name="curve" /> to the raw points
    ///     (<paramref name="xs" />[i], <paramref name="ys" />[i]). <see cref="DataPoints" /> holds the transformed
    ///     points, as for the list constructor.
    /// </summary>
    /// <param name="xs">The raw x values.</param>
    /// <param name="ys">The raw y values, the same length as <paramref name="xs" />.</param>
    /// <param name="curve">Linear, Exponential, Power or Logarithmic.</param>
    /// <param name="outOfDomain">What to do with a point outside the transform's domain. The default keeps it.</param>
    /// <exception cref="ArgumentException"><paramref name="xs" /> and <paramref name="ys" /> differ in length.</exception>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="curve" /> is <see cref="CurveFit.Custom" />
    ///     or undefined.</exception>
    public RegressionPvalue(ReadOnlySpan<double> xs, ReadOnlySpan<double> ys, CurveFit curve,
        OutOfDomainPoints outOfDomain = OutOfDomainPoints.Include)
        : this(CurveTransform.For(curve), outOfDomain)
    {
        AddPoints(xs, ys);
    }

    /// <summary>
    ///     Initialize an instance that applies <paramref name="transform" /> to each raw point
    ///     (<paramref name="xs" />[i], <paramref name="ys" />[i]).
    /// </summary>
    /// <param name="xs">The raw x values.</param>
    /// <param name="ys">The raw y values, the same length as <paramref name="xs" />.</param>
    /// <param name="transform">The transforms to apply (built-in or custom).</param>
    /// <param name="outOfDomain">What to do with a point outside the transform's domain. The default keeps it.</param>
    /// <exception cref="ArgumentException"><paramref name="xs" /> and <paramref name="ys" /> differ in length.</exception>
    public RegressionPvalue(ReadOnlySpan<double> xs, ReadOnlySpan<double> ys, CurveTransform transform,
        OutOfDomainPoints outOfDomain = OutOfDomainPoints.Include)
        : this(transform, outOfDomain)
    {
        AddPoints(xs, ys);
    }

    /// <summary>
    ///     Initialize an instance with ids that fits <paramref name="curve" /> to the raw points.
    /// </summary>
    /// <param name="ids">One id per point. Ids need not be unique.</param>
    /// <param name="xs">The raw x values, the same length as <paramref name="ids" />.</param>
    /// <param name="ys">The raw y values, the same length as <paramref name="xs" />.</param>
    /// <param name="curve">Linear, Exponential, Power or Logarithmic.</param>
    /// <param name="outOfDomain">What to do with a point outside the transform's domain. The default keeps it.</param>
    /// <exception cref="ArgumentException">The three spans differ in length.</exception>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="curve" /> is <see cref="CurveFit.Custom" />
    ///     or undefined.</exception>
    public RegressionPvalue(ReadOnlySpan<string> ids, ReadOnlySpan<double> xs, ReadOnlySpan<double> ys, CurveFit curve,
        OutOfDomainPoints outOfDomain = OutOfDomainPoints.Include)
        : this(CurveTransform.For(curve), outOfDomain)
    {
        AddPoints(ids, xs, ys);
    }

    /// <summary>
    ///     Initialize an instance with ids that applies <paramref name="transform" /> to each raw point.
    /// </summary>
    /// <param name="ids">One id per point. Ids need not be unique.</param>
    /// <param name="xs">The raw x values, the same length as <paramref name="ids" />.</param>
    /// <param name="ys">The raw y values, the same length as <paramref name="xs" />.</param>
    /// <param name="transform">The transforms to apply (built-in or custom).</param>
    /// <param name="outOfDomain">What to do with a point outside the transform's domain. The default keeps it.</param>
    /// <exception cref="ArgumentException">The three spans differ in length.</exception>
    public RegressionPvalue(ReadOnlySpan<string> ids, ReadOnlySpan<double> xs, ReadOnlySpan<double> ys,
        CurveTransform transform, OutOfDomainPoints outOfDomain = OutOfDomainPoints.Include)
        : this(transform, outOfDomain)
    {
        AddPoints(ids, xs, ys);
    }

    private void AddPoints(ReadOnlySpan<double> xs, ReadOnlySpan<double> ys)
    {
        if (xs.Length != ys.Length)
            throw new ArgumentException($"xs and ys must have the same length (xs: {xs.Length}, ys: {ys.Length}).", nameof(ys));

        _dataPoints.Capacity = xs.Length; // one allocation for the stored points
        AddRange(xs, ys);
    }

    private void AddPoints(ReadOnlySpan<string> ids, ReadOnlySpan<double> xs, ReadOnlySpan<double> ys)
    {
        if (ids.Length != xs.Length)
            throw new ArgumentException($"ids and xs must have the same length (ids: {ids.Length}, xs: {xs.Length}).", nameof(ids));
        if (xs.Length != ys.Length)
            throw new ArgumentException($"xs and ys must have the same length (xs: {xs.Length}, ys: {ys.Length}).", nameof(ys));

        _dataPoints.Capacity = xs.Length;
        _idPoints.Capacity = ids.Length;
        for (var i = 0; i < xs.Length; i++)
            AddWithId(ids[i], xs[i], ys[i]); // id as given, including null; a dropped point keeps neither
    }
}

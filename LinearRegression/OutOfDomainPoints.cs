namespace LinearRegression;

/// <summary>
///     What <see cref="RegressionPvalue" /> does with a point whose transformed coordinates are not
///     both finite. The default keeps today's behavior: the point is stored, counted in
///     <see cref="Regression.N" />, and poisons the fit.
/// </summary>
public enum OutOfDomainPoints
{
    /// <summary>
    ///     Keep the point. A transform that returns NaN or ±∞ (ln of a value ≤ 0, a raw NaN or infinity,
    ///     or a custom transform) is stored and counted. The fit's statistics become NaN. This is the
    ///     default, and it is what every constructor did before this option existed.
    /// </summary>
    Include = 0,

    /// <summary>
    ///     Drop the point. It is not stored, not counted in <see cref="Regression.N" />, and
    ///     <see cref="RegressionPvalue.ExcludedPointCount" /> increases by one. The rest of the points
    ///     are fitted as if it had not been supplied.
    /// </summary>
    Drop = 1
}

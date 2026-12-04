namespace LinearRegression
{
    /// <summary>
    ///     Experimental. A <see cref="RegressionPvalue" /> that can also report the Benjamini-Hochberg q-value
    ///     (false discovery rate adjusted p-value) of its slope within a family of tests, for example many regressions
    ///     from one data dredge. For a whole batch, the static <see cref="BenjaminiHochberg" /> method returns every q-value
    ///     at once. Invalid (NaN) p-values are left out of the ranking and of m.
    /// </summary>
    public class RegressionQValue : RegressionPvalue
    {
        // Q-values are not cached (unlike PValue): a q-value depends on the family of p-values
        // passed in, so a cached value would be wrong for the next call with a different family.

        /// <summary>
        /// Initializes a new instance of the <see cref="RegressionQValue"/> class with the specified data points.
        /// Experimental class to compute Q-values for regression slopes.
        /// </summary>
        /// <param name="dataPoints">A list of tuples representing the data points for regression analysis.</param>
        public RegressionQValue(List<(double x, double y)> dataPoints) : base(dataPoints)
        {
        }

        /// <summary>
        /// Initializes a new instance of the <see cref="RegressionQValue"/> class with the specified data points including IDs.
        /// </summary>
        /// <param name="dataPoints">A list of tuples with an ID, X value, and Y value.</param>
        public RegressionQValue(List<(string id, double x, double y)> dataPoints) : base(dataPoints)
        {
        }

        /// <summary>
        /// Initializes a new instance from parallel spans of x and y values (the same length).
        /// </summary>
        /// <param name="xs">The x values.</param>
        /// <param name="ys">The y values, the same length as <paramref name="xs"/>.</param>
        /// <exception cref="ArgumentException"><paramref name="xs"/> and <paramref name="ys"/> differ in length.</exception>
        public RegressionQValue(ReadOnlySpan<double> xs, ReadOnlySpan<double> ys) : base(xs, ys)
        {
        }

        /// <summary>
        /// Initializes a new instance with ids from parallel spans (the same length).
        /// </summary>
        /// <param name="ids">One id per point.</param>
        /// <param name="xs">The x values.</param>
        /// <param name="ys">The y values.</param>
        /// <exception cref="ArgumentException">The three spans differ in length.</exception>
        public RegressionQValue(ReadOnlySpan<string> ids, ReadOnlySpan<double> xs, ReadOnlySpan<double> ys)
            : base(ids, xs, ys)
        {
        }

        /// <summary>
        ///     Initialize an empty instance that fits <paramref name="curve" />. Like
        ///     <see cref="RegressionPvalue(CurveFit)" />, it has no stored points, so the tests are NaN until
        ///     points are added. <see cref="Regression.Add(double, double)" /> takes raw x, y and applies the transform.
        /// </summary>
        /// <param name="curve">Linear, Exponential, Power or Logarithmic.</param>
        /// <exception cref="ArgumentOutOfRangeException"><paramref name="curve" /> is <see cref="CurveFit.Custom" />
        ///     or undefined.</exception>
        public RegressionQValue(CurveFit curve) : base(curve)
        {
        }

        /// <summary>
        ///     Initialize an empty instance that applies <paramref name="transform" />. See
        ///     <see cref="RegressionQValue(CurveFit)" />.
        /// </summary>
        /// <param name="transform">The transforms to apply (built-in or custom).</param>
        public RegressionQValue(CurveTransform transform) : base(transform)
        {
        }

        /// <summary>
        ///     Initialize an instance that fits <paramref name="curve" /> to the raw (x, y) points.
        ///     <see cref="RegressionPvalue.DataPoints" /> holds the transformed points, and
        ///     <see cref="RegressionPvalue.PValue" /> (and so <see cref="QValue(IReadOnlyList{double})" /> and
        ///     <see cref="BenjaminiHochberg" />) tests the slope of the <b>linearized</b> fit, for example m = 0
        ///     in ln y against x for an exponential fit. Same results as
        ///     <see cref="RegressionPvalue(List{ValueTuple{double, double}}, CurveFit)" />.
        /// </summary>
        /// <param name="dataPoints">Raw (x, y) pairs, in original units.</param>
        /// <param name="curve">Linear, Exponential, Power or Logarithmic. Linear gives the same results as
        ///     <see cref="RegressionQValue(List{ValueTuple{double, double}})" />.</param>
        /// <remarks>A point outside the transform's domain (ln of a value ≤ 0) becomes NaN, so the tests and
        ///     the q-value return NaN, the same as NaN in the data.</remarks>
        /// <exception cref="ArgumentOutOfRangeException"><paramref name="curve" /> is <see cref="CurveFit.Custom" />
        ///     or undefined.</exception>
        public RegressionQValue(List<(double x, double y)> dataPoints, CurveFit curve) : base(dataPoints, curve)
        {
        }

        /// <summary>
        ///     Initialize an instance that applies <paramref name="transform" /> to each raw (x, y) point. See
        ///     <see cref="RegressionQValue(List{ValueTuple{double, double}}, CurveFit)" />.
        /// </summary>
        /// <param name="dataPoints">Raw (x, y) pairs, in original units.</param>
        /// <param name="transform">The transforms to apply (built-in or custom).</param>
        public RegressionQValue(List<(double x, double y)> dataPoints, CurveTransform transform)
            : base(dataPoints, transform)
        {
        }

        /// <summary>
        ///     Initialize an instance with ids that fits <paramref name="curve" /> to the raw (x, y) points. See
        ///     <see cref="RegressionQValue(List{ValueTuple{double, double}}, CurveFit)" />.
        /// </summary>
        /// <param name="dataPoints">(id, x, y) triples, x and y in original units. Ids need not be unique.</param>
        /// <param name="curve">Linear, Exponential, Power or Logarithmic.</param>
        /// <exception cref="ArgumentOutOfRangeException"><paramref name="curve" /> is <see cref="CurveFit.Custom" />
        ///     or undefined.</exception>
        public RegressionQValue(List<(string id, double x, double y)> dataPoints, CurveFit curve)
            : base(dataPoints, curve)
        {
        }

        /// <summary>
        ///     Initialize an instance with ids that applies <paramref name="transform" /> to each raw (x, y) point.
        ///     See <see cref="RegressionQValue(List{ValueTuple{double, double}}, CurveFit)" />.
        /// </summary>
        /// <param name="dataPoints">(id, x, y) triples, x and y in original units. Ids need not be unique.</param>
        /// <param name="transform">The transforms to apply (built-in or custom).</param>
        public RegressionQValue(List<(string id, double x, double y)> dataPoints, CurveTransform transform)
            : base(dataPoints, transform)
        {
        }

        /// <summary>
        ///     Initialize an instance that fits <paramref name="curve" /> to the raw points
        ///     (<paramref name="xs" />[i], <paramref name="ys" />[i]). Same results as
        ///     <see cref="RegressionQValue(List{ValueTuple{double, double}}, CurveFit)" /> and as
        ///     <see cref="RegressionPvalue(ReadOnlySpan{double}, ReadOnlySpan{double}, CurveFit)" />.
        ///     The q-value tests the slope of the linearized fit.
        /// </summary>
        /// <param name="xs">The raw x values.</param>
        /// <param name="ys">The raw y values, the same length as <paramref name="xs" />.</param>
        /// <param name="curve">Linear, Exponential, Power or Logarithmic.</param>
        /// <exception cref="ArgumentException"><paramref name="xs" /> and <paramref name="ys" /> differ in length.</exception>
        /// <exception cref="ArgumentOutOfRangeException"><paramref name="curve" /> is <see cref="CurveFit.Custom" />
        ///     or undefined.</exception>
        public RegressionQValue(ReadOnlySpan<double> xs, ReadOnlySpan<double> ys, CurveFit curve)
            : base(xs, ys, curve)
        {
        }

        /// <summary>
        ///     Initialize an instance that applies <paramref name="transform" /> to each raw point
        ///     (<paramref name="xs" />[i], <paramref name="ys" />[i]). See
        ///     <see cref="RegressionQValue(ReadOnlySpan{double}, ReadOnlySpan{double}, CurveFit)" />.
        /// </summary>
        /// <param name="xs">The raw x values.</param>
        /// <param name="ys">The raw y values, the same length as <paramref name="xs" />.</param>
        /// <param name="transform">The transforms to apply (built-in or custom).</param>
        /// <exception cref="ArgumentException"><paramref name="xs" /> and <paramref name="ys" /> differ in length.</exception>
        public RegressionQValue(ReadOnlySpan<double> xs, ReadOnlySpan<double> ys, CurveTransform transform)
            : base(xs, ys, transform)
        {
        }

        /// <summary>
        ///     Initialize an instance with ids that fits <paramref name="curve" /> to the raw points. See
        ///     <see cref="RegressionQValue(ReadOnlySpan{double}, ReadOnlySpan{double}, CurveFit)" />.
        /// </summary>
        /// <param name="ids">One id per point. Ids need not be unique.</param>
        /// <param name="xs">The raw x values, the same length as <paramref name="ids" />.</param>
        /// <param name="ys">The raw y values, the same length as <paramref name="xs" />.</param>
        /// <param name="curve">Linear, Exponential, Power or Logarithmic.</param>
        /// <exception cref="ArgumentException">The three spans differ in length.</exception>
        /// <exception cref="ArgumentOutOfRangeException"><paramref name="curve" /> is <see cref="CurveFit.Custom" />
        ///     or undefined.</exception>
        public RegressionQValue(ReadOnlySpan<string> ids, ReadOnlySpan<double> xs, ReadOnlySpan<double> ys, CurveFit curve)
            : base(ids, xs, ys, curve)
        {
        }

        /// <summary>
        ///     Initialize an instance with ids that applies <paramref name="transform" /> to each raw point. See
        ///     <see cref="RegressionQValue(ReadOnlySpan{double}, ReadOnlySpan{double}, CurveFit)" />.
        /// </summary>
        /// <param name="ids">One id per point. Ids need not be unique.</param>
        /// <param name="xs">The raw x values, the same length as <paramref name="ids" />.</param>
        /// <param name="ys">The raw y values, the same length as <paramref name="xs" />.</param>
        /// <param name="transform">The transforms to apply (built-in or custom).</param>
        /// <exception cref="ArgumentException">The three spans differ in length.</exception>
        public RegressionQValue(ReadOnlySpan<string> ids, ReadOnlySpan<double> xs, ReadOnlySpan<double> ys,
            CurveTransform transform) : base(ids, xs, ys, transform)
        {
        }

        /// <summary>
        /// Calculates the Q-value (FDR-adjusted P-value) for the regression slope using the Benjamini-Hochberg procedure.
        /// </summary>
        /// <param name="pValues">
        /// P-values of the whole family of tests, normally including this regression's own <see cref="RegressionPvalue.PValue" />
        /// (it is added if missing). Invalid entries (NaN, or outside [0, 1]) are excluded from the ranking and from m,
        /// as in statsmodels <c>fdr_bh</c> applied to the valid subset.
        /// </param>
        /// <returns>
        /// The q-value in [0, 1], or <see cref="double.NaN" /> when this regression's own p-value is NaN (see
        /// <see cref="RegressionPvalue.PValue" />). Never throws.
        /// </returns>
        public double QValue(IReadOnlyList<double> pValues)
        {
            var currentPValue = PValue;
            if (!IsValidPValue(currentPValue))
                return double.NaN;

            var family = pValues.Where(IsValidPValue).ToList();
            if (!family.Contains(currentPValue))
                family.Add(currentPValue);

            family.Sort();
            var rank = family.IndexOf(currentPValue) + 1; // 1-based; first of any ties
            var m = family.Count;

            // Benjamini-Hochberg step-up: q(rank) = min over k >= rank of p(k) * m / k,
            // i.e. a cumulative minimum taken from the top rank (m) down to this rank.
            var qValue = double.PositiveInfinity;
            for (var k = m; k >= rank; k--)
                qValue = Math.Min(qValue, family[k - 1] * m / k);

            return Math.Min(1.0, qValue);
        }

        /// <summary>
        /// Benjamini-Hochberg q-values for a whole family in one pass (O(m log m)), aligned with the input.
        /// Use this rather than calling <see cref="QValue(IReadOnlyList{double})" /> once per regression when the
        /// family is large. Invalid entries (NaN, or outside [0, 1]) get a NaN q-value and are excluded from the
        /// ranking and from m.
        /// </summary>
        /// <param name="pValues">The family of p-values.</param>
        /// <returns>An array of q-values, one per input p-value, in the same order.</returns>
        public static double[] BenjaminiHochberg(IReadOnlyList<double> pValues)
        {
            var q = new double[pValues.Count];
            Array.Fill(q, double.NaN);

            var valid = Enumerable.Range(0, pValues.Count)
                .Where(i => IsValidPValue(pValues[i]))
                .OrderBy(i => pValues[i])
                .ToArray();
            var m = valid.Length;

            var running = double.PositiveInfinity;
            for (var k = m; k >= 1; k--)
            {
                var index = valid[k - 1];
                running = Math.Min(running, pValues[index] * m / k);
                q[index] = Math.Min(1.0, running);
            }

            return q;
        }

        private static bool IsValidPValue(double p) => p >= 0 && p <= 1; // false for NaN

        /// <summary>
        /// Calculates the Q-value using a list of RegressionPvalue instances.
        /// </summary>
        /// <param name="regressions">A list of RegressionPvalue instances, including this instance.</param>
        /// <returns>The Q-value for this regression's slope.</returns>
        public double QValue(IReadOnlyList<RegressionPvalue> regressions)
        {
            var pValues = regressions.Select(r => r.PValue).ToList();
            return QValue(pValues);
        }
    }
}

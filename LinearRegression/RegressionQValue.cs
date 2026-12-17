namespace LinearRegression
{
    /// <summary>
    ///     A <see cref="RegressionPvalue" /> that can also adjust a slope's p-value within a family of
    ///     tests, for example many regressions from one data dredge. Three static batch methods are available:
    ///     <see cref="BenjaminiHochberg" /> (FDR q-values, under independence or PRDS),
    ///     <see cref="BenjaminiYekutieli" /> (FDR q-values under arbitrary dependence), and <see cref="Holm" />
    ///     (FWER-adjusted p-values under arbitrary dependence). Instance <see cref="QValue(IReadOnlyList{double})" />
    ///     is the Benjamini-Hochberg q-value of this slope in a family. Invalid (NaN, or outside [0, 1]) p-values
    ///     are left out of the ranking and of m.
    /// </summary>
    public class RegressionQValue : RegressionPvalue
    {
        // Q-values are not cached (unlike PValue): a q-value depends on the family of p-values
        // passed in, so a cached value would be wrong for the next call with a different family.

        /// <summary>
        /// Initializes a new instance of the <see cref="RegressionQValue"/> class from a list of (x, y) points.
        /// </summary>
        /// <param name="dataPoints">A list of tuples representing the data points for regression analysis.</param>
        /// <param name="outOfDomain">What to do with a non-finite transformed point. The default keeps it.</param>
        public RegressionQValue(List<(double x, double y)> dataPoints,
            OutOfDomainPoints outOfDomain = OutOfDomainPoints.Include) : base(dataPoints, outOfDomain)
        {
        }

        /// <summary>
        /// Initializes a new instance of the <see cref="RegressionQValue"/> class with the specified data points including IDs.
        /// </summary>
        /// <param name="dataPoints">A list of tuples with an ID, X value, and Y value.</param>
        /// <param name="outOfDomain">What to do with a non-finite transformed point. The default keeps it.</param>
        public RegressionQValue(List<(string id, double x, double y)> dataPoints,
            OutOfDomainPoints outOfDomain = OutOfDomainPoints.Include) : base(dataPoints, outOfDomain)
        {
        }

        /// <summary>
        /// Initializes a new instance from parallel spans of x and y values (the same length).
        /// </summary>
        /// <param name="xs">The x values.</param>
        /// <param name="ys">The y values, the same length as <paramref name="xs"/>.</param>
        /// <exception cref="ArgumentException"><paramref name="xs"/> and <paramref name="ys"/> differ in length.</exception>
        /// <param name="outOfDomain">What to do with a non-finite transformed point. The default keeps it.</param>
        public RegressionQValue(ReadOnlySpan<double> xs, ReadOnlySpan<double> ys,
            OutOfDomainPoints outOfDomain = OutOfDomainPoints.Include) : base(xs, ys, outOfDomain)
        {
        }

        /// <summary>
        /// Initializes a new instance with ids from parallel spans (the same length).
        /// </summary>
        /// <param name="ids">One id per point.</param>
        /// <param name="xs">The x values.</param>
        /// <param name="ys">The y values.</param>
        /// <exception cref="ArgumentException">The three spans differ in length.</exception>
        /// <param name="outOfDomain">What to do with a non-finite transformed point. The default keeps it.</param>
        public RegressionQValue(ReadOnlySpan<string> ids, ReadOnlySpan<double> xs, ReadOnlySpan<double> ys,
            OutOfDomainPoints outOfDomain = OutOfDomainPoints.Include)
            : base(ids, xs, ys, outOfDomain)
        {
        }

        /// <summary>
        ///     Initialize an empty instance that fits <paramref name="curve" />. Like
        ///     <see cref="RegressionPvalue(CurveFit, OutOfDomainPoints)" />, it has no stored points, so the tests are NaN until
        ///     points are added. <see cref="Regression.Add(double, double)" /> takes raw x, y and applies the transform.
        /// </summary>
        /// <param name="curve">Linear, Exponential, Power or Logarithmic.</param>
        /// <exception cref="ArgumentOutOfRangeException"><paramref name="curve" /> is <see cref="CurveFit.Custom" />
        ///     or undefined.</exception>
        /// <param name="outOfDomain">What later <see cref="Regression.Add(double, double)" /> calls do with a
        ///     non-finite transformed point. The default keeps it.</param>
        public RegressionQValue(CurveFit curve, OutOfDomainPoints outOfDomain = OutOfDomainPoints.Include)
            : base(curve, outOfDomain)
        {
        }

        /// <summary>
        ///     Initialize an empty instance that applies <paramref name="transform" />. See
        ///     <see cref="RegressionQValue(CurveFit, OutOfDomainPoints)" />.
        /// </summary>
        /// <param name="transform">The transforms to apply (built-in or custom).</param>
        /// <param name="outOfDomain">What later <see cref="Regression.Add(double, double)" /> calls do with a
        ///     non-finite transformed point. The default keeps it.</param>
        public RegressionQValue(CurveTransform transform, OutOfDomainPoints outOfDomain = OutOfDomainPoints.Include)
            : base(transform, outOfDomain)
        {
        }

        /// <summary>
        ///     Initialize an instance that fits <paramref name="curve" /> to the raw (x, y) points.
        ///     <see cref="RegressionPvalue.DataPoints" /> holds the transformed points, and
        ///     <see cref="RegressionPvalue.PValue" /> (and so <see cref="QValue(IReadOnlyList{double})" /> and
        ///     <see cref="BenjaminiHochberg" />) tests the slope of the <b>linearized</b> fit, for example m = 0
        ///     in ln y against x for an exponential fit. Same results as
        ///     <see cref="RegressionPvalue(List{ValueTuple{double, double}}, CurveFit, OutOfDomainPoints)" />.
        /// </summary>
        /// <param name="dataPoints">Raw (x, y) pairs, in original units.</param>
        /// <param name="curve">Linear, Exponential, Power or Logarithmic. Linear gives the same results as
        ///     <see cref="RegressionQValue(List{ValueTuple{double, double}}, OutOfDomainPoints)" />.</param>
        /// <remarks>A point outside the transform's domain (ln of a value ≤ 0) becomes NaN, so the tests and
        ///     the q-value return NaN, the same as NaN in the data.</remarks>
        /// <exception cref="ArgumentOutOfRangeException"><paramref name="curve" /> is <see cref="CurveFit.Custom" />
        ///     or undefined.</exception>
        /// <param name="outOfDomain">What to do with a point outside the transform's domain. The default keeps it.</param>
        public RegressionQValue(List<(double x, double y)> dataPoints, CurveFit curve,
            OutOfDomainPoints outOfDomain = OutOfDomainPoints.Include) : base(dataPoints, curve, outOfDomain)
        {
        }

        /// <summary>
        ///     Initialize an instance that applies <paramref name="transform" /> to each raw (x, y) point. See
        ///     <see cref="RegressionQValue(List{ValueTuple{double, double}}, CurveFit, OutOfDomainPoints)" />.
        /// </summary>
        /// <param name="dataPoints">Raw (x, y) pairs, in original units.</param>
        /// <param name="transform">The transforms to apply (built-in or custom).</param>
        /// <param name="outOfDomain">What to do with a point outside the transform's domain. The default keeps it.</param>
        public RegressionQValue(List<(double x, double y)> dataPoints, CurveTransform transform,
            OutOfDomainPoints outOfDomain = OutOfDomainPoints.Include)
            : base(dataPoints, transform, outOfDomain)
        {
        }

        /// <summary>
        ///     Initialize an instance with ids that fits <paramref name="curve" /> to the raw (x, y) points. See
        ///     <see cref="RegressionQValue(List{ValueTuple{double, double}}, CurveFit, OutOfDomainPoints)" />.
        /// </summary>
        /// <param name="dataPoints">(id, x, y) triples, x and y in original units. Ids need not be unique.</param>
        /// <param name="curve">Linear, Exponential, Power or Logarithmic.</param>
        /// <exception cref="ArgumentOutOfRangeException"><paramref name="curve" /> is <see cref="CurveFit.Custom" />
        ///     or undefined.</exception>
        /// <param name="outOfDomain">What to do with a point outside the transform's domain. The default keeps it.</param>
        public RegressionQValue(List<(string id, double x, double y)> dataPoints, CurveFit curve,
            OutOfDomainPoints outOfDomain = OutOfDomainPoints.Include)
            : base(dataPoints, curve, outOfDomain)
        {
        }

        /// <summary>
        ///     Initialize an instance with ids that applies <paramref name="transform" /> to each raw (x, y) point.
        ///     See <see cref="RegressionQValue(List{ValueTuple{double, double}}, CurveFit, OutOfDomainPoints)" />.
        /// </summary>
        /// <param name="dataPoints">(id, x, y) triples, x and y in original units. Ids need not be unique.</param>
        /// <param name="transform">The transforms to apply (built-in or custom).</param>
        /// <param name="outOfDomain">What to do with a point outside the transform's domain. The default keeps it.</param>
        public RegressionQValue(List<(string id, double x, double y)> dataPoints, CurveTransform transform,
            OutOfDomainPoints outOfDomain = OutOfDomainPoints.Include)
            : base(dataPoints, transform, outOfDomain)
        {
        }

        /// <summary>
        ///     Initialize an instance that fits <paramref name="curve" /> to the raw points
        ///     (<paramref name="xs" />[i], <paramref name="ys" />[i]). Same results as
        ///     <see cref="RegressionQValue(List{ValueTuple{double, double}}, CurveFit, OutOfDomainPoints)" /> and as
        ///     <see cref="RegressionPvalue(ReadOnlySpan{double}, ReadOnlySpan{double}, CurveFit, OutOfDomainPoints)" />.
        ///     The q-value tests the slope of the linearized fit.
        /// </summary>
        /// <param name="xs">The raw x values.</param>
        /// <param name="ys">The raw y values, the same length as <paramref name="xs" />.</param>
        /// <param name="curve">Linear, Exponential, Power or Logarithmic.</param>
        /// <exception cref="ArgumentException"><paramref name="xs" /> and <paramref name="ys" /> differ in length.</exception>
        /// <exception cref="ArgumentOutOfRangeException"><paramref name="curve" /> is <see cref="CurveFit.Custom" />
        ///     or undefined.</exception>
        /// <param name="outOfDomain">What to do with a point outside the transform's domain. The default keeps it.</param>
        public RegressionQValue(ReadOnlySpan<double> xs, ReadOnlySpan<double> ys, CurveFit curve,
            OutOfDomainPoints outOfDomain = OutOfDomainPoints.Include)
            : base(xs, ys, curve, outOfDomain)
        {
        }

        /// <summary>
        ///     Initialize an instance that applies <paramref name="transform" /> to each raw point
        ///     (<paramref name="xs" />[i], <paramref name="ys" />[i]). See
        ///     <see cref="RegressionQValue(ReadOnlySpan{double}, ReadOnlySpan{double}, CurveFit, OutOfDomainPoints)" />.
        /// </summary>
        /// <param name="xs">The raw x values.</param>
        /// <param name="ys">The raw y values, the same length as <paramref name="xs" />.</param>
        /// <param name="transform">The transforms to apply (built-in or custom).</param>
        /// <exception cref="ArgumentException"><paramref name="xs" /> and <paramref name="ys" /> differ in length.</exception>
        /// <param name="outOfDomain">What to do with a point outside the transform's domain. The default keeps it.</param>
        public RegressionQValue(ReadOnlySpan<double> xs, ReadOnlySpan<double> ys, CurveTransform transform,
            OutOfDomainPoints outOfDomain = OutOfDomainPoints.Include)
            : base(xs, ys, transform, outOfDomain)
        {
        }

        /// <summary>
        ///     Initialize an instance with ids that fits <paramref name="curve" /> to the raw points. See
        ///     <see cref="RegressionQValue(ReadOnlySpan{double}, ReadOnlySpan{double}, CurveFit, OutOfDomainPoints)" />.
        /// </summary>
        /// <param name="ids">One id per point. Ids need not be unique.</param>
        /// <param name="xs">The raw x values, the same length as <paramref name="ids" />.</param>
        /// <param name="ys">The raw y values, the same length as <paramref name="xs" />.</param>
        /// <param name="curve">Linear, Exponential, Power or Logarithmic.</param>
        /// <exception cref="ArgumentException">The three spans differ in length.</exception>
        /// <exception cref="ArgumentOutOfRangeException"><paramref name="curve" /> is <see cref="CurveFit.Custom" />
        ///     or undefined.</exception>
        /// <param name="outOfDomain">What to do with a point outside the transform's domain. The default keeps it.</param>
        public RegressionQValue(ReadOnlySpan<string> ids, ReadOnlySpan<double> xs, ReadOnlySpan<double> ys, CurveFit curve,
            OutOfDomainPoints outOfDomain = OutOfDomainPoints.Include)
            : base(ids, xs, ys, curve, outOfDomain)
        {
        }

        /// <summary>
        ///     Initialize an instance with ids that applies <paramref name="transform" /> to each raw point. See
        ///     <see cref="RegressionQValue(ReadOnlySpan{double}, ReadOnlySpan{double}, CurveFit, OutOfDomainPoints)" />.
        /// </summary>
        /// <param name="ids">One id per point. Ids need not be unique.</param>
        /// <param name="xs">The raw x values, the same length as <paramref name="ids" />.</param>
        /// <param name="ys">The raw y values, the same length as <paramref name="xs" />.</param>
        /// <param name="transform">The transforms to apply (built-in or custom).</param>
        /// <param name="outOfDomain">What to do with a point outside the transform's domain. The default keeps it.</param>
        /// <exception cref="ArgumentException">The three spans differ in length.</exception>
        public RegressionQValue(ReadOnlySpan<string> ids, ReadOnlySpan<double> xs, ReadOnlySpan<double> ys,
            CurveTransform transform, OutOfDomainPoints outOfDomain = OutOfDomainPoints.Include)
            : base(ids, xs, ys, transform, outOfDomain)
        {
        }

        /// <summary>
        /// Calculates the Q-value (FDR-adjusted P-value) for the regression slope using the Benjamini-Hochberg procedure.
        /// Tied p-values receive the same q-value as the static <see cref="BenjaminiHochberg" /> method: this method
        /// ranks the first of any ties, while the static method sorts stably by input index, and the step-up
        /// cumulative minimum makes the results agree.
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

            var valid = ValidIndicesSorted(pValues);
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

        /// <summary>
        /// Holm FWER-adjusted p-values for a whole family in one pass (O(m log m)), aligned with the input.
        /// This is a family-wise error rate adjusted p-value, not a q-value. Holm is uniformly more powerful
        /// than Bonferroni (min(1, m p)) and controls the FWER under arbitrary dependence. Invalid entries
        /// (NaN, or outside [0, 1]) get a NaN result and are excluded from the ranking and from m. Results
        /// are clamped to [0, 1]. Never throws. An empty input returns an empty array.
        /// </summary>
        /// <param name="pValues">The family of p-values.</param>
        /// <returns>An array of FWER-adjusted p-values, one per input p-value, in the same order.</returns>
        public static double[] Holm(IReadOnlyList<double> pValues)
        {
            var adj = new double[pValues.Count];
            Array.Fill(adj, double.NaN);

            var valid = ValidIndicesSorted(pValues);
            var m = valid.Length;

            var running = 0.0;
            for (var j = 1; j <= m; j++)
            {
                var index = valid[j - 1];
                running = Math.Max(running, Math.Min(1.0, (m - j + 1) * pValues[index]));
                adj[index] = running;
            }

            return adj;
        }

        /// <summary>
        /// Benjamini-Yekutieli q-values for a whole family in one pass (O(m log m)), aligned with the input.
        /// This is the Benjamini-Hochberg step-up with the extra factor c(m) = sum_{k=1..m} 1/k (the m-th
        /// harmonic number), and it controls the false discovery rate under arbitrary dependence. For a
        /// family of about 300,000 tests, c(m) is about 13.2, so these q-values are much more conservative
        /// than <see cref="BenjaminiHochberg" />. Invalid entries (NaN, or outside [0, 1]) get a NaN q-value
        /// and are excluded from the ranking and from m. Results are clamped to [0, 1]. Never throws.
        /// An empty input returns an empty array.
        /// </summary>
        /// <param name="pValues">The family of p-values.</param>
        /// <returns>An array of q-values, one per input p-value, in the same order.</returns>
        public static double[] BenjaminiYekutieli(IReadOnlyList<double> pValues)
        {
            var q = new double[pValues.Count];
            Array.Fill(q, double.NaN);

            var valid = ValidIndicesSorted(pValues);
            var m = valid.Length;
            var c = HarmonicNumber(m);

            var running = double.PositiveInfinity;
            for (var k = m; k >= 1; k--)
            {
                var index = valid[k - 1];
                running = Math.Min(running, pValues[index] * m * c / k);
                q[index] = Math.Min(1.0, running);
            }

            return q;
        }

        // Stable sort by p-value, then input index (OrderBy is stable), matching BenjaminiHochberg.
        private static int[] ValidIndicesSorted(IReadOnlyList<double> pValues) =>
            Enumerable.Range(0, pValues.Count)
                .Where(i => IsValidPValue(pValues[i]))
                .OrderBy(i => pValues[i])
                .ToArray();

        // Harmonic number H_m = sum_{k=1..m} 1/k, summed small-to-large. H_0 = 0.
        private static double HarmonicNumber(int m)
        {
            var sum = 0.0;
            for (var k = m; k >= 1; k--)
                sum += 1.0 / k;
            return sum;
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

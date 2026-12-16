using MathNet.Numerics.Distributions;

namespace LinearRegression;

/// <summary>
///     A <see cref="Regression" /> that also keeps a copy of its points, so it can test the fit: slope p-value and
///     its base-10 logarithm (<see cref="PValue" />, <see cref="Log10PValue" />), confidence interval
///     (<see cref="ConfidenceInterval" />, <see cref="ConfidenceIntervalPlus" />), intercept standard error,
///     p-value and interval, a mean-response band and prediction interval at a given x
///     (<see cref="MeanResponseInterval" />, <see cref="PredictionInterval" />), and the margin of error of a mean.
///     All tests use the Student t
///     distribution with n − 2 degrees of freedom (n − 1 for <see cref="MarginOfError" />), and every invalid
///     result is <see cref="double.NaN" />. The formulas are in docs/MATH.md.
/// </summary>
/// <remarks>
///     The points are copied at construction and then kept in step with the running sums:
///     <see cref="Regression.Add(double, double)" /> appends to <see cref="DataPoints" /> and
///     <see cref="Regression.Dec(double, double)" /> removes one matching stored point, so residual-based
///     results (p-values, standard errors, intervals, residuals) stay consistent with the current point set.
/// </remarks>
[Serializable]
public partial class RegressionPvalue : Regression
{
    /// <summary>
    ///     True when any stored x or y is NaN. Updated by <see cref="Add(double, double)" /> and
    ///     <see cref="Dec(double, double)" />; the tests then return <see cref="double.NaN" />.
    /// </summary>
    protected bool IsDataContainsNan;

    /// <summary>
    ///     True when any stored x or y is +∞ or −∞. Updated by <see cref="Add(double, double)" /> and
    ///     <see cref="Dec(double, double)" />; the tests then return <see cref="double.NaN" />.
    /// </summary>
    protected bool IsDataContainsInf;

    // Mutable copies, same order. DataPoints holds linearized (transformed) coordinates for a curve fit.
    private readonly List<(double x, double y)> _dataPoints = [];
    private readonly List<string> _idPoints = [];

    /// <summary>
    ///     The (x, y) points, in insertion order. Copied from the constructor argument (later changes to the
    ///     caller's list do not affect it). <see cref="Add(double, double)" /> appends a point and
    ///     <see cref="Dec(double, double)" /> removes one matching occurrence, so this stays aligned with the
    ///     running sums. For a curve fit the stored coordinates are the transformed values (for example (x, ln y)).
    ///     Use <c>.ElementAt(i)</c> for one point.
    /// </summary>
    public IEnumerable<(double x, double y)> DataPoints => _dataPoints;

    /// <summary>
    ///     Optional ids, one per point and in the same order as <see cref="DataPoints" />; empty when the instance
    ///     has no ids. Ids need not be unique. When this list is in use it stays the same length as
    ///     <see cref="DataPoints" /> through <see cref="Add(double, double)" /> and <see cref="Dec(double, double)" />.
    /// </summary>
    public IEnumerable<string> IdPoints => _idPoints;

    /// <summary>
    ///     Initialize an empty instance with no points. Every test result (<see cref="PValue" />, intervals,
    ///     standard errors) is <see cref="double.NaN" /> until there are at least 3 points.
    /// </summary>
    public RegressionPvalue()
    {
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="RegressionPvalue"/> class with the specified data points.
    /// </summary>
    /// <remarks>If any of the provided data points contain <see cref="double.NaN"/> for either the X or Y
    /// value, the instance will mark the data as containing invalid values.</remarks>
    /// <param name="dataPoints">A list of tuples representing the data points for regression analysis, where each tuple contains an X value and
    /// a Y value.</param>
    public RegressionPvalue(List<(double x, double y)> dataPoints) : base(dataPoints.Select(tuple => (tuple.x, tuple.y)))
    {
        // DataPoints, NaN/Inf flags and min/max are filled by the Add override during the base constructor.
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="RegressionPvalue"/> class with the specified data points including a key for each x, y pair.
    /// The internal array is read only, ids are not required to be unique.
    /// </summary>
    /// <remarks>If any of the provided data points contain <see cref="double.NaN"/> for either the X or Y
    /// value, the instance will mark the data as containing invalid values.</remarks>
    /// <param name="dataPoints">A list of tuples representing the data points for regression analysis, where each tuple contains an X value and
    /// a Y value.</param>
    public RegressionPvalue(List<(string id, double x, double y)> dataPoints) : base(dataPoints.Select(tuple => (tuple.x, tuple.y)))
    {
        // DataPoints are filled by the Add override during the base constructor; ids are not, so copy them here.
        _idPoints.AddRange(dataPoints.Select(tuple => tuple.id));
    }

    /// <summary>
    ///     Number of stored points in <see cref="DataPoints" />. Equals <see cref="Regression.N" /> after any
    ///     sequence of <see cref="Add(double, double)" /> and <see cref="Dec(double, double)" />.
    /// </summary>
    /// <returns>The number of stored (x, y) points.</returns>
    public int DataPointsCount() => _dataPoints.Count;

    /// <summary>
    ///     The <see cref="Regression.ToString" /> summary followed by the slope p-value, or "n/a" when the
    ///     p-value is invalid (<see cref="double.NaN" />; see <see cref="PValue" />).
    /// </summary>
    public override string ToString()
    {
        var p = PValue;
        var pValue = double.IsNaN(p) ? "n/a" : p.ToString("G4");
        return $"{base.ToString()} PValue: {pValue}";
    }

    private double _savedPvalue = double.NaN;
    private bool _isSavedPvalue = false;

    /// <summary>
    ///     Two-tailed p-value for the null hypothesis slope = 0 (Student t, n - 2 degrees of freedom).
    /// </summary>
    /// <value>
    ///     <para>A value in [0, 1], or <see cref="double.NaN" /> when the test is invalid. NaN is the only
    ///     "invalid" marker: this property never returns 1 or infinity as a stand-in, and never throws, so
    ///     invalid results can be filtered with <see cref="double.IsNaN" /> in large batches.</para>
    ///     <para>Invalid (NaN) when: fewer than 3 data points; any x or y is NaN or infinite; x has no
    ///     variation (all x equal); y has no variation (all y equal: slope 0 with zero residual, t = 0/0).</para>
    ///     <para>Valid edge case: a perfect fit with a non-zero slope (zero residual) returns 0.</para>
    ///     <para><see cref="Log10PValue" /> is the base-10 logarithm of this value, including when it underflows to 0.</para>
    /// </value>
    public double PValue
    {
        get
        {
            if (_isSavedPvalue)
                return _savedPvalue;

            _savedPvalue = ComputePValue();
            _isSavedPvalue = true;
            return _savedPvalue;
        }
    }

    private double ComputePValue()
    {
        if (!IsSlopeTestDefined())
            return double.NaN;

        if (MinY == MaxY)
            return double.NaN; // all y equal: slope 0, residual 0, t = 0/0

        var slope = Slope;
        var n = DataPoints.Count();
        var seSlope = ComputeSlopeStandardError(SumOfSquaresX, n);

        if (seSlope == 0)
            return slope == 0 ? double.NaN : 0.0; // perfect fit with non-zero slope: p = 0 is valid

        var t = slope / seSlope;
        if (double.IsNaN(t) || double.IsInfinity(t))
            return double.NaN;

        // Two-tailed p-value from the t distribution: p = 2 * CDF(-|t|), the lower tail.
        // (2 * (1 - CDF(|t|)) loses every digit below about 1e-16 and rounds tiny p-values to 0.)
        double degreesOfFreedom = n - 2;
        var pValue = 2 * DistributionCdf(-Math.Abs(t), degreesOfFreedom);

        if (double.IsNaN(pValue))
            return double.NaN;

        return Math.Clamp(pValue, 0.0, 1.0); // only absorbs floating-point rounding
    }

    /// <summary>
    ///     Base-10 logarithm of <see cref="PValue" />, the two-tailed test that the slope is not 0.
    /// </summary>
    /// <value>
    ///     <para>log10 of the Student t p-value with n − 2 degrees of freedom. NaN in every case where
    ///     <see cref="PValue" /> is NaN (fewer than 3 points, any NaN or infinite coordinate, all x equal,
    ///     or all y equal).</para>
    ///     <para>When <see cref="PValue" /> is positive this is <c>Math.Log10(PValue)</c>. Below about 1e-308
    ///     the probability underflows to 0 and this stays finite, computed from the log of the same
    ///     regularized incomplete beta. A perfect fit with a non-zero slope (<see cref="PValue" /> is 0
    ///     exactly, not by underflow) returns <see cref="double.NegativeInfinity" />. Never throws.
    ///     With a curve fit this is the log10 p-value of the linearized slope.</para>
    /// </value>
    public double Log10PValue
    {
        get
        {
            var p = PValue;
            if (double.IsNaN(p))
                return double.NaN;
            if (p > 0.0)
                return Math.Log10(p);

            // PValue is 0: either a perfect non-zero fit (true p = 0) or the t CDF underflowed.
            var n = DataPoints.Count();
            var seSlope = ComputeSlopeStandardError(SumOfSquaresX, n);
            if (seSlope == 0.0)
                return double.NegativeInfinity;

            var t = Slope / seSlope;
            if (!double.IsFinite(t))
                return double.NaN;

            return Log10TwoTailedStudentT(Math.Abs(t), n - 2.0);
        }
    }

    /// <summary>
    ///     True when the slope t-test is defined: at least 3 points, all finite, and x varies.
    ///     Shared by <see cref="PValue" />, <see cref="ConfidenceInterval" />,
    ///     <see cref="ConfidenceIntervalPlus" />, <see cref="MeanResponseInterval" />,
    ///     <see cref="PredictionInterval" /> and the stacked slope tests.
    /// </summary>
    internal bool IsSlopeTestDefined() =>
        DataPoints.Count() >= 3
        && !IsDataContainsNan
        && !IsDataContainsInf
        && MinX != MaxX
        && SumOfSquaresX > 0;

    /// <summary>
    ///     Corrected sum of squares of x: Sxx = sum((x - mean x)^2), accumulated with Welford's update
    ///     (see <see cref="Regression.CenteredSumSquaresX" />).
    /// </summary>
    internal double SumOfSquaresX => CenteredSumSquaresX;

    /// <summary>
    ///     Standard error of the slope: sqrt( (RSS / (n - 2)) / Sxx ).
    ///     (Previously divided by VarianceX = Sxx / n, which inflated the SE by sqrt(n).)
    /// </summary>
    private double ComputeSlopeStandardError(double sxx, int n) => Math.Sqrt(ResidualSumOfSquares / (n - 2) / sxx);

    internal double ResidualSumOfSquares
    {
        get
        {
            double rss = 0;
            var slope = Slope;

            // RSS = sum of (y - predicted y)^2, computed from centred values: residual = (y - mean y) - m (x - mean x).
            // Same value as y - (m x + b), but without the cancellation of m x + b when x is far from zero.
            foreach (var (x, y) in DataPoints)
            {
                var residual = DeviationY(y) - slope * DeviationX(x);
                rss += residual * residual;
            }

            return rss;
        }
    }

    /// <summary>
    ///     CDF of the t-distribution (for calculating p-value).
    ///     You can replace this with a library function if available.
    /// </summary>
    private static double DistributionCdf(double t, double degreesOfFreedom)
    {
        // Create a t-distribution with specified degrees of freedom
        var tDistribution = new StudentT(0, 1, degreesOfFreedom);

        // Compute the CDF at t
        return tDistribution.CumulativeDistribution(t);
    }

}

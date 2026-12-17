namespace LinearRegression;

// Slope comparisons between stacked levels. The arithmetic lives in SlopeComparisons so a
// standalone two-group or K-group test uses the same formulas. StackedRegression keeps the
// adjacent-pair, pairwise-pooled shape it has always written.
public static partial class StackedRegression
{
    private static StackedSlopeComparison[] BuildSlopeComparisons(List<FittedLevel> fitted)
    {
        if (fitted.Count < 2)
            return [];

        var result = new StackedSlopeComparison[fitted.Count - 1];
        for (var i = 0; i < fitted.Count - 1; i++)
        {
            var cmp = SlopeComparisons.CompareSlopes(fitted[i].Regression, fitted[i + 1].Regression);
            result[i] = new StackedSlopeComparison(
                fitted[i].Z,
                fitted[i + 1].Z,
                cmp.Difference,
                cmp.StandardError,
                cmp.TStatistic,
                cmp.DegreesOfFreedom,
                cmp.PValue);
        }

        return result;
    }

    private static StackedSlopeHomogeneity BuildSlopeHomogeneity(List<FittedLevel> fitted)
    {
        if (fitted.Count < 2)
            return new StackedSlopeHomogeneity(double.NaN, double.NaN, double.NaN, double.NaN);

        var h = SlopeComparisons.TestSlopeHomogeneity(fitted.Select(level => level.Regression));
        return new StackedSlopeHomogeneity(h.FStatistic, h.Df1, h.Df2, h.PValue);
    }
}

using LinearRegression;

namespace RegressionTest;

public class PValueTest(ITestOutputHelper testOutputHelper)
{
    [Fact]
    public void PValueToString()
    {
        var dataPoints = new List<(double x, double y)>();

        double x = 0;
        double y = -1;

        while (x < 100)
            dataPoints.Add((x++, y++));
        var regression = new RegressionPvalue(dataPoints);
        var text = regression.ToString();
        testOutputHelper.WriteLine(text);

        // RegressionPvalue.ToString = Regression.ToString + the slope p-value.
        Assert.StartsWith(new Regression(dataPoints).ToString(), text);
        Assert.EndsWith($" PValue: {regression.PValue:G4}", text);
    }

    [Fact]
    public void PValueToStringWithTooFewPointsShowsNa()
    {
        var regression = new RegressionPvalue([(1.0, 2.0), (2.0, 3.0)]);
        Assert.EndsWith(" PValue: n/a", regression.ToString());
    }

    [Fact]
    public void PValueToStringEmptyAndOnePointDoNotThrow()
    {
        Assert.EndsWith(" PValue: n/a", new RegressionPvalue().ToString());
        Assert.EndsWith(" PValue: n/a", new RegressionPvalue([(1.0, 2.0)]).ToString());
    }

    [Fact]
    public void EmptyPValueIsNaN()
    {
        var test = new RegressionPvalue();
        Assert.True(test.IsNaN);
    }

    [Fact]
    public void NewRegressionFromDataPointsHasSameValues()
    {
        var dataPoints = new List<(double x, double y)>();

        double x = 0;
        double y = -1;

        while (x < 100)
            dataPoints.Add((x++, y++));

        var original = new RegressionPvalue(dataPoints);
        var newFromDataPoints = new RegressionPvalue(original.DataPoints.ToList());

        Assert.Equal(original.DataPoints.Count(), newFromDataPoints.DataPoints.Count());
        for (int i = 0; i < original.DataPoints.Count(); i++)
        {
            Assert.Equal(original.DataPoints.ElementAt(i).x, newFromDataPoints.DataPoints.ElementAt(i).x);
            Assert.Equal(original.DataPoints.ElementAt(i).y, newFromDataPoints.DataPoints.ElementAt(i).y);
        }
        Assert.Equal(original.Slope, newFromDataPoints.Slope);

    }

    [Fact]
    public void R2IsBetweenZeroAndOne()
    {
        var dataPoints = new List<(double x, double y)>();
        for (int i = 0; i < 100; i++) dataPoints.Add((i, i * 2 + 1)); // Linear relationship

        var stat = new RegressionPvalue(dataPoints);

        testOutputHelper.WriteLine(stat.ToString());
        var r2 = stat.RSquared;
        Assert.True(r2 is >= 0 and <= 1, "R-squared should be between 0 and 1.");
    }

    [Fact]
    public void SlopeIsCorrect()
    {
        var dataPoints = new List<(double x, double y)>() { (1, 2), (2, 4), (3, 6) };
        var stat = new RegressionPvalue(dataPoints);
        Assert.Equal(2, stat.Slope);
    }

    [Fact]
    public void KnownDatasetStat()
    {
        var dataPoints = new List<(double x, double y)>();

        double x = 0;
        double y = -1;

        while (x < 100)
            dataPoints.Add((x++, y++));

        var stat = new RegressionPvalue(dataPoints);
        testOutputHelper.WriteLine(stat.ToString());

        Assert.False(stat.IsNaN);
        Assert.Equal(100, stat.DataPointsCount());

        Assert.Equal(0, stat.MinX);
        Assert.Equal(1, stat.Correlation);
        Assert.Equal(49.5, stat.MeanX);
        Assert.Equal(1, stat.Slope);

        testOutputHelper.WriteLine(stat.PValue
            .ToString($"P-value: {stat.PValue:F4}"));
    }

    [Fact]
    public void DataPointsIsReadAccessible()
    {
        var dataPoints = new List<(double x, double y)>
        {
            (1, 2),
            (2, 3)
        };
        var stat = new RegressionPvalue(dataPoints);
        Assert.NotNull(stat.DataPoints);
        Assert.Equal(2, stat.DataPoints.Count());
        Assert.Equal((1, 2), stat.DataPoints.ElementAt(0));
        Assert.Equal((2, 3), stat.DataPoints.ElementAt(1));
    }

    [Fact]
    public void PValueWithInsufficientDataReturnsNaN()
    {
        var dataPoints = new List<(double x, double y)>
        {
            (1, 2),
            (2, 3)
        };
        var stat = new RegressionPvalue(dataPoints);
        // Only 2 data points: the t-test has 0 degrees of freedom, so PValue is NaN (it used to throw)
        Assert.True(double.IsNaN(stat.PValue));
    }

    [Fact]
    public void PValueWithSufficientDataReturnsValidValue()
    {
        var dataPoints = new List<(double x, double y)>
        {
            (1, 2),
            (2, 3),
            (3, 4)
        };
        var stat = new RegressionPvalue(dataPoints);

        var pValue = stat.PValue;
        Assert.True(pValue is >= 0 and <= 1, "P-value should be between 0 and 1.");
    }

    [Fact]
    public void PValueWithNegativeSlopeReturnsValidValue()
    {
        var dataPoints = new List<(double x, double y)>
        {
            (1, 3.4),
            (2, 2),
            (3, 1)
        };

        var stat = new RegressionPvalue(dataPoints);

        var pValue = stat.PValue;
        Assert.True(pValue is >= 0 and <= 1, "P-value should be between 0 and 1.");
    }

    [Fact]
    public void PValueWithLargeDatasetReturnsValidValue()
    {
        var dataPoints = new List<(double x, double y)>();

        var j = 0;
        while (j < 1000)
            dataPoints.Add((j++, 2 * j + 1));

        var stat = new RegressionPvalue(dataPoints);

        var pValue = stat.PValue;
        Assert.True(pValue is >= 0 and <= 1, "P-value should be between 0 and 1.");
    }

    [Fact]
    public void PValueWithNoVariationInXReturnsNaN()
    {
        var dataPoints = new List<(double x, double y)>
        {
            (1, 2),
            (1, 3),
            (1, 4)
        };
        var stat = new RegressionPvalue(dataPoints);

        testOutputHelper.WriteLine(stat.ToString());

        // No variation in X: slope undefined, so PValue is NaN (it used to be 1.0)
        Assert.True(double.IsNaN(stat.PValue));
    }

    [Fact]
    public void PValueWithNaNValuesReturnsNaN()
    {
        var dataPoints = new List<(double x, double y)>
        {
            (1, double.NaN),
            (2, 3),
            (3, 4)
        };
        var stat = new RegressionPvalue(dataPoints);

        testOutputHelper.WriteLine(stat.ToString());

        var pValue = stat.PValue;
        Assert.True(double.IsNaN(pValue), "P-value should be NaN when data contains NaN values.");
    }

    [Fact]
    public void PValueWithAllNaNValuesReturnsNaN()
    {
        var dataPoints = new List<(double x, double y)>
        {
            (double.NaN, double.NaN),
            (double.NaN, double.NaN),
            (double.NaN, double.NaN)
        };

        var stat = new RegressionPvalue(dataPoints);

        testOutputHelper.WriteLine(stat.ToString());

        var pValue = stat.PValue;
        Assert.True(double.IsNaN(pValue), "P-value should be NaN when all data points are NaN.");
    }

    [Fact]
    public void PValueWithSingleDataPointReturnsNaN()
    {
        var dataPoints = new List<(double x, double y)>
        {
            (1, 2)
        };
        var stat = new RegressionPvalue(dataPoints);
        testOutputHelper.WriteLine(stat.ToString());
        // PValue is NaN (it used to throw)
        Assert.True(double.IsNaN(stat.PValue));
    }

    [Fact]
    public void PValueWithTwoDataPointsReturnsNaN()
    {

        var dataPoints = new List<(double x, double y)>
        {
            (1, 2),
            (2, 3)
        };

        var stat = new RegressionPvalue(dataPoints);

        testOutputHelper.WriteLine(stat.ToString());

        // PValue is NaN (it used to throw)
        Assert.True(double.IsNaN(stat.PValue));
    }

    [Fact]
    public void PValueWithThreeDataPointsReturnsValidValue()
    {
        var dataPoints = new List<(double x, double y)>
        {
            (1, 2),
            (2, 3),
            (3, 4)
        };

        var stat = new RegressionPvalue(dataPoints);

        testOutputHelper.WriteLine(stat.ToString());
        var pValue = stat.PValue;
        Assert.True(pValue is >= 0 and <= 1, "P-value should be between 0 and 1.");
    }

    [Fact]
    public void PValueWithNegativeSlopeAndNaNReturnsNaN()
    {
        var dataPoints = new List<(double x, double y)>
        {
            (1, 3),
            (2, double.NaN),
            (3, 1)
        };
        var stat = new RegressionPvalue(dataPoints);

        testOutputHelper.WriteLine(stat.ToString());
        var pValue = stat.PValue;
        Assert.True(double.IsNaN(pValue), "P-value should be NaN when data contains NaN values.");
    }

    [Fact]
    public void PValueWithZeroSlopeAndNaNReturnsNaN()
    {
        var dataPoints = new List<(double x, double y)>
        {
            (1, 2),
            (2, double.NaN),
            (3, 2)
        };

        var stat = new RegressionPvalue(dataPoints);

        testOutputHelper.WriteLine(stat.ToString());

        var pValue = stat.PValue;
        Assert.True(double.IsNaN(pValue), "P-value should be NaN when data contains NaN values.");
    }

    [Fact]
    public void PValueWithLargeDatasetAndNaNReturnsNaN()
    {
        var dataPoints = new List<(double x, double y)>();

        for (var i = 0; i < 1000; i++) dataPoints.Add(i % 100 == 0 ? (i, double.NaN) : (i, 2 * i + 1)); // Linear relationship
        // Introduce NaN every 100th point
        var stat = new RegressionPvalue(dataPoints);

        testOutputHelper.WriteLine(stat.ToString());
        var pValue = stat.PValue;
        Assert.True(double.IsNaN(pValue), "P-value should be NaN when data contains NaN values.");
    }

    [Fact]
    public void PValueWithLargeDatasetAndNoVariationInXReturnsNaN()
    {
        var dataPoints = new List<(double x, double y)>();
        for (var i = 0; i < 1000; i++) dataPoints.Add((1, i)); // All X values are 1

        var stat = new RegressionPvalue(dataPoints);

        testOutputHelper.WriteLine(stat.ToString());

        // No variation in X: PValue is NaN (it used to be 1.0)
        Assert.True(double.IsNaN(stat.PValue));
    }

    [Fact]
    public void PValueWithLargeDatasetAndNoVariationInXDescendingYReturnsNaN()
    {
        var dataPoints = new List<(double x, double y)>();
        for (var i = 0; i < 1000; i++) dataPoints.Add((1, 1000 - i)); // All X values are 1

        var stat = new RegressionPvalue(dataPoints);

        testOutputHelper.WriteLine(stat.ToString());
        // Degenerate (no variation in x): no valid t-test, so PValue is NaN (it used to be 1.0)
        Assert.True(double.IsNaN(stat.PValue));
    }

    [Fact]
    public void PValueWithAllPointsIdenticalReturnsNaN()
    {

        var dataPoints = new List<(double x, double y)>();
        for (var i = 0; i < 1000; i++) dataPoints.Add((1, 5));

        var stat = new RegressionPvalue(dataPoints);

        testOutputHelper.WriteLine(stat.ToString());
        // Degenerate (all points identical (no x or y variation)): no valid t-test, so PValue is NaN (it used to be 1.0)
        Assert.True(double.IsNaN(stat.PValue));
    }

    [Fact]
    public void PValueWithNaNYReturnsNaN()
    {
        // Three numeric points, one of them a NaN y.
        var dataPoints = new List<(double x, double y)>
        {
            (1, 2),
            (2, double.NaN),
            (3, 4)
        };

        var stat = new RegressionPvalue(dataPoints);

        testOutputHelper.WriteLine(stat.ToString());

        var pValue = stat.PValue;
        Assert.True(double.IsNaN(pValue), "P-value should be NaN when data contains NaN values.");
    }

    [Fact]
    public void PValueWithNegativeAndPositiveValuesReturnsValidValue()
    {
        var dataPoints = new List<(double x, double y)>
        {
            (-1, -2),
            (0, 0),
            (1, 2)
        };

        var stat = new RegressionPvalue(dataPoints);

        testOutputHelper.WriteLine(stat.ToString());
        var pValue = stat.PValue;
        Assert.True(pValue is >= 0 and <= 1, "P-value should be between 0 and 1.");
    }

    [Fact]
    public void PValueWithLargeNegativeValuesReturnsValidValue()
    {
        var dataPoints = new List<(double x, double y)>
        {
            (-1000, -2000),
            (-500, -1000),
            (0, 0)
        };
        var stat = new RegressionPvalue(dataPoints);

        testOutputHelper.WriteLine(stat.ToString());
        var pValue = stat.PValue;
        Assert.True(pValue is >= 0 and <= 1, "P-value should be between 0 and 1.");
    }

    [Fact]
    public void PValueWithLargePositiveValuesReturnsValidValue()
    {
        var dataPoints = new List<(double x, double y)>
        {
            (1000, 2000),
            (500, 1000),
            (0, 0)
        };

        var stat = new RegressionPvalue(dataPoints);

        testOutputHelper.WriteLine(stat.ToString());

        var pValue = stat.PValue;
        Assert.True(pValue is >= 0 and <= 1, "P-value should be between 0 and 1.");
    }

    [Fact]
    public void PValueWithMixedSignValuesReturnsValidValue()
    {
        var dataPoints = new List<(double x, double y)>
        {
            (-1, -2),
            (0, 0),
            (1, 2)
        };
        var stat = new RegressionPvalue(dataPoints);

        testOutputHelper.WriteLine(stat.ToString());
        var pValue = stat.PValue;
        Assert.True(pValue is >= 0 and <= 1, "P-value should be between 0 and 1.");
    }

    [Fact]
    public void PValueWithLargeDatasetAndMixedSignValuesReturnsValidValue()
    {
        var dataPoints = new List<(double x, double y)>();

        for (var i = -500; i < 500; i++) dataPoints.Add((i, 2 * i + 1)); // Linear relationship with mixed signs

        var stat = new RegressionPvalue(dataPoints);

        testOutputHelper.WriteLine(stat.ToString());

        var pValue = stat.PValue;
        Assert.True(pValue is >= 0 and <= 1, "P-value should be between 0 and 1.");
    }

    [Fact]
    public void PValueWithLargeDatasetAndAllYZeroReturnsNaN()
    {
        var dataPoints = new List<(double x, double y)>();
        for (var i = 0; i < 1000; i++) dataPoints.Add((i, 0)); // All Y values are zero
        var stat = new RegressionPvalue(dataPoints);

        testOutputHelper.WriteLine(stat.ToString());
        // Degenerate (constant y (all zero)): no valid t-test, so PValue is NaN (it used to be 1.0)
        Assert.True(double.IsNaN(stat.PValue));
    }

    [Fact]
    public void PValueWithLargeDatasetAndNegativeValuesReturnsValidValue()
    {
        var dataPoints = new List<(double x, double y)>();
        for (var i = 0; i < 1000; i++) dataPoints.Add((i, -2 * i - 1)); // Linear relationship with negative values
        var stat = new RegressionPvalue(dataPoints);

        testOutputHelper.WriteLine(stat.ToString());
        var pValue = stat.PValue;
        Assert.True(pValue is >= 0 and <= 1, "P-value should be between 0 and 1.");
    }

    [Fact]
    public void PValueWithLargeDatasetAndPositiveValuesReturnsValidValue()
    {
        var dataPoints = new List<(double x, double y)>();
        for (var i = 0; i < 1000; i++) dataPoints.Add((i, 2 * i + 1)); // Linear relationship with positive values
        var stat = new RegressionPvalue(dataPoints);

        testOutputHelper.WriteLine(stat.ToString());
        var pValue = stat.PValue;
        Assert.True(pValue is >= 0 and <= 1, "P-value should be between 0 and 1.");
    }

    [Fact]
    public void PValueWithLargeDatasetAndConstantYReturnsNaN()
    {
        var dataPoints = new List<(double x, double y)>();
        for (var i = 0; i < 1000; i++) dataPoints.Add((i, 5)); // All Y values are constant
        var stat = new RegressionPvalue(dataPoints);

        testOutputHelper.WriteLine(stat.ToString());
        // Degenerate (constant y): no valid t-test, so PValue is NaN (it used to be 1.0)
        Assert.True(double.IsNaN(stat.PValue));
    }

    [Fact]
    public void PValueWithLargeDatasetAndNegativeSlopeReturnsValidValue()
    {
        var dataPoints = new List<(double x, double y)>();
        for (var i = 0; i < 1000; i++) dataPoints.Add((i, 1000 - i)); // Negative slope
        var stat = new RegressionPvalue(dataPoints);

        testOutputHelper.WriteLine(stat.ToString());
        var pValue = stat.PValue;
        Assert.True(pValue is >= 0 and <= 1, "P-value should be between 0 and 1.");
    }

    [Fact]
    public void PValueWithLargeDatasetAndPositiveSlopeReturnsValidValue()
    {
        var dataPoints = new List<(double x, double y)>();

        for (var i = 0; i < 1000; i++)
            dataPoints.Add((i, 2 * i + 1)); // Linear relationship with positive slope

        var stat = new RegressionPvalue(dataPoints);

        testOutputHelper.WriteLine(stat.ToString());
        var pValue = stat.PValue;
        Assert.True(pValue is >= 0 and <= 1, "P-value should be between 0 and 1.");
    }
}
using LinearRegression;

namespace RegressionTest;

/// <summary>
///     Holm FWER-adjusted p-values and Benjamini-Yekutieli q-values on
///     <see cref="RegressionQValue" /> (issue #30). Reference values: statsmodels
///     <c>multipletests(p, method="holm")</c> and <c>method="fdr_by"</c>, with
///     <c>method="fdr_bh"</c> for the Benjamini-Hochberg comparisons.
/// </summary>
public class MultipleTestingTests
{
    // Hand-checkable family. Sorted: 0.01, 0.03, 0.04, 0.20, 0.50; m = 5.
    // Holm: min(1, (m-j+1) p_(j)) then running max:
    //   j=1: 5*0.01 = 0.05; j=2: 4*0.03 = 0.12; j=3: 3*0.04 = 0.12;
    //   j=4: 2*0.20 = 0.40; j=5: 1*0.50 = 0.50.
    // BH step-up (p m / k, running min, cap 1):
    //   k=5: 0.50; k=4: 0.25; k=3: 0.04*5/3 = 1/15; k=2: 0.075 → 1/15; k=1: 0.05.
    // BY = cap(BH * c(5)), c(5) = 1 + 1/2 + 1/3 + 1/4 + 1/5 = 2.2833...
    private static readonly double[] Hand5 = [0.01, 0.04, 0.03, 0.20, 0.50];
    private static readonly double[] Hand5Holm = [0.05, 0.12, 0.12, 0.40, 0.50];
    private static readonly double[] Hand5Bh =
        [0.049999999999999996, 0.06666666666666667, 0.06666666666666667, 0.25, 0.50];
    private static readonly double[] Hand5By =
        [0.11416666666666667, 0.15222222222222223, 0.15222222222222223, 0.5708333333333333, 1.0];

    private static readonly double[] Ties20 =
    [
        0.001, 0.01, 0.01, 0.02, 0.05, 0.05, 0.05, 0.08, 0.10, 0.10,
        0.15, 0.20, 0.25, 0.30, 0.40, 0.50, 0.60, 0.80, 0.90, 1.00
    ];

    private static readonly double[] Ties20Holm =
    [
        0.02, 0.19, 0.19, 0.34, 0.8, 0.8, 0.8, 1.0, 1.0, 1.0,
        1.0, 1.0, 1.0, 1.0, 1.0, 1.0, 1.0, 1.0, 1.0, 1.0
    ];

    private static readonly double[] Ties20By =
    [
        0.07195479314287363, 0.23984931047624547, 0.23984931047624547, 0.35977396571436815,
        0.5139628081633831, 0.5139628081633831, 0.5139628081633831, 0.7195479314287363,
        0.7195479314287365, 0.7195479314287365, 0.9812017246755494, 1.0, 1.0, 1.0, 1.0, 1.0,
        1.0, 1.0, 1.0, 1.0
    ];

    // Fixed "random" family of 16; statsmodels multipletests.
    private static readonly double[] Random16 =
    [
        0.137, 0.002, 0.891, 0.044, 0.512, 0.023, 0.078, 0.334,
        0.009, 0.650, 0.041, 0.221, 0.003, 0.970, 0.015, 0.180
    ];

    private static readonly double[] Random16Holm =
    [
        1.0, 0.032, 1.0, 0.451, 1.0, 0.276, 0.702, 1.0,
        0.126, 1.0, 0.451, 1.0, 0.045, 1.0, 0.195, 1.0
    ];

    private static readonly double[] Random16By =
    [
        0.8233953281286617, 0.08113749583749584, 1.0, 0.34000474446188733, 1.0,
        0.24882165390165395, 0.527393722943723, 1.0, 0.16227499167499168, 1.0,
        0.34000474446188733, 1.0, 0.08113749583749584, 1.0, 0.2028437395937396,
        0.9736499500499501
    ];

    // Valid subset m = 7: 0.001, 0.01, 0.03, 0.04, 0.04, 0.20, 0.50.
    private static readonly double[] Mixed =
        [0.01, double.NaN, 0.04, 0.03, -0.1, 0.20, 1.5, 0.04, 0.5, double.NaN, 0.001];

    private static readonly double[] MixedHolm =
        [0.06, double.NaN, 0.16, 0.15, double.NaN, 0.4, double.NaN, 0.16, 0.5, double.NaN, 0.007];

    private static readonly double[] MixedBy =
    [
        0.09075, double.NaN, 0.14519999999999997, 0.14519999999999997, double.NaN, 0.605,
        double.NaN, 0.14519999999999997, 1.0, double.NaN, 0.01815
    ];

    private static void AssertClose(double[] expected, double[] actual)
    {
        Assert.Equal(expected.Length, actual.Length);
        for (var i = 0; i < expected.Length; i++)
        {
            if (double.IsNaN(expected[i]))
            {
                Assert.True(double.IsNaN(actual[i]), $"index {i}: expected NaN, got {actual[i]:R}");
                continue;
            }

            var scale = Math.Max(Math.Abs(expected[i]), 1e-300);
            Assert.True(Math.Abs(expected[i] - actual[i]) / scale <= 1e-12,
                $"index {i}: expected {expected[i]:R}, got {actual[i]:R}");
        }
    }

    [Fact]
    public void Hand5_MatchesStatsmodelsAndArithmetic()
    {
        AssertClose(Hand5Holm, RegressionQValue.Holm(Hand5));
        AssertClose(Hand5Bh, RegressionQValue.BenjaminiHochberg(Hand5));
        AssertClose(Hand5By, RegressionQValue.BenjaminiYekutieli(Hand5));
    }

    [Fact]
    public void Ties20_MatchesStatsmodels()
    {
        AssertClose(Ties20Holm, RegressionQValue.Holm(Ties20));
        AssertClose(Ties20By, RegressionQValue.BenjaminiYekutieli(Ties20));
    }

    [Fact]
    public void Random16_MatchesStatsmodels()
    {
        AssertClose(Random16Holm, RegressionQValue.Holm(Random16));
        AssertClose(Random16By, RegressionQValue.BenjaminiYekutieli(Random16));
    }

    [Fact]
    public void MixedInvalidEntries_MatchStatsmodelsOnValidSubset()
    {
        AssertClose(MixedHolm, RegressionQValue.Holm(Mixed));
        AssertClose(MixedBy, RegressionQValue.BenjaminiYekutieli(Mixed));
        AssertClose(
            RegressionQValue.BenjaminiHochberg([0.01, 0.04, 0.03, 0.20, 0.04, 0.5, 0.001]),
            [.. RegressionQValue.BenjaminiHochberg(Mixed).Where(v => !double.IsNaN(v))]);
    }

    [Fact]
    public void AllInvalid_AllNaN()
    {
        double[] p = [double.NaN, -0.1, 1.5, double.NaN];
        var holm = RegressionQValue.Holm(p);
        var by = RegressionQValue.BenjaminiYekutieli(p);
        Assert.Equal(4, holm.Length);
        Assert.All(holm, v => Assert.True(double.IsNaN(v)));
        Assert.All(by, v => Assert.True(double.IsNaN(v)));
    }

    [Fact]
    public void Empty_EmptyArray()
    {
        Assert.Empty(RegressionQValue.Holm([]));
        Assert.Empty(RegressionQValue.BenjaminiYekutieli([]));
    }

    [Theory]
    [InlineData(0.0)]
    [InlineData(1.0)]
    [InlineData(0.05)]
    public void SingleP_EqualsItself(double p)
    {
        AssertClose([p], RegressionQValue.Holm([p]));
        AssertClose([p], RegressionQValue.BenjaminiYekutieli([p]));
    }

    [Fact]
    public void ZeroAndOne_MatchStatsmodels()
    {
        double[] p = [0.0, 0.01, 1.0, 0.5];
        AssertClose([0.0, 0.03, 1.0, 1.0], RegressionQValue.Holm(p));
        AssertClose([0.0, 0.04166666666666666, 1.0, 1.0], RegressionQValue.BenjaminiYekutieli(p));
    }

    [Fact]
    public void TiedPValues_SameAdjustmentRegardlessOfOrder()
    {
        double[] original = [0.02, 0.01, 0.01, 0.20, 0.05, 0.05, 0.05, 0.20];
        double[] shuffled = [0.05, 0.20, 0.01, 0.05, 0.02, 0.01, 0.20, 0.05];

        static Dictionary<double, HashSet<double>> Group(double[] raw, double[] adj)
        {
            var map = new Dictionary<double, HashSet<double>>();
            for (var i = 0; i < raw.Length; i++)
            {
                if (!map.TryGetValue(raw[i], out var set))
                    map[raw[i]] = set = [];
                set.Add(adj[i]);
            }
            return map;
        }

        var holmA = Group(original, RegressionQValue.Holm(original));
        var holmB = Group(shuffled, RegressionQValue.Holm(shuffled));
        var byA = Group(original, RegressionQValue.BenjaminiYekutieli(original));
        var byB = Group(shuffled, RegressionQValue.BenjaminiYekutieli(shuffled));

        foreach (var p in original.Distinct())
        {
            Assert.Single(holmA[p]);
            Assert.Single(holmB[p]);
            Assert.Single(byA[p]);
            Assert.Single(byB[p]);
            Assert.Equal(holmA[p].Single(), holmB[p].Single(), 12);
            Assert.Equal(byA[p].Single(), byB[p].Single(), 12);
        }
    }

    [Fact]
    public void Holm_AtMostBonferroni_AtLeastRaw()
    {
        foreach (var p in new[] { Hand5, Ties20, Random16, RandomFamily(200) })
        {
            var holm = RegressionQValue.Holm(p);
            var m = p.Count(v => v >= 0 && v <= 1);
            for (var i = 0; i < p.Length; i++)
            {
                if (!(p[i] >= 0 && p[i] <= 1))
                    continue;
                Assert.InRange(holm[i], p[i], Math.Min(1.0, m * p[i]) + 1e-15);
            }
        }
    }

    [Fact]
    public void BenjaminiYekutieli_AtLeastBenjaminiHochberg()
    {
        foreach (var p in new[] { Hand5, Ties20, Random16, Mixed, RandomFamily(200) })
        {
            var bh = RegressionQValue.BenjaminiHochberg(p);
            var by = RegressionQValue.BenjaminiYekutieli(p);
            for (var i = 0; i < p.Length; i++)
            {
                if (double.IsNaN(bh[i]))
                {
                    Assert.True(double.IsNaN(by[i]));
                    continue;
                }
                Assert.True(by[i] + 1e-15 >= bh[i], $"index {i}: BY {by[i]:R} < BH {bh[i]:R}");
            }
        }
    }

    [Fact]
    public void Both_MonotoneInRank()
    {
        foreach (var p in new[] { Hand5, Ties20, Random16, RandomFamily(200) })
        {
            var order = Enumerable.Range(0, p.Length).OrderBy(i => p[i]).ToArray();
            var holm = RegressionQValue.Holm(p);
            var by = RegressionQValue.BenjaminiYekutieli(p);
            for (var k = 1; k < order.Length; k++)
            {
                Assert.True(holm[order[k]] + 1e-15 >= holm[order[k - 1]]);
                Assert.True(by[order[k]] + 1e-15 >= by[order[k - 1]]);
            }
        }
    }

    [Fact]
    public void BenjaminiYekutieli_EqualsBenjaminiHochbergTimesHarmonicNumberBeforeCap()
    {
        foreach (var p in new[] { Hand5, Ties20, Random16, Mixed, RandomFamily(200) })
        {
            var bh = RegressionQValue.BenjaminiHochberg(p);
            var by = RegressionQValue.BenjaminiYekutieli(p);
            var m = p.Count(v => v >= 0 && v <= 1);
            var c = 0.0;
            for (var k = m; k >= 1; k--)
                c += 1.0 / k;

            for (var i = 0; i < p.Length; i++)
            {
                if (double.IsNaN(bh[i]))
                    continue;
                var expected = Math.Min(1.0, bh[i] * c);
                var scale = Math.Max(Math.Abs(expected), 1e-300);
                Assert.True(Math.Abs(expected - by[i]) / scale <= 1e-12,
                    $"index {i}: expected {expected:R}, got {by[i]:R}");
            }
        }
    }

    private static double[] RandomFamily(int n)
    {
        var rng = new Random(20261204);
        return Enumerable.Range(0, n).Select(_ => rng.NextDouble()).ToArray();
    }
}

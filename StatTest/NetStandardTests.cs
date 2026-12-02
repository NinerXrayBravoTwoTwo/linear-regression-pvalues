using System.Reflection;
using System.Runtime.Versioning;
using LinearRegression;

namespace RegressionTest;

/// <summary>
///     The netstandard2.0 build has to give the same numbers as net8.0 and net10.0. The error-free product behind
///     the double-double sums uses FMA where the runtime has it and Dekker's algorithm on netstandard2.0; the
///     Dekker form is compiled everywhere, so it is checked here against the FMA form on every target. The suite
///     also runs against the netstandard2.0 assembly (see the comment in RegressionTest.csproj).
/// </summary>
public class NetStandardTests
{
    [Fact]
    public void LibraryUnderTest_IsTheExpectedBuild()
    {
        var framework = typeof(Regression).Assembly.GetCustomAttribute<TargetFrameworkAttribute>()!.FrameworkName;
#if LIB_NETSTANDARD20
        Assert.Equal(".NETStandard,Version=v2.0", framework);
#else
        Assert.StartsWith(".NETCoreApp,Version=v", framework);
#endif
    }

    private static void AssertSameProduct(double a, double b)
    {
        var dekker = DoubleDouble.TwoProductDekker(a, b);
        var reference = DoubleDouble.TwoProductReference(a, b);
        Assert.Equal(BitConverter.DoubleToInt64Bits(reference.Hi), BitConverter.DoubleToInt64Bits(dekker.Hi));
        if (double.IsNaN(reference.Lo))
            Assert.True(double.IsNaN(dekker.Lo), $"{a:R} * {b:R}: lo should be NaN, got {dekker.Lo:R}");
        else
            Assert.True(reference.Lo == dekker.Lo, $"{a:R} * {b:R}: FMA error {reference.Lo:R}, Dekker {dekker.Lo:R}");
    }

    [Fact]
    public void TwoProduct_DekkerEqualsFma_RandomValuesAcrossMagnitudes()
    {
        var rng = new Random(20261202);
        for (var i = 0; i < 200_000; i++)
        {
            var a = (rng.NextDouble() - 0.5) * Math.Pow(10, rng.Next(-120, 120));
            var b = (rng.NextDouble() - 0.5) * Math.Pow(10, rng.Next(-120, 120));
            AssertSameProduct(a, b);
        }
    }

    [Fact]
    public void TwoProduct_DekkerEqualsFma_AwkwardValues()
    {
        double[] values =
        [
            0, 1, -1, 3, 0.1, 1.0 / 3, Math.PI, 1e9 + 1, 1e9 + 0.001, 134217729.0, 134217728.0, 67108865.0,
            1e150, -1e150, 1e200, 6.7e299, 6.7e299 * 1.01, 1e300, 1.7e308, 1e-150, 1e-200, double.Epsilon * 1e200,
            double.MaxValue, 2.0 / 3, 4503599627370497.0, 9007199254740993.0
        ];
        foreach (var a in values)
        foreach (var b in values)
        {
            // Products near or below the subnormal range keep their last bits in the FMA form only; the library
            // never multiplies values that small (documented in DoubleDouble.TwoProductDekker).
            var p = Math.Abs(a * b);
            if (p != 0 && p < 1e-280) continue;
            AssertSameProduct(a, b);
            AssertSameProduct(-a, b);
        }
    }

    [Fact]
    public void TwoProduct_DekkerEqualsFma_NonFiniteAndOverflow()
    {
        double[] values = [double.NaN, double.PositiveInfinity, double.NegativeInfinity, 0, 1, 1e200, -1e200, double.MaxValue];
        foreach (var a in values)
        foreach (var b in values)
            AssertSameProduct(a, b);
    }

    [Fact]
    public void TwoProduct_ExactForSimpleCases()
    {
        // (2^27 + 1)^2 = 2^54 + 2^28 + 1 needs 55 bits: the double holds 2^54 + 2^28, the error is exactly 1.
        var p = DoubleDouble.TwoProductDekker(134217729.0, 134217729.0);
        Assert.Equal(18014398777917440.0, p.Hi);
        Assert.Equal(1.0, p.Lo);
    }

    [Fact]
    public void StreamingStatistics_FarFromZeroAndDec_AreStable()
    {
        // Same data the Welford tests use: x = 1e9 + k. Exercises Add, Dec and the double-double products.
        var all = Enumerable.Range(0, 20).Select(k => (x: 1e9 + k, y: 3.0 * k + (k % 3))).ToList();
        var r = new Regression(all);
        r.Dec(all[7].x, all[7].y);
        var without = new Regression(all.Where((_, i) => i != 7).ToList());
        Assert.Equal(without.N, r.N);
        Assert.Equal(without.Slope, r.Slope, 9);
        Assert.Equal(without.VarianceX, r.VarianceX, 9);
        Assert.Equal(without.StdDevY, r.StdDevY, 9);
    }
}

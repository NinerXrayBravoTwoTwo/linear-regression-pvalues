namespace LinearRegression;

/// <summary>
///     Unevaluated sum hi + lo of two doubles (about 32 significant digits), used for the streaming moments so a
///     Welford downdate (<see cref="Regression.Dec(double, double)" />) can remove a point exactly enough even when that
///     point dominated the sums. Error-free transforms: Knuth TwoSum and a TwoProduct (FMA on net8.0 and later, Dekker's algorithm on netstandard2.0).
/// </summary>
[Serializable]
internal readonly struct DoubleDouble
{
    public readonly double Hi;
    public readonly double Lo;

    public DoubleDouble(double hi, double lo = 0)
    {
        Hi = hi;
        Lo = lo;
    }

    public static readonly DoubleDouble Zero = new(0);

    /// <summary>Nearest double to hi + lo.</summary>
    public double Value => Hi + Lo;

    public static implicit operator DoubleDouble(double d) => new(d);

    private static DoubleDouble TwoSum(double a, double b)
    {
        var s = a + b;
        var bb = s - a;
        var err = (a - (s - bb)) + (b - bb);
        return new DoubleDouble(s, err);
    }

    private static DoubleDouble QuickTwoSum(double a, double b)
    {
        var s = a + b;
        return new DoubleDouble(s, b - (s - a));
    }

    private static DoubleDouble TwoProduct(double a, double b)
    {
#if NETSTANDARD2_0
        return TwoProductDekker(a, b); // Math.FusedMultiplyAdd does not exist on netstandard2.0
#else
        var p = a * b;
        return new DoubleDouble(p, Math.FusedMultiplyAdd(a, b, -p));
#endif
    }

    private const double Splitter = 134217729.0;               // 2^27 + 1 (Veltkamp)
    private const double SplitThreshold = 6.69692879491417e299; // 2^996: above this Splitter * a would overflow
    private const double Scale = 268435456.0;                   // 2^28

    /// <summary>
    ///     Veltkamp split of <paramref name="a" /> (|a| at most 2^996) into a high and a low half of 26 bits each,
    ///     so products of the halves are exact.
    /// </summary>
    private static void Split(double a, out double hi, out double lo)
    {
        var u = Splitter * a;
        hi = u - (u - a);
        lo = a - hi;
    }

    /// <summary>
    ///     Error-free product by Dekker's algorithm (no FMA needed): p = fl(a·b) and the exact rounding error
    ///     e, with a·b = p + e. Gives the same (p, e) as the FMA form for every product that does not underflow
    ///     (|a·b| above about 1e-280), including overflow and non-finite inputs. This is what netstandard2.0
    ///     uses; it is compiled on every target so the tests can compare it with the FMA form.
    /// </summary>
    internal static DoubleDouble TwoProductDekker(double a, double b)
    {
        var p = a * b;
        if (!Num.IsFinite(p)) // overflow or NaN: same (hi, lo) the FMA form gives, so every target agrees
            return new DoubleDouble(p, Num.IsFinite(a) && Num.IsFinite(b) ? -p : double.NaN);

        // An operand above 2^996 cannot be split without overflow. The product is finite, so the other operand is
        // below 2^28: scale the big one down by 2^-28 (exact), multiply, and scale the result back (exact).
        if (Math.Abs(a) > SplitThreshold)
        {
            var scaled = TwoProductDekker(a / Scale, b);
            return new DoubleDouble(p, scaled.Lo * Scale);
        }

        if (Math.Abs(b) > SplitThreshold)
        {
            var scaled = TwoProductDekker(a, b / Scale);
            return new DoubleDouble(p, scaled.Lo * Scale);
        }

        Split(a, out var ah, out var al);
        Split(b, out var bh, out var bl);
        var err = ((ah * bh - p) + ah * bl + al * bh) + al * bl;
        return new DoubleDouble(p, err);
    }

    /// <summary>The FMA form of the error-free product, for tests (same result as <see cref="TwoProductDekker" />).</summary>
    internal static DoubleDouble TwoProductReference(double a, double b) => TwoProduct(a, b);

    /// <summary>Exact difference a - b of two doubles.</summary>
    public static DoubleDouble Difference(double a, double b) => TwoSum(a, -b);

    public static DoubleDouble operator +(DoubleDouble a, DoubleDouble b)
    {
        var s = TwoSum(a.Hi, b.Hi);
        var t = TwoSum(a.Lo, b.Lo);
        var hi = s.Hi;
        var lo = s.Lo + t.Hi;
        var u = QuickTwoSum(hi, lo);
        return QuickTwoSum(u.Hi, u.Lo + t.Lo);
    }

    public static DoubleDouble operator -(DoubleDouble a) => new(-a.Hi, -a.Lo);

    public static DoubleDouble operator -(DoubleDouble a, DoubleDouble b) => a + -b;

    public static DoubleDouble operator *(DoubleDouble a, DoubleDouble b)
    {
        var p = TwoProduct(a.Hi, b.Hi);
        var lo = p.Lo + (a.Hi * b.Lo + a.Lo * b.Hi);
        return QuickTwoSum(p.Hi, lo);
    }

    public static DoubleDouble operator /(DoubleDouble a, double b)
    {
        var q1 = a.Hi / b;
        var r = a - TwoProduct(q1, b);
        var q2 = r.Hi / b;
        r -= TwoProduct(q2, b);
        var q3 = r.Hi / b;
        var q = QuickTwoSum(q1, q2);
        return q + q3;
    }
}

using System.Globalization;

namespace LinearRegression;

public sealed partial class CurveTransform
{
    /// <summary>
    ///     Signed log offset on x only: x′ = sign(x)·log(1 + |x|/a), y′ = y. Domain is every finite x,
    ///     including zero and negatives. Inverse is sign(z)·a·(e^|z| − 1).
    ///     This is a named <see cref="CurveFit.Custom" /> transform, so
    ///     <see cref="Regression.CurveB" /> stays the linearized intercept rather than
    ///     <c>Math.Exp(<see cref="Regression.YIntercept" />)</c>.
    /// </summary>
    /// <param name="a">Offset. Must be finite and strictly greater than 0.</param>
    /// <returns>A named custom transform whose <see cref="Name" /> is <c>signed-log-x(a=…)</c>.</returns>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="a" /> is not finite, or
    ///     <paramref name="a" /> ≤ 0 (including −0.0).</exception>
    public static CurveTransform SignedLogX(double a) =>
        CreateSignedLog(a, "signed-log-x", transformX: true, transformY: false);

    /// <summary>
    ///     Signed log offset on y only: x′ = x, y′ = sign(y)·log(1 + |y|/a). Domain is every finite y,
    ///     including zero and negatives. Inverse is sign(z)·a·(e^|z| − 1).
    ///     This is a named <see cref="CurveFit.Custom" /> transform, so
    ///     <see cref="Regression.CurveB" /> stays the linearized intercept rather than
    ///     <c>Math.Exp(<see cref="Regression.YIntercept" />)</c>.
    /// </summary>
    /// <param name="a">Offset. Must be finite and strictly greater than 0.</param>
    /// <returns>A named custom transform whose <see cref="Name" /> is <c>signed-log-y(a=…)</c>.</returns>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="a" /> is not finite, or
    ///     <paramref name="a" /> ≤ 0 (including −0.0).</exception>
    public static CurveTransform SignedLogY(double a) =>
        CreateSignedLog(a, "signed-log-y", transformX: false, transformY: true);

    /// <summary>
    ///     Signed log offset on both axes: x′ = sign(x)·log(1 + |x|/a), y′ = sign(y)·log(1 + |y|/a).
    ///     Domain is every finite x and y, including zero and negatives. Inverse on each axis is
    ///     sign(z)·a·(e^|z| − 1).
    ///     This is a named <see cref="CurveFit.Custom" /> transform, so
    ///     <see cref="Regression.CurveB" /> stays the linearized intercept rather than
    ///     <c>Math.Exp(<see cref="Regression.YIntercept" />)</c>.
    /// </summary>
    /// <param name="a">Offset. Must be finite and strictly greater than 0.</param>
    /// <returns>A named custom transform whose <see cref="Name" /> is <c>signed-log-xy(a=…)</c>.</returns>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="a" /> is not finite, or
    ///     <paramref name="a" /> ≤ 0 (including −0.0).</exception>
    public static CurveTransform SignedLogXY(double a) =>
        CreateSignedLog(a, "signed-log-xy", transformX: true, transformY: true);

    /// <summary>
    ///     Unsigned log offset on x only: x′ = ln(x + a) on x ≥ 0, y′ = y. Inverse is e^z − a.
    ///     A negative x, a non-finite x, or x + a ≤ 0 (including x = 0 and a = 0) becomes
    ///     <see cref="double.NaN" />. Inverse values that would land below x ≥ 0 are also NaN.
    ///     This is a named <see cref="CurveFit.Custom" /> transform, so
    ///     <see cref="Regression.CurveB" /> stays the linearized intercept rather than
    ///     <c>Math.Exp(<see cref="Regression.YIntercept" />)</c>.
    /// </summary>
    /// <param name="a">Offset. Must be finite and ≥ 0. Zero matches the standard ln(x) on x &gt; 0.</param>
    /// <returns>A named custom transform whose <see cref="Name" /> is <c>unsigned-log-x(a=…)</c>.</returns>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="a" /> is not finite, or
    ///     <paramref name="a" /> &lt; 0.</exception>
    public static CurveTransform UnsignedLogX(double a) =>
        CreateUnsignedLog(a, "unsigned-log-x", transformX: true, transformY: false);

    /// <summary>
    ///     Unsigned log offset on y only: x′ = x, y′ = ln(y + a) on y ≥ 0. Inverse is e^z − a.
    ///     A negative y, a non-finite y, or y + a ≤ 0 (including y = 0 and a = 0) becomes
    ///     <see cref="double.NaN" />. Inverse values that would land below y ≥ 0 are also NaN.
    ///     This is a named <see cref="CurveFit.Custom" /> transform, so
    ///     <see cref="Regression.CurveB" /> stays the linearized intercept rather than
    ///     <c>Math.Exp(<see cref="Regression.YIntercept" />)</c>.
    /// </summary>
    /// <param name="a">Offset. Must be finite and ≥ 0. Zero matches the standard ln(y) on y &gt; 0.</param>
    /// <returns>A named custom transform whose <see cref="Name" /> is <c>unsigned-log-y(a=…)</c>.</returns>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="a" /> is not finite, or
    ///     <paramref name="a" /> &lt; 0.</exception>
    public static CurveTransform UnsignedLogY(double a) =>
        CreateUnsignedLog(a, "unsigned-log-y", transformX: false, transformY: true);

    /// <summary>
    ///     Unsigned log offset on both axes: x′ = ln(x + a) on x ≥ 0, y′ = ln(y + a) on y ≥ 0.
    ///     Inverse on each axis is e^z − a. A negative or non-finite coordinate, or a coordinate
    ///     whose sum with a is ≤ 0 (including 0 when a = 0), becomes <see cref="double.NaN" />.
    ///     Inverse values that would land below the original ≥ 0 domain are also NaN.
    ///     This is a named <see cref="CurveFit.Custom" /> transform, so
    ///     <see cref="Regression.CurveB" /> stays the linearized intercept rather than
    ///     <c>Math.Exp(<see cref="Regression.YIntercept" />)</c>.
    /// </summary>
    /// <param name="a">Offset. Must be finite and ≥ 0. Zero matches the standard ln on values &gt; 0.</param>
    /// <returns>A named custom transform whose <see cref="Name" /> is <c>unsigned-log-xy(a=…)</c>.</returns>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="a" /> is not finite, or
    ///     <paramref name="a" /> &lt; 0.</exception>
    public static CurveTransform UnsignedLogXY(double a) =>
        CreateUnsignedLog(a, "unsigned-log-xy", transformX: true, transformY: true);

    private static CurveTransform CreateSignedLog(double a, string axisName, bool transformX, bool transformY)
    {
        if (!double.IsFinite(a) || a <= 0)
            throw new ArgumentOutOfRangeException(nameof(a), a,
                "Signed log offset a must be a finite value strictly greater than 0.");

        Func<double, double> forward = w => SignedLogForward(w, a);
        Func<double, double> inverse = z => SignedLogInverse(z, a);
        return new CurveTransform(
            FormatLogOffsetName(axisName, a),
            transformX ? forward : null,
            transformY ? forward : null,
            transformX ? inverse : null,
            transformY ? inverse : null);
    }

    private static CurveTransform CreateUnsignedLog(double a, string axisName, bool transformX, bool transformY)
    {
        if (!double.IsFinite(a) || a < 0)
            throw new ArgumentOutOfRangeException(nameof(a), a,
                "Unsigned log offset a must be a finite value greater than or equal to 0.");

        Func<double, double> forward = w => UnsignedLogForward(w, a);
        Func<double, double> inverse = z => UnsignedLogInverse(z, a);
        return new CurveTransform(
            FormatLogOffsetName(axisName, a),
            transformX ? forward : null,
            transformY ? forward : null,
            transformX ? inverse : null,
            transformY ? inverse : null);
    }

    /// <summary>
    ///     Canonical name: mode, axis and a, with −0.0 written as 0 so 0.5 and 0.50 share one string.
    /// </summary>
    private static string FormatLogOffsetName(string axisName, double a)
    {
        double canonicalA = a == 0.0 ? 0.0 : a;
        return axisName + "(a=" + canonicalA.ToString(CultureInfo.InvariantCulture) + ")";
    }

    /// <summary>
    ///     sign(w)·log(1 + |w|/a). Returns 0 for ±0, and NaN when w is not finite.
    ///     Uses <see cref="double.LogP1" /> so |w| ≪ a keeps its digits.
    ///     On a framework without <c>double.LogP1</c>, the portable fallback is
    ///     <c>Math.Log(1.0 + Math.Abs(w) / a)</c>.
    /// </summary>
    private static double SignedLogForward(double w, double a)
    {
        if (!double.IsFinite(w))
            return double.NaN;
        if (w == 0.0)
            return 0.0;
        // .NET 10: double.LogP1(x) is log(1+x) without losing x when |x| is tiny.
        // Portable fallback: Math.Log(1.0 + Math.Abs(w) / a).
        return Math.Sign(w) * double.LogP1(Math.Abs(w) / a);
    }

    /// <summary>
    ///     sign(z)·a·(e^|z| − 1). NaN when the result is not finite.
    ///     Uses <see cref="double.ExpM1" /> so |z| ≪ 1 keeps its digits.
    ///     On a framework without <c>double.ExpM1</c>, the portable fallback is
    ///     <c>Math.Exp(Math.Abs(z)) - 1.0</c>.
    /// </summary>
    private static double SignedLogInverse(double z, double a)
    {
        if (!double.IsFinite(z))
            return double.NaN;
        if (z == 0.0)
            return 0.0;
        // .NET 10: double.ExpM1(x) is exp(x)−1 without losing x when |x| is tiny.
        // Portable fallback: Math.Exp(Math.Abs(z)) - 1.0.
        double result = Math.Sign(z) * a * double.ExpM1(Math.Abs(z));
        return double.IsFinite(result) ? result : double.NaN;
    }

    /// <summary>
    ///     ln(w + a) on w ≥ 0. NaN when w is negative, not finite, or w + a ≤ 0.
    /// </summary>
    private static double UnsignedLogForward(double w, double a)
    {
        if (!double.IsFinite(w) || w < 0)
            return double.NaN;
        double arg = w + a;
        if (arg <= 0)
            return double.NaN;
        return Math.Log(arg);
    }

    /// <summary>
    ///     e^z − a, or NaN when z or e^z is not finite, or when the result would be below w ≥ 0
    ///     (z &lt; ln(a), or e^z − a &lt; 0).
    /// </summary>
    private static double UnsignedLogInverse(double z, double a)
    {
        if (!double.IsFinite(z))
            return double.NaN;
        double exp = Math.Exp(z);
        if (!double.IsFinite(exp))
            return double.NaN;
        if (z < Math.Log(a))
            return double.NaN;
        double result = exp - a;
        return result < 0 ? double.NaN : result;
    }
}

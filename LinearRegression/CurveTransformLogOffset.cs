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
    ///     Same transform as <see cref="SignedLogXY(double, double)" /> with equal offsets.
    /// </summary>
    /// <param name="a">Offset. Must be finite and strictly greater than 0.</param>
    /// <returns>A named custom transform whose <see cref="Name" /> is <c>signed-log-xy(a=…)</c>.</returns>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="a" /> is not finite, or
    ///     <paramref name="a" /> ≤ 0 (including −0.0).</exception>
    public static CurveTransform SignedLogXY(double a) =>
        CreateSignedLogXY(a, a, nameof(a), nameof(a));

    /// <summary>
    ///     Signed log offset on both axes with a separate offset on each:
    ///     x′ = sign(x)·log(1 + |x|/ax), y′ = sign(y)·log(1 + |y|/ay).
    ///     Domain is every finite x and y, including zero and negatives. Inverse on x is
    ///     sign(z)·ax·(e^|z| − 1); inverse on y uses ay.
    ///     This is a named <see cref="CurveFit.Custom" /> transform, so
    ///     <see cref="Regression.CurveB" /> stays the linearized intercept rather than
    ///     <c>Math.Exp(<see cref="Regression.YIntercept" />)</c>.
    ///     Equal offsets are the same transform as <see cref="SignedLogXY(double)" />.
    /// </summary>
    /// <param name="ax">Offset for x. Must be finite and strictly greater than 0.</param>
    /// <param name="ay">Offset for y. Must be finite and strictly greater than 0.</param>
    /// <returns>
    ///     A named custom transform. Equal offsets use <c>signed-log-xy(a=…)</c>; unequal offsets use
    ///     <c>signed-log-xy(ax=…,ay=…)</c>.
    /// </returns>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="ax" /> or <paramref name="ay" /> is
    ///     not finite, or is ≤ 0 (including −0.0). The first bad argument is named.</exception>
    public static CurveTransform SignedLogXY(double ax, double ay) =>
        CreateSignedLogXY(ax, ay, nameof(ax), nameof(ay));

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
    ///     Same transform as <see cref="UnsignedLogXY(double, double)" /> with equal offsets.
    /// </summary>
    /// <param name="a">Offset. Must be finite and ≥ 0. Zero matches the standard ln on values &gt; 0.</param>
    /// <returns>A named custom transform whose <see cref="Name" /> is <c>unsigned-log-xy(a=…)</c>.</returns>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="a" /> is not finite, or
    ///     <paramref name="a" /> &lt; 0.</exception>
    public static CurveTransform UnsignedLogXY(double a) =>
        CreateUnsignedLogXY(a, a, nameof(a), nameof(a));

    /// <summary>
    ///     Unsigned log offset on both axes with a separate offset on each:
    ///     x′ = ln(x + ax) on x ≥ 0, y′ = ln(y + ay) on y ≥ 0. Inverse on x is e^z − ax; inverse on y
    ///     uses ay. A negative or non-finite coordinate, or a coordinate whose sum with that axis's
    ///     offset is ≤ 0 (including 0 when that offset is 0), becomes <see cref="double.NaN" />.
    ///     Inverse values that would land below the original ≥ 0 domain of that axis are also NaN.
    ///     This is a named <see cref="CurveFit.Custom" /> transform, so
    ///     <see cref="Regression.CurveB" /> stays the linearized intercept rather than
    ///     <c>Math.Exp(<see cref="Regression.YIntercept" />)</c>.
    ///     Equal offsets are the same transform as <see cref="UnsignedLogXY(double)" />.
    /// </summary>
    /// <param name="ax">Offset for x. Must be finite and ≥ 0. Zero matches the standard ln on x &gt; 0.</param>
    /// <param name="ay">Offset for y. Must be finite and ≥ 0. Zero matches the standard ln on y &gt; 0.</param>
    /// <returns>
    ///     A named custom transform. Equal offsets use <c>unsigned-log-xy(a=…)</c>; unequal offsets use
    ///     <c>unsigned-log-xy(ax=…,ay=…)</c>.
    /// </returns>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="ax" /> or <paramref name="ay" /> is
    ///     not finite, or is &lt; 0. The first bad argument is named.</exception>
    public static CurveTransform UnsignedLogXY(double ax, double ay) =>
        CreateUnsignedLogXY(ax, ay, nameof(ax), nameof(ay));

    private static CurveTransform CreateSignedLog(double a, string axisName, bool transformX, bool transformY)
    {
        RequireSignedLogOffset(a, nameof(a));

        Func<double, double> forward = w => SignedLogForward(w, a);
        Func<double, double> inverse = z => SignedLogInverse(z, a);
        Func<double, double> deriv = w => SignedLogDeriv(w, a);
        return new CurveTransform(
            FormatLogOffsetName(axisName, a),
            transformX ? forward : null,
            transformY ? forward : null,
            transformX ? inverse : null,
            transformY ? inverse : null,
            transformY ? deriv : null);
    }

    private static CurveTransform CreateSignedLogXY(double ax, double ay, string axName, string ayName)
    {
        RequireSignedLogOffset(ax, axName);
        RequireSignedLogOffset(ay, ayName);

        return new CurveTransform(
            FormatLogOffsetXyName("signed-log-xy", ax, ay),
            w => SignedLogForward(w, ax),
            w => SignedLogForward(w, ay),
            z => SignedLogInverse(z, ax),
            z => SignedLogInverse(z, ay),
            w => SignedLogDeriv(w, ay));
    }

    private static CurveTransform CreateUnsignedLog(double a, string axisName, bool transformX, bool transformY)
    {
        RequireUnsignedLogOffset(a, nameof(a));

        Func<double, double> forward = w => UnsignedLogForward(w, a);
        Func<double, double> inverse = z => UnsignedLogInverse(z, a);
        Func<double, double> deriv = w => UnsignedLogDeriv(w, a);
        return new CurveTransform(
            FormatLogOffsetName(axisName, a),
            transformX ? forward : null,
            transformY ? forward : null,
            transformX ? inverse : null,
            transformY ? inverse : null,
            transformY ? deriv : null);
    }

    private static CurveTransform CreateUnsignedLogXY(double ax, double ay, string axName, string ayName)
    {
        RequireUnsignedLogOffset(ax, axName);
        RequireUnsignedLogOffset(ay, ayName);

        return new CurveTransform(
            FormatLogOffsetXyName("unsigned-log-xy", ax, ay),
            w => UnsignedLogForward(w, ax),
            w => UnsignedLogForward(w, ay),
            z => UnsignedLogInverse(z, ax),
            z => UnsignedLogInverse(z, ay),
            w => UnsignedLogDeriv(w, ay));
    }

    private static void RequireSignedLogOffset(double a, string paramName)
    {
        if (!double.IsFinite(a) || a <= 0)
            throw new ArgumentOutOfRangeException(paramName, a,
                "Signed log offset " + paramName + " must be a finite value strictly greater than 0.");
    }

    private static void RequireUnsignedLogOffset(double a, string paramName)
    {
        if (!double.IsFinite(a) || a < 0)
            throw new ArgumentOutOfRangeException(paramName, a,
                "Unsigned log offset " + paramName + " must be a finite value greater than or equal to 0.");
    }

    /// <summary>
    ///     Canonical name: mode, axis and a, with −0.0 written as 0 so 0.5 and 0.50 share one string.
    /// </summary>
    private static string FormatLogOffsetName(string axisName, double a)
    {
        double canonicalA = CanonicalLogOffset(a);
        return axisName + "(a=" + canonicalA.ToString(CultureInfo.InvariantCulture) + ")";
    }

    /// <summary>
    ///     Equal offsets keep the one-argument XY name. Unequal offsets write ax and ay.
    /// </summary>
    private static string FormatLogOffsetXyName(string axisName, double ax, double ay)
    {
        double canonicalAx = CanonicalLogOffset(ax);
        double canonicalAy = CanonicalLogOffset(ay);
        if (canonicalAx == canonicalAy)
            return FormatLogOffsetName(axisName, canonicalAx);

        return axisName
            + "(ax=" + canonicalAx.ToString(CultureInfo.InvariantCulture)
            + ",ay=" + canonicalAy.ToString(CultureInfo.InvariantCulture) + ")";
    }

    private static double CanonicalLogOffset(double a) => a == 0.0 ? 0.0 : a;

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

    /// <summary>T′(y) = 1/(a + |y|) for the signed map. NaN when y is not finite.</summary>
    private static double SignedLogDeriv(double y, double a)
    {
        if (!double.IsFinite(y))
            return double.NaN;
        return 1.0 / (a + Math.Abs(y));
    }

    /// <summary>T′(y) = 1/(y + a) on the unsigned domain. NaN otherwise.</summary>
    private static double UnsignedLogDeriv(double y, double a)
    {
        if (!double.IsFinite(y) || y < 0)
            return double.NaN;
        double arg = y + a;
        return arg > 0 ? 1.0 / arg : double.NaN;
    }

    /// <summary>
    ///     Rebuild a named log-offset transform from <see cref="Name" />. Used to restore stacked
    ///     likelihood after JSON reload. Returns null when the name is not a log-offset factory name.
    /// </summary>
    internal static CurveTransform? TryFromLogOffsetName(string? name)
    {
        if (string.IsNullOrEmpty(name))
            return null;

        if (TryParseEqualOffset(name, "signed-log-x", out var a))
            return SignedLogX(a);
        if (TryParseEqualOffset(name, "signed-log-y", out a))
            return SignedLogY(a);
        if (TryParseXyOffset(name, "signed-log-xy", signed: true, out var ax, out var ay))
            return SignedLogXY(ax, ay);
        if (TryParseEqualOffset(name, "unsigned-log-x", out a))
            return UnsignedLogX(a);
        if (TryParseEqualOffset(name, "unsigned-log-y", out a))
            return UnsignedLogY(a);
        if (TryParseXyOffset(name, "unsigned-log-xy", signed: false, out ax, out ay))
            return UnsignedLogXY(ax, ay);
        return null;
    }

    private static bool TryParseEqualOffset(string name, string prefix, out double a)
    {
        a = double.NaN;
        var head = prefix + "(a=";
        if (!name.StartsWith(head, StringComparison.Ordinal) || !name.EndsWith(')'))
            return false;
        return TryParseOffsetToken(name[head.Length..^1], out a);
    }

    private static bool TryParseXyOffset(string name, string prefix, bool signed, out double ax, out double ay)
    {
        ax = ay = double.NaN;
        if (TryParseEqualOffset(name, prefix, out var a))
        {
            ax = ay = a;
            return OffsetInFactoryDomain(a, signed);
        }

        var head = prefix + "(ax=";
        if (!name.StartsWith(head, StringComparison.Ordinal) || !name.EndsWith(')'))
            return false;
        var body = name[head.Length..^1];
        var split = body.IndexOf(",ay=", StringComparison.Ordinal);
        if (split < 0)
            return false;
        return TryParseOffsetToken(body[..split], out ax)
               && TryParseOffsetToken(body[(split + 4)..], out ay)
               && OffsetInFactoryDomain(ax, signed)
               && OffsetInFactoryDomain(ay, signed);
    }

    private static bool TryParseOffsetToken(string token, out double a) =>
        double.TryParse(token, NumberStyles.Float, CultureInfo.InvariantCulture, out a);

    private static bool OffsetInFactoryDomain(double a, bool signed) =>
        signed ? double.IsFinite(a) && a > 0 : double.IsFinite(a) && a >= 0;
}

// Small internal shims so the same source builds for netstandard2.0 (no new package dependency).
// On net8.0 and net10.0 these compile to the runtime's own methods.
using System.Runtime.CompilerServices;

#if !NET5_0_OR_GREATER
namespace System.Runtime.CompilerServices
{
    /// <summary>Lets the compiler emit C# 9 <c>init</c> accessors and <c>record struct</c> members on older targets.</summary>
    internal static class IsExternalInit
    {
    }
}
#endif

namespace LinearRegression
{
    /// <summary>
    ///     Numeric helpers that exist in the runtime of net8.0 and net10.0 but not in netstandard2.0:
    ///     <c>double.IsFinite</c> and <c>Math.Clamp</c>. Same results on every target.
    /// </summary>
    internal static class Num
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool IsFinite(double d) =>
#if NETSTANDARD2_0
            !double.IsNaN(d) && !double.IsInfinity(d);
#else
            double.IsFinite(d);
#endif

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static double Clamp(double value, double min, double max) =>
#if NETSTANDARD2_0
            value < min ? min : value > max ? max : value;
#else
            Math.Clamp(value, min, max);
#endif
    }
}

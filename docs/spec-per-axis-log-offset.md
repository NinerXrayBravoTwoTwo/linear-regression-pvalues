# Spec: per-axis log offsets for two-axis fits

Status: specification only. Target library: `LinearRegression.Pvalues` 2.2.0 (`net10.0`). Proposed release: **2.3.0** (semver minor). Implementation, README, `docs/MATH.md`, and `CHANGELOG.md` are out of scope for this note.

This note is the library half of [Keto_Cta issue #80](https://github.com/NinerXrayBravoTwoTwo/Keto_Cta/issues/80). Grammar and `Dust.Key` stay in a separate Keto_Cta design note.

Existing 2.2.0 behaviour is defined in `LinearRegression/CurveTransformLogOffset.cs`, the log-offset subsection of `docs/MATH.md`, and `StatTest/LogOffsetTransformTests.cs`. New factories reuse those maps, that validation, and that name formatter.

## 1. Problem and motivation

`CurveTransform.SignedLogXY(double a)` and `UnsignedLogXY(double a)` apply one offset $a$ to both axes. $T_a$ (signed) and $\ln(w + a)$ (unsigned) are nearly linear for $|w| \ll a$ and nearly logarithmic for $|w| \gg a$. The offset is the scale at which that bend sits. When the two axes have different magnitudes, one shared $a$ puts the bend in a different place on each axis.

Example from the issue: Ncpv (plaque-volume change) can be negative and is typically larger in magnitude; Cac (calcium score) is $\ge 0$ and lives on a smaller scale. `SignedLogXY(a)` or `UnsignedLogXY(a)` cannot put a suitable bend on both. Single-axis factories (`SignedLogX`/`Y`, `UnsignedLogX`/`Y`) transform one coordinate, so they are already free of this coupling.

**Scale.** The signed map depends only on the ratio $w/a$:

$$
T_a(w) = \mathop{\mathrm{sign}}(w)\ln\bigl(1 + |w|/a\bigr) = T_1(w/a), \qquad a > 0.
$$

So $a$ is a scale parameter. Rescaling one axis by a constant $c > 0$ and sending that axis's offset to $c\cdot a$ leaves every signed transformed coordinate unchanged:

$$
T_{c a}(c w) = T_a(w).
$$

The unsigned map is the same idea up to a constant that ordinary least squares absorbs into the intercept:

$$
\ln(c w + c a) = \ln c + \ln(w + a), \qquad w \ge 0,\ a \ge 0,\ c > 0.
$$

A shared $a$ ties the two axes' units together. Changing only $x$ from millimetres to micrometres, for example, either leaves $a$ wrong for $x$ or, if $a$ is scaled with $x$, leaves $a$ wrong for $y$. Per-axis offsets $(a_x, a_y)$ make the linearized **slope** and its p-value invariant to each axis's units separately: scale $x$ by $c$ and $a_x$ by $c$, leave $y$ and $a_y$ alone.

The linearized slope is an elasticity only where $|w| \gg a$ on **both** axes, because then $T_a(w) \sim \mathop{\mathrm{sign}}(w)(\ln|w| - \ln a)$ and $\ln(w + a) \sim \ln w$. Where either axis sits in the linear regime $|w| \ll a$, the slope mixes units and is not $\mathrm{d}\ln|y|/\mathrm{d}\ln|x|$.

A scratch check of these identities (signed ratio form, signed and unsigned round trips, per-axis rescaling of slope and p-value, shared-$a$ slope change under a one-axis rescale, and the elasticity comparison) matched 2.2.0 library output.

## 2. Public API

Keep the six 2.2.0 factories. Add two-argument overloads for the same-mode XY case, a small immutable offset value, and one mixed-mode factory.

```csharp
public readonly struct LogOffset
{
    public static LogOffset Signed(double a);
    public static LogOffset Unsigned(double a);
}

public static partial class CurveTransform
{
    public static CurveTransform SignedLogXY(double ax, double ay);
    public static CurveTransform UnsignedLogXY(double ax, double ay);
    public static CurveTransform LogXY(LogOffset x, LogOffset y);
}
```

`LogOffset` is a `readonly struct` with no public constructor, no public fields, and no public properties. Callers build one only through `Signed` or `Unsigned`. `default(LogOffset)` is signed with offset $0$, which is invalid; `LogXY` rejects it.

**Why this shape.** Two-argument overloads match the existing `SignedLogXY` / `UnsignedLogXY` names, so the common same-mode call stays a pair of doubles. Mixed signed/unsigned cannot be expressed by those overloads. Four extra mixed factories would grow the surface; a mode flag pair would be easy to mis-order. One `LogOffset` type plus `LogXY` covers mixed mode and, when both sides share a mode, produces the same transform as the matching XY overload. Single-axis factories stay one-offset: they have nothing to split.

`SignedLogXY(a, a)` is allowed and is the same transform as `SignedLogXY(a)` (same `Name`, same maps). Same for unsigned. `LogXY(LogOffset.Signed(ax), LogOffset.Signed(ay))` is the same transform as `SignedLogXY(ax, ay)`. Same for unsigned. `LogXY` with one signed side and one unsigned side is the mixed transform.

**Validation** (throw `ArgumentOutOfRangeException`; ordinary bad data still returns NaN):

| Call | Parameter | Rule (same as 2.2.0) |
|---|---|---|
| `Signed(a)` | `a` | finite and $a > 0$; $-0$ is rejected |
| `Unsigned(a)` | `a` | finite and $a \ge 0$; $-0$ is accepted and treated as $0$ |
| `SignedLogXY(ax, ay)` | `ax`, then `ay` | signed rule on each |
| `UnsignedLogXY(ax, ay)` | `ax`, then `ay` | unsigned rule on each |
| `LogXY(x, y)` | `x`, then `y` | each side's own rule, including `default(LogOffset)` |

Validate left to right and throw on the first bad argument, naming that parameter (`ax` / `ay`, or `x` / `y`). Messages stay the 2.2.0 sentences, with the parameter name substituted: signed, "must be a finite value strictly greater than 0"; unsigned, "must be a finite value greater than or equal to 0".

The existing one-argument factories keep parameter name `a`.

## 3. Forward maps, inverses, domain

Each axis uses its own mode and offset. The 2.2.0 maps are unchanged; only the offset (and, in mixed mode, the mode) may differ between $x$ and $y$.

Signed, $a > 0$, every finite $w$:

$$
T_a(w) = \mathop{\mathrm{sign}}(w)\ln\bigl(1 + |w|/a\bigr), \qquad
T_a^{-1}(z) = \mathop{\mathrm{sign}}(z)\,a\,(e^{|z|} - 1).
$$

Implementation stays `double.LogP1` / `double.ExpM1`. $\pm 0$ maps to $+0$. Non-finite $w$ or $z$, or an inverse whose result is not finite, is NaN.

Unsigned, $a \ge 0$, domain $w \ge 0$:

$$
U_a(w) = \ln(w + a), \qquad U_a^{-1}(z) = e^z - a.
$$

Forward NaN: $w < 0$, non-finite $w$, or $w + a \le 0$ (including $w = 0$ and $a = 0$). Inverse NaN: $z$ not finite, $e^z$ not finite, $z < \ln a$, or $e^z - a < 0$. At $z = \ln a$ the inverse is $0$ (or a non-negative rounding of it), matching 2.2.0.

A point is out of domain when **either** transformed coordinate is non-finite. That is already how `CurveTransform.Apply` and `RegressionPvalue` treat a pair: `OutOfDomainPoints.Include` (default) stores the NaN and poisons the fit; `OutOfDomainPoints.Drop` omits the point and increments `ExcludedPointCount`. A NaN on $x$ alone, on $y$ alone, or on both, counts as one excluded point. `Regression` has no Drop path; a non-finite transform still poisons the sums.

`PredictY` applies the $x$ forward map, evaluates the linearized line, then `InverseY`. `PredictX` applies the $y$ forward map, solves the line, then `InverseX`. `CurveMeanResponseInterval`, `CurvePredictionInterval`, `CurveResiduals`, and the stacked grid/`YHat` path use the same per-axis inverses. An unsigned inverse on an axis is NaN when that axis's linearized value is below $\ln a$. A signed inverse is NaN when the result is not finite.

`Add` / `Dec` keep taking raw $(x, y)$ and re-applying the per-axis maps, as in 2.2.0.

## 4. Canonical `Name`

Formatting of every offset token is the 2.2.0 rule: map $-0$ to $+0$, then `ToString(CultureInfo.InvariantCulture)` (the default general format; on .NET 10 that is the shortest round-trip form, the same strings `"R"` produced for the values checked). No spaces. Invariant culture. Existing names stay byte-identical.

Let $\langle a\rangle$ be that token.

**Same mode, equal offsets** (including `SignedLogXY(a)`, `SignedLogXY(a, a)`, and `LogXY` of two signed offsets with the same $a$; likewise unsigned):

- `signed-log-xy(a=⟨a⟩)`
- `unsigned-log-xy(a=⟨a⟩)`

Required equalities:

```text
SignedLogXY(0.5, 0.5).Name == SignedLogXY(0.5).Name == "signed-log-xy(a=0.5)"
UnsignedLogXY(0, 0).Name   == UnsignedLogXY(0).Name   == "unsigned-log-xy(a=0)"
LogXY(LogOffset.Signed(0.5), LogOffset.Signed(0.5)).Name == "signed-log-xy(a=0.5)"
```

Old and new spellings of the same transform are therefore compatible.

**Same mode, unequal offsets:**

- `signed-log-xy(ax=⟨ax⟩,ay=⟨ay⟩)`
- `unsigned-log-xy(ax=⟨ax⟩,ay=⟨ay⟩)`

Examples: `signed-log-xy(ax=0.5,ay=10)`, `unsigned-log-xy(ax=0,ay=10)`.

**Mixed modes** (always this form, even when the two numeric offsets happen to be equal):

- `log-xy(x=signed(a=⟨ax⟩),y=unsigned(a=⟨ay⟩))`
- `log-xy(x=unsigned(a=⟨ax⟩),y=signed(a=⟨ay⟩))`

Examples: `log-xy(x=signed(a=0.5),y=unsigned(a=10))`, `log-xy(x=unsigned(a=0),y=signed(a=0.5))`.

These three families do not overlap each other or the six 2.2.0 names (`signed-log-x`, `signed-log-y`, `signed-log-xy`, and the unsigned counterparts). Single-axis names are unchanged.

The format is deterministic and parseable: a future `CurveTransform.TryFromName` could rebuild any log-offset transform from `Name` (mode, axes, offsets). That parser, and `ToJson` / `FromJson` of named log-offset fits, are **not** in 2.3.0. `ToJson` on a custom transform still throws `InvalidOperationException`.

## 5. Compatibility, slope comparison, stacking

`IsCompatibleWith` does not change. Built-in curves still match on `CurveFit`. Custom transforms still match when both `Name` values are non-empty and ordinally equal. `SlopeComparisons` still requires every fit to be compatible with the first. `StackedRegression.Fit` still takes one `CurveTransform` and applies it to every level.

Consequence: two log-offset fits compare or stack only when both axes have the same mode and the same canonical offset. `SignedLogXY(0.5)` and `SignedLogXY(0.5, 0.5)` match. `SignedLogXY(0.5, 10)` does not match `SignedLogXY(0.5)`. A mixed name never matches a same-mode name.

Jill's existing stacked rule still holds: all members of a stacked regression use the same fit, and all transforms tagged into the fit. Per-axis offsets do not add a per-level transform.

## 6. Fit statistics

Unchanged from 2.2.0 named log-offset fits. These remain named `CurveFit.Custom` transforms. `Slope`, `YIntercept`, `Correlation`, `RSquared`, `PValue`, intervals, and `Residuals()` describe the linearized fit. `CurveB` equals `YIntercept`. `CurveM` equals `Slope`. `PredictY` / `PredictX` and the curve intervals return original units through the per-axis inverses. `ToJson` still throws on these transforms.

## 7. Backward compatibility

Purely additive.

- Existing factories, one-argument overloads, names, validation, maps, and `CurveFit` values stay as in 2.2.0.
- `SignedLogXY(0.5)` keeps `Name` `signed-log-xy(a=0.5)`.
- `ToJson` / `FromJson` behaviour is unchanged; `schemaVersion` stays 1.
- New public surface: `LogOffset`, `SignedLogXY(ax, ay)`, `UnsignedLogXY(ax, ay)`, `LogXY(x, y)`.
- Semver: **2.3.0**.

## 8. Test plan (later implementation)

- Equal-offset name equality: `SignedLogXY(0.5, 0.5).Name == SignedLogXY(0.5).Name`; same for unsigned, for `0.50`, and for `LogXY` of two equal same-mode offsets. `UnsignedLogXY(-0.0, -0.0).Name == "unsigned-log-xy(a=0)"`.
- Unequal and mixed names match the strings in §4, including invariant formatting of a value such as `1e-10` (`1E-10` on .NET 10).
- Per-axis round trips: signed $x$ and $y$ independently; unsigned on $w \ge 0$; mixed signed/unsigned.
- Mixed-mode NaN: unsigned side $w < 0$, or $w = 0$ with $a = 0$; signed side still finite; the point is out of domain. Unsigned inverse NaN below $\ln a$ on that axis only.
- Validation: signed $a \le 0$, $-0$, NaN, $\pm\infty$ throw with `ax` or `ay` (or `a` on `LogOffset.Signed`); unsigned $a < 0$ throws; `LogXY` names `x` or `y`; `default(LogOffset)` throws.
- Unit-rescaling invariance: scale $x$ by $c > 0$ and $a_x$ by $c$; slope and slope p-value match the unscaled fit (signed: linearized points match exactly; unsigned: slope and p-value match within ordinary rounding). Repeat for $y$ and $a_y$. A shared-$a$ control with only $x$ scaled changes the slope.
- `IsCompatibleWith`, `SlopeComparisons`, and stacked `CurveName`: matching per-axis names succeed; mismatched offsets or mixed vs same-mode throw `ArgumentException` on comparison. Stacked fit of one per-axis transform reports that transform's `Name`.
- `OutOfDomainPoints.Drop` / `Include`: a point bad on either axis is excluded or poisons; `ExcludedPointCount` counts it once; `N + ExcludedPointCount` equals the points offered.
- `CurveB == YIntercept`; `ToJson` throws `InvalidOperationException`; `Add`/`Dec` restore the fit.
- Existing `LogOffsetTransformTests` keep passing with no name or numeric changes.

## 9. Choosing an offset (guidance, not library behaviour)

The library does not pick $a_x$ or $a_y$. A caller who wants the bend near a typical magnitude or a noise floor of **that** variable can set the offset to that scale, in that variable's units. Issue #80's focused study uses a decade grid ($1$, $10$, $100$) as a search, not as a library default. Automatic choice of $a$ from the data is out of scope.

## 10. Out of scope

- Keto_Cta grammar, decorations, log-axis titles, and `Dust.Key` (separate design note).
- Implementation, tests, README, `docs/MATH.md`, `docs/API-MAP.md`, `CHANGELOG.md`.
- `CurveTransform.TryFromName`, JSON round-trip of named log-offset fits.
- New `CurveFit` enum values.
- Changing single-axis factories.

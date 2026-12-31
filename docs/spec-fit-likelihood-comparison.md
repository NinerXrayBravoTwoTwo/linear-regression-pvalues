# Spec: original-units likelihood for comparing y transforms

Status: specification only. Target library: `LinearRegression.Pvalues` 2.3.0 (`net10.0`). Proposed release: **2.4.0** (semver minor). Implementation, README, `docs/MATH.md`, `docs/API-MAP.md`, and `CHANGELOG.md` are out of scope for this note.

See also: [spec-fit-likelihood-followon.md](spec-fit-likelihood-followon.md) (BIC and an offset-profile report).

This note is the library half of a Keto_Cta sweep of `fit=power +ax:ay` (per-axis log offsets, `CurveTransform.SignedLogXY(ax, ay)` / `UnsignedLogXY`) on Ncpv1−Ncpv0 vs Cac1−Cac0 (\(N = 50\)). Grammar and sweep logic stay in Keto_Cta.

Existing 2.3.0 behaviour is defined in `LinearRegression/Regression.cs`, `RegressionPvalue.cs`, `RegressionFitStats.cs`, `CurveFit.cs`, `CurveTransformLogOffset.cs`, and `StackedRegression.cs`. A search of the library and docs finds no log-likelihood, AIC, AICc, or Jacobian term. `RSquared`, `PValue`, `ResidualStandardError`, and `AdjustedRSquared` describe the **linearized** fit.

## 1. Problem and motivation

Within one \(y\) transform, \(R^2\) and the slope p-value compare fairly: they live on the same \(y'\) scale. Across different \(a_y\), or across linear, logarithmic, exponential, power, and signed/unsigned log-offset fits, those numbers sit on different \(y\) scales. An exponential \(R^2\) of \(0.99\) on \(\ln y\) is not larger or smaller than a linear \(R^2\) of \(0.92\) on \(y\).

Keto_Cta needs a score in **original \(y\) units** so fits with different \(y\) transforms can be ranked on one dataset.

\(x\) transforms are a separate matter. Conditioning on \(x\), a change of \(f(x)\) changes only the design and therefore RSS of the same \(y'\). Ranking \(y\) transforms is the problem this spec solves.

## 2. Likelihood in original units

Assume normal errors on the transformed response: \(y'_i = T(y_i)\), \(y'_i \mid x_i \sim N(b + m\, x'_i, \sigma^2)\), with \(x'_i = f(x_i)\). The density of original \(y\) carries the Jacobian of \(T\):

$$
p(y \mid x) = p\bigl(T(y) \mid x\bigr)\,\lvert T'(y)\rvert.
$$

Only \(T'\) enters. \(x\) is conditioned on, so \(f'\) does not.

The Gaussian log-likelihood on the original scale is

$$
\ell(\beta, \sigma^2)
  = -\frac n2\ln(2\pi) - \frac n2\ln\sigma^2 - \frac{\mathrm{RSS}}{2\sigma^2}
    + \sum_{i=1}^{n} \ln\lvert T'(y_i)\rvert,
$$

where RSS is the residual sum of squares of the **linearized** fit (the same RSS `RootMeanSquareError` already uses). The MLEs are the OLS slope and intercept, and \(\hat\sigma^2 = \mathrm{RSS}/n\). Substituting those values gives the maximized log-likelihood

$$
\ell
  = -\frac n2\Bigl(\ln 2\pi + 1 + \ln(\mathrm{RSS}/n)\Bigr)
    + \sum_{i=1}^{n} \ln\lvert T'(y_i)\rvert.
$$

The proposed formula is correct. A perfect fit (\(\mathrm{RSS} = 0\)) with a finite Jacobian gives \(\ell = +\infty\), the same class of defined infinity as `Log10PValue` \(= -\infty\) on a perfect slope test.

AIC and AICc, with \(k\) as in §4:

$$
\mathrm{AIC} = 2k - 2\ell, \qquad
\mathrm{AICc} = \mathrm{AIC} + \frac{2k(k+1)}{n-k-1}.
$$

AICc is NaN when \(n \le k+1\).

### 2.1 Jacobian of the library maps

\(T\) is strictly increasing on its domain for every built-in and named log-offset map, so \(\lvert T'\rvert = T'\).

| \(y\) map | \(T(y)\) | \(T'(y)\) | \(\sum\ln\lvert T'(y_i)\rvert\) |
|---|---|---|---|
| identity (linear, logarithmic, `SignedLogX`, `UnsignedLogX`) | \(y\) | \(1\) | \(0\) |
| \(\ln y\) (exponential, power) | \(\ln y\) | \(1/y\) | \(-\sum\ln y_i\) |
| signed log offset | \(\mathop{\mathrm{sign}}(y)\ln(1+\lvert y\rvert/a)\) | \(1/(a+\lvert y\rvert)\) | \(-\sum\ln(a+\lvert y_i\rvert)\) |
| unsigned log offset | \(\ln(y+a)\) | \(1/(y+a)\) | \(-\sum\ln(y_i+a)\) |

Signed derivative, checked: for \(y > 0\), \(T(y) = \ln(1+y/a)\), so \(T' = 1/(a+y)\). For \(y < 0\), \(T(y) = -\ln(1-y/a)\), so \(T' = 1/(a-y) = 1/(a+\lvert y\rvert)\). At \(0\), \(T'(0) = 1/a\). The chain-rule form \(\frac{\mathrm d}{\mathrm d y}\ln(1+\lvert y\rvert/a) = 1/(a+\lvert y\rvert)\) is the same identity.

**Does the \(1/a\) inside the signed log matter for the Jacobian?** No. \(\lvert T'\rvert = 1/(a+\lvert y\rvert)\) for the library map, and the same absolute derivative holds for \(\mathop{\mathrm{sign}}(y)\ln(\lvert y\rvert+a)\). The \(1/a\) is an intercept shift of \(\ln a\) on each side of zero after the sign is applied: on \(y > 0\),

$$
\mathop{\mathrm{sign}}(y)\ln(1+y/a) = \ln(y+a) - \ln a.
$$

OLS absorbs that constant. RSS, slope, Jacobian, \(\ell\), and AIC of `SignedLogY(a)` and `UnsignedLogY(a)` therefore match on \(y \ge 0\). The library map still keeps the \(1/a\): it is what makes the signed transform continuous at \(0\).

Unsigned \(a = 0\) is plain \(\ln y\), Jacobian \(-\sum\ln y_i\).

A scratch check of these derivatives (numeric central difference of the signed and unsigned maps, signed vs unsigned RSS/likelihood on the worked dataset, and the identity above) matched the closed forms.

## 3. Public API

**Recommendation.** Put the new statistics on the fit, as read-only properties, matching every other statistic since 1.1.0. Add a small comparison helper that returns NaN on mismatched samples. Each fit carries its own \(\ell\); the helper only checks that two fits may be ranked.

`CurveTransform` is where the \(y\) derivative is known. `Regression` is where points stream in. `RegressionPvalue` is where RSS, \(N\), and `ExcludedPointCount` already live, and where `RegressionQValue` inherits.

### 3.1 `CurveTransform.DerivY`

```csharp
public Func<double, double>? DerivY { get; }

// Existing constructors stay as in 2.3.0. A new overload takes derivY as a required last argument,
// because an optional Func last argument made `new CurveTransform(null, Math.Log, null, Math.Exp)`
// ambiguous with the named constructor.
public CurveTransform(
    Func<double, double>? x, Func<double, double>? y,
    Func<double, double>? inverseX, Func<double, double>? inverseY,
    Func<double, double>? derivY);

public CurveTransform(
    string? name,
    Func<double, double>? x, Func<double, double>? y,
    Func<double, double>? inverseX, Func<double, double>? inverseY,
    Func<double, double>? derivY);
```

`DerivY` returns \(T'(y)\) in original units, not \(\ln\lvert T'\rvert\). The fit takes the log of the absolute value.

| Transform | `DerivY` |
|---|---|
| `Linear`, `Logarithmic` | \(y \mapsto 1\) |
| `Exponential`, `Power` | \(y \mapsto 1/y\) for \(y > 0\), else NaN |
| `SignedLogY`, `SignedLogXY` | \(y \mapsto 1/(a_y + \lvert y\rvert)\) |
| `UnsignedLogY`, `UnsignedLogXY` | \(y \mapsto 1/(y + a_y)\) on the unsigned domain, else NaN |
| `SignedLogX`, `UnsignedLogX` | \(y \mapsto 1\) ( \(y\) is untransformed) |
| custom, `y` is null | identity, `DerivY` is \(y \mapsto 1\) |
| custom, `y` supplied, `derivY` omitted | `DerivY` is null |

A custom transform with a \(y\) map and no `DerivY` leaves \(\ell\), AIC, and AICc as NaN. That is ordinary missing information, same rule as a missing inverse making `PredictY` NaN. Nothing throws.

Existing constructors stay source-compatible: the new argument is optional and last. Built-in instances and the named log-offset factories fill `DerivY`. `IsCompatibleWith` does not change.

### 3.2 Running Jacobian sum

\(\sum\ln\lvert T'(y_i)\rvert\) is additive, so it is a running sum, updated from **raw** \(y\) before the transform, on the same `Add` / `Dec` path as the other sums.

- `Add(x, y)`: if raw \(y\) is finite and `DerivY` is present, add \(\ln\lvert T'(y)\rvert\). A non-finite contribution poisons the sum to NaN.
- `Dec(x, y)`: subtract the same term, re-computed from the raw \(y\) that `Dec` already requires. On `RegressionPvalue`, `Dec` of a pair that is not stored stays a no-op, so the Jacobian sum stays aligned with the points.
- `Merge`: add the two Jacobian sums. The result already keeps this instance's `Transform`; merging different curves is already meaningless. A NaN on either side stays NaN.
- Clone copies the sum. Empty instance starts at \(0\).
- Direct assignment to a raw sum (`Sx` and the rest) already drops Welford. It also sets the Jacobian sum to NaN: the original \(y_i\) are gone.
- `OutOfDomainPoints.Drop` never adds the point, so it never adds a Jacobian term. `ExcludedPointCount` is unchanged.

`Regression` has no stored original \(y\). The running sum is what lets a streaming fit report \(\ell\) after the points are gone. `RegressionPvalue` stores linearized `DataPoints`, not raw \(y\); the same running sum is the source of truth there too.

Each Jacobian term is \(O(\ln\lvert y\rvert)\), and `Dec` subtracts one term, so ordinary double addition is enough. Keep a NaN/poison flag so a later finite `Add` cannot hide an earlier bad term.

### 3.3 JSON reload and sums-only fits

`schemaVersion` stays 1. The Jacobian sum is a derived running sum, so it is **not** written, matching the rule that sums are rebuilt on reload.

`FromJson` currently adds the stored (already linearized) points with the identity transform, then `RestoreTransform`. After that restore, rebuild the Jacobian sum from stored \(y'\) and `InverseY`: original \(y = T^{-1}(y')\), then \(\ln\lvert T'(y)\rvert\). Built-in curves have inverses. Custom transforms still cannot round-trip JSON (`ToJson` throws). If a stored \(y'\) cannot be inverted, the rebuilt sum is NaN and \(\ell\) is NaN.

The `CopySumsFrom(new Regression(_dataPoints))` path that rebuilds sums after the last NaN point is removed uses linearized coordinates and the identity transform. After that copy, rebuild the Jacobian sum the same way as `FromJson`.

`FromSums` / `FromCenteredSums` have no original \(y_i\). When \(T\) is the identity, the Jacobian is \(0\) and \(\ell\) is defined from \(n\) and RSS. When \(T\) transforms \(y\), \(\ell\) is NaN. Do not add the Jacobian sum to the sums-only constructors in 2.4.0.

### 3.4 Properties and helper

On `RegressionPvalue` (and therefore `RegressionQValue`):

| Member | Meaning |
|---|---|
| `LogLikelihood` | \(\ell\) in original \(y\) units. NaN when the line is undefined (\(n < 2\), no variation in \(x\), non-finite stored point), RSS is NaN, or the Jacobian sum is NaN. \(+\infty\) on a perfect fit with a finite Jacobian. Never throws. |
| `Aic(int extraParameters = 0)` | \(2k - 2\ell\), \(k = 3 +\) `extraParameters`. NaN when \(\ell\) is NaN. \(-\infty\) when \(\ell = +\infty\). Negative `extraParameters` returns NaN. C# cannot declare a property `Aic` and a method `Aic(int)` on the same type, so the \(k = 3\) value is `Aic()`. |
| `Aicc(int extraParameters = 0)` | AICc with the same \(k\). NaN when AIC is NaN or \(n \le k+1\). |

`Regression` keeps the running Jacobian sum so `Add` / `Dec` / `Merge` stay correct. The public `LogLikelihood`, `Aic`, and `Aicc` properties ship on `RegressionPvalue`, next to `RootMeanSquareError` and `AdjustedRSquared`.

Comparison helper, same NaN-never-throw rule as `SlopeComparisons` for ordinary bad input:

```csharp
public static class FitLikelihood
{
    public static double DeltaAic(RegressionPvalue a, RegressionPvalue b,
        int extraParametersA = 0, int extraParametersB = 0);
    public static double DeltaAicc(RegressionPvalue a, RegressionPvalue b,
        int extraParametersA = 0, int extraParametersB = 0);
}
```

`DeltaAic` is \(\mathrm{AIC}_a - \mathrm{AIC}_b\) (negative means \(a\) ranks better). Return NaN when either AIC is NaN, when `N` differs, when `ExcludedPointCount` differs, or when both fits store points and the recovered original \((x, y)\) multisets differ. Recover original \(y\) with `InverseY`; if either transform has no inverse, return NaN rather than guess. Null arguments throw `ArgumentNullException`, the same structural rule as `SlopeComparisons`.

`N` is already on the fit. The helper does not invent a new count.

### 3.5 Rejected: helper-only API

A helper that takes two fits and returns \(\Delta\mathrm{AIC}\) would hide \(\ell\) and force every caller through a pair. Sweeps rank many transforms against one dataset; each fit should carry its own \(\ell\) and AIC. The helper exists only to enforce the identical-sample rule.

## 4. What \(k\) counts

**Recommendation.** Library \(k = 3\): slope, intercept, and \(\sigma\). That is R `logLik(lm)` `df` and R `AIC(lm)` for simple regression. statsmodels `OLS.aic` uses \(k = 2\) (coefficients only) and is **not** the reference for AIC.

The library does not choose \(a_x\) or \(a_y\). A fixed offset supplied by the caller is not an estimated parameter and does not add to \(k\).

A caller who **tunes** an offset on the same data — the Keto_Cta decade sweep is this case — has estimated that offset. Add \(1\) to \(k\) per tuned axis, through `extraParameters` or by adding \(2\) per extra parameter to the reported AIC. Tuning \(a_y\) changes both RSS and the Jacobian. Tuning \(a_x\) changes only RSS, and still counts: it was chosen from the data.

Worked example of the penalty, signed-log-\(y\) with \(a = 2\) treated as tuned: \(k = 4\), AIC \(= 18.7382371183\) instead of \(16.7382371183\).

AICc uses the same \(k\). For \(N = 50\), \(k = 3\), the AICc correction is \(2\cdot3\cdot4/(50-3-1) = 0.5217\). For \(k = 4\) it is \(0.8889\). Report both AIC and AICc. Rank with AICc when \(n/k < 40\) (Burnham and Anderson), which covers this library's typical \(n\).

## 5. Which \(\sigma\)

**Recommendation.** \(\ell\), AIC, and AICc use the MLE \(\hat\sigma^2 = \mathrm{RSS}/n\). Existing inference stays on \(n-2\):

| Quantity | Divisor | Where it already lives |
|---|---|---|
| \(\hat\sigma^2\) for \(\ell\) and AIC | \(n\) | new |
| `RootMeanSquareError` | \(n\) | \(\sqrt{\mathrm{RSS}/n}\) |
| `ResidualStandardError`, slope SE, p-value, intervals | \(n-2\) | unchanged |

R `logLik.lm` uses \(\mathrm{RSS}/n\). `summary(lm)$sigma` uses \(n-2\). Mixing those two is the usual source of a log-likelihood that is off by a constant. On the worked linear fit, \(\sqrt{\mathrm{RSS}/n} = 1.21873397425\) and `ResidualStandardError` \(= 1.40727277621\).

## 6. Dropped points, NaN points, and \(N\) mismatch

\(\ell\) is a sum over the points that entered the fit. Two values of \(\ell\) compare only when those point sets are the same original observations.

- `OutOfDomainPoints.Include` (default): an out-of-domain point is stored as NaN and poisons the fit. \(\ell\) is NaN. That fit cannot win a ranking.
- `OutOfDomainPoints.Drop`: the point is omitted, `N` falls, `ExcludedPointCount` rises. A \(\ln y\) fit that drops every \(y \le 0\) is a likelihood on a **subset**. Comparing it with a signed-log fit that kept every point is invalid, even if both \(\ell\) values are finite.
- Equal `N` is necessary and not sufficient: two Drop fits can keep different subsets of the same size.
- The helper therefore requires equal `N`, equal `ExcludedPointCount`, and matching recovered original points (§3.4). Callers who compare properties by hand must apply the same rule.
- `FitLikelihood.ProfileLogOffset` uses the same rule inside one report: every candidate that is compared or selected, including the linear and plain-log limits, keeps the same original points. A limit that would retain a different sample is reported as NaN.

`N + ExcludedPointCount` equals the points offered at construction. After later `Add` / `Dec` that identity still describes the current instance, not a sibling fit.

## 7. Stacked fits

`StackedRegression` already requires one curve for every level. Levels are independent, so the joint log-likelihood is the sum of the level log-likelihoods:

$$
\ell_{\mathrm{stack}} = \sum_{j=1}^{L} \ell_j.
$$

Each level estimates its own slope, intercept, and \(\sigma\), so \(k = 3L\). A tuned offset shared by the stack adds \(1\) per tuned axis, once, not once per level. If any level has NaN \(\ell\), the stacked \(\ell\) is NaN.

Expose `LogLikelihood`, `Aic`, and `Aicc` on `StackedLevelFit` (that level, \(k = 3\)) and on `StackedRegressionResult` (the sum, \(k = 3L\)). Do not add those fields to stacked JSON in 2.4.0: they rebuild from the stored level fits, and `schemaVersion` stays 1.

A stacked comparison of two curves still requires the same original points at every level. Drop on one curve can change one level's `N` and invalidate the stack ranking.

## 8. Test plan (later implementation)

Reference tools used for the numbers below: R 4.3.3 (`logLik.lm`, `AIC`), statsmodels 0.15.0 (`OLS.llf`), SciPy 1.18.1 (`scipy.stats.boxcox_llf`), NumPy 2.6.0, CPython 3.12.3.

Checks against those tools:

- Linear and logarithmic fits: `LogLikelihood` equals R `logLik(lm)` and statsmodels `OLS.llf` on the same \(y\). Jacobian is \(0\).
- Exponential and power: R `logLik(lm(log(y) ~ x))` is the **transformed** likelihood. Original-units \(\ell\) equals that value plus \(-\sum\ln y_i\).
- AIC equals R `AIC(lm)` on the transformed response, plus \(-2\sum\ln\lvert T'(y_i)\rvert\). Do not match statsmodels `OLS.aic`: that value uses \(k = 2\). On the worked linear fit, R AIC is \(31.8680180339\) and statsmodels AIC is \(29.8680180339\).
- `SignedLogY(a)` and `UnsignedLogY(a)` match on \(y \ge 0\): same RSS, same Jacobian, same \(\ell\).
- `Add` / `Dec` / `Merge` restore \(\ell\). JSON round-trip of a built-in curve restores \(\ell\). `FromJson` does not read a stored Jacobian.
- Custom transform with `y` and no `DerivY`: \(\ell\) is NaN, nothing throws.
- `FromSums` of a linear fit: \(\ell\) matches the point fit. `FromSums` of an exponential fit: \(\ell\) is NaN.
- Helper returns NaN when `N` differs, when `ExcludedPointCount` differs, or when recovered points differ.
- Perfect fit: \(\ell = +\infty\), AIC \(= -\infty\).
- AICc NaN for \(n \le k+1\).

**Box-Cox check, \(\lambda = 0\).** SciPy defines

$$
\ell_{\mathrm{boxcox}}(\lambda)
  = (\lambda-1)\sum_{i=1}^{N}\ln x_i
    - \frac N2\ln\Biggl(\sum_{i=1}^{N}(y_i-\bar y)^2\Big/ N\Biggr),
$$

the profile log-likelihood of the **unconditional** sample (mean and variance only), with the constant \(-\frac N2(\ln 2\pi + 1)\) dropped. At \(\lambda = 0\), \(y_i = \ln x_i\) and the Jacobian term is \(-\sum\ln x_i\). This is not a regression likelihood. Use it to check the \(\ln y\) Jacobian and the dropped constant, then use `lm` for the regression RSS.

On the worked \(y\) below, intercept-only \(\ln y\): SciPy `boxcox_llf(0, y)` \(= -10.3730420985\). Full original-units \(\ell = -21.7245503641\). Difference \(= -11.3515082656 = -\frac n2(\ln 2\pi + 1)\).

### 8.1 Worked dataset

\(n = 8\), every \(x > 0\) and \(y > 0\), so every built-in curve and both log-offset modes are in domain:

```text
x: 1, 2, 3, 4, 5, 6, 7, 8
y: 2.0, 2.4, 3.5, 4.1, 6.8, 8.2, 11.5, 15.0
```

\(\sum\ln y_i = 13.4038198630\), so the \(\ln y\) Jacobian is \(-13.4038198630\). For \(a_y = 2\), \(\sum\ln(2+\lvert y_i\rvert) = 16.3139782367\), Jacobian \(-16.3139782367\).

\(k = 3\) unless noted. AIC \(= 6 - 2\ell\). AICc \(= \mathrm{AIC} + 6\) at this \(n\).

| Fit | RSS | \(R^2\) (linearized) | Jacobian | \(\ell\) | AIC | AICc |
|---|---:|---:|---:|---:|---:|---:|
| linear \(y\sim x\) | 11.8825 | 0.921706543673 | 0 | −12.9340090169 | 31.8680180339 | 37.8680180339 |
| logarithmic \(y\sim\ln x\) | 42.1966072647 | 0.721967748534 | 0 | −18.0031013839 | 42.0062027678 | 48.0062027678 |
| exponential \(\ln y\sim x\) | 0.0300976259409 | 0.991973896272 | −13.4038198630 | −2.42432603103 | 10.8486520621 | 16.8486520621 |
| power \(\ln y\sim\ln x\) | 0.391530802204 | 0.895590873605 | −13.4038198630 | −12.6867976050 | 31.3735952100 | 37.3735952100 |
| `SignedLogY(2)` | 0.0303593588742 | 0.984422501597 | −16.3139782367 | −5.36911855914 | 16.7382371183 | 22.7382371183 |
| `UnsignedLogY(2)` | 0.0303593588742 | 0.984422501597 | −16.3139782367 | −5.36911855914 | 16.7382371183 | 22.7382371183 |
| `SignedLogXY(1, 2)` | 0.191357823096 | 0.901813599030 | −16.3139782367 | −12.7332795987 | 31.4665591974 | 37.4665591974 |

R `logLik` of the transformed exponential fit is \(10.9794938320\); adding the Jacobian gives \(-2.42432603103\). Linearized \(R^2\) ranks exponential first and power (\(0.896\)) below linear (\(0.922\)). Original-units AIC ranks exponential first, then signed/unsigned \(a_y = 2\), then power, then linear. Those two rankings disagree, which is the point of the Jacobian term.

Stacked illustration, same points split into two levels of four, linear: level \(\ell = 2.09890665286\) and \(-3.34464674397\), stack \(\ell = -1.24574009112\), \(k = 6\), AIC \(= 14.4914801822\). AICc is NaN at \(n = 4\), \(k = 3\).

Signed fit with a negative \(y\), \(a = 1.5\), \(x = 1\ldots 8\), \(y = -3.0, -0.5, 0.0, 1.2, 2.4, 3.5, 4.1, 6.8\): RSS \(= 0.281537287558\), Jacobian \(= -10.4053780366\), \(\ell = -8.36915861575\), AIC \(= 22.7383172315\). \(\ln y\) is out of domain on the first three points, so that comparison is invalid unless both fits use the same retained subset.

## 9. Interpretation

Lower AIC (or AICc) ranks better. Burnham and Anderson's rough scale for \(\Delta\mathrm{AIC} = \mathrm{AIC}_i - \mathrm{AIC}_{\min}\):

- \(0\)–\(2\): substantial support for the rival
- \(4\)–\(7\): considerably less
- \(> 10\): essentially none

On the worked set, exponential vs signed-log-\(y\) has \(\Delta\mathrm{AIC} \approx 5.9\); exponential vs linear has \(\Delta\mathrm{AIC} \approx 21\).

This ranks **\(y\) transforms**. Two fits that share \(T(y)\) and differ only in \(f(x)\) have the same Jacobian; \(\Delta\ell\) is then only the RSS difference on that shared \(y'\) scale. Linear vs logarithmic is already a fair \(R^2\) comparison, and AIC agrees with that ranking up to the shared \(k\).

Caveats:

- The model assumes normal errors on the **transformed** scale, with constant \(\sigma\). If the true errors are additive and normal on original \(y\), a log fit is the wrong likelihood, even when its AIC looks good.
- AIC is not a p-value and does not replace the slope test on a chosen transform.
- A sweep that maximises \(\ell\) over \(a_y\) must add the tuned-parameter penalty (§4). Reporting the winning \(a_y\) with \(k = 3\) overstates the evidence.
- Points invalid under one transform make a cross-transform comparison invalid unless every fit is restricted to the same original rows (§6).
- Back-transformed \(R^2\) on original \(y\) is a different score: it ignores the Jacobian and the Gaussian density, and it is not what this spec adds.

## 10. Related ideas (not in scope)

- BIC \(= k\ln n - 2\ell\), same \(\ell\) and \(k\).
- A continuous Box-Cox \(\lambda\) search; the library's named maps are a discrete family, not `boxcox`.
- Automatic choice of \(a_x, a_y\) from the data. The 2.3.0 spec already leaves offset choice to the caller.
- Likelihood-ratio tests between nested transforms.
- Storing original \((x, y)\) beside linearized `DataPoints`.
- Writing \(\ell\) into JSON. Reload can rebuild it; `schemaVersion` stays 1.
- `FromSums` overloads that accept a caller-supplied Jacobian sum.
- Lognormal or other original-scale error models, as opposed to normal errors after \(T(y)\).
- Keto_Cta grammar, `Dust.Key`, and the Ncpv/Cac sweep driver.

## 11. Backward compatibility

Purely additive.

- Existing transforms, names, `Add` / `Dec` / `Merge`, JSON, and every current statistic stay as in 2.3.0.
- New public surface: `CurveTransform.DerivY` and the `derivY` constructor overload; `LogLikelihood`, `Aic()`, `Aicc()` (and the `extraParameters` arguments) on `RegressionPvalue`; `FitLikelihood.DeltaAic` / `DeltaAicc`; stacked in-memory likelihood fields if implemented with the rest.
- Semver: **2.4.0**.

## 12. Out of scope

- Implementation, tests, README, `docs/MATH.md`, `docs/API-MAP.md`, `CHANGELOG.md`.
- Changing linearized \(R^2\), p-values, or residual SE.
- Plotting or rendering.
- Tuning offsets inside the library.

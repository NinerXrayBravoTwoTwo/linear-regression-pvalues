# API map

A quick guide to which public type or call to use. The full member tables are in the
[README API overview](../README.md#api-overview); formulas are in [MATH.md](MATH.md); the stacked
JSON shape is in [stacked-regression-contract.md](stacked-regression-contract.md). The
`RegressionPvalue` JSON shape, including missing keys and invalid JSON, is in the README under
RegressionPvalue JSON and on `ToJson` / `FromJson`.

Rules that apply everywhere: statistics are read-only properties, operations with arguments are
methods, and undefined results are `double.NaN`, not exceptions (exceptions are only for structural
misuse such as null arguments, mismatched lengths, an invalid `FromSums` argument, or JSON that does
not match the expected shape).

## Which type?

| You have / you want | Use |
|---|---|
| Running sums only (fit, means, variances), points not kept | `Regression` |
| The same, plus slope/intercept tests, intervals, residuals, stored points or ids | `RegressionPvalue` (adds to `Regression`) |
| Summary statistics only (raw sums, or centred moments), plus inference, points not kept | `RegressionPvalue.FromSums` / `FromCenteredSums` |
| The slope p-value adjusted within a family of tests | `RegressionQValue` (adds to `RegressionPvalue`) |
| Exponential, power, logarithmic, log-offset or custom-transform fit | any of the above with a `CurveFit` or `CurveTransform` argument |
| Leave out points a curve cannot transform (instead of a NaN fit) | `OutOfDomainPoints.Drop` on a `RegressionPvalue` constructor; read `ExcludedPointCount` |
| Compare linearized slopes across 2 or more fits, or test that they are all equal | `SlopeComparisons` |
| Rank fits with different y transforms on one original-units likelihood | `RegressionPvalue.LogLikelihood`, `Aic()`, `Aicc()`, `Bic()`, `FitLikelihood` |
| Several independent lines or curves at different Z levels, on one shared x-grid, as JSON | `StackedRegression.Fit` |

## `Regression` — running sums, no stored points

| Entry point | Use it when |
|---|---|
| Constructors: `()`, `(x, y)`, `(IEnumerable<(x, y)>)`, `(Regression clone)`, spans `(xs, ys)` | start empty and `Add`, or load all points at once |
| `Add(x, y)`, `Add(x)` (y = sample number), `AddRange(xs, ys)` | streaming points in |
| `Dec(x, y)`, `Dec(x)` | remove a previously added point |
| `Merge(other)` | combine two regressions into a new one |
| `N`, `Sx`, `Sy`, `Sx2`, `Sy2`, `Sxy`, `MinX`…`MaxY` | raw sums and ranges |
| `MeanX/Y`, `VarianceX/Y`, `StdDevX/Y` | descriptive stats, sample (n − 1) |
| `VarianceXPopulation/YPopulation`, `StdDevXPopulation/YPopulation` | population (N) versions |
| `Slope`, `YIntercept`, `Correlation`, `RSquared` | the fitted line, no inference |
| `PredictY(x)`, `PredictX(y)` | predict in original units (also with a curve fit) |
| `Curve`, `Transform`, `CurveB`, `CurveM` | which curve, and its b, m in original form |

Use `RegressionPvalue` instead if you need p-values, intervals, residuals, or the points themselves.

## `RegressionPvalue : Regression` — keeps the points, tests the slope

| Entry point | Use it when |
|---|---|
| Constructors: list `(x, y)`, list `(id, x, y)`, spans, curve variants | `DataPoints` / `IdPoints` keep the points (and ids) |
| `PValue` | two-tailed test that the slope ≠ 0 |
| `Log10PValue` | log10 of that p-value; finite when `PValue` underflows below about 1e-308; −∞ for a perfect non-zero slope |
| `SlopeStandardError`, `ConfidenceInterval(level)`, `ConfidenceIntervalPlus(level)` | slope SE and CI; `Plus` also returns slope, SE and p together |
| `InterceptStandardError`, `InterceptPValue`, `InterceptConfidenceInterval(level)` | the same for the y-intercept |
| `MeanResponseInterval(x, level)` | band for the fitted mean at x |
| `PredictionInterval(x, level)` | interval for one new observation at x (wider) |
| `PredictionStandardError(x)` | SE under the prediction interval |
| `ResidualStandardError`, `RootMeanSquareError`, `AdjustedRSquared` | fit quality: √(RSS/(n − 2)), RMSE √(RSS/n), and 1 − (1 − R²)(n − 1)/(n − 2) |
| `LogLikelihood`, `Aic(extraParameters = 0)`, `Aicc(...)`, `Bic(...)` | original-units Gaussian ℓ (σ² = RSS/n) and AIC / AICc / BIC with k = 3 plus tuned offsets. NaN when DerivY is missing or the Jacobian cannot be rebuilt |
| `Residuals()` | per-point residual, standardized/studentized residual, leverage, Cook's distance |
| `CurveMeanResponseInterval`, `CurvePredictionInterval`, `CurveResiduals` | curve fits, back-transformed to original units |
| `OutOfDomain`, `ExcludedPointCount` | `Drop` omits a point whose transformed coordinates are not finite; `Include` (default) keeps today's NaN-poisoning behavior. `N + ExcludedPointCount` is the number of points passed to the constructor |
| `MarginOfError(useY, level)` | margin of error of the mean of x or y |
| `FromSums(n, sumX, sumY, sumXX, sumYY, sumXY, curve = Linear, minX, maxX, minY, maxY)` and the `CurveTransform` overload | fit from the raw sums, no stored points. Inference uses `n`. RSS is Syy − Cxy²/Sxx. With a curve, the sums are already linearized |
| `FromCenteredSums(n, meanX, meanY, sumSquaresX, sumSquaresY, sumProducts, ...)` | the same from the centred moments (Sxx, Syy, Cxy), so data far from zero keep their precision. `sumSquaresX` is not Σx² |
| `ToJson()` / `FromJson(json)` | save and reload the stored points, ids and built-in curve. camelCase, NaN → `null`, `schemaVersion` 1. Missing `curve` means linear; missing `points` or `ids` means none; a missing `x` or `y` is 0. Invalid JSON, `custom`, or a mismatched `ids` length throws `JsonException`. A sums-only fit writes empty `points`; `FromJson` does not restore n or the sums |

## `RegressionQValue : RegressionPvalue` — multiple testing

| Entry point | Use it when |
|---|---|
| `QValue(pValues)` / `QValue(regressions)` | Benjamini-Hochberg q-value of this instance's slope in a family |
| `BenjaminiHochberg(pValues)` (static) | BH FDR q-values for a whole batch |
| `BenjaminiYekutieli(pValues)` (static) | FDR under arbitrary dependence |
| `Holm(pValues)` (static) | FWER-adjusted p-values (not q-values) |

## Curve fits

`CurveFit` enum: `Linear`, `Exponential`, `Power`, `Logarithmic`, `Custom`. `CurveTransform` holds
the forward/inverse transforms (`Linear`, `Exponential`, `Power`, `Logarithmic`, `For(curve)`).
Pass either to a constructor of `Regression`, `RegressionPvalue` or `RegressionQValue`.

Named log-offset factories, each a `CurveFit.Custom` transform: `SignedLogX(a)`, `SignedLogY(a)`,
`SignedLogXY(a)` (`a > 0`; every finite value, including 0 and negatives) and `UnsignedLogX(a)`,
`UnsignedLogY(a)`, `UnsignedLogXY(a)` (`a ≥ 0`; `w ≥ 0`, NaN otherwise, and inverse NaN when
`z < ln a`). X transforms x only, Y transforms y only, XY transforms both with the same `a`.
`SignedLogXY(ax, ay)` and `UnsignedLogXY(ax, ay)` transform both axes with a separate offset on each;
equal offsets are the same transform as the one-argument factory. `Name` is `signed-log-y(a=0.5)` /
`unsigned-log-xy(a=0)`, or `signed-log-xy(ax=0.5,ay=10)` when the XY offsets differ (invariant culture;
−0 written as 0), so `IsCompatibleWith` requires the same mode, axis and canonical offset on each
transformed axis. Invalid `a` throws `ArgumentOutOfRangeException`; the two-argument overloads name
`ax` or `ay`. `CurveB` stays `YIntercept`. Formulas:
[MATH.md](MATH.md#curve-fits-exponential-power-logarithmic).

`CurveTransform.Name` is `Linear`, `Exponential`, `Power` or `Logarithmic` for those built-ins, the
canonical log-offset name above, the string passed to the named custom constructor, or `""` when
the custom transform is unnamed.
`IsCompatibleWith` is the slope-comparison rule: same built-in `CurveFit`, or the same non-empty
custom name (ordinal). An unnamed custom transform matches only that instance. It is not `Equals`.

`OutOfDomainPoints.Drop` on a `RegressionPvalue` or `RegressionQValue` constructor (and on `Add`
afterwards) skips a point the transform cannot turn into two finite numbers. `ExcludedPointCount`
is the number skipped.

## `FitLikelihood` — original-units ranking and offset profiles

| Entry point | Use it when |
|---|---|
| `DeltaAic(a, b, extraA = 0, extraB = 0)`, `DeltaAicc`, `DeltaBic` | AIC_a − AIC_b (negative means a ranks better). NaN when N, ExcludedPointCount, or recovered original points differ |
| `ProfileLogOffset(points, mode, axis, min, max, …)` | report ℓ over a log-spaced offset grid, with a refined maximizer and a profile interval. Does not install a transform. Limit candidates use the same retained original points; a mismatching limit is NaN |
| `ProfileLogOffset(levels, …)` | the same report on a stack: one shared offset and stacked ℓ |

## `SlopeComparisons` — K ≥ 2 linearized slopes

| Entry point | Use it when |
|---|---|
| `CompareSlopes(a, b, confidenceLevel = 0.95, pooling = Pairwise)` | one pairwise test. Difference is slope(b) − slope(a). With two fits, `Overall` pooling equals `Pairwise` |
| `CompareSlopes(fits, confidenceLevel, pooling, adjustment = None)` | the homogeneity F test and every pair, not only neighbours. `adjustment` is `None`, `Holm`, `BenjaminiHochberg` or `BenjaminiYekutieli` |
| `TestSlopeHomogeneity(fits)` | only the ANCOVA F test: common slope, F, df1, df2, upper-tail p, and the indexes of the groups used |

All fits must share a curve. A null fit throws `ArgumentNullException`. A different curve, or fewer
than two fits, throws `ArgumentException`. Formulas are in [MATH.md](MATH.md).

## `StackedRegression` — several Z levels, one shared x-grid

| Entry point | Use it when |
|---|---|
| `new StackedLevelInput(z, label, points)` | one level without point ids |
| `StackedLevelInput.WithIds(z, label, (id, x, y) points)` | levels whose subjects are paired across Z (displacements) |
| `StackedRegression.Fit(levels, confidenceLevel = 0.95, gridCount = 50, axes = null, curve = Linear, outOfDomain = Include)` | shared grid in original x, built from the data. Optional curve |
| `StackedRegression.Fit(levels, xGrid, …)` | caller-supplied shared grid, still in original x. An x outside the curve domain is NaN on the line |
| `StackedRegression.Fit(levels, transform, …)` and `Fit(levels, xGrid, transform, …)` | a custom or built-in `CurveTransform` on every level |
| `StackedAxes` | optional labels/units for x, y, z (metadata only) |
| `StackedRegressionResult` | `XGrid`, `Levels` (linearized fit, `Line` back-transformed, `Points`, residual SE, RMSE, adjusted R², `ExcludedPointCount`, in-memory `LogLikelihood` / `Aic()` / `Aicc()` / `Bic()`), `Displacements`, `UnpairedCounts`, `SlopeComparisons`, `SlopeHomogeneity`, `Axes`, `Curve`, `CurveName`. Stacked ℓ is Σ ℓⱼ with k = 3L. Those likelihood fields are not written to JSON |
| `ToJson()` / `FromJson(json)` | hand the result to a renderer; camelCase, NaN → `null`, `schemaVersion` 1. Missing `curve` means linear |

Details: [stacked-regression-contract.md](stacked-regression-contract.md).

## Other docs

- [MATH.md](MATH.md) — formulas, conventions and a worked example.
- [SCAFFOLDING.md](SCAFFOLDING.md) — closed historical record of a 2026-11-21 cleanup.

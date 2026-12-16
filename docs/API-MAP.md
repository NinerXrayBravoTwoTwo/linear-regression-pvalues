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
| Exponential, power, logarithmic or custom-transform fit | any of the above with a `CurveFit` or `CurveTransform` argument |
| Several independent lines at different Z levels, on one shared x-grid, as JSON | `StackedRegression.Fit` |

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
| `Residuals()` | per-point residual, standardized/studentized residual, leverage, Cook's distance |
| `CurveMeanResponseInterval`, `CurvePredictionInterval`, `CurveResiduals` | curve fits, back-transformed to original units |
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

## `StackedRegression` — several Z levels, one shared x-grid

| Entry point | Use it when |
|---|---|
| `new StackedLevelInput(z, label, points)` | one level without point ids |
| `StackedLevelInput.WithIds(z, label, (id, x, y) points)` | levels whose subjects are paired across Z (displacements) |
| `StackedRegression.Fit(levels, confidenceLevel = 0.95, gridCount = 50, axes = null)` | shared grid built from the data |
| `StackedRegression.Fit(levels, xGrid, confidenceLevel = 0.95, axes = null)` | caller-supplied shared grid |
| `StackedAxes` | optional labels/units for x, y, z (metadata only) |
| `StackedRegressionResult` | `XGrid`, `Levels` (fit, `Line` with mean and prediction bands, `Points`, residual SE, RMSE, adjusted R²), `Displacements`, `UnpairedCounts`, `SlopeComparisons`, `SlopeHomogeneity`, `Axes` |
| `ToJson()` / `FromJson(json)` | hand the result to a renderer; camelCase, NaN → `null`, `schemaVersion` 1 |

Details: [stacked-regression-contract.md](stacked-regression-contract.md).

## Other docs

- [MATH.md](MATH.md) — formulas, conventions and a worked example.
- [SCAFFOLDING.md](SCAFFOLDING.md) — closed historical record of a 2026-11-21 cleanup.

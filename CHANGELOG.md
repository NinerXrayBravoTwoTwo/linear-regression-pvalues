# Changelog

All notable changes to `LinearRegression.Pvalues`. Dates are release or version-bump dates.
The NuGet package carries the same notes in its README. The git history has notes on every small change.

## [Unreleased]

### Documentation
- Note on added-variable plots, marginal versus partial slopes, and composing a two-predictor fit from three bivariate regressions (`docs/note-added-variable-plots.md`).
- Kutner Chapter 13 pages and a note relating penalized least squares to AIC/BIC (`docs/academic-references.md`).
- Design note for optional multiple linear regression and a thin cosinor layer (`docs/design-multiple-regression-cosinor.md`).

## [2.4.1] - 2026-12-30

Patch version (semantic versioning): bug fixes only, no public API changes.
Some `FitLikelihood.ProfileLogOffset` limit candidates now report NaN instead
of a value from a different point set.

### Fixed
- `FitLikelihood.ProfileLogOffset` no longer ranks or selects a linear or plain-log limit whose retained original points differ from the profiled fits. A signed y-offset profile with `OutOfDomainPoints.Drop`, a held x offset, and negative x used to let the unsigned plain-log candidate drop those rows and win on a different sample. The signed a → 0 edge now keeps the signed map on the other axis, so Drop and Include use the same points. A limit that would still change the retained set is reported as NaN. Unsigned sweeps still return NaN when Drop would change the set across the grid; a linear limit that would keep rows the unsigned fits dropped is NaN.

## [2.4.0] - 2026-12-30

Minor version (semantic versioning): adds new public API (original-units
`LogLikelihood`, `Aic`/`Aicc`/`Bic`, `CurveTransform.DerivY`, `FitLikelihood`
comparison and `ProfileLogOffset` helpers) with no breaking changes.

### Added
- Original-units Gaussian log-likelihood on `RegressionPvalue`: `LogLikelihood`, `Aic`, `Aicc` and `Bic` (k = 3, plus `extraParameters` for offsets tuned on the same data). σ² = RSS/n. `CurveTransform.DerivY` supplies T′(y); the fit keeps Σ ln|T′(yᵢ)| through `Add` / `Dec` / `Merge` and rebuilds it on JSON reload. `FitLikelihood.DeltaAic` / `DeltaAicc` / `DeltaBic` return NaN when the original samples differ. Stacked fits expose the same scores in memory (not in stacked JSON). `FitLikelihood.ProfileLogOffset` reports ℓ over log offsets and does not install a transform.

### Documentation
- Specs for original-units fit likelihood comparison (`docs/spec-fit-likelihood-comparison.md`) and the BIC / log-offset profile follow-on (`docs/spec-fit-likelihood-followon.md`).
- Cloud agent environment (`.cursor/environment.json`) and `AGENTS.md` workflow notes. Repo-only; the NuGet package is unchanged.

## [2.3.0] - 2026-12-30

Minor version (semantic versioning): adds new public API (per-axis log-offset
`CurveTransform` overloads `SignedLogXY(ax, ay)` and `UnsignedLogXY(ax, ay)`)
with no breaking changes.

### Added
- Per-axis log-offset overloads `CurveTransform.SignedLogXY(ax, ay)` and `UnsignedLogXY(ax, ay)`. Each axis uses the existing 2.2.0 signed or unsigned map with its own offset. Equal offsets keep the one-argument `Name` (`SignedLogXY(0.5, 0.5)` is `signed-log-xy(a=0.5)`); unequal offsets use `signed-log-xy(ax=0.5,ay=10)` / `unsigned-log-xy(ax=0,ay=10)`. Invalid offsets throw `ArgumentOutOfRangeException` naming `ax` or `ay`. `IsCompatibleWith`, `CurveB`, and `ToJson` are unchanged.

### Removed
- `[Serializable]` removed from `CurveTransform`, `DoubleDouble`, `Regression` and `RegressionPvalue`. It only applied to legacy binary serialization (`BinaryFormatter`, removed in .NET 9). JSON `ToJson`/`FromJson` is unchanged, so this is not a breaking change for net10.0 consumers.
- `docs/design-curve-fit-extension.md`. The spec shipped in 2.2.0; the log-offset rationale and prior work are now in `docs/MATH.md`.

## [2.2.0] - 2026-12-28

Minor version (semantic versioning): adds new public API (named log-offset `CurveTransform`
factories `SignedLogX`, `SignedLogY`, `SignedLogXY`, `UnsignedLogX`, `UnsignedLogY` and
`UnsignedLogXY`) with no breaking changes.

### Added
- NuGet package icon (`icon.png`), packed into the package root.
- Extended curve-fit spec in the docs.
- Named log-offset `CurveTransform` factories: `SignedLogX`, `SignedLogY`, `SignedLogXY` (`a > 0`, sign-preserving `LogP1`/`ExpM1`) and `UnsignedLogX`, `UnsignedLogY`, `UnsignedLogXY` (`a ≥ 0`, `ln(w + a)` on `w ≥ 0`). Each is a named `CurveFit.Custom` transform whose `Name` carries the mode, axis and canonical offset, so `IsCompatibleWith`, `SlopeComparisons` and `StackedRegression` require the same transform. Invalid `a` throws `ArgumentOutOfRangeException`. Unsigned values outside `w ≥ 0` become `NaN`, so `OutOfDomainPoints.Drop` / `Include` apply. `CurveB` stays the linearized intercept. Built-in curves, `CurveFit` and `ToJson` on custom transforms are unchanged.
- Document the named log-offset `CurveTransform` factories in `docs/MATH.md`, the README API table and `docs/API-MAP.md`.

### Changed
- Invalid-data theories are xUnit-serializable, so the discovery count equals the execution count.

## [2.1.0] - 2026-12-17

Minor version (semantic versioning): adds new public API (`SlopeComparisons` with pairwise and overall
pooling, `Log10PValue`, confidence intervals, and Holm / Benjamini-Hochberg / Benjamini-Yekutieli
adjustment; `OutOfDomainPoints.Drop` and `ExcludedPointCount`; named `CurveTransform` matching; and
curve fits on `StackedRegression` with backward-compatible JSON `curve`, `curveName` and
`excludedPointCount`) with no breaking changes.

### Added
- `OutOfDomainPoints` on `RegressionPvalue` and `RegressionQValue` constructors (and on later `Add`): `Include` (default) still stores a point whose transformed x or y is not finite, counts it in `N`, and lets it poison the fit. `Drop` omits that point. `ExcludedPointCount` is how many were omitted, so `N + ExcludedPointCount` is the number of points offered at construction. `Dec` of a dropped point is a no-op and does not reduce the count. Sums-only fits stay at 0.
- `CurveTransform.Name` (`Linear`, `Exponential`, `Power`, `Logarithmic` for the built-ins). The existing custom constructor stays unnamed (`""`). A new constructor takes a name. `IsCompatibleWith` matches built-in curves by `CurveFit`, and custom curves by a shared non-empty name (ordinal, case-sensitive). An unnamed custom transform matches only itself. `==` stays reference equality. A custom transform does not match a built-in curve.
- `SlopeComparisons.CompareSlopes(a, b)`, `CompareSlopes(fits)`, and `TestSlopeHomogeneity(fits)` compare the linearized slope `m` (`CurveM`, equal to `Slope`) for `K >= 2` fits that share a curve, including `FromSums` / `FromCenteredSums`. A null argument throws `ArgumentNullException`. A curve mismatch, or fewer than two fits, throws `ArgumentException`. A group whose slope test is undefined makes every pair that includes it NaN and is left out of the F test.
- Pairwise test of `m_j − m_i`: `SlopeVariancePooling.Pairwise` (default) uses `s_p² = (RSS_i + RSS_j) / (n_i + n_j − 4)` and `df = n_i + n_j − 4`. `Overall` uses the homogeneity MSE `Σ RSS_k / (N − 2K)` and `df = N − 2K` (identical to pairwise when exactly two groups are valid). Each comparison returns `Difference`, `StandardError`, `TStatistic`, `DegreesOfFreedom`, two-tailed `PValue`, underflow-safe `Log10PValue`, and a confidence interval (`CiLower`, `CiUpper`, level 0.95 by default, NaN outside (0, 1)).
- `CompareSlopes(fits)` also returns the ANCOVA parallel-slopes F test (`FStatistic`, `Df1`, `Df2`, upper-tail `PValue`, `CommonSlope`, `GroupCount`, `GroupIndices`) and all `K(K−1)/2` pairs, not only adjacent ones. Optional `PValueAdjustment`: `None` (default), `Holm`, `BenjaminiHochberg`, `BenjaminiYekutieli`, reusing `RegressionQValue`. The adjusted value is `AdjustedPValue` (a q-value for BH and BY). The F test is not adjusted.
- `StackedRegression.Fit` accepts a `CurveFit` or a `CurveTransform`, and the same out-of-domain option. The shared grid, fitted curve, mean-response band and prediction band are in original (x, y) units (`CurveMeanResponseInterval` / `CurvePredictionInterval`; a grid x outside the domain is NaN). Slope, intercept, standard errors, p-values, adjacent-pair slope tests and the homogeneity F test stay on the linearized slope. `StackedRegression` still pools adjacent pairs with `Pairwise`, so existing linear results are unchanged. `StackedLevelFit.ExcludedPointCount` records dropped points. JSON gains optional `curve`, `curveName` and per-level `excludedPointCount`. `schemaVersion` stays 1: a document without those fields reads back as linear with no points excluded.

## [2.0.0] - 2026-12-16

Major version (semantic versioning): drops the `net8.0` target. Projects that target .NET 8 can no
longer use this package. The library and tests target `net10.0` only (.NET 10, the current LTS).
Microsoft ended support for .NET 8 and .NET 9 on November 10, 2026. Also adds new public API
(`FromSums` / `FromCenteredSums`, `ToJson` / `FromJson`, `Log10PValue`).

### Breaking
- Dropped `net8.0`. The package targets `net10.0` only, so a project that targets .NET 8 cannot
  reference 2.0.0. Stay on 1.8.0 for `net8.0`. CI and publish install the .NET 10 SDK and test
  `net10.0`.

### Added
- `RegressionPvalue.FromSums(n, sumX, sumY, sumXX, sumYY, sumXY, curve = Linear, minX, maxX, minY, maxY)` builds a fit from the six raw-sum registers with no stored points. `FromCenteredSums(n, meanX, meanY, sumSquaresX, sumSquaresY, sumProducts, ...)` takes the means and the centred moments Sxx, Syy and Cxy, which keep their digits when x or y are far from zero (raw Σx² − (Σx)²/n does not). Both have a `CurveTransform` overload. The sums are of the already linearized coordinates when a curve is set; they are not transformed again. Slope, intercept, correlation, R², slope and intercept standard errors, `PValue`, `Log10PValue`, confidence intervals, mean-response and prediction intervals, `ResidualStandardError`, `RootMeanSquareError` and `AdjustedRSquared` use the supplied n and RSS = Syy − Cxy²/Sxx. `DataPoints`, `IdPoints`, `Residuals()` and `CurveResiduals()` are empty (`DataPointsCount()` is 0). `Add` / `Dec` throw `InvalidOperationException`.
- Omitted min/max: an axis whose centred sum of squares is finite and ≤ 0 is treated as constant (`Min` = `Max` = the mean), so constant x leaves the slope test undefined and constant y leaves `PValue` NaN. Otherwise that min and max are NaN, and a tiny positive centred sum counts as variation. That can disagree with a point fit of repeated values such as x = 0.1, where the point fit sees min == max. Pass equal min and max to force the undefined result. A range with min ≠ max does not restore variation that the sums have already lost (Sxx ≤ 0 still leaves the slope test undefined).
- Invalid sums arguments: a negative or non-finite n, `CurveFit.Custom` on the enum overload, a half-specified range, or a finite min greater than the matching finite max throws. Non-finite sums do not throw; the tests are NaN, same as a non-finite point. A negative RSS larger than about 1e-8 of the subtracted terms (inconsistent sums) is NaN, so the residual-based statistics are NaN. A smaller negative RSS is rounding and becomes 0. n may be a non-integer; degrees of freedom are n − 2.
- `ToJson` / `FromJson` are unchanged. `schemaVersion` stays 1 and the document is still `schemaVersion`, `curve`, `points`, `ids`. A sums-only instance writes an empty `points` array, and `FromJson` of that document is an empty regression. Keep the sums, or serialize a point-based instance when the points have to round-trip.
- `RegressionPvalue.ToJson()` / `FromJson(json)`: camelCase JSON (`schemaVersion`, `curve`, `points`, `ids`) with `schemaVersion` 1. `points` are the stored coordinates, already linearized for a curve fit, and are not transformed again on read. `ids` is null when the instance has no ids. Non-finite numbers are JSON `null` and read back as NaN, so ±∞ is not preserved. `FromJson` rebuilds the running sums from the points, so the slope, intercept, R², p-values, standard errors, fit statistics and residuals match. A custom `CurveTransform` cannot be serialized (`InvalidOperationException` on write, `JsonException` on read).
- Missing keys are accepted: no `curve` means linear, no `points` or `ids` means none, a missing `x` or `y` is 0, and a missing `schemaVersion` is accepted (`FromJson` does not require version 1). Unknown properties are ignored. Malformed JSON, an unknown curve, or an `ids` length that differs from `points` throws `JsonException`. A null string throws `ArgumentNullException`.
- `RegressionPvalue.Log10PValue`: base-10 logarithm of the two-tailed slope p-value
  (Student t, n − 2). Equals `Math.Log10(PValue)` when that p-value is representable.
  When `PValue` underflows to 0 (below about 1e-308) the logarithm is computed from the
  log of the regularized incomplete beta and stays finite. NaN in the same invalid cases
  as `PValue`. A perfect fit with a non-zero slope returns negative infinity.

## [1.8.0] - 2026-12-12

Minor version (semantic versioning): adds new public API (`ResidualStandardError`, `RootMeanSquareError`,
`AdjustedRSquared`) with no breaking changes.

### Added
- `RegressionPvalue.ResidualStandardError` = √(RSS / (n − 2)), `RootMeanSquareError` = √(RSS / n)
  (denominator n) and `AdjustedRSquared` = 1 − (1 − R²)(n − 1)/(n − 2). NaN when undefined.
- The same three values per stacked level: `StackedLevelFit.ResidualStandardError`,
  `RootMeanSquareError` and `AdjustedRSquared`, written by `ToJson` after `points` as
  `residualStandardError`, `rootMeanSquareError` and `adjustedRSquared` (NaN as `null`).
  Additive: `schemaVersion` stays 1.

## [1.7.0] - 2026-12-07

Minor version (semantic versioning): adds new public API (`StackedRegression` and its result types,
`PredictionStandardError`) with no breaking changes.

### Changed
- Cleanup (no public API or statistics changes): added [docs/API-MAP.md](docs/API-MAP.md), a short map
  of the public entry points, linked from both READMEs. Renamed `LinearRegression/RegressionPValue.cs`
  to `RegressionPvalue.cs` to match the class name. Marked `docs/SCAFFOLDING.md` as a closed historical
  record. Removed the three internal wrapper accessors added for the stacked slope tests
  (`SlopeTestDefined`, `ResidualSumOfSquaresValue`, `SumOfSquaresXValue`) by making the existing
  private `IsSlopeTestDefined()`, `ResidualSumOfSquares` and `SumOfSquaresX` internal. Fixed the
  README feature line that said "variance (n)" (it is n − 1), the README stacked feature line (now mentions
  the extras), and a stale "constructor" reference to
  `StackedLevelInput.WithIds`.

### Added
- `StackedRegression.Fit`: independent linear fits at distinct Z levels, evaluated on a shared x-grid,
  with slope and intercept inference and a mean-response band. `ToJson` / `FromJson` use camelCase and
  write non-finite numbers as null, so a mesh consumer can load the result without re-fitting
  ([docs/stacked-regression-contract.md](docs/stacked-regression-contract.md)).
- `StackedLevelInput.WithIds` and `StackedDisplacement`: optional point ids pair the same subject
  across consecutive Z levels. Each pair yields component deltas and rates (no mixed-unit Euclidean
  length) and a propagated SD of the y-rate from the two levels' prediction standard errors,
  `√(s0(x0)² + s1(x1)²) / Δz`. `RegressionPvalue.PredictionStandardError(x)` exposes that per-observation
  SE. Schema version 1.
- Stacked extras, all additive, schema version stays 1: each level's `Points` (id, x, y, ŷ, residual);
  `PredictionLower` / `PredictionUpper` on each shared-grid line point; `SlopeComparisons`, a pooled
  two-sample t-test of equal slopes for each adjacent pair of levels (df = n₁ + n₂ − 4); and
  `SlopeHomogeneity`, the ANCOVA parallel-slopes F test across all valid levels. Optional `StackedAxes`
  (label and unit for x, y and z) via a new optional `axes` parameter on both `Fit` overloads.

## [1.6.0] - 2026-12-04

Minor version (semantic versioning): adds new public API (`SlopeStandardError`, `Holm`, `BenjaminiYekutieli`,
span overloads, and curve-fit constructors on `RegressionQValue`) with no breaking changes.

### Added
- `RegressionQValue.Holm` and `RegressionQValue.BenjaminiYekutieli`: static batch adjustments with the same
  contract as `BenjaminiHochberg` (aligned with the input; invalid entries excluded from m and returned as
  NaN). Holm is an FWER-adjusted p-value, not a q-value, and dominates Bonferroni; Benjamini-Yekutieli is
  the FDR procedure that holds under arbitrary dependence
  ([#30](https://github.com/NinerXrayBravoTwoTwo/linear-regression-pvalues/issues/30)).
- `RegressionPvalue.SlopeStandardError` (also on `RegressionQValue`): √(s²/Sxx), Excel `LINEST` row 2, column 1,
  equal to `ConfidenceIntervalPlus().StandardError`; NaN when the slope test is undefined, linearized slope SE for
  curve fits ([#31](https://github.com/NinerXrayBravoTwoTwo/linear-regression-pvalues/issues/31)).
- Span overloads: `Regression(ReadOnlySpan<double> xs, ReadOnlySpan<double> ys)` and the same with a `CurveFit` or
  `CurveTransform`, `Regression.AddRange(xs, ys)`, and on `RegressionPvalue` (and `RegressionQValue`) constructors
  from `xs`, `ys` with an optional `ReadOnlySpan<string> ids` and an optional curve. Results equal the tuple-list
  constructors exactly. `ArgumentException` when the lengths differ.
- Curve-fit constructors on `RegressionQValue`, matching `RegressionPvalue`: empty `(CurveFit)` / `(CurveTransform)`,
  the list constructors with a curve or a `CurveTransform` (including the (id, x, y) variants), and the span
  overloads with a curve or a `CurveTransform` (optional ids). The q-value uses the linearized-space slope p-value
  (for example m = 0 on (x, ln y) for an exponential fit).

### Changed
- `RegressionQValue` is now a stable public API
  ([#34](https://github.com/NinerXrayBravoTwoTwo/linear-regression-pvalues/issues/34)). The public API is
  unchanged; future breaking changes will follow semver and need a major version bump. The NuGet package
  description was updated to match the current API (also issue #35, item 4).

### Build and release
- Dependabot: monthly NuGet and GitHub Actions updates, with minor and patch updates grouped into one PR per ecosystem.

### Fixed
- `RegressionPvalue.Add` / `Dec` now keep `DataPoints` (and `IdPoints`, when in use) in step with the running sums,
  so `PValue`, intervals, `Residuals` and `CurveResiduals` match a fresh instance built from the resulting point set.
  Stored coordinates are the same form the constructors use (linearized, for a curve fit). `Dec` removes the first
  matching stored point; if the pair is not present it is a no-op (sums and stored points stay aligned; nothing
  throws). `Regression.Dec` of a pair that was never added still subtracts from the sums, as before, because it has
  no stored points to consult. New overloads `Add(id, x, y)` and `Dec(id, x, y)` keep ids aligned; `Add(x, y)` on an
  instance that already has ids appends an empty id. `Dec` now updates min and max: an empty instance is restored to
  the empty sentinels, and `RegressionPvalue` rescans the remaining points when the removed value was an extreme
  (O(n) only then). On `Regression` itself, removing the last occurrence of the current min or max still leaves that
  extreme unchanged. The cached slope p-value is invalidated after `Add`/`Dec`. Adding a NaN or ∞ poisons the running sums (a double cannot un-add NaN); when `Dec` removes the last non-finite point, the sums are rebuilt from the remaining stored points so the instance again matches a fresh one.

### Housekeeping
- Renamed two misnamed tests and struck through resolved notes in `docs/SCAFFOLDING.md`. The package
  description was already updated in PR 36
  ([#35](https://github.com/NinerXrayBravoTwoTwo/linear-regression-pvalues/issues/35)).
- `RegressionTest.MergeStat` now uses a fixed-seed `Random`, so the whole suite is deterministic. The unused
  `StatTest/RandomGen.cs` helper (unseeded) was removed.
- Removed stale test comments left over from the old `PValueStat` / `AddDataPoint` names
  ([#37](https://github.com/NinerXrayBravoTwoTwo/linear-regression-pvalues/issues/37)).

## [1.5.0] - 2026-11-28

Minor version (semantic versioning): adds new public API (`Residuals`/`CurveResiduals` and `ResidualPoint`)
with no breaking changes.

### Added
- Residuals and regression diagnostics on `RegressionPvalue`: `Residuals()` returns one `ResidualPoint` per stored point,
  in `DataPoints` order, with `X`, `Y`, `Fit`, `Residual`, `Standardized` (residual / s), `Studentized`
  (residual / (s·√(1 − h))), `Leverage` (h = 1/n + (x − x̄)²/Sxx) and `CooksDistance`. For a residual-versus-x plot
  and for flagging outliers and influential points. `ResidualPoint` is a `readonly record struct`. Same NaN cases as
  the slope tests (fewer than 3 points, NaN or infinity in the data, all x equal: every field but X and Y is NaN);
  a perfect fit gives residual 0 with NaN scaled fields; leverage 1 gives NaN studentized residual and Cook's
  distance. `CurveResiduals()` is the curve-fit version: X, Y, Fit and Residual in original units, with the
  scaled fields from the linearized fit. Matches statsmodels `OLS.resid` and `get_influence()`
  (`resid_studentized_internal`, `hat_matrix_diag`, `cooks_distance`). Like the intervals, it reads `DataPoints`.
  Formulas in `docs/MATH.md`.

## [1.4.0] - 2026-11-27

Minor version (semantic versioning): adds new public API (`MeanResponseInterval`/`PredictionInterval` and
curve fits after TI ST-12) with no breaking changes.

### Added
- Mean-response and prediction intervals on `RegressionPvalue`: `MeanResponseInterval(x, level)` and
  `PredictionInterval(x, level)` return `(Fit, Lower, Upper)`. The mean-response interval is the band
  around the fitted line (Excel-style trend-line band): ŷ ± t·s·√(1/n + (x − x̄)²/Sxx). The prediction
  interval is the wider interval for a single new observation (an extra 1 under the square root). Same
  NaN cases as the slope tests, plus a non-finite x or a level outside (0, 1). A perfect fit (zero
  residual) collapses the interval to Fit. Matches statsmodels `OLS.get_prediction`.
- Curve fits after the TI-59 *Applied Statistics* ST-12 program (issue #20): `enum CurveFit { Linear,
  Exponential, Power, Logarithmic, Custom }` and `CurveTransform` (built-ins, or your own `Func<double, double>`
  for x and y with optional inverses). New constructors on `Regression` and `RegressionPvalue` take the raw (x, y)
  table plus a curve, and empty constructors take a curve for streaming; `Add`/`Dec` then take raw values and
  apply the transform. New members: `Curve`, `Transform`, `CurveB` (b in original form, e.g. e^intercept for
  exponential and power), `CurveM`, `PredictY(x)` and `PredictX(y)` in original units, and on `RegressionPvalue`
  `CurveMeanResponseInterval` and `CurvePredictionInterval` (back-transformed bounds). Existing statistics,
  `DataPoints` and the p-values describe the linearized fit. A value outside the transform's domain (ln of a
  value ≤ 0) becomes NaN, so the affected statistics are NaN; nothing throws for bad data. Results without a curve
  are unchanged. Census example (manual p. 5-11) and statsmodels checks in the tests.

## [1.3.0] - 2026-11-22

Minor version (semantic versioning): adds new public API (intercept inference, population variance and standard
deviation) with no breaking changes. Results from 1.2.0 are unchanged except where listed under Fixed: tiny
p-values now keep their digits instead of rounding to 0, and `Dec` of a far-away point now restores the statistics
(other results may differ only in the last digit or so).

### Added
- Intercept inference on `RegressionPvalue`: `InterceptStandardError` (√(s²(1/n + x̄²/Sxx)), Excel `LINEST`
  row 2, col 2), `InterceptPValue` (two-tailed, df = n − 2, small-p-safe 2·CDF(−|t|)) and
  `InterceptConfidenceInterval(level)`. Invalid cases return NaN, as for the slope. Example (x = 1..5,
  y = 2, 4, 5, 4, 5): a = 2.2, SE 0.938083, t 2.3452, p 0.100743, 95% CI [−0.785399, 5.185399].
- `docs/MATH.md`: formulas for every statistic, the n − 1 and n − 2 conventions, and a worked example.
- Population (N) variance and standard deviation, opt-in: `VarianceXPopulation`, `VarianceYPopulation`,
  `StdDevXPopulation`, `StdDevYPopulation` (Excel `VAR.P` / `STDEV.P`). The defaults stay n − 1, and regression
  SE, p-values and CIs keep df = n − 2.

### Documentation
- XML doc comments for every public member (summary, parameters, returns, NaN behavior). The XML file ships in the
  NuGet package, so IntelliSense shows them. (PR #18)
- `docs/MATH.md` "Why Add and Dec exist": the TI-58/59 calculator history behind `Add`/`Dec` (`2nd Σ+` and
  `INV 2nd Σ+`) and the six running-sum registers, from TI's *Personal Programming* (1977). (PR #16)

### Fixed
- **Tiny p-values no longer round to 0.** `PValue` (and so `ConfidenceIntervalPlus().PValue`) is now
  2·CDF(−|t|) instead of 2·(1 − CDF(|t|)), which lost every digit below about 1e−16. Example (n = 30, t = 25.05):
  p was 0, now 1.0294e−20 (SciPy 1.0294e−20). Small p-values also gain digits, e.g. 2.0625857e−10 →
  2.0625847e−10 (SciPy 2.0625847e−10). p-values near 1 and NaN for invalid results are unchanged.
- **`Dec` after removing a far-away point** (#14): with data far from zero, `Add` then `Dec` of a point far from
  the rest no longer leaves wrong statistics. Example (x = 1e6 + 0.00..0.04, Add/Dec (0, 0)): slope was
  4.8 → 4.9152 and `VarianceX` 2.5e−4 → 2.441e−4; now both restore exactly. The streaming moments are kept in
  double-double (about 32 digits). Add/Dec cost about 3× more (about 70 ns per point instead of 25 ns). See docs/MATH.md.

### Build and release
- GitHub Actions: `ci.yml` builds and tests (Release, net8.0 + net10.0) on pull requests and on pushes to `main`.
  `publish.yml` publishes to nuget.org with Trusted Publishing (OIDC, `NuGet/login@v1`, no stored API key) when a
  `vX.Y.Z` tag is pushed, or on demand for an existing tag. It then creates the GitHub release from the CHANGELOG
  section. Setup and steps are in the README under "Releasing".

## [1.2.0] - 2026-11-21

Numeric results change in this release: p-values, confidence intervals, standard deviations and
margins of error from 1.1.x were wrong (see Fixed). Re-run any analysis that relied on them.

1.2.0 also changes how invalid results are reported (always `NaN`), makes `VarianceX`/`VarianceY` the sample
(n − 1) variance, and accumulates the sums in a numerically stable way.

**NuGet note:** 1.1.3 was never published to NuGet. On nuget.org, 1.2.0 follows 1.1.2, so the 1.1.3 changes
below ship for the first time in 1.2.0.

### Breaking
- Removed `Add(Regression)`; use `Merge`. `a.Add(b)` becomes `a = a.Merge(b)`; the sums, count and min/max
  are the same, but `Merge` returns a new `Regression` instead of changing `a`.
- Invalid results are now `double.NaN` instead of 1, +∞ or an exception (n < 3 used to throw). See
  "Invalid results are NaN" below. (PR #7)
- `VarianceX`/`VarianceY` are now the sample (n − 1) variance, so their values grow by n/(n − 1). (PR #8)

### Fixed
- **Slope standard error** was too large by √n (it divided by `VarianceX` = Sxx/n instead of Sxx). This
  affected `PValue`, `ConfidenceInterval` and `ConfidenceIntervalPlus`. README 5-point example: p was 0.208,
  now 0.0374 (matches SciPy); 95% CI was [−0.891, 2.691], now [0.0991, 1.7009]. (PR #2)
- **`StdDevX`/`StdDevY`** computed √Sxx/(n−1) instead of √(Sxx/(n−1)), the n−1 sample standard deviation.
  This also fixes `MarginOfError`. Example: 0.7906 → 1.5811. `Correlation` was unaffected. (PR #2)
- `Regression(IEnumerable)` (and so `RegressionPvalue`) started `MinX`/`MinY`/`MaxX`/`MaxY` at 0
  instead of ±`double.MaxValue`. (PR #3)
- `Merge(null)` now throws `ArgumentNullException`. The old check tested a constant string. (PR #3)
- `Dec(x)` removed y = N−1; it now removes y = N, the value `Add(x)` stored. (PR #3)
- `RegressionPvalue` now copies the caller's list (`DataPoints`, `IdPoints`) instead of holding a live
  view of it, so later changes to that list no longer desynchronize the points and the sums. (PR #3)
- `RegressionQValue.QValue` (experimental): the Benjamini-Hochberg step-up is now a cumulative minimum
  from the top rank. It only compared with the next rank, which could overstate q (e.g. 0.10 instead of
  0.0625). Matches statsmodels `fdr_bh` / R `p.adjust("BH")`. (PR #3)

### Changed: invalid results are NaN (PR #7)
Invalid results are now always `double.NaN`: never 1, never ±∞, never an exception. With many regressions,
filter invalid ones with `double.IsNaN(r.PValue)`; a real p = 1 is no longer mixed in with them.

| Case | `PValue` before | `PValue` now |
|---|---|---|
| n < 3 | throws `InvalidOperationException` | NaN |
| ±∞ in x or y | +∞ (b49b96d) | NaN |
| All x equal | 1.0 (or a garbage value from rounding, e.g. x = 0.1 repeated) | NaN |
| All y equal (slope 0, zero residual) | 1.0 | NaN |
| Perfect fit, slope ≠ 0 | 0 | 0 (unchanged, valid) |

- `Slope` is NaN when every x is equal (`MinX == MaxX`). Rounding used to give garbage, e.g. 5.96e−8.
- `ConfidenceInterval`/`ConfidenceIntervalPlus` return NaN for n < 3 (it threw), ±∞ data, no x variation, or a
  confidence level outside (0, 1) (it threw MathNet `NonConvergenceException`). A constant y still gives `(0, 0)`.
- `MarginOfError` returns NaN for n < 2 (it threw) and for ±∞ data (it gave a finite or half-NaN result).
- `RegressionPvalue.ToString()` shows `PValue: n/a` whenever the p-value is NaN (was `n/a (needs 3+ points)`).
- `RegressionQValue.QValue`: NaN/out-of-range family entries are excluded from the ranking and from m (matches
  statsmodels `fdr_bh` on the valid subset) instead of making the result NaN. It returns NaN when this regression's
  own p-value is NaN (it threw for n < 3). An empty family means m = 1, so q = p (it threw).
- The +∞ p-value for infinite data came from b49b96d, which was never in a published package. It is
  now `NaN`, as shown in the table above.

### Changed: Variance uses the sample divisor n − 1 (PR #8)
`VarianceX`/`VarianceY` now return the sample variance (Sxx/(n − 1), numpy `var(ddof=1)`), the same divisor
`StdDevX`/`StdDevY` already used, so `StdDev² == Variance`. Values grow by n/(n − 1). Examples: README 5-point
2.0 → 2.5; Anscombe I x 10 → 11, y 3.752 → 4.127. Nothing else in the library read `VarianceX`/`VarianceY` (slope SE
uses Sxx directly), so slope, p-values, confidence intervals, margin of error, correlation and q-values are
unchanged for valid data.
- `VarianceX`/`VarianceY` with N < 2 return NaN. N = 0 used to throw `DivideByZeroException`; N = 1 used to give 0.
- `Regression.ToString()` (and so `RegressionPvalue.ToString()`) no longer throws on an empty instance; MinMax shows `n/a`.
- When every x (or y) is equal, Variance and StdDev are exactly 0. Rounding used to leave noise, e.g. StdDevX 1.3e−9 for
  x = 0.1 repeated, which also gave `MarginOfError` 1.6e−9 instead of 0.

### Changed: numerically stable streaming accumulation (PR #9)
Sxx, Syy and the co-moment Cxy are now accumulated with Welford's streaming update, relative to the first point
added ("shifted data"). `Dec` applies the exact reverse update; `Merge` uses the Chan–Golub–LeVeque pairwise combine.
Slope, intercept, RSS (now computed from centred residuals), correlation, variances, slope SE, p-values and CIs
no longer cancel catastrophically when the data are far from zero. Public API unchanged.
- Before, x = 1e9 + small gave `VarianceX` = 0 and `Slope`/`PValue` = NaN; y = 1e9 + small gave `VarianceY` = 0 and a
  p-value off by ~1e−6 relative. x = 1e6 + small gave p off by ~1e−9. Now the results match exact arithmetic to ~1e−14.
- Ordinary data change only in the last digits (≈1e−15 relative), usually toward the exact value
  (Anscombe I slope 0.5000909090909079 → 0.5000909090909091, exact 0.50009090909…).
- `Sx`, `Sy`, `Sx2`, `Sy2`, `Sxy` still hold the raw sums (accumulated alongside). Setting one directly switches that
  instance to the old raw-sum formulas. NaN/±∞ data also use the raw-sum formulas, so NaN propagation is unchanged.
- Cost: `Add` ≈ 3.8 → 6.4 ns per point (10M points, .NET 10, Release).

### Added
- `RegressionPvalue.ToString()` appends ` PValue: <value>`, or ` PValue: n/a` when the p-value is NaN. (PRs #4, #7)
- Reference-value tests against SciPy/numpy/statsmodels (README dataset, Anscombe's quartet I), edge-case
  tests, and a StdDev/Variance divisor comparison. (PRs #2–#4)
- `RegressionQValue.BenjaminiHochberg(IReadOnlyList<double>)`: q-values for a whole family in one O(m log m)
  pass. NaN p-values give NaN q-values. Calling `QValue` once per regression is O(m² log m) in total. (PR #7)
- Numerical-stability tests: shifted-data invariance, catastrophic cancellation, Dec/Merge round trips. (PR #9)
- 56 → 146 tests in total (PRs #2–#9).

### Packaging
- License expression corrected to `AGPL-3.0-or-later` to match `LICENSE` (it said `LGPL-3.0-or-later`).
- Targets `net8.0` and `net10.0` (was `net8.0`).
- XML documentation is now included in the package.
- `dotnet pack` works with multi-targeting (removed `GeneratePackageOnBuild`, NU5026).
- `global.json`: .NET 10 SDK and the Microsoft.Testing.Platform test runner (xunit v3), so `dotnet test`
  works on the .NET 10 SDK.
- Test project runs on Microsoft.Testing.Platform only: removed `xunit.abstractions` (tests use xunit v3's
  `Xunit.ITestOutputHelper`), and the VSTest-only `xunit.runner.visualstudio`, `Microsoft.NET.Test.Sdk`
  and `coverlet.collector`. Coverage now comes from `Microsoft.Testing.Extensions.CodeCoverage`
  (`dotnet test --coverage`). Test Explorer needs Visual Studio 2022 17.14+ (or another MTP-aware IDE).

### Documentation
- Rewrote the root and package READMEs to match the current API, with installation, compiling usage
  examples, an API overview, lineage, license and contact. (PR #1)
- Added this changelog. (PR #1)
- Scaffolding review: each item and decision recorded in [docs/SCAFFOLDING.md](docs/SCAFFOLDING.md);
  `Regresion.cs` renamed to `Regression.cs`; commented-out code removed. (PR #4)

## [1.1.3] - 2025-08-20
Never published to NuGet; these changes first ship in 1.2.0, which follows 1.1.2 on nuget.org.
- Cache the p-value after the first calculation so repeated reads of `PValue` are cheap.
- Removed an obsolete `RegressionPvalue` constructor.

## [1.1.2] - 2025-08-07
- Fixed the parameterless `RegressionPvalue()` constructor so empty instances are reliable.

## [1.1.1] - 2025-08-07
- `DataPoints` is now `IEnumerable<(double x, double y)>` instead of `List<>`. Code that indexed with
  `[i]` needs `.ElementAt(i)`.

## [1.1.0] - 2025-08-01
- Breaking: statistics that were methods are now properties (for example `Slope` instead of `Slope()`).
- Experimental: optional string id per point (`IdPoints`) via `RegressionPvalue(List<(string id, double x, double y)>)`.

## [1.0.7] - 2025-07-22
- Breaking: renamed legacy `Qx`, `Qy`, `Qx2`, `Qy2` to `StdDevX`, `StdDevY`, `VarianceX`, `VarianceY`.

## [1.0.6] - 2025-07-21
- Added `MarginOfError` (± value for the mean of x or y).
- Split confidence-interval code into partial classes.

## [1.0.5] - 2025-07-21
- Added `ConfidenceInterval` and `ConfidenceIntervalPlus` (slope, standard error, p-value).
- Fixed the p-value code computing the variance of x outside the checks built into `Regression`.

## [1.0.4] - 2025-06-08
- Made `DataPoints` publicly readable so the regression object can carry its data.

## [1.0.3] - 2025-06-03
## [1.0.1] - 2025-06-02
## [1.0.0] - 2025-06-02
- First NuGet releases.

[Unreleased]: https://github.com/NinerXrayBravoTwoTwo/linear-regression-pvalues/compare/v2.4.1...HEAD
[2.4.1]: https://github.com/NinerXrayBravoTwoTwo/linear-regression-pvalues/compare/v2.4.0...v2.4.1
[2.4.0]: https://github.com/NinerXrayBravoTwoTwo/linear-regression-pvalues/compare/v2.3.0...v2.4.0
[2.3.0]: https://github.com/NinerXrayBravoTwoTwo/linear-regression-pvalues/compare/v2.2.0...v2.3.0
[2.2.0]: https://github.com/NinerXrayBravoTwoTwo/linear-regression-pvalues/compare/v2.1.0...v2.2.0
[2.1.0]: https://github.com/NinerXrayBravoTwoTwo/linear-regression-pvalues/compare/v2.0.0...v2.1.0
[2.0.0]: https://github.com/NinerXrayBravoTwoTwo/linear-regression-pvalues/compare/v1.8.0...v2.0.0
[1.8.0]: https://github.com/NinerXrayBravoTwoTwo/linear-regression-pvalues/compare/v1.7.0...v1.8.0
[1.7.0]: https://github.com/NinerXrayBravoTwoTwo/linear-regression-pvalues/compare/v1.6.0...v1.7.0
[1.6.0]: https://github.com/NinerXrayBravoTwoTwo/linear-regression-pvalues/compare/v1.5.0...v1.6.0
[1.5.0]: https://github.com/NinerXrayBravoTwoTwo/linear-regression-pvalues/compare/v1.4.0...v1.5.0
[1.4.0]: https://github.com/NinerXrayBravoTwoTwo/linear-regression-pvalues/compare/v1.3.0...v1.4.0

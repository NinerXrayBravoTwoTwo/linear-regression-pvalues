# LinearRegression.Pvalues

A small, dependency-light C# library for bivariate (x, y) linear regression. It computes slope,
y-intercept, correlation, R², means, standard deviations and variances from running sums, and adds a
two-tailed p-value for the slope, slope and intercept confidence intervals, a mean-response band and prediction interval at a given x, and a margin of error for the means.
It is aimed at developers, analysts and statisticians who want these numbers without a large
statistics package.

Source: <https://github.com/NinerXrayBravoTwoTwo/linear-regression-pvalues>

## Features

- **Streaming by design** — `Regression` keeps only running sums, so points can be added, removed
  (`Dec`) and whole regressions merged without storing the data.
- **Descriptive statistics** — N, sums, min/max, means, standard deviation and variance (n − 1; population (N) versions available).
- **Fit** — slope, y-intercept, Pearson correlation, R².
- **Original-units likelihood** (`LogLikelihood`, `Aic`, `Aicc`, `Bic`) — compare fits with different y transforms on one Gaussian score.
- **Inference** (`RegressionPvalue`) — slope p-value and its base-10 logarithm
  (`Log10PValue` stays finite when the p-value underflows; Student t, n − 2 degrees of freedom), confidence
  interval at any level, standard error, intercept inference, a mean-response band around the fitted
  line (`MeanResponseInterval`) and a prediction interval for a new observation, margin of error for the mean of x or y.
- **Curve fits** — exponential (y = b·e^(mx)), power (y = b·x^m) and logarithmic (y = b + m·ln x), or your own
  transforms, after the TI-59 ST-12 program: enter raw (x, y), get b, m and predictions back in original units.
  A point outside the transform's domain can be dropped (`OutOfDomainPoints.Drop`) instead of poisoning the fit;
  `ExcludedPointCount` is how many were left out. Custom transforms can be matched by `CurveTransform.Name`.
- **Point ids** — optionally tag each (x, y) with a string id that stays aligned with the data.
- **JSON** (`RegressionPvalue`) — `ToJson` / `FromJson` persist the stored points, optional ids and the built-in curve (camelCase, `schemaVersion` 1, NaN as `null`). Reloading rebuilds the sums, so the residuals and the derived statistics match. A sums-only fit has no points to write; the sums are not part of that document.
- **Fit from sums** (`RegressionPvalue.FromSums`, `FromCenteredSums`) — slope, intercept, correlation, R², standard errors, p-values, confidence intervals, mean-response and prediction intervals, residual standard error, RMSE and adjusted R² from summary statistics, with no stored points. Raw sums match a point fit within the precision those sums still hold. Centred moments (Sxx, Syy, Cxy) keep data far from zero accurate.
- **Numerically stable streaming** — Welford updates (with Dec and Merge support) keep results accurate for data
  far from zero, e.g. x = 1e9 + small, where raw sums of squares cancel.
- **Q-values** (`RegressionQValue`) — Benjamini-Hochberg and Benjamini-Yekutieli FDR adjustment, and Holm FWER-adjusted p-values.
- **Slope comparison** (`SlopeComparisons`) — test linearized slopes across two or more fits (any curve,
  including a sums-only fit): pairwise t-tests for every pair, with optional overall variance pooling and
  Holm / Benjamini-Hochberg / Benjamini-Yekutieli adjustment, and an ANCOVA homogeneity-of-slopes F test.
- **Stacked regression** (`StackedRegression`) — fit an independent line or curve at each Z level and evaluate
  all of them on a shared x-grid in original units, then serialize to JSON for a mesh consumer. Optional point ids add
  per-subject displacement vectors and a y-rate SD between consecutive levels. Each level also lists its
  input points with fitted values and residuals, each grid point has a prediction band, and the result
  compares linearized slopes between levels (adjacent-pair t-test and overall homogeneity-of-slopes F test).
- **No exceptions for ordinary bad data** — undefined results come back as `double.NaN`; the few
  exceptions are listed in the API overview.

## Installation

From NuGet:

```bash
dotnet add package LinearRegression.Pvalues
```

Or from source: clone this repository and add a project reference to `LinearRegression/LinearRegression.csproj`.

Requirements: .NET 10 or later (the package targets `net10.0`). Building from source needs the .NET 10 SDK (see `global.json`). The only dependency is [MathNet.Numerics](https://numerics.mathdotnet.com/) 5.0
(for the Student t distribution), which NuGet installs for you.

Build and test:

```bash
dotnet build
dotnet test                      # net10.0, via Microsoft.Testing.Platform (global.json)
dotnet test --coverage --coverage-output-format cobertura   # code coverage, written under TestResults/
```

## Quick start

```csharp
using LinearRegression;

// 1. Running sums only (no points stored): add points one at a time.
var r = new Regression();
r.Add(1, 2);
r.Add(2, 3);
r.Add(3, 5);
r.Add(4, 4);
r.Add(5, 6);

Console.WriteLine($"Slope {r.Slope}, intercept {r.YIntercept}, r {r.Correlation}, R² {r.RSquared}");
Console.WriteLine($"Mean x {r.MeanX}, mean y {r.MeanY}, N {r.N}");

// 2. Keep the points so the slope can be tested: p-value and confidence intervals.
var data = new List<(double x, double y)> { (1, 2), (2, 3), (3, 5), (4, 4), (5, 6) };
var pr = new RegressionPvalue(data);

double p = pr.PValue;                                  // two-tailed p-value for slope != 0 (needs n >= 3)
double log10p = pr.Log10PValue;                        // log10(p); finite when p underflows below ~1e-308
var (lower, upper) = pr.ConfidenceInterval();          // 95% CI for the slope
var plus = pr.ConfidenceIntervalPlus(0.90);            // (Lower, Upper, Slope, StandardError, PValue)
var band = pr.MeanResponseInterval(3.0);               // 95% band for the fitted mean at x
var pred = pr.PredictionInterval(3.0);                 // 95% interval for a new observation at x
var (mean, moe) = pr.MarginOfError(useY: true);        // mean of y ± margin of error (95%)

Console.WriteLine($"p = {p}, 95% CI [{lower}, {upper}], 90% SE {plus.StandardError}, y = {mean} ± {moe}");
Console.WriteLine($"fitted band [{band.Lower}, {band.Upper}], prediction [{pred.Lower}, {pred.Upper}]");

// 3. Optional ids that line up with the points.
var tagged = new RegressionPvalue(new List<(string id, double x, double y)>
{
    ("a", 1, 2), ("b", 2, 3), ("c", 3, 5)
});
Console.WriteLine($"{tagged.IdPoints.ElementAt(0)} -> {tagged.DataPoints.ElementAt(0)}");

// 4. Combine two running regressions.
var left = new Regression(new List<(double x, double y)> { (1, 2), (2, 3) });
var right = new Regression(new List<(double x, double y)> { (3, 5), (4, 4), (5, 6) });
Regression combined = left.Merge(right);
Console.WriteLine(combined);

// 5. Curve fits: pass raw (x, y); the transform (here ln y) is applied for you. Slope, PValue, intervals and
//    DataPoints describe the linearized fit (x, ln y); CurveB, PredictY, PredictX and Curve*Interval are in
//    original units. US census 1890-1970, TI Applied Statistics (1977) p. 5-11.
var census = new List<(double x, double y)>
{
    (1890, 62947714), (1900, 75994575), (1910, 91972266), (1920, 105710620), (1930, 122775046),
    (1940, 131669275), (1950, 150697361), (1960, 179323175), (1970, 203235298)
};
var growth = new RegressionPvalue(census, CurveFit.Exponential);   // y = b·e^(m·x)
double b = growth.CurveB;                         // 0.000171644735...
double rate = growth.CurveM;                      // 0.0141183... per year
double pop2000 = growth.PredictY(2000);           // ≈ 314.5 million (the 2000 census counted ≈ 281 million)
double year300M = growth.PredictX(300e6);         // ≈ 1996.65
var curveBand = growth.CurveMeanResponseInterval(2000);   // (Fit, Lower, Upper) in people

var stream = new Regression(CurveFit.Power);      // streaming works too: Add/Dec take raw values
stream.Add(1, 2.1); stream.Add(2, 3.9); stream.Add(3, 6.2);
stream.Dec(3, 6.2);                               // re-enter the raw pair to remove it, as on the TI-59

var custom = new CurveTransform(x: null, y: v => 1 / v, inverseY: v => 1 / v);   // your own g(y) and its inverse
var recip = new Regression(census, custom);

// 6. Residuals and diagnostics: one record per stored point, in DataPoints order, for a residual-vs-x plot
//    and for flagging outliers (|Studentized| > 2), high leverage (Leverage > 4/n) and influence (Cook's D > 4/n).
foreach (var pt in pr.Residuals())
    Console.WriteLine($"x {pt.X}: fit {pt.Fit:F2}, residual {pt.Residual:F2}, studentized {pt.Studentized:F2}, " +
                      $"leverage {pt.Leverage:F2}, Cook's D {pt.CooksDistance:F3}");
var growthResiduals = growth.CurveResiduals();    // X, Y, Fit, Residual in original units (people);
                                                  // Standardized, Studentized, Leverage, Cook's D are from the ln y fit

// 7. Parallel arrays or spans instead of a list of tuples: same results as the list
//    constructors, without building the tuple list first. Lengths must match (ArgumentException otherwise).
double[] xs = { 1, 2, 3, 4, 5 };
double[] ys = { 2, 3, 5, 4, 6 };
var fromSpans = new RegressionPvalue(xs, ys);                        // = new RegressionPvalue(data)
var curveFromSpans = new RegressionPvalue(xs, ys, CurveFit.Power);   // raw values in, transformed points stored
var withIds = new RegressionPvalue(new[] { "a", "b", "c", "d", "e" }, xs, ys);
fromSpans.AddRange(new double[] { 6, 7 }, new double[] { 7, 9 });    // same as Add(x, y) for each pair

// 8. JSON: stored points (linearized, when a curve is in use), ids and the built-in curve.
//    FromJson rebuilds the sums, so the p-value, intervals and residuals match.
string json = growth.ToJson();
RegressionPvalue again = RegressionPvalue.FromJson(json);

// 9. Fit from sums when the points are already gone. These are the same registers as N, Sx, Sy, Sx2, Sy2, Sxy.
//    Pass min and max when you know them: constant x or y is not visible in the sums alone.
//    FromCenteredSums takes the means and Sxx, Syy, Cxy when the raw sums would cancel (x far from zero).
var fromSums = RegressionPvalue.FromSums(
    pr.N, pr.Sx, pr.Sy, pr.Sx2, pr.Sy2, pr.Sxy,
    minX: pr.MinX, maxX: pr.MaxX, minY: pr.MinY, maxY: pr.MaxY);
Console.WriteLine($"sums-only p = {fromSums.PValue}, residual SE {fromSums.ResidualStandardError}");
Console.WriteLine($"residuals stored: {fromSums.Residuals().Count}"); // 0 — there are no points
```

### Q-values and multiple-testing adjustment

When many regressions are screened at once, `RegressionQValue` adjusts a slope's p-value against
the whole family. `QValue` and `BenjaminiHochberg` use the Benjamini-Hochberg FDR procedure
(independence or PRDS). `BenjaminiYekutieli` is the FDR procedure that holds under arbitrary
dependence. `Holm` returns FWER-adjusted p-values (not q-values) and also holds under arbitrary
dependence; it is uniformly more powerful than Bonferroni.

```csharp
var a = new RegressionQValue(new List<(double x, double y)> { (1, 2), (2, 3), (3, 5), (4, 4), (5, 6) });
var b = new RegressionQValue(new List<(double x, double y)> { (1, 5), (2, 1), (3, 4), (4, 2), (5, 3) });

double qA = a.QValue(new List<RegressionPvalue> { a, b });   // or a.QValue(listOfPValues)
```

**Caveats.** Benjamini-Hochberg assumes the tests are independent or positively dependent. When tests
share subjects, as in a dredge, use Benjamini-Yekutieli or Holm instead. Adjust the full family you
tested, not a pre-filtered subset. With a curve fit, the p-values come from the linearized slope.

## API overview

Formulas and a worked example: [docs/MATH.md](https://github.com/NinerXrayBravoTwoTwo/linear-regression-pvalues/blob/main/docs/MATH.md).

Choosing a type or call: [docs/API-MAP.md](https://github.com/NinerXrayBravoTwoTwo/linear-regression-pvalues/blob/main/docs/API-MAP.md) maps every public entry point and says when to use it.

All statistics are read-only **properties** (no parentheses) since version 1.1.0. Operations that take
arguments are methods.

### `Regression` — running sums, no stored points

| Member | Kind | Notes |
|---|---|---|
| `Regression()`, `Regression(x, y)`, `Regression(Regression clone)`, `Regression(IEnumerable<(double x, double y)>)` | constructors | |
| `Add(x, y)` / `Add(x)` | methods | `Add(x)` uses y = sample number (1, 2, 3, ...) |
| `Dec(x, y)` / `Dec(x)` | methods | remove a previously added point (on `RegressionPvalue`, a pair not in `DataPoints` is a no-op); min/max are updated (rescanned on `RegressionPvalue` when the removed value was an extreme; on `Regression`, only reset when the instance becomes empty) |
| `Merge(Regression other)` | method | returns a new combined `Regression` |
| `N`, `Sx`, `Sy`, `Sx2`, `Sy2`, `Sxy` | properties | count and running sums |
| `MinX`, `MaxX`, `MinY`, `MaxY` | properties | |
| `MeanX`, `MeanY` | properties | 0 when N = 0 |
| `StdDevX`, `StdDevY` | properties | sample (n − 1), = √Variance, numpy `std(ddof=1)`; NaN when N < 2 |
| `VarianceX`, `VarianceY` | properties | sample (n − 1), numpy `var(ddof=1)`; exactly 0 when all values are equal; NaN when N < 2 |
| `VarianceXPopulation`, `VarianceYPopulation`, `StdDevXPopulation`, `StdDevYPopulation` | properties | population (N), Excel `VAR.P` / `STDEV.P`, numpy `ddof=0`; 0 for one point; NaN when N < 1 |
| `Slope`, `YIntercept`, `Correlation`, `RSquared` | properties | NaN when undefined (N < 2, no variation in x, ...) |
| `IsNaN` | property | true when any core statistic is NaN |
| `Regression(ReadOnlySpan<double> xs, ReadOnlySpan<double> ys)`, `Regression(xs, ys, CurveFit)`, `Regression(xs, ys, CurveTransform)`, `AddRange(ReadOnlySpan<double> xs, ReadOnlySpan<double> ys)` | constructors, method | same results as the tuple-list constructors (exactly); `ArgumentException` when the lengths differ, and `AddRange` then adds nothing. Arrays convert to spans implicitly |
| `Regression(CurveFit)`, `Regression(CurveTransform)`, `Regression(IEnumerable<(double x, double y)>, CurveFit)`, `Regression(IEnumerable<(double x, double y)>, CurveTransform)` | constructors | curve fit on raw points; `Add`/`Dec` then take raw x, y and apply the transform. `CurveFit.Custom` throws `ArgumentOutOfRangeException` (use a `CurveTransform`) |
| `Curve`, `Transform` | properties | the `CurveFit` (Linear unless chosen) and its `CurveTransform`. With a curve, every other statistic (sums, means, min/max, `Slope`, `YIntercept`, `Correlation`, `RSquared`) describes the **linearized** fit, e.g. on (x, ln y) |
| `CurveB`, `CurveM` | properties | b and m of the curve in original form: `CurveB` = e^`YIntercept` for Exponential and Power, else `YIntercept`; `CurveM` = `Slope` |
| `PredictY(double x)`, `PredictX(double y)` | methods | prediction in original units (TI's x→y′ and y→x′). NaN when the fit is undefined, the value is outside the transform's domain, a custom transform has no inverse, the slope is 0 (`PredictX`) or the result is not finite. Also work with no curve (plain line) |
| `ToString()` | method | one-line summary |

### `RegressionPvalue : Regression` — keeps the points, tests the slope

| Member | Kind | Notes |
|---|---|---|
| `RegressionPvalue()` | constructor | empty instance |
| `RegressionPvalue(List<(double x, double y)>)` | constructor | |
| `RegressionPvalue(List<(string id, double x, double y)>)` | constructor | ids line up with points; need not be unique |
| `RegressionPvalue(ReadOnlySpan<double> xs, ReadOnlySpan<double> ys)`, `RegressionPvalue(ReadOnlySpan<string> ids, xs, ys)`, and the same with a trailing `CurveFit` or `CurveTransform`; `RegressionQValue(xs, ys)`, `RegressionQValue(ids, xs, ys)` | constructors | equal to the list constructors exactly, `DataPoints` included; `ArgumentException` when the lengths differ |
| `DataPoints`, `IdPoints` | properties | `IEnumerable<...>`; use `.ElementAt(i)`. `Add`/`Dec` keep these aligned with the running sums (and with each other when ids are in use). `Add(id, x, y)` / `Dec(id, x, y)` when you want to attach or match an id |
| `DataPointsCount()` | method | |
| `PValue` | property | two-tailed t-test of slope ≠ 0, in [0, 1]; cached after first read; **NaN when invalid**: n < 3, any NaN or ±∞ point, no variation in x, or no variation in y. Never 1 or ∞ as a stand-in, never throws. A perfect fit with non-zero slope gives 0 |
| `Log10PValue` | property | log10 of `PValue`. Equals `Math.Log10(PValue)` when that p-value is representable. When `PValue` underflows to 0 (below about 1e-308) this stays finite. **NaN in the same invalid cases as `PValue`**. A perfect fit with a non-zero slope gives −∞ |
| `ConfidenceInterval(double confidenceLevel = 0.95)` | method | `(Lower, Upper)` for the slope; NaN in the same invalid cases as `PValue` (except constant y, which gives `(0, 0)`) or when the level is outside (0, 1) |
| `ConfidenceIntervalPlus(double confidenceLevel = 0.95)` | method | `(Lower, Upper, Slope, StandardError, PValue)`; all NaN when the slope test is invalid |
| `SlopeStandardError` | property | SE of the slope, √(s²/Sxx) (Excel `LINEST` row 2, col 1); equals `ConfidenceIntervalPlus().StandardError`; linearized slope for curve fits; NaN when n < 3, any NaN or ±∞ point, or no variation in x; 0 for a perfect fit |
| `InterceptStandardError` | property | SE of the y-intercept, √(s²(1/n + x̄²/Sxx)) (Excel `LINEST` row 2, col 2); NaN when n < 3, any NaN or ±∞ point, or no variation in x |
| `InterceptPValue` | property | two-tailed t-test of intercept ≠ 0 (df = n − 2), in [0, 1]; NaN in the same cases; a perfect fit with non-zero intercept gives 0 |
| `InterceptConfidenceInterval(double confidenceLevel = 0.95)` | method | `(Lower, Upper)` for the intercept; NaN in the same cases or when the level is outside (0, 1) |
| `MeanResponseInterval(double x, double confidenceLevel = 0.95)` | method | `(Fit, Lower, Upper)` confidence band for the fitted mean at x (Excel-style trend-line band); NaN in the same cases as the slope test, or when x is non-finite, or when the level is outside (0, 1); collapses to Fit when the residual is zero |
| `PredictionInterval(double x, double confidenceLevel = 0.95)` | method | `(Fit, Lower, Upper)` interval for a single new observation at x (wider than `MeanResponseInterval`); same NaN and collapse rules |
| `PredictionStandardError(double x)` | method | SE of a new observation at x, s·√(1 + 1/n + (x − x̄)²/Sxx), the quantity under the prediction interval; NaN in the same cases; 0 for a perfect fit |
| `RegressionPvalue(CurveFit)`, `RegressionPvalue(CurveTransform)` | constructors | empty curve-fit instance; `Add` updates only the sums, so the tests stay NaN (as for `RegressionPvalue()`) |
| `RegressionPvalue(List<(double x, double y)>, CurveFit)`, `RegressionPvalue(List<(double x, double y)>, CurveTransform)`, and the same with `(string id, double x, double y)` | constructors | raw points in, **transformed** points stored in `DataPoints`, so p-values, SEs and intervals all describe the linearized fit. A point outside the domain (ln of a value ≤ 0, or a custom transform that returns a non-finite value) becomes NaN, so the tests are NaN, unless `outOfDomain` is `OutOfDomainPoints.Drop` |
| `OutOfDomain`, `ExcludedPointCount` | properties | `Include` (default) keeps an out-of-domain point. `Drop` omits it from `N` and `DataPoints` and counts it here. The same optional argument is on the point, span and curve constructors, including `RegressionQValue` |
| `CurveMeanResponseInterval(double x, double confidenceLevel = 0.95)`, `CurvePredictionInterval(double x, double confidenceLevel = 0.95)` | methods | `MeanResponseInterval` / `PredictionInterval` computed at f(x) on the linearized fit, then back-transformed to original units; for Exponential and Power the band is for the median of y and is not symmetric. NaN when the linear interval is NaN, x is outside the domain, or a custom y transform has no inverse |
| `ResidualStandardError` | property | residual standard error √(RSS / (n − 2)), df = n − 2 (Excel `STEYX`); NaN when the slope test is undefined (n < 3, NaN/∞ in the data, all x equal); 0 for a perfect fit |
| `RootMeanSquareError` | property | RMSE √(RSS / n), denominator n, so RMSE = `ResidualStandardError` · √((n − 2) / n); NaN when the line is undefined (n < 2, NaN/∞ in the data, all x equal) |
| `AdjustedRSquared` | property | adjusted R² for one predictor, 1 − (1 − R²)(n − 1)/(n − 2); NaN in the same cases as `ResidualStandardError`, or when `RSquared` is NaN |
| `Residuals()`, `CurveResiduals()` | methods | `IReadOnlyList<ResidualPoint>`, one per stored point in `DataPoints` order: `X`, `Y`, `Fit`, `Residual`, `Standardized` (residual / s), `Studentized` (residual / (s·√(1 − h))), `Leverage` (h) and `CooksDistance`. Matches statsmodels `resid` and `get_influence()`. NaN fields when the fit is undefined (fewer than 3 points, NaN/∞ in the data, all x equal); a perfect fit gives residual 0 with NaN scaled fields. `Residuals()` of a curve fit is in the linearized units; `CurveResiduals()` gives `X`, `Y`, `Fit`, `Residual` in original units, with the other fields from the linearized fit |
| `MarginOfError(bool useY = false, double confidenceLevel = 0.95)` | method | `(Mean, MarginOfError)` for mean of x or y; NaN when n < 2, any NaN or ±∞ point, or level outside (0, 1) |
| `FromSums(n, sumX, sumY, sumXX, sumYY, sumXY, curve = Linear, minX, maxX, minY, maxY)`, `FromSums(..., CurveTransform)`, `FromCenteredSums(n, meanX, meanY, sumSquaresX, sumSquaresY, sumProducts, ...)` | static methods | fit from summary statistics, no stored points. Inference uses `n`; RSS is Syy − Cxy²/Sxx. See [Fit from sums](#fit-from-sums) |
| `ToJson()` / `FromJson(string json)` | methods | camelCase, stable property order, `schemaVersion` 1. Writes the stored points (linearized for a curve), optional ids and the built-in curve; NaN and ±∞ are `null`. `FromJson` rebuilds the sums from those points. A sums-only fit writes empty `points` and does not round-trip. See [RegressionPvalue JSON](#regressionpvalue-json) |
| `ToString()` | method | `Regression` summary plus ` PValue: …` (`n/a` when the p-value is NaN) |

#### RegressionPvalue JSON

`ToJson()` writes indented camelCase JSON with `schemaVersion`, `curve`, `points` and `ids`, in that order. `schemaVersion` is `1` (`RegressionPvalue.CurrentSchemaVersion`). `points` are the stored `DataPoints`. For a curve fit those coordinates are already linearized — `(x, ln y)` for exponential, `(ln x, ln y)` for power, `(ln x, y)` for logarithmic — and `FromJson` does not transform them again. `ids` is `null` when the instance has no ids, or one string per point when `IdPoints` is in use (empty strings included). Derived statistics are not written. `FromJson` adds the points in order and rebuilds the sums, so the slope, intercept, R², p-values, standard errors, fit statistics and residuals match. A direct edit of the raw sums (`Sx` and the rest) is not in the document and is not restored. A sums-only fit (`FromSums` / `FromCenteredSums`) has no points, so `ToJson` writes an empty `points` array and `FromJson` does not restore n or the sums. `schemaVersion` stays 1; the sums are not added to the document. Keep the sums yourself, or build a point-based instance when the points have to round-trip. NaN and ±∞ are JSON `null` and read back as NaN, so a round trip cannot tell infinity from NaN.

Missing keys are accepted. A missing `curve` means linear. A missing or JSON-null `points` means no points. A missing or JSON-null `ids` means no ids. A missing `schemaVersion` is accepted and is not stored; `ToJson` always writes `1`, and `FromJson` does not require `schemaVersion` to equal `1`. A missing `x` or `y` on a point is `0`, the same System.Text.Json default as a missing value-type field on a stacked result. JSON `null` for `x` or `y` is NaN. A null entry in `ids` is stored as `""`. Unknown properties are ignored. When `ids` is present, including an empty array, its length must equal `points`.

Invalid JSON throws `JsonException`: malformed text, a JSON `null` document, a wrong type, an unknown curve name, `curve` of `custom` (or the integer 4), and an `ids` length that differs from `points`. `FromJson(null)` throws `ArgumentNullException`. `ToJson()` throws `InvalidOperationException` when `Curve` is `CurveFit.Custom`, because a custom transform is a pair of functions and has no JSON form. Built-in curve names are `linear`, `exponential`, `power` and `logarithmic` (any casing). The enum's integer value is also accepted.

#### Fit from sums

`FromSums` loads `n`, Σx, Σy, Σx², Σy² and Σxy (the properties `N`, `Sx`, `Sy`, `Sx2`, `Sy2`, `Sxy`) and returns a `RegressionPvalue` with no stored points. Slope, intercept, correlation, R², slope and intercept standard errors, `PValue`, `Log10PValue`, the confidence intervals, `MeanResponseInterval`, `PredictionInterval`, `PredictionStandardError`, `ResidualStandardError`, `RootMeanSquareError` and `AdjustedRSquared` use that `n` and RSS = Syy − Cxy²/Sxx. They match a point fit of the same sums within the precision the sums still hold. `FromCenteredSums` takes the means and the centred moments Sxx, Syy and Cxy instead of the raw sums. Use it when x or y sit far from zero: raw Σx² − (Σx)²/n cancels, and the centred moments do not. `sumSquaresX` is Σ(x − mean)², not Σx².

With a curve, pass sums of the already linearized coordinates (the values `DataPoints` would hold). The curve is not applied to the sums. A `CurveTransform` overload covers a custom transform the same way.

`n` is a finite double ≥ 0, the same type as `N`, and it does not have to be an integer. Degrees of freedom are n − 2. Fewer than 3 observations makes the slope tests NaN, same as a short point list. A negative, NaN or infinite `n` throws `ArgumentOutOfRangeException`. `CurveFit.Custom` on the enum overload throws the same way (pass a `CurveTransform`).

**Min and max.** Constant x is `MinX == MaxX` and constant y is `MinY == MaxY`. The sums do not contain the range. Pass both ends of an axis, or omit both. A finite min greater than the matching finite max throws `ArgumentException`. One end without the other throws too.

- When an axis is omitted and its centred sum of squares is finite and ≤ 0, that axis is constant: min and max are both the mean. Constant x makes the slope NaN and the slope test undefined. Constant y makes `PValue` NaN.
- When an axis is omitted and its centred sum of squares is > 0, or is not finite, min and max are NaN. NaN is not equal to NaN, so the constant shortcut does not run. A tiny positive sum counts as variation, and the slope test is defined when n ≥ 3, the values are finite, and Sxx > 0. Repeated values such as `x = 0.1` can leave a raw Sxx around 1e-18. A point fit sees min == max and reports the slope test undefined. `FromSums` with the range omitted reports it defined. Pass equal min and max to force the undefined result.
- A supplied range is stored as given. min ≠ max does not restore variation the sums have lost: Sxx ≤ 0 still leaves the slope test undefined. Raw sums of data far from zero often round Sxx to 0 or below. `FromCenteredSums` with a positive Sxx is what keeps the test defined.

Non-finite sums, and non-finite supplied endpoints, do not throw. They set the same NaN or infinity flags as a non-finite point, and the tests are NaN. Inconsistent sums are not rejected up front. `Slope` is the usual quotient. A negative RSS larger than about 1e-8 of the terms being subtracted is NaN, so the residual-based statistics are NaN. A smaller negative RSS is rounding and becomes 0.

**What a sums-only fit does not contain.** `DataPoints`, `IdPoints`, `Residuals()` and `CurveResiduals()` are empty. `DataPointsCount()` is 0 while `N` is the supplied count. There is no per-point leverage, studentized residual or Cook's distance. `Add` and `Dec` throw `InvalidOperationException`. `ToJson` writes the usual document with an empty `points` array, and `FromJson` reloads an empty regression.

The reconstructed raw sums on a `FromCenteredSums` fit (`Sx2` and the rest) can drop digits when the mean is large. `MeanX` is `Sx / N` from that reconstruction. The intercept and the intervals use the means you passed.

### `RegressionQValue : RegressionPvalue`

| Member | Kind | Notes |
|---|---|---|
| `RegressionQValue(List<(double x, double y)>)`, `RegressionQValue(List<(string id, double x, double y)>)` | constructors | same as the matching `RegressionPvalue` list constructors |
| `RegressionQValue(ReadOnlySpan<double> xs, ReadOnlySpan<double> ys)`, `RegressionQValue(ids, xs, ys)`, and the same with a trailing `CurveFit` or `CurveTransform` | constructors | equal to the list constructors exactly, including the curve-fit variants; `ArgumentException` when the lengths differ |
| `RegressionQValue(CurveFit)`, `RegressionQValue(CurveTransform)`, `RegressionQValue(List<(double x, double y)>, CurveFit)`, `RegressionQValue(List<(double x, double y)>, CurveTransform)`, and the same with `(string id, double x, double y)` | constructors | same as the `RegressionPvalue` curve constructors; `PValue` and the q-value test the slope of the linearized fit |
| `QValue(IReadOnlyList<double> pValues)` | method | Benjamini-Hochberg q-value of this slope within the family; NaN family entries are excluded from ranking and m; NaN when this `PValue` is NaN |
| `QValue(IReadOnlyList<RegressionPvalue> regressions)` | method | same, from a list of regressions |
| `BenjaminiHochberg(IReadOnlyList<double> pValues)` | static method | BH FDR q-values for a whole family in one O(m log m) pass, same order as the input; NaN in → NaN out, excluded from m. Use this for large batches |
| `Holm(IReadOnlyList<double> pValues)` | static method | Holm FWER-adjusted p-values (not q-values) for a whole family, same order as the input; dominates Bonferroni; valid under arbitrary dependence; NaN in → NaN out, excluded from m |
| `BenjaminiYekutieli(IReadOnlyList<double> pValues)` | static method | BY FDR q-values (BH with the extra factor c(m) = Σ 1/k) under arbitrary dependence; at m ≈ 300,000, c(m) ≈ 13.2; NaN in → NaN out, excluded from m |

### `SlopeComparisons` — linearized slopes, two or more fits

Every fit must use the same curve (`CurveTransform.IsCompatibleWith`: built-ins by `CurveFit`, custom
transforms by a non-empty `Name`, otherwise by reference). The slope under test is `CurveM` (`Slope`)
in transformed space. A group with `N < 3`, a non-finite coordinate, or `Sxx ≤ 0` makes its pairs NaN
and is left out of the F test. Works for point fits and `FromSums` / `FromCenteredSums`.

| Member | Kind | Notes |
|---|---|---|
| `CompareSlopes(a, b, confidenceLevel = 0.95, pooling = Pairwise)` | static method | H₀: m_a = m_b. Difference is m_b − m_a. Returns SE, t, df, two-tailed p, `Log10PValue`, and a CI (NaN when the level is outside (0, 1)) |
| `CompareSlopes(fits, confidenceLevel, pooling, adjustment = None)` | static method | All K(K−1)/2 pairs, in index order (0,1), (0,2), …, plus the homogeneity F test |
| `TestSlopeHomogeneity(fits)` | static method | ANCOVA parallel-slopes F: `CommonSlope`, `FStatistic`, `Df1 = K−1`, `Df2 = N−2K`, upper-tail p, and which groups were used |
| `SlopeVariancePooling.Pairwise` | enum | s_p² = (RSS_i + RSS_j) / (n_i + n_j − 4), df = n_i + n_j − 4. Default. This is what `StackedRegression` uses |
| `SlopeVariancePooling.Overall` | enum | MSE = Σ RSS_k / (N − 2K) over the valid groups, df = N − 2K. Same as pairwise when two groups are valid |
| `PValueAdjustment` | enum | `None`, `Holm`, `BenjaminiHochberg`, `BenjaminiYekutieli`. Invalid p-values stay NaN and are left out of the family. `AdjustedPValue` equals `PValue` when the adjustment is `None` |

### `StackedRegression`

Fits one regression per Z level and evaluates every curve on a shared x-grid in original units so a
consumer can mesh by grid index without re-fitting. Contract: [docs/stacked-regression-contract.md](https://github.com/NinerXrayBravoTwoTwo/linear-regression-pvalues/blob/main/docs/stacked-regression-contract.md).
The default curve is linear. `schemaVersion` stays 1; a JSON document with no `curve` is linear.
Non-finite numbers become JSON `null`. Slope tests use the linearized slope.

| Member | Kind | Notes |
|---|---|---|
| `Fit(levels, confidenceLevel = 0.95, gridCount = 50, axes = null, curve = Linear, outOfDomain = Include)` | static method | one `RegressionPvalue` per level; shared grid over the union of original x-ranges; levels sorted by Z. `curve` is `CurveFit.Custom` only on the `CurveTransform` overload. `ArgumentException` for empty input, duplicate or non-finite Z, or `gridCount < 2`; ordinary bad data is NaN, not an exception |
| `Fit(levels, xGrid, confidenceLevel = 0.95, axes = null, curve = Linear, outOfDomain = Include)` | static method | same, with a caller-supplied shared grid in original x (copied). A grid x outside the curve domain evaluates to NaN |
| `Fit(levels, transform, …)` and `Fit(levels, xGrid, transform, …)` | static methods | the same fits with a built-in or custom `CurveTransform` |
| `StackedLevelInput.WithIds(z, label, identifiedPoints)` | static method | level with `(id, x, y)` points so a subject can be paired across consecutive Z; duplicate non-empty ids in a level throw |
| `StackedRegressionResult.Displacements` / `UnpairedCounts` | properties | per-point component deltas and y-rate SD between consecutive identified levels; empty when levels were constructed without ids |
| `StackedLevelFit.Points` | property | this level's input points in input order: `Id` (null when not given), `X`, `Y`, `YHat`, `Residual`; ŷ and residual NaN when the fit is invalid |
| `StackedLevelFit.ResidualStandardError` / `RootMeanSquareError` / `AdjustedRSquared` | properties | this level's residual standard error √(RSS/(n − 2)), RMSE √(RSS/n) and adjusted R²; JSON `residualStandardError`, `rootMeanSquareError`, `adjustedRSquared`, NaN as `null` |
| `StackedLevelFit.ExcludedPointCount` | property | points dropped for being outside the curve domain. JSON `excludedPointCount`. A missing field reads as 0 |
| `StackedLinePoint.PredictionLower` / `PredictionUpper` | properties | prediction interval for a new observation at that grid x, next to the mean-response band |
| `StackedRegressionResult.SlopeComparisons` | property | pooled two-sample t-test of equal slopes for each adjacent pair of levels: difference (later − earlier), SE, t, df = n₁ + n₂ − 4, p |
| `StackedRegressionResult.SlopeHomogeneity` | property | ANCOVA parallel-slopes F test across all valid levels: F, df1, df2, p; NaN with fewer than 2 valid levels |
| `StackedAxes` and `axes` on both `Fit` overloads | record, optional parameter | optional label and unit for x, y and z; metadata only, no bounds |
| `StackedRegressionResult.ToJson()` / `FromJson(json)` | methods | camelCase, stable property order, `schemaVersion` 1; NaN and ±∞ are written as `null` and read back as NaN |

## Release notes
- **Version 2.4.1:  December 30, 2026** (bug fixes, no public API changes):
- `FitLikelihood.ProfileLogOffset` ranks and selects linear and plain-log limits only on the same retained original points as the profiled fits. A signed y-offset profile with `OutOfDomainPoints.Drop`, a held x offset, and negative x used to let the unsigned plain-log candidate drop those rows and win on a different sample. Some profile limit candidates now report NaN instead of a value from a different point set.
- **Version 2.4.0:  December 30, 2026** (new API, no breaking changes):
- Original-units Gaussian log-likelihood on `RegressionPvalue`: `LogLikelihood`, `Aic()`, `Aicc()` and `Bic()` (k = 3, plus `extraParameters` for offsets tuned on the same data). σ² = RSS/n. `CurveTransform.DerivY` supplies T′(y). `FitLikelihood.DeltaAic` / `DeltaAicc` / `DeltaBic` compare two fits on the same original sample. `FitLikelihood.ProfileLogOffset` reports ℓ over log offsets and does not install a transform. Limit candidates in that report use the same retained original points as the profiled fits. Stacked fits expose the same scores in memory; stacked JSON is unchanged (`schemaVersion` stays 1).
- **Version 2.3.0:  December 30, 2026** (new API, no breaking changes):
- Per-axis log-offset overloads `SignedLogXY(ax, ay)` and `UnsignedLogXY(ax, ay)`. Each axis uses the existing 2.2.0 signed or unsigned map with its own offset. Equal offsets keep the one-argument `Name`; unequal offsets use `signed-log-xy(ax=0.5,ay=10)` / `unsigned-log-xy(ax=0,ay=10)`. Invalid offsets throw `ArgumentOutOfRangeException` naming `ax` or `ay`. `IsCompatibleWith`, `CurveB` and `ToJson` are unchanged.
- `[Serializable]` removed from `CurveTransform`, `DoubleDouble`, `Regression` and `RegressionPvalue`. That attribute only applied to legacy binary serialization (`BinaryFormatter`, removed in .NET 9). JSON `ToJson`/`FromJson` is unchanged, so this is not a breaking change for net10.0 consumers.
- **Version 2.2.0:  December 28, 2026** (new API, no breaking changes):
- Named log-offset `CurveTransform` factories: `SignedLogX`, `SignedLogY`, `SignedLogXY` (`a > 0`, every finite value including 0 and negatives) and `UnsignedLogX`, `UnsignedLogY`, `UnsignedLogXY` (`a ≥ 0`, `w ≥ 0`). Each is a named `CurveFit.Custom` transform; `Name` carries the mode, axis and canonical offset, so `IsCompatibleWith`, `SlopeComparisons` and `StackedRegression` require the same transform. Invalid `a` throws `ArgumentOutOfRangeException`. `CurveB` stays the linearized intercept. Documented in `docs/MATH.md`, the README API table and `docs/API-MAP.md`.
- NuGet package icon (`icon.png`).
- **Version 2.1.0:  December 17, 2026** (new API, no breaking changes):
- New `SlopeComparisons`: compare linearized slopes across two or more fits that share a curve, including sums-only fits. Pairwise or overall variance pooling, `Log10PValue`, a confidence interval, and optional Holm, Benjamini-Hochberg or Benjamini-Yekutieli adjustment, plus an ANCOVA homogeneity-of-slopes F test.
- `OutOfDomainPoints.Drop` omits a point whose transformed x or y is not finite, instead of counting it and poisoning the fit. `ExcludedPointCount` is how many were omitted. `Include` stays the default.
- Named `CurveTransform` matching: built-in curves match by kind, and custom curves match by a shared non-empty name.
- `StackedRegression` fits a curve at each Z level. The shared grid, fitted curve and bands are in original units. JSON gains optional `curve`, `curveName` and per-level `excludedPointCount`. `schemaVersion` stays 1; a document without those fields is linear with no points excluded.
- **Version 2.0.0:  December 16, 2026** (major version: drops `net8.0`):
- The package targets `net10.0` only. Microsoft ended support for .NET 8 and .NET 9 on November 10, 2026. A project that targets .NET 8 can no longer use this package; stay on 1.8.0 for `net8.0`.
- New `RegressionPvalue.FromSums` and `FromCenteredSums`: a fit from summary statistics with no stored points. Raw sums, or centred moments when x or y are far from zero. JSON `schemaVersion` stays 1; a sums-only fit does not round-trip through `ToJson`.
- New `RegressionPvalue.ToJson` / `FromJson`: camelCase JSON of the stored points, optional ids and the built-in curve (`schemaVersion` 1, NaN as `null`). Reloading rebuilds the sums.
- New `RegressionPvalue.Log10PValue`: base-10 logarithm of the slope p-value. Stays finite when `PValue` underflows to 0; negative infinity for a perfect fit with a non-zero slope.
- **Version 1.8.0:  December 12, 2026** (new API, no breaking changes):
- New fit statistics on `RegressionPvalue`: `ResidualStandardError` = √(RSS / (n − 2)), `RootMeanSquareError` = √(RSS / n) and `AdjustedRSquared` = 1 − (1 − R²)(n − 1)/(n − 2). Each stacked level reports the same three values (`StackedLevelFit`), written by `ToJson` as `residualStandardError`, `rootMeanSquareError` and `adjustedRSquared`. Additive; `schemaVersion` stays 1.
- **Version 1.7.0:  December 7, 2026** (new API, no breaking changes):
- New `StackedRegression`: independent linear fits at several Z levels, evaluated on a shared x-grid and serialized to JSON for a mesh consumer. With point ids, paired displacement vectors and a y-rate SD between consecutive levels. Stacked extras: each level's raw points with fitted values and residuals, a prediction band on each grid point, slope comparisons (pooled adjacent-pair t-test and overall homogeneity-of-slopes F test), and optional axis labels and units. New `PredictionStandardError(x)` on `RegressionPvalue`. New `docs/API-MAP.md` maps the public API; cleanup of internal helpers, file names and docs.
- **Version 1.6.0:  December 4, 2026** (new API, no breaking changes):
- New `SlopeStandardError` on `RegressionPvalue`. New `Holm` and `BenjaminiYekutieli` batch adjustments on `RegressionQValue`; that class is now a stable public API. Span overloads and curve-fit constructors on `RegressionQValue`. `Add`/`Dec` keep `DataPoints` in step with the running sums.
- **Version 1.5.0:  November 28, 2026** (new API, no breaking changes):
- New residuals and regression diagnostics: `Residuals()` returns one `ResidualPoint` per stored point, in `DataPoints` order, with `X`, `Y`, `Fit`, `Residual`, `Standardized`, `Studentized`, `Leverage` and `CooksDistance`. For a residual-versus-x plot and for flagging outliers and influential points. `CurveResiduals()` is the curve-fit version: `X`, `Y`, `Fit` and `Residual` in original units, with the scaled fields from the linearized fit.
- **Version 1.4.0:  November 27, 2026** (new API, no breaking changes):
- New mean-response and prediction intervals: `MeanResponseInterval(x, level)` and `PredictionInterval(x, level)` return `(Fit, Lower, Upper)`. The mean-response interval is the band around the fitted line; the prediction interval is the wider interval for a single new observation.
- New curve fits after the TI-59 *Applied Statistics* ST-12 program: exponential, power and logarithmic (or your own transforms). Enter raw (x, y); `CurveB`, `CurveM`, `PredictY` and `PredictX` are in original units. On `RegressionPvalue`, `CurveMeanResponseInterval` and `CurvePredictionInterval` give back-transformed bounds. Existing statistics describe the linearized fit.
- **Version 1.3.0:  November 22, 2026** (new API, no breaking changes):
- New intercept inference: `InterceptStandardError`, `InterceptPValue` and `InterceptConfidenceInterval` (df = n − 2; matches Excel `LINEST`).
- New opt-in population (N) variance and standard deviation: `VarianceXPopulation`, `VarianceYPopulation`, `StdDevXPopulation`, `StdDevYPopulation` (Excel `VAR.P` / `STDEV.P`). The defaults stay n − 1.
- Fixed: tiny p-values no longer round to 0 (p is now 2·CDF(−|t|)); `Dec` after removing a far-away point now restores the statistics.
- XML docs for every public member, shown by IntelliSense. Formulas and history in [docs/MATH.md](https://github.com/NinerXrayBravoTwoTwo/linear-regression-pvalues/blob/main/docs/MATH.md).
- **Version 1.2.0:  November 21, 2026** (follows 1.1.2 on NuGet; 1.1.3 was never published, and its changes are included here):
- Corrected results: slope standard error (p-values and confidence intervals were too large/wide by √n), StdDev (n − 1) and MarginOfError. Re-run analyses that used 1.1.x.
- Invalid results are now `double.NaN`, never 1, ∞ or an exception: n < 3, NaN or infinite data, no variation in x or y, or a confidence level outside (0, 1). Filter them with `double.IsNaN`.
- Breaking-ish: `VarianceX`/`VarianceY` are now the sample (n − 1) variance, consistent with `StdDevX`/`StdDevY` (values grow by n/(n − 1)); NaN when N < 2.
- Numerically stable Welford accumulation (with reverse updates for `Dec` and a pairwise combine for `Merge`): results stay accurate for data far from zero, e.g. x = 1e9 + small, where 1.1.x returned variance 0 and slope/p-value NaN.
- New `RegressionQValue.BenjaminiHochberg(pValues)`: Benjamini-Hochberg q-values for a whole family in one pass; NaN p-values get NaN q-values and are excluded from the count.
- Fixed min/max when constructed from a list, `Merge(null)`, `Dec(x)`, a live view of the caller's list, and the Benjamini-Hochberg step-up.
- Breaking: removed `Add(Regression)`; use `Merge`.
- `ToString()` includes the p-value and no longer throws on an empty instance. License expression corrected to AGPL-3.0-or-later. Targets net8.0 and net10.0; XML docs included.
- **Version 1.1.3:  August 20, 2025** (never published to NuGet):
- Buffer the p-value calculation to avoid unnecessary recalculations.
- **Version 1.1.2:  August 08, 2025**:
- Fix the signature of the parameterless constructor so empty `RegressionPvalue` instances are reliable.
- **Version 1.1.1:  August 07, 2025**:
- Generalize the Pvalue constructor to use more generalized `IEnumerable<>` instead of `List<>`
This means some of your code may need to be updated with the .ElementAt(x) to replace [i].
Overall this should be a big win in compatibility and portability.
- **Version 1.1.0:  August 07, 2025**:
- Upgraded all the methods into properties so they are accessed without parens. *:) you are welcome*
- Major change to the interface so I bumped a major version number
- Experiment with feature to allow user to save a key value along with the x, y values.
The math does not require an id, that is its feature.  Later processing might want to identify a point, however.
*"Wouldn't it be nice to have an array of ids that lines up with the (x,y) data points?"*
- **Version 1.0.7:  July 22, 2025**: 
- Big possible change.  Renamed legacy Qx, Qy, Qx2, Qy2 to StdDev and Variance. Q was an old stand-in for sigma.
- **Version 1.0.6:  July 21, 2025**: 
- Added `MarginOfError` method which provides a +/- value for MeanX or MeanY
- Split the Confidence Interval work into partial classes to limit impact of changes.
- **Version 1.0.5:  July 21, 2025**: 
- Updated `PValueStat` (now `RegressionPvalue`) to include:
- Added `ConfidenceInterval` method to compute the confidence interval for the regression slope.
- Added `StandardError` as well for the standard error of the regression slope.
- Fixed a possible bug in PValue regression that calculated the variance of 'x'  (called Qx2 by oldtimers) outside the checks build into the `Regression` class.

Full history: [CHANGELOG.md](https://github.com/NinerXrayBravoTwoTwo/linear-regression-pvalues/blob/main/CHANGELOG.md)

## Lineage

- **1978** — algorithms first written for the TI-58 and TI-59 programmable calculators. The running-sum
  design (Σx, Σy, Σx², Σy², Σxy, n) comes from there: it needs no stored data and allows points to be
  removed again.
  Pairs were keyed in one at a time; that is why `Add` and `Dec` exist (see [docs/MATH.md](https://github.com/NinerXrayBravoTwoTwo/linear-regression-pvalues/blob/main/docs/MATH.md#why-add-and-dec-exist)).
- **1982** — ported to C.
- **1987** — ported to Perl 3.
- **2001 onward** — C# versions, revised in 2001, 2002, 2003, 2008, 2012, 2016, 2018, 2019, 2022 and 2025.
- **2025** — p-values, confidence intervals, margin of error, optional point ids, properties instead of
  methods, published on NuGet as `LinearRegression.Pvalues`.

Some names are traditional rather than modern (for example `Sx2` for Σx²). Older versions used `Qx`/`Qy`
(Q standing in for σ); these became `StdDevX`/`StdDevY` and `VarianceX`/`VarianceY` in 1.0.7.

## License

GNU Affero General Public License v3.0 or later (SPDX `AGPL-3.0-or-later`). See [`LICENSE`](https://github.com/NinerXrayBravoTwoTwo/linear-regression-pvalues/blob/main/LICENSE) for the full text.

## Contact

Jillian England

- Email: jill.england@comcast.net
- X: [@Firefox_XB9R](https://x.com/Firefox_XB9R)
- Facebook: Jillian England Seattle
- Issues and corrections: <https://github.com/NinerXrayBravoTwoTwo/linear-regression-pvalues/issues>

Any omissions or errors in this software or its documentation are unintentional; please report them so they can be corrected.

Copyright © Jillian England, 2001–2025.

# Stacked regression contract

This library fits the lines. A consumer such as PythonMathPlot in the Keto_Cta repo builds the
mesh and renders it. The consumer must not re-fit, and it does not need any regression internals:
it loads the JSON from `StackedRegressionResult.ToJson()`, then connects the same grid index
between consecutive Z levels. When points carry ids, the same file also has one displacement
vector per paired subject between consecutive Z levels, plus a standard deviation of that
point's y-rate, which a renderer can draw as an uncertainty cone.

The fit is a `RegressionPvalue` at each level. The default is a straight line. Pass `curve` or a
`CurveTransform` to fit an exponential, power, logarithmic or custom curve at every level. The shared
grid and the drawn curve are in original $(x, y)$ units; slope, intercept, standard errors, p-values
and the slope tests are the linearized fit. `schemaVersion` stays 1. A document that has no `curve`
is linear.

## Fitting

```csharp
var result = StackedRegression.Fit(
    [
        new StackedLevelInput(1.0, "tiny5", tiny5Points),
        new StackedLevelInput(2.0, "wide", widePoints)
    ],
    confidenceLevel: 0.95,   // default 0.95; same rule as ConfidenceInterval
    gridCount: 50);          // default 50, must be at least 2

// Same fit, with ids so a subject's change from one Z to the next is paired:
var identified = StackedRegression.Fit(
    [
        StackedLevelInput.WithIds(0.0, "t0", t0Points),  // (id, x, y)
        StackedLevelInput.WithIds(1.0, "t1", t1Points)
    ]);

// Optional axis labels and units (metadata only), on either overload:
var labelled = StackedRegression.Fit(levels, axes: new StackedAxes(YLabel: "CAC", YUnit: "Agatston"));

// Optional curve. Points are raw (x, y). The grid and yHat are in original units.
// OutOfDomainPoints.Drop omits a point the transform cannot accept (y <= 0 here) instead of
// poisoning that level. ExcludedPointCount on the level is how many were omitted.
var curved = StackedRegression.Fit(levels, curve: CurveFit.Exponential, outOfDomain: OutOfDomainPoints.Drop);

// A custom transform is the overload that takes a CurveTransform (CurveFit.Custom throws):
var named = new CurveTransform("ln-y", x: null, y: Math.Log, inverseY: Math.Exp);
var custom = StackedRegression.Fit(levels, named);

// Or pass an explicit shared grid (copied, not aliased):
var result = StackedRegression.Fit(levels, xGrid: new[] { 0.0, 2.0, 4.0, 6.0, 8.0 });

string json = result.ToJson();
var copy = StackedRegressionResult.FromJson(json);
```

- Each level is `new StackedLevelInput(Z, Label, Points)` without ids, or
  `StackedLevelInput.WithIds(Z, Label, identifiedPoints)` with `(id, x, y)` observations.
  `Label` may be null. The points sequence must not be null.
- Z values must be finite and distinct. The result lists levels sorted by increasing Z.
- `ArgumentNullException` for a null level list, a null points sequence, or a null explicit grid.
- `ArgumentException` for an empty level list, a duplicate or non-finite Z, a duplicate non-empty
  id within a level, `gridCount < 2`, or an empty explicit grid.
- Ordinary bad data (fewer than 3 points, no variation in x, NaN in the points, a confidence level
  outside (0, 1)) does **not** throw. The affected numeric fields are NaN, as they are on
  `RegressionPvalue`. `CurveFit.Custom` on the enum overload throws `ArgumentOutOfRangeException`;
  pass a `CurveTransform`.
- The default shared grid is `gridCount` evenly spaced x values covering the union of every level's
  finite x-range in **original** x (first point = the global minimum, last = the global maximum).
  For a curve, that range is the raw x of points whose transformed coordinates are both finite, so a
  log or power fit is not gridded in $\ln x$. If no level has a finite x-range, `xGrid` is empty.
- `OutOfDomainPoints.Include` (default) keeps a point the transform cannot accept and that level's
  fit becomes NaN, the same as a NaN in the data. `Drop` omits it. `n` is the count that remains.
  `excludedPointCount` is how many were omitted. Dropped points are not in `points`.
- A confidence level outside (0, 1) is stored on the result and makes the interval fields NaN; the
  fitted line itself is unchanged.

## JSON shape

`ToJson()` writes indented camelCase JSON with a stable property order. The root object is
`schemaVersion`, `confidenceLevel`, `xGrid`, `levels`, `displacements`, `unpairedCounts`,
`slopeComparisons`, `slopeHomogeneity`, `axes`, `curve`, `curveName`.

`schemaVersion` is `1`, first released in 1.7.0. Fields were added during development without a bump: older
fields are unchanged and keep their order. `FromJson` treats missing `displacements`,
`unpairedCounts`, `slopeComparisons` and each level's `points` as empty, a missing
`slopeHomogeneity` as all-NaN, a missing `axes` as all-null, a missing `curve` as linear, a missing
`curveName` as null, and a missing `excludedPointCount` as 0. One caveat: a missing
`predictionLower` / `predictionUpper` on a line point is read as `0`, not NaN, because
System.Text.Json supplies the default for an absent value-type property; the same applies to a
missing `residualStandardError` / `rootMeanSquareError` / `adjustedRSquared` on a level. JSON written by this
version always contains those keys. A published breaking change to this shape would need a new
schema version.

### NaN policy

JSON has no NaN or Infinity. **Non-finite numbers (NaN and ±∞) are written as `null`.** Python
`json.loads` reads those as `None`, which is easy to turn into `numpy.nan`. `FromJson` reads
`null` back as NaN. A round-trip therefore cannot tell Infinity from NaN; both come back as NaN.

### Units and meanings

All fields are ordinary doubles unless noted. Slope, intercept, standard errors, p-values, R² and
confidence intervals are exactly the corresponding `RegressionPvalue` members at the given
confidence level (`PValue` is the slope p-value; `YIntercept` is serialized as `intercept`).
With a curve those members describe the **linearized** fit (for example $m$ in $\ln y = \ln b + m x$).
`n` is `Regression.N` after any out-of-domain points were dropped. `yHat` is ŷ = intercept + slope · x
for a linear fit, and the back-transformed `PredictY(x)` for a curve. `meanLower` / `meanUpper` are the
mean-response interval at that x (`MeanResponseInterval`, or `CurveMeanResponseInterval` for a curve),
not the wider prediction interval. A grid x outside the transform's domain (x ≤ 0 for a power or
logarithmic fit) makes `yHat` and both bands null.
`inRange` is true when that grid x lies inside this level's observed x-range `[xMin, xMax]`;
false means an extrapolation (or an undefined range), and a renderer may fade or clip it.
`predictionLower` / `predictionUpper` are the prediction interval for a single new observation at
that x (`PredictionInterval`, same confidence level). It is wider than the mean-response band.
Each level also has `residualStandardError`, `rootMeanSquareError` and `adjustedRSquared`
(see [Fit statistics per level](#fit-statistics-per-level)).

Every level's `line` has the same length as `xGrid`, and `line[i].x` equals `xGrid[i]`. Mesh by
index: connect `levels[k].line[i]` to `levels[k+1].line[i]` for each i.

### Example

Two levels, a 5-point shared grid over the union x-range [0, 8]. The first level's data only
cover [1, 5], so the grid ends are marked `inRange: false`. This is actual library output.

```json
{
  "schemaVersion": 1,
  "confidenceLevel": 0.95,
  "xGrid": [0, 2, 4, 6, 8],
  "levels": [
    {
      "z": 1,
      "label": "tiny5",
      "n": 5,
      "slope": 0.6,
      "intercept": 2.2,
      "slopeStandardError": 0.282842712474619,
      "interceptStandardError": 0.938083151964686,
      "slopePValue": 0.12402706265755441,
      "interceptPValue": 0.1007434560854198,
      "rSquared": 0.6000000000000001,
      "slopeCI": { "lower": -0.30013174529127506, "upper": 1.500131745291275 },
      "interceptCI": { "lower": -0.7853992610189153, "upper": 5.185399261018915 },
      "xMin": 1,
      "xMax": 5,
      "line": [
        { "x": 0, "yHat": 2.2, "meanLower": -0.7853992610189153, "meanUpper": 5.185399261018915, "inRange": false, "predictionLower": -1.924921858229978, "predictionUpper": 6.324921858229978 },
        { "x": 2, "yHat": 3.4000000000000004, "meanLower": 1.8409260836498638, "meanUpper": 4.959073916350136, "inRange": true, "predictionLower": 0.15452883767941605, "predictionUpper": 6.645471162320584 },
        { "x": 4, "yHat": 4.6, "meanLower": 3.0409260836498637, "meanUpper": 6.159073916350136, "inRange": true, "predictionLower": 1.3545288376794158, "predictionUpper": 7.8454711623205835 },
        { "x": 6, "yHat": 5.8, "meanLower": 2.8146007389810843, "meanUpper": 8.785399261018915, "inRange": false, "predictionLower": 1.6750781417700216, "predictionUpper": 9.924921858229979 },
        { "x": 8, "yHat": 7, "meanLower": 2.3227782509495922, "meanUpper": 11.677221749050407, "inRange": false, "predictionLower": 1.5247123474102908, "predictionUpper": 12.47528765258971 }
      ],
      "points": [
        { "id": null, "x": 1, "y": 2, "yHat": 2.8, "residual": -0.8 },
        { "id": null, "x": 2, "y": 4, "yHat": 3.4, "residual": 0.6 },
        { "id": null, "x": 3, "y": 5, "yHat": 4, "residual": 1 },
        { "id": null, "x": 4, "y": 4, "yHat": 4.6, "residual": -0.6 },
        { "id": null, "x": 5, "y": 5, "yHat": 5.2, "residual": -0.19999999999999996 }
      ],
      "residualStandardError": 0.8944271909999159,
      "rootMeanSquareError": 0.6928203230275509,
      "adjustedRSquared": 0.4666666666666668
    },
    {
      "z": 2,
      "label": "wide",
      "n": 5,
      "slope": 1.05,
      "intercept": 0.7999999999999998,
      "slopeStandardError": 0.12583057392117916,
      "interceptStandardError": 0.6164414002968976,
      "slopePValue": 0.0036078774097786695,
      "interceptPValue": 0.2851386609987039,
      "rSquared": 0.9586956521739133,
      "slopeCI": { "lower": 0.6495509549328142, "upper": 1.4504490450671859 },
      "interceptCI": { "lower": -1.161791656798781, "upper": 2.7617916567987804 },
      "xMin": 0,
      "xMax": 8,
      "line": [
        { "x": 0, "yHat": 0.7999999999999998, "meanLower": -1.161791656798781, "meanUpper": 2.7617916567987804, "inRange": true, "predictionLower": -2.403592360537487, "predictionUpper": 4.003592360537487 },
        { "x": 2, "yHat": 2.9, "meanLower": 1.5128038162023898, "meanUpper": 4.28719618379761, "inRange": true, "predictionLower": 0.012320869599342643, "predictionUpper": 5.787679130400657 },
        { "x": 4, "yHat": 5, "meanLower": 3.8673590588532623, "meanUpper": 6.132640941146738, "inRange": true, "predictionLower": 2.22560763240478, "predictionUpper": 7.77439236759522 },
        { "x": 6, "yHat": 7.1000000000000005, "meanLower": 5.712803816202389, "meanUpper": 8.487196183797609, "inRange": true, "predictionLower": 4.212320869599342, "predictionUpper": 9.987679130400657 },
        { "x": 8, "yHat": 9.2, "meanLower": 7.238208343201219, "meanUpper": 11.16179165679878, "inRange": true, "predictionLower": 5.996407639462513, "predictionUpper": 12.403592360537486 }
      ],
      "points": [
        { "id": null, "x": 0, "y": 1, "yHat": 0.7999999999999998, "residual": 0.20000000000000018 },
        { "id": null, "x": 2, "y": 3, "yHat": 2.9, "residual": 0.10000000000000009 },
        { "id": null, "x": 4, "y": 4, "yHat": 5, "residual": -1 },
        { "id": null, "x": 6, "y": 8, "yHat": 7.1, "residual": 0.8999999999999999 },
        { "id": null, "x": 8, "y": 9, "yHat": 9.2, "residual": -0.20000000000000018 }
      ],
      "residualStandardError": 0.7958224257542215,
      "rootMeanSquareError": 0.6164414002968976,
      "adjustedRSquared": 0.9449275362318844
    }
  ],
  "displacements": [],
  "unpairedCounts": [],
  "slopeComparisons": [
    {
      "fromZ": 1,
      "toZ": 2,
      "slopeDifference": 0.45000000000000007,
      "standardError": 0.2993047499344662,
      "t": 1.5034843252522023,
      "degreesOfFreedom": 6,
      "pValue": 0.18340772065199087
    }
  ],
  "slopeHomogeneity": { "f": 2.2604651162790703, "df1": 1, "df2": 6, "pValue": 0.18340772065199087 },
  "axes": { "xLabel": null, "xUnit": null, "yLabel": null, "yUnit": null, "zLabel": null, "zUnit": null }
}
```

A degenerate level (n < 3, or all x equal) still appears in `levels`. Its slope, p-values, intervals
and (when the slope is undefined) `yHat` values are JSON `null`. It does not throw.

## Displacements (paired observations)

Levels constructed with `WithIds` can pair the same subject across consecutive Z levels. Pairing
runs only when **both** sides of an interval have ids. Un-id'd input is unchanged: `displacements`
and `unpairedCounts` are empty arrays.

Rules:

- Pair by id, case-sensitive (`Ordinal`). A non-empty id must be unique within a level, otherwise
  `Fit` throws `ArgumentException`. Empty or null ids are included in the fit but are not paired;
  they count as unpaired on that side.
- An id present at only one of the two levels is skipped (no vector) and is counted in
  `unpairedCounts` for that interval (`unpairedFrom` on the earlier level, `unpairedTo` on the later).
- Three or more levels produce one interval per consecutive pair (two intervals for three levels).
  There is no extra cross-interval SD; each interval is independent.
- Vectors are sorted by `fromZ`, then `toZ`, then `id`.

Each entry in `displacements` is the observed change of one id from level k to k+1:

- `deltaX`, `deltaY`, `deltaZ` are the component changes (`x1−x0`, `y1−y0`, `toZ−fromZ`).
- `deltaZ` is always positive, because levels are sorted by increasing Z. The sign of change lives
  in `deltaY` (and `deltaX`).
- `rateX` = `deltaX / deltaZ`, `rateY` = `deltaY / deltaZ` (change per unit Z).
- `direction` is `+1` if `deltaY > 0` (progressing), `−1` if `deltaY < 0` (regressing), and `0`
  if `deltaY` is zero or not finite.
- There is **no Euclidean magnitude**. x, y and z need not share units, so a single combined length
  would be meaningless. Use the components and rates.

### Standard deviation of the y-rate

With only two observations, a point cannot supply its own SD. The reported
`rateYStandardDeviation` is error propagation from the two fitted levels' scatter, treating the
two residuals as independent:

$$
\mathrm{SD}(\dot y) = \frac{\sqrt{s_0(x_0)^2 + s_1(x_1)^2}}{\Delta z}
$$

where $s_k(x)$ is the **prediction** standard error of level $k$ at that observed $x$ (the same
quantity that sits under the prediction interval), available as
`RegressionPvalue.PredictionStandardError(x)`:

$$
s_k(x) = s_{(k)}\sqrt{1 + \frac{1}{n_k} + \frac{(x-\bar x_k)^2}{S_{xx,k}}}, \qquad s_{(k)}^2 = \frac{\mathrm{RSS}_k}{n_k-2}.
$$

This is wider than the mean-response standard error (it includes the extra $1$ under the square
root) because it describes a single observation, not the fitted mean. If either level is
degenerate (n < 3, no x variation, and so on) or a coordinate is not finite, the SD is JSON
`null`. A perfect fit (zero residual) contributes $s_k = 0$.

### Displacement example

Subject `a` regresses (y 2 → 1, `direction` −1), `e` progresses (y 5 → 7, `direction` +1),
`d` is unchanged. Δz = 1. Actual library output:

```json
{
  "id": "a",
  "fromZ": 0,
  "toZ": 1,
  "x0": 1,
  "y0": 2,
  "x1": 1,
  "y1": 1,
  "deltaX": 0,
  "deltaY": -1,
  "deltaZ": 1,
  "rateX": 0,
  "rateY": -1,
  "rateYStandardDeviation": 1.514375558880073,
  "direction": -1
}
```

## Raw points per level

Each level has a `points` array, in input order, one entry per input point:

- `id`: the point id when the level was built with `StackedLevelInput.WithIds` and the id is
  non-empty; otherwise `null` (including an empty id).
- `x`, `y`: the observed coordinates.
- `yHat`: the fitted value on this level's line at that x, and `residual` = y − ŷ. Both come from
  `RegressionPvalue.Residuals()` (its `Fit` and `Residual`). When the fit is invalid (fewer than 3
  points, non-finite data, or no variation in x) both are NaN, written as JSON `null`.

## Fit statistics per level

Each level has three more fit-quality numbers, the same as the `RegressionPvalue` properties
`ResidualStandardError`, `RootMeanSquareError` and `AdjustedRSquared`. RSS is the residual sum of
squares, sum (y − ŷ)², and n is the level's number of points.

| JSON field | C# property | Definition | NaN (JSON `null`) when |
|---|---|---|---|
| `residualStandardError` | `ResidualStandardError` | √(RSS / (n − 2)), the residual standard error (standard error of the estimate), df = n − 2 | n ≤ 2, non-finite data, or no variation in x |
| `rootMeanSquareError` | `RootMeanSquareError` | √(RSS / n), RMSE with **denominator n** | n < 2, non-finite data, or no variation in x |
| `adjustedRSquared` | `AdjustedRSquared` | 1 − (1 − R²)(n − 1)/(n − 2), for one predictor | n ≤ 2, non-finite data, no variation in x, or `rSquared` is NaN (for example all y equal) |

The two error measures differ only in the denominator: residual standard error divides by n − 2
(the degrees of freedom left after fitting the intercept and slope) and is the s used by the slope
and intercept standard errors; RMSE divides by n and is a descriptive measure of fit.
RMSE = residualStandardError · √((n − 2) / n), so RMSE is never larger. For 2 points the line passes
through both, so `rootMeanSquareError` is 0 while the other two are `null`.
`residualStandardError` matches Excel `STEYX` and statsmodels `sqrt(mse_resid)`; `adjustedRSquared`
matches statsmodels `rsquared_adj`.

In the JSON each level lists them after `points`, in the order `residualStandardError`,
`rootMeanSquareError`, `adjustedRSquared`. They were added in 1.8.0 without a schema bump:
`schemaVersion` stays 1 and every earlier field is unchanged.

## Prediction band

Each `line` point also has `predictionLower` and `predictionUpper`: the prediction interval for a
single new observation at that grid x, `RegressionPvalue.PredictionInterval(x, confidenceLevel)`:

$$
\hat y \pm t_{1-\alpha/2,\;n-2}\; s\sqrt{1 + \frac{1}{n} + \frac{(x-\bar x)^2}{S_{xx}}}, \qquad s^2 = \frac{\mathrm{RSS}}{n-2}.
$$

`meanLower` / `meanUpper` stay the mean-response band (the same formula without the extra 1 under
the square root). Both use the result's `confidenceLevel`; outside (0, 1) both are `null`.

## Slope comparison

### Adjacent levels: pooled two-sample t-test

`slopeComparisons` has one entry per pair of adjacent levels (levels sorted by increasing Z), so
K levels give K − 1 entries. Each entry tests H₀: the two levels have the same slope, using the two
independent fits.

$$
s_p^2 = \frac{\mathrm{RSS}_1 + \mathrm{RSS}_2}{n_1 + n_2 - 4}, \qquad
\mathrm{SE}(b_2 - b_1) = \sqrt{s_p^2\left(\frac{1}{S_{xx,1}} + \frac{1}{S_{xx,2}}\right)}, \qquad
t = \frac{b_2 - b_1}{\mathrm{SE}(b_2 - b_1)}, \qquad \mathrm{df} = n_1 + n_2 - 4 .
$$

Level 1 is the earlier level (`fromZ`), level 2 the later (`toZ`). `slopeDifference` = b₂ − b₁, so a
positive value means the slope increased with Z (the same later-minus-earlier convention as the
displacement `deltaY`). The p-value is two-tailed, 2·F_t(−|t|; df).

**Why pooled.** The denominator pools the two residual variances, which assumes the levels share
one error variance. That matches df = n₁ + n₂ − 4 and the ANOVA decomposition used by the overall F
test below: with exactly two levels, F = t² and the p-values are equal. The alternative is the
unpooled (Welch) statistic, SE = √(SE₁² + SE₂²) with each level's own slope SE and the
Welch–Satterthwaite df. It does not assume equal variances, but it is not exposed. If the levels'
residual variances differ a lot, the pooled p-value can be off.

Fields: `fromZ`, `toZ`, `slopeDifference`, `standardError`, `t`, `degreesOfFreedom`, `pValue`.
If either level's slope is undefined, all statistics are NaN (`null`). If both fits are perfect
(SE = 0) and the slopes differ, t is ±∞ (JSON `null`) and p = 0; if the slopes are equal, t and p
are NaN (0/0).

### All levels: homogeneity-of-slopes F test

`slopeHomogeneity` is the ANCOVA parallel-slopes test: the full model (a separate intercept and a
separate slope per level) against the reduced model (a separate intercept per level, one common
slope).

$$
b_{\text{common}} = \frac{\sum_k b_k\,S_{xx,k}}{\sum_k S_{xx,k}}, \qquad
\mathrm{RSS}_{\text{common}} - \mathrm{RSS}_{\text{separate}} = \sum_k S_{xx,k}\,(b_k - b_{\text{common}})^2,
$$

$$
F = \frac{(\mathrm{RSS}_{\text{common}} - \mathrm{RSS}_{\text{separate}}) / \mathrm{df}_1}{\mathrm{RSS}_{\text{separate}} / \mathrm{df}_2},
\qquad \mathrm{df}_1 = K - 1, \qquad \mathrm{df}_2 = N - 2K .
$$

K is the number of **valid** levels (slope defined: at least 3 points, all finite, x varies) and N
their total point count. Invalid levels are left out. Fields: `f`, `df1`, `df2`, `pValue` (upper
tail of F). The p-value is computed as the regularized incomplete beta I(d₂/2, d₁/2) at
d₂/(d₂ + d₁·F), which keeps tiny tail probabilities that 1 − CDF would round to 0.
With a curve, $b_k$ is the linearized slope. `StackedRegression` always uses the pairwise pool above.
`SlopeComparisons` is the same arithmetic for a standalone list of fits, including every pair (not
only neighbours) and an optional overall pool $\mathrm{MSE} = \sum \mathrm{RSS}_k / (N - 2K)$.

NaN (`null`) when fewer than 2 valid levels or df₂ ≤ 0. When every valid level is a perfect fit
and the slopes differ, F is +∞ (JSON `null`) and p = 0; when the slopes are also equal, F and p are
NaN.

Reference (scipy `linregress` and an OLS design-matrix comparison): tiny5 (z = 1) slope 0.6,
wide (z = 2) slope 1.05, third = (1, 3), (2, 3.5), (3, 6), (4, 5), (5, 8), (6, 7) (z = 3) slope
0.9286. Pooled pair tiny5 → wide: difference 0.45, SE 0.2993047499344661, t 1.5034843252522028,
df 6, p 0.18340772065199126. Three-level homogeneity: F 0.969708396178988, df 2 and 10,
p 0.41217764532838763.

## Curve fits

`curve` is `linear`, `exponential`, `power`, `logarithmic` or `custom` (any casing on read, or the
enum integer). `curveName` is the transform's `Name`: `Linear`, `Exponential`, `Power`,
`Logarithmic`, the custom name, or `""` when the custom transform was unnamed. A custom transform's
functions are not in the JSON. The evaluated `line` is, so a renderer does not need them.
`FromJson` of `custom` restores `curve`, `curveName` and the numbers; it does not rebuild a
`CurveTransform`.

For a curve, `xMin` / `xMax` / `xGrid` / each line point's `x` are original x. `yHat`,
`meanLower`, `meanUpper`, `predictionLower` and `predictionUpper` are original y
(`CurveMeanResponseInterval` and `CurvePredictionInterval`). `points` uses `CurveResiduals`: `x`,
`y`, `yHat` and `residual` in original units. `slope`, `intercept` and their standard errors,
p-values and confidence intervals stay in the linearized space, which is also where
`slopeComparisons` and `slopeHomogeneity` work. For a linear fit the back-transform is the identity,
and `yHat` is still `intercept + slope · x`.

A displacement is still the change in the observed raw $(x, y)$. `rateYStandardDeviation` uses the
prediction standard error in original y: the linearized prediction SE at $f(x)$, multiplied by
$|\hat y|$ for an exponential or power curve (the derivative of $\exp$), left as-is for a
logarithmic curve, and scaled by a numerical derivative of a custom inverse.

## Axis metadata

Both `Fit` overloads take an optional last parameter `axes` (`StackedAxes`), with `XLabel`,
`XUnit`, `YLabel`, `YUnit`, `ZLabel`, `ZUnit`. It is metadata only and does not change the fit.
There are no axis bounds. When omitted, the result's `axes` object is present with every field
`null`.

```csharp
var result = StackedRegression.Fit(levels, axes: new StackedAxes(
    XLabel: "age", XUnit: "years", YLabel: "CAC", YUnit: "Agatston", ZLabel: "visit"));
```

## What the Python side does

Load the JSON, take `xGrid` and each level's `line` as arrays, and build a mesh by connecting the
same index between consecutive levels (already sorted by `z`). Do not fit anything. Use `inRange`
to fade or clip extrapolated segments. This snippet is illustrative only; it is not added to Keto_Cta.

```python
import json
import numpy as np

with open("stacked.json") as f:
    data = json.load(f)

# JSON null (NaN on the C# side) becomes numpy.nan
def nums(xs):
    return np.array([np.nan if v is None else v for v in xs], dtype=float)

x = nums(data["xGrid"])
zs = nums([level["z"] for level in data["levels"]])
# shape (n_levels, n_grid)
y = np.vstack([nums([p["yHat"] for p in level["line"]]) for level in data["levels"]])
in_range = np.vstack([
    np.array([p["inRange"] for p in level["line"]], dtype=bool)
    for level in data["levels"]
])

# Mesh: for each adjacent pair of Z levels, connect column i to column i.
# The surface is then (x[i], y[k, i], zs[k]) and (x[i], y[k+1, i], zs[k+1]).

# Displacement arrows: from (x0, y0, fromZ) to (x1, y1, toZ).
# An uncertainty cone around the y-rate can use rateYStandardDeviation
# (None in JSON means numpy.nan: skip or hide the cone).
arrows = data["displacements"]
for d in arrows:
    x0, y0, z0 = d["x0"], d["y0"], d["fromZ"]
    x1, y1, z1 = d["x1"], d["y1"], d["toZ"]
    sd = np.nan if d["rateYStandardDeviation"] is None else d["rateYStandardDeviation"]
    # direction: -1 regressing, +1 progressing, 0 unchanged
    # cone width along y scales with sd * (z1 - z0), i.e. the SD of deltaY
```

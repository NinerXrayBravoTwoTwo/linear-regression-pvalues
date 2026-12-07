# Stacked regression contract

This library fits the lines. A consumer such as PythonMathPlot in the Keto_Cta repo builds the
mesh and renders it. The consumer must not re-fit, and it does not need any regression internals:
it loads the JSON from `StackedRegressionResult.ToJson()`, then connects the same grid index
between consecutive Z levels. When points carry ids, the same file also has one displacement
vector per paired subject between consecutive Z levels, plus a standard deviation of that
point's y-rate, which a renderer can draw as an uncertainty cone.

The fit is **ordinary bivariate linear regression** (`RegressionPvalue`) at each level. Curve fits
(exponential, power, logarithmic) are not part of schema version 1.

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
  `RegressionPvalue`.
- The default shared grid is `gridCount` evenly spaced x values covering the union of every level's
  finite x-range (first point = the global minimum, last = the global maximum). If no level has a
  finite x-range, `xGrid` is empty.
- A confidence level outside (0, 1) is stored on the result and makes the interval fields NaN; the
  fitted line itself is unchanged.

## JSON shape

`ToJson()` writes indented camelCase JSON with a stable property order. The root object is
`schemaVersion`, `confidenceLevel`, `xGrid`, `levels`, `displacements`, `unpairedCounts`.

`schemaVersion` stays `1`. This work is still unreleased, and the new arrays are additive: older
fields are unchanged, and `FromJson` treats missing `displacements` / `unpairedCounts` as empty.
A published breaking change to this shape would need a new schema version.

### NaN policy

JSON has no NaN or Infinity. **Non-finite numbers (NaN and ±∞) are written as `null`.** Python
`json.loads` reads those as `None`, which is easy to turn into `numpy.nan`. `FromJson` reads
`null` back as NaN. A round-trip therefore cannot tell Infinity from NaN; both come back as NaN.

### Units and meanings

All fields are ordinary doubles unless noted. Slope, intercept, standard errors, p-values, R² and
confidence intervals are exactly the corresponding `RegressionPvalue` members at the given
confidence level (`PValue` is the slope p-value; `YIntercept` is serialized as `intercept`).
`n` is `Regression.N`. `yHat` is ŷ = intercept + slope · x. `meanLower` / `meanUpper` are the
mean-response interval at that x (`MeanResponseInterval`), not the wider prediction interval.
`inRange` is true when that grid x lies inside this level's observed x-range `[xMin, xMax]`;
false means an extrapolation (or an undefined range), and a renderer may fade or clip it.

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
        { "x": 0, "yHat": 2.2, "meanLower": -0.7853992610189153, "meanUpper": 5.185399261018915, "inRange": false },
        { "x": 2, "yHat": 3.4000000000000004, "meanLower": 1.8409260836498638, "meanUpper": 4.959073916350136, "inRange": true },
        { "x": 4, "yHat": 4.6, "meanLower": 3.0409260836498637, "meanUpper": 6.159073916350136, "inRange": true },
        { "x": 6, "yHat": 5.8, "meanLower": 2.8146007389810843, "meanUpper": 8.785399261018915, "inRange": false },
        { "x": 8, "yHat": 7, "meanLower": 2.3227782509495922, "meanUpper": 11.677221749050407, "inRange": false }
      ]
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
        { "x": 0, "yHat": 0.7999999999999998, "meanLower": -1.161791656798781, "meanUpper": 2.7617916567987804, "inRange": true },
        { "x": 2, "yHat": 2.9, "meanLower": 1.5128038162023898, "meanUpper": 4.28719618379761, "inRange": true },
        { "x": 4, "yHat": 5, "meanLower": 3.8673590588532623, "meanUpper": 6.132640941146738, "inRange": true },
        { "x": 6, "yHat": 7.1000000000000005, "meanLower": 5.712803816202389, "meanUpper": 8.487196183797609, "inRange": true },
        { "x": 8, "yHat": 9.2, "meanLower": 7.238208343201219, "meanUpper": 11.16179165679878, "inRange": true }
      ]
    }
  ],
  "displacements": [],
  "unpairedCounts": []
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

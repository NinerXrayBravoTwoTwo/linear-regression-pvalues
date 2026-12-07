# Stacked regression contract

This library fits the lines. A consumer such as PythonMathPlot in the Keto_Cta repo builds the
mesh and renders it. The consumer must not re-fit, and it does not need any regression internals:
it loads the JSON from `StackedRegressionResult.ToJson()`, then connects the same grid index
between consecutive Z levels.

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

// Or pass an explicit shared grid (copied, not aliased):
var result = StackedRegression.Fit(levels, xGrid: new[] { 0.0, 2.0, 4.0, 6.0, 8.0 });

string json = result.ToJson();
var copy = StackedRegressionResult.FromJson(json);
```

- Each level is `(Z, Label, Points)`. `Label` may be null. `Points` must not be null.
- Z values must be finite and distinct. The result lists levels sorted by increasing Z.
- `ArgumentNullException` for a null level list, a null `Points` sequence, or a null explicit grid.
- `ArgumentException` for an empty level list, a duplicate or non-finite Z, `gridCount < 2`, or an empty explicit grid.
- Ordinary bad data (fewer than 3 points, no variation in x, NaN in the points, a confidence level
  outside (0, 1)) does **not** throw. The affected numeric fields are NaN, as they are on
  `RegressionPvalue`.
- The default shared grid is `gridCount` evenly spaced x values covering the union of every level's
  finite x-range (first point = the global minimum, last = the global maximum). If no level has a
  finite x-range, `xGrid` is empty.
- A confidence level outside (0, 1) is stored on the result and makes the interval fields NaN; the
  fitted line itself is unchanged.

## JSON shape

`ToJson()` writes indented camelCase JSON with a stable property order. `schemaVersion` is `1`.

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
  ]
}
```

A degenerate level (n < 3, or all x equal) still appears in `levels`. Its slope, p-values, intervals
and (when the slope is undefined) `yHat` values are JSON `null`. It does not throw.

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
```

# Log Offset Transform Spec

## The math catch with
$\operatorname{sign}(w)\ln(|w| + a)$

When $a \neq 1$ (like $a = 0.5$), $\operatorname{sign}(w)\ln(|w| + a)$ breaks at zero:

- As $w \to 0^+$, it approaches $+\ln(0.5) \approx -0.693$ (small positive numbers flip negative).
- As $w \to 0^-$, it approaches $-\ln(0.5) \approx +0.693$ (small negative numbers flip positive).

For any $a \neq 1$, it has a jump discontinuity of $2|\ln a|$ at $w = 0$, so it isn't monotonic or invertible across zero.

Subtracting $\ln a$ inside each half fixes it completely:

$$T_a(w) = \operatorname{sign}(w)\,\ln\!\left(1 + \frac{|w|}{a}\right), \qquad a > 0$$

- $T_a(0) = 0$, continuous and smooth (slope $1/a$ from both sides at 0).
- Strictly increasing everywhere on $(-\infty, \infty)$ and preserves sign.
- Exact inverse everywhere: $T_a^{-1}(z) = \operatorname{sign}(z)\,a\left(e^{|z|} - 1\right)$, so predictions, bands, and `StackedRegression` back-transform cleanly into original units.
- At $a = 1$, it is $\operatorname{sign}(w)\ln(1 + |w|)$; at $a = 0.5$, it is $\operatorname{sign}(w)\ln(1 + 2|w|)$.

## Clean spec summary

### 1. External parser syntax (`Keto_Cta`)

```
A vs. B | fit=<model> [+a] [unsigned]
```

Example: `fit=exp +0.5` (signed), `fit=exp +0.5 unsigned` (unsigned).

- `<model>` chooses which axis gets transformed (`exp` = y, `log` = x, `power` = both).
- Optional `+a` supplies a finite `double` parameter.
- Optional `[unsigned]` selects the unsigned offset. Without it, `+a` is the signed offset.

### 2. Transform definitions (`LinearRegression.Pvalues`)

Named `CurveTransform` factories. They are additive: no new `CurveFit` values, and the built-in curves and `StackedRegression` stay as they are. Each factory returns `CurveFit.Custom`, so `Regression.CurveB` stays the linearized intercept rather than `Math.Exp(YIntercept)`. `RegressionPvalue.ToJson` still throws on `CurveFit.Custom`.

| Factory | Axes | Name |
|---|---|---|
| `CurveTransform.SignedLogX(a)` | x only (`log`) | `signed-log-x(a=…)` |
| `CurveTransform.SignedLogY(a)` | y only (`exp`) | `signed-log-y(a=…)` |
| `CurveTransform.SignedLogXY(a)` | x and y (`power`) | `signed-log-xy(a=…)` |
| `CurveTransform.UnsignedLogX(a)` | x only (`log`) | `unsigned-log-x(a=…)` |
| `CurveTransform.UnsignedLogY(a)` | y only (`exp`) | `unsigned-log-y(a=…)` |
| `CurveTransform.UnsignedLogXY(a)` | x and y (`power`) | `unsigned-log-xy(a=…)` |

- **Standard** (current default, no `+a`): $T(w) = \ln(w)$, domain $w > 0$, inverse $e^z$.
- **Signed offset** ($a > 0$ strictly): $T_a(w) = \operatorname{sign}(w)\,\operatorname{LogP1}(|w|/a)$, domain all finite $w$, inverse $\operatorname{sign}(z)\,a\,\operatorname{ExpM1}(|z|)$. `w == 0` and `w == -0.0` return `0.0`. Non-finite `w` returns `double.NaN`. A non-finite inverse result returns `double.NaN`.
- **Unsigned offset** ($a \ge 0$): $T_a(w) = \ln(w + a)$ on domain $w \ge 0$. Inverse $e^z - a$. `+0 unsigned` (`a == 0`) matches standard $\ln(w)$ on $w > 0$ with inverse $e^z$.

`.NET 10` supplies `double.LogP1` and `double.ExpM1`, which keep digits when $|w| \ll a$. A port to an older framework can fall back to `Math.Log(1.0 + |w|/a)` and `Math.Exp(|z|) - 1.0`.

`Name` embeds mode, axis and canonical `a`. Before formatting, `canonicalA = a == 0.0 ? 0.0 : a`, then `canonicalA.ToString(CultureInfo.InvariantCulture)`, so `-0.0` never writes `"-0"` and `0.5` / `0.50` produce the same `Name`. `IsCompatibleWith`, `SlopeComparisons` and `StackedRegression` already require a matching custom `Name`, so they enforce the same mode, axis and offset.

### 3. Domain and error rules

- Signed: reject $a \le 0$ (including $-0.0$) or non-finite $a$ up front with `ArgumentOutOfRangeException`.
- Unsigned: reject $a < 0$ or non-finite $a$ up front with `ArgumentOutOfRangeException`.
- Unsigned forward: return `double.NaN` whenever $w < 0$, $w + a \le 0$ (including $w = 0$ and $a = 0$), or $w$ is non-finite. Never substitute $0$.
- Unsigned inverse: return `double.NaN` when $z$ is non-finite, $e^z$ is non-finite, or $z < \ln(a)$ / $e^z - a < 0$ (extrapolation below $w \ge 0$).
- Those NaN results plug directly into `OutOfDomainPoints.Drop` (omits the point and increments `ExcludedPointCount`) and `OutOfDomainPoints.Include` (poisons the fit).

### 4. Library integration

- Expose as named `CurveTransform` factories with the mode, axis and exact $a$ in `Name` (e.g. `"signed-log-y(a=0.5)"`, `"unsigned-log-x(a=0.5)"`), so `StackedRegression` and `SlopeComparisons` automatically require every member to share the exact same transform and offset without touching `CurveFit` or existing stacked code.

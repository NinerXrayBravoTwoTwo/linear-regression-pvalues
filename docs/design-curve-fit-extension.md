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
A vs. B | fit=<model> [+a]
```

Example: `fit=exp +0.5`

- `<model>` chooses which axis gets transformed (`exp` = y, `log` = x, `power` = both).
- Optional `+a` supplies a finite `double` parameter.

### 2. Transform definitions (`LinearRegression.Pvalues`)

- **Standard** (current default, no `+a`): $T(w) = \ln(w)$, domain $w > 0$, inverse $e^z$.
- **Unsigned offset** ($a \ge 0$): $T_a(w) = \ln(|w| + a)$. Note that $a = 0$ gives $\ln|w|$ (keeps negatives, drops only $w = 0$), which is not the same as the current plain $\ln(w)$ default. Not invertible when data has both signs (only invertible on $w \ge 0$ as $e^z - a$).
- **Signed offset** ($a > 0$ strictly): $T_a(w) = \operatorname{sign}(w)\ln(1 + |w|/a)$, domain all finite $w$, inverse $\operatorname{sign}(z)\,a(e^{|z|} - 1)$.

### 3. Domain and error rules

- Reject $a < 0$ (and $a \le 0$ for the signed form) or non-finite $a$ up front as an invalid argument.
- Whenever the log argument is $\le 0$ (including $w = 0$, $a = 0$), return non-finite (`NaN`), never substitute 0. That plugs directly into `OutOfDomainPoints.Drop` (omits the point and increments `ExcludedPointCount`) and `OutOfDomainPoints.Include` (poisons the fit).

### 4. Library integration

- Expose as named `CurveTransform` factories with the mode and exact $a$ in `Name` (e.g. `"signed-log-y(a=0.5)"`), so `StackedRegression` and `SlopeComparisons` automatically require every member to share the exact same transform and offset without touching `CurveFit` or existing stacked code.

# Math definitions

The formulas behind `Regression` and `RegressionPvalue`: ordinary least squares on one predictor, $y = a + b\,x$.
They match Excel `LINEST(y, x, TRUE, TRUE)`, R `lm`, statsmodels `OLS` and SciPy `linregress`.

A two-predictor partial slope from three bivariate fits, and the added-variable plot: [docs/note-added-variable-plots.md](note-added-variable-plots.md).

## Sums and means

For $n$ points $(x_i, y_i)$:

$$
\bar x = \frac{1}{n}\sum_{i=1}^{n} x_i, \qquad \bar y = \frac{1}{n}\sum_{i=1}^{n} y_i
$$

$$
S_{xx} = \sum_{i=1}^{n} (x_i - \bar x)^2, \qquad
S_{yy} = \sum_{i=1}^{n} (y_i - \bar y)^2, \qquad
S_{xy} = \sum_{i=1}^{n} (x_i - \bar x)(y_i - \bar y)
$$

The library accumulates these centred sums with Welford's streaming update, measured from the first point
(Chan's pairwise combine is used in `Merge`, and the exact reverse update in `Dec`), so they stay accurate when the data
are far from zero. The raw sums `Sx`, `Sx2` and so on are still kept for the public properties.

`RegressionPvalue.FromSums` loads all six raw registers in one call, including `N` (which has no public
setter). The centred moments are then the textbook formulas, so they have only the precision those raw
sums still hold. `FromCenteredSums` loads $\bar x$, $\bar y$, $S_{xx}$, $S_{yy}$ and $S_{xy}$ directly
and keeps them as the streaming moments, which is how a fit far from zero stays accurate after the points
are gone.

**Downdate precision (`Dec`).** Removing a point reverses the Welford update by subtraction. If the removed point
dominated the sums (for example $x = 0$ added to data near $10^6$, where it adds about $10^{12}$ to $S_{xx}$
against a true $S_{xx}$ of about $10^{-3}$), plain doubles keep only about 16 digits of that $10^{12}$, and the
subtraction leaves mostly rounding error (issue #14). The streaming means, $S_{xx}$, $S_{yy}$ and $S_{xy}$ are therefore
held as double-double values (an unevaluated sum of two doubles, about 32 digits) and updated with error-free
TwoSum/FMA products, so an `Add` followed by `Dec` of the same point restores the statistics to full double
precision. The remaining limit: removing a point whose contribution exceeds the remaining $S_{xx}$ by more than
about $10^{16}$ loses digits in proportion. For example, a point at $x = 10^{12}$ against $S_{xx} = 10^{-3}$ keeps about 6 digits.
Add and Dec cost about 3 times as much as with plain doubles (about 70 ns instead of 25 ns per point).

## Descriptive statistics (sample, n − 1)

`VarianceX`, `VarianceY`, `StdDevX` and `StdDevY` use the sample divisor $n - 1$ (Excel `VAR.S` / `STDEV.S`):

$$
s_x^2 = \frac{S_{xx}}{n-1}, \qquad s_x = \sqrt{\frac{S_{xx}}{n-1}}
$$

The data are treated as a sample from a larger population (for example patients in a study), not as the whole
population. When the data are the whole population, use `VarianceXPopulation`, `VarianceYPopulation`,
`StdDevXPopulation` and `StdDevYPopulation` (divisor $n$; Excel `VAR.P` / `STDEV.P`, numpy `ddof=0`). They are 0
for a single point and NaN with no data. The TI-58/59 manual offered the same choice between N and N − 1 weighting
(Texas Instruments, *Personal Programming*, 1977, section V). The regression standard errors, p-values and
confidence intervals have no such option: they always use $\mathrm{df} = n - 2$.

## Fit

$$
b = \frac{S_{xy}}{S_{xx}}, \qquad a = \bar y - b\,\bar x, \qquad
r = \frac{S_{xy}}{\sqrt{S_{xx}\,S_{yy}}}, \qquad R^2 = r^2
$$

Residual sum of squares and residual variance, with $n - 2$ degrees of freedom (two parameters were fitted):

$$
\mathrm{RSS} = \sum_{i=1}^{n} \bigl(y_i - a - b\,x_i\bigr)^2, \qquad
s^2 = \frac{\mathrm{RSS}}{n-2}, \qquad \mathrm{df} = n - 2
$$

$s$ is Excel's `STEYX`, the standard error of the y estimate.

With $b = S_{xy}/S_{xx}$ the residual sum of squares is also

$$
\mathrm{RSS} = S_{yy} - \frac{S_{xy}^2}{S_{xx}}.
$$

A point fit still sums the squared residuals of the stored points, and that total matches this value.
`FromSums` and `FromCenteredSums` use the identity because they have no points: an empty point list would
otherwise sum to 0 and look like a perfect fit. A negative result within about $10^{-8}$ of the size of
the terms is rounding and becomes 0. A larger negative value means the sums disagree (real points cannot
produce it); RSS is then NaN and the residual-based statistics are NaN.

## Slope: standard error, t, p-value, confidence interval

$$
\mathrm{SE}_b = \sqrt{\frac{s^2}{S_{xx}}}, \qquad t_b = \frac{b}{\mathrm{SE}_b}
$$

Two-sided p-value for $H_0: b = 0$, with $F_{\mathrm{df}}$ the Student t CDF:

$$
p_b = 2\,F_{\mathrm{df}}\!\left(-\lvert t_b \rvert\right)
$$

This is mathematically equal to $2\,(1 - F(\lvert t\rvert))$. The library uses the lower-tail form because
$1 - F$ rounds to 0 once $p$ falls below about $10^{-16}$, while $F(-\lvert t\rvert)$ keeps full precision
(for example $p = 1.03\times10^{-20}$ instead of 0). This is Excel's `T.DIST.2T(ABS(t), n-2)`.

`Log10PValue` is $\log_{10}(p_b)$. When `PValue` is a positive double it is that logarithm.
Below about $10^{-308}$, `PValue` underflows to 0 and the logarithm is taken from the same probability
written as a regularized incomplete beta,

$$
p_b = I_x\!\left(\frac{\mathrm{df}}{2},\ \frac{1}{2}\right), \qquad
x = \frac{\mathrm{df}}{\mathrm{df} + t_b^2},
$$

which is the identity MathNet uses for the Student t CDF (MathNet.Numerics 5.0.0 has no log-CDF for
Student t, and no log of the regularized incomplete beta). The power series of $I_x$ is summed in
log space, so the result stays finite. A perfect fit with a non-zero slope is the limit $p_b = 0$,
so `Log10PValue` is $-\infty$. Invalid cases match `PValue` (NaN). A curve fit reports this for the
linearized slope.

Confidence interval at level $1 - \alpha$ (default 0.95), where $t_{1-\alpha/2,\,\mathrm{df}}$ is the t quantile:

$$
b \pm t_{1-\alpha/2,\,n-2}\;\mathrm{SE}_b
$$

Members: `PValue`, `Log10PValue`, `SlopeStandardError` ($\mathrm{SE}_b$, Excel `LINEST` row 2, column 1), `ConfidenceInterval(level)`, `ConfidenceIntervalPlus(level)` (which also returns $\mathrm{SE}_b$).

## Intercept: standard error, t, p-value, confidence interval

$$
\mathrm{SE}_a = \sqrt{s^2\left(\frac{1}{n} + \frac{\bar x^{\,2}}{S_{xx}}\right)}
= \mathrm{SE}_b\,\sqrt{\frac{S_{xx}}{n} + \bar x^{\,2}}
$$

$$
t_a = \frac{a}{\mathrm{SE}_a}, \qquad p_a = 2\,F_{n-2}\!\left(-\lvert t_a \rvert\right), \qquad
a \pm t_{1-\alpha/2,\,n-2}\;\mathrm{SE}_a
$$

Members: `InterceptStandardError`, `InterceptPValue`, `InterceptConfidenceInterval(level)`.
$\mathrm{SE}_a$ is Excel `LINEST` row 2, column 2.

**Extrapolation.** The intercept is the fitted value at $x = 0$. The $\bar x^{\,2}/S_{xx}$ term grows as the data
move away from zero, so $\mathrm{SE}_a$ grows and the intercept test loses power and meaning. For example, with
$\bar x = 10^6$ and $x$ spread over about $\pm 0.03$, $\mathrm{SE}_a \approx 6\times10^5$. The intercept is also
ill-conditioned there: a tiny change in the slope moves it a lot, so expect fewer correct digits. If the value
at a meaningful $x_0$ matters, shift the data ($x - x_0$) before fitting. With $\bar x = 0$, $a = \bar y$ and
$\mathrm{SE}_a = s/\sqrt{n}$.

## Mean-response band and prediction interval

At a chosen $x$, the fitted value is $\hat y = a + b\,x$. Two intervals sit around it, both with $\mathrm{df} = n-2$.

The **mean-response interval** (the band around the fitted line, as on an Excel chart trend line) is the confidence interval for the mean of $y$ at that $x$:

$$
\hat y \pm t_{1-\alpha/2,\,n-2}\; s\sqrt{\frac{1}{n} + \frac{(x-\bar x)^2}{S_{xx}}}
$$

It is narrowest at $x = \bar x$, where the standard error is $s/\sqrt{n}$, and widens as $x$ moves away from the data. At $x = 0$ it is the same as the intercept interval.

The **prediction interval** is the interval for a single new observation at that $x$. It is wider because it also includes the scatter of a new $y$ around the line (the extra $1$ under the square root):

$$
\hat y \pm t_{1-\alpha/2,\,n-2}\; s\sqrt{1 + \frac{1}{n} + \frac{(x-\bar x)^2}{S_{xx}}}
$$

Members: `MeanResponseInterval(x, level)` and `PredictionInterval(x, level)`, each returning `(Fit, Lower, Upper)`.
They match statsmodels `OLS.get_prediction(x).summary_frame` (`mean_ci_*` and `obs_ci_*`).
`PredictionStandardError(x)` is the standard error in the prediction formula,
$s\sqrt{1 + 1/n + (x-\bar x)^2/S_{xx}}$; it does not depend on a confidence level.

In the tiny5 example, at $\bar x = 3$ the fitted value is $4$. The 95% mean-response interval is $[2.727021, 5.272979]$ and the 95% prediction interval is $[0.881852, 7.118148]$. At $x = 0$ the mean-response interval is the intercept interval, $[−0.785399, 5.185399]$.

## Stacked displacements

When the same point is observed at two consecutive $Z$ levels (paired by id), the change in $y$
over the interval is $\Delta y = y_1 - y_0$ and the rate is $\Delta y/\Delta z$, with
$\Delta z = z_1 - z_0 > 0$ because levels are sorted by increasing $Z$. The sign of change is
the sign of $\Delta y$ (progressing if positive, regressing if negative). x, y and z need not
share units, so there is no Euclidean magnitude.

With only two observations a point cannot supply its own standard deviation. The reported SD of
the $y$-rate uses error propagation from the two levels' prediction standard errors, treating the
residuals as independent:

$$
\mathrm{SD}(\dot y) = \frac{\sqrt{s_0(x_0)^2 + s_1(x_1)^2}}{\Delta z}, \qquad
s_k(x) = s_{(k)}\sqrt{1 + \frac{1}{n_k} + \frac{(x-\bar x_k)^2}{S_{xx,k}}}
$$

$s_k(x)$ is `PredictionStandardError(x)` at level $k$. The JSON contract, pairing rules and
examples are in [docs/stacked-regression-contract.md](stacked-regression-contract.md).

## Stacked extras: points, prediction band and slope tests

Each stacked level also lists its input points with the fitted value and residual from
`Residuals()` (see below). Each shared-grid line point carries the prediction interval
$\hat y \pm t_{1-\alpha/2,\,n-2}\, s\sqrt{1 + 1/n + (x-\bar x)^2/S_{xx}}$ next to the
mean-response band.

**Adjacent slopes, pooled t-test.** For two adjacent levels, with the pooled residual variance
$s_p^2 = (\mathrm{RSS}_1 + \mathrm{RSS}_2)/(n_1 + n_2 - 4)$:

$$
t = \frac{b_2 - b_1}{\sqrt{s_p^2\,(1/S_{xx,1} + 1/S_{xx,2})}}, \qquad \mathrm{df} = n_1 + n_2 - 4 .
$$

$b_2$ is the later level (higher Z). Pooling assumes a common error variance; it is the two-level
case of the F test below (F = t²). The unpooled Welch form, $\sqrt{SE_1^2 + SE_2^2}$ with
Welch–Satterthwaite df, is not reported.

**Homogeneity of slopes, F test.** Separate lines (intercept and slope per level) versus a common
slope with separate intercepts, over the K valid levels (N points):

$$
F = \frac{\sum_k S_{xx,k}\,(b_k - b_{\text{common}})^2 / (K - 1)}{\sum_k \mathrm{RSS}_k / (N - 2K)},
\qquad b_{\text{common}} = \frac{\sum_k b_k S_{xx,k}}{\sum_k S_{xx,k}} .
$$

df₁ = K − 1, df₂ = N − 2K. NaN when K < 2 or df₂ ≤ 0. See
[docs/stacked-regression-contract.md](stacked-regression-contract.md).

## Fit statistics: residual standard error, RMSE and adjusted R²

With $\mathrm{RSS} = \sum (y_i - \hat y_i)^2$ and $n$ stored points:

$$
s = \sqrt{\frac{\mathrm{RSS}}{n-2}}, \qquad
\mathrm{RMSE} = \sqrt{\frac{\mathrm{RSS}}{n}}, \qquad
\bar R^2 = 1 - (1 - R^2)\,\frac{n-1}{n-2} .
$$

$s$ is `ResidualStandardError` (residual standard error, or standard error of the estimate). It
divides by the n − 2 degrees of freedom left after fitting the intercept and slope, and it is the
$s$ behind `SlopeStandardError`, `InterceptStandardError` and the intervals. `RootMeanSquareError`
divides by $n$ instead, so $\mathrm{RMSE} = s\sqrt{(n-2)/n}$; it describes the fit and is not
used for inference. Adjusted $R^2$ (`AdjustedRSquared`) is the one-predictor form and can be
negative.

$s$ and adjusted $R^2$ are NaN when the slope test is undefined (n < 3, non-finite data, or no
variation in x); adjusted $R^2$ is also NaN when $R^2$ is NaN (for example all y equal). RMSE needs
only the line, so it is NaN when n < 2, the data are non-finite, or x does not vary; with n = 2 it
is 0. For tiny5, RSS = 2.4 and n = 5 give $s = \sqrt{0.8} = 0.894427$,
$\mathrm{RMSE} = \sqrt{0.48} = 0.692820$ and adjusted $R^2 = 1 - 0.4 \cdot 4/3 = 0.466667$.
Each stacked level reports the same three values.

## Residuals, leverage and Cook's distance

For each point $(x_i, y_i)$ the fitted value is $\hat y_i = \bar y + b\,(x_i - \bar x)$ and the **residual** is
$e_i = y_i - \hat y_i$. The residuals sum to 0, and $\sum e_i^2 = \mathrm{RSS}$, the same sum behind
$s^2 = \mathrm{RSS}/(n-2)$ in the p-values. The residual is computed from centred values
($e_i = (y_i - \bar y) - b\,(x_i - \bar x)$), so it keeps its digits when the data sit far from zero.

The **standardized residual** divides by the overall scale: $e_i / s$. It treats every point alike, but points far
from $\bar x$ pull the line toward themselves, so their residuals are smaller than the noise would suggest.

The **leverage** (hat value) measures how far $x_i$ is from the middle of the data:

$$
h_i = \frac{1}{n} + \frac{(x_i - \bar x)^2}{S_{xx}}, \qquad \tfrac{1}{n} \le h_i \le 1, \qquad \sum h_i = 2 .
$$

The **internally studentized residual** corrects for that: the variance of $e_i$ is $\sigma^2 (1 - h_i)$, so

$$
r_i = \frac{e_i}{s\sqrt{1 - h_i}} .
$$

**Cook's distance** combines size and leverage into how much the fit would move if point $i$ were dropped
(two parameters, so $p = 2$):

$$
D_i = \frac{r_i^2}{2}\cdot\frac{h_i}{1 - h_i} .
$$

Common rules of thumb, not tests: $|r_i| > 2$ is an outlier, $h_i > 4/n$ is high leverage ($2p/n$), and
$D_i > 4/n$ is influential. A plot of $e_i$ against $x_i$ should look like an even band around 0; a bend suggests
curvature and a widening funnel suggests the scatter grows with $x$.

Members: `RegressionPvalue.Residuals()` and `CurveResiduals()`, each returning one `ResidualPoint` per stored point
in `DataPoints` order. They match statsmodels `OLS.resid` and `get_influence()` (`resid_studentized_internal`,
`hat_matrix_diag`, `cooks_distance[0]`).

**Not defined.** With the same conditions as the p-value ($n < 3$, any NaN or infinite value, all $x$ equal) every
field except `X` and `Y` is NaN, and an instance with no points returns an empty list. A perfect fit has $s = 0$:
`Residual` is 0 and the standardized and studentized residuals and Cook's distance are NaN (0/0), while `Fit` and
`Leverage` are still reported. Leverage 1 (one point alone fixes the line, for example when all the other $x$ are
equal) leaves that point's studentized residual and Cook's distance NaN ($0/0$); `Residual` is 0 there.

**Curve fits.** With a curve, `DataPoints` holds the transformed points, so `Residuals()` describes the linearized
fit (for an exponential fit, $\ln y$ against $x$). `CurveResiduals()` returns `X`, `Y`, `Fit` and `Residual` in
original units: $X = f^{-1}(x'_i)$, $Y = g^{-1}(y'_i)$, $\mathrm{Fit} = g^{-1}(\hat y'_i)$ (the same as `PredictY`)
and $\mathrm{Residual} = Y - \mathrm{Fit}$. `Standardized`, `Studentized`, `Leverage` and `CooksDistance` are copied
from the linearized fit: they are unitless, and "outlier" is judged in log space, where the least-squares fit lives.
They are not the standardized residuals of the original-unit `Residual`. For the exponential and power fits the
back-transformed curve is the median curve, so the original-unit residuals do not sum to 0, and they grow with $y$
(the log-space errors are multiplicative). Where an inverse transform is missing, `X` (no $f^{-1}$) or `Y`, `Fit` and
`Residual` (no $g^{-1}$) are NaN and the diagnostics are still reported.

In the tiny5 example ($y$ = 2, 4, 5, 4, 5 at $x = 1 \ldots 5$; $\hat y = 2.2 + 0.6\,x$, $s^2 = 2.4/3 = 0.8$) the
residuals are $-0.8,\ 0.6,\ 1,\ -0.6,\ -0.2$, the leverages are $0.6,\ 0.3,\ 0.2,\ 0.3,\ 0.6$, the studentized
residuals are $-1.4142,\ 0.8018,\ 1.25,\ -0.8018,\ -0.3536$, and Cook's distances are $1.5,\ 0.1378,\ 0.1953,\ 0.1378,\ 0.0938$.

## Curve fits (exponential, power, logarithmic)

Three common curves become straight lines after a log transform, so the same least-squares line can fit them:

| `CurveFit` | Curve | Points fitted | b in original form | Domain |
|---|---|---|---|---|
| `Linear` | $y = b + m x$ | $(x, y)$ | $b = a$ | any |
| `Exponential` | $y = b\,e^{m x}$ | $(x, \ln y)$ | $b = e^{a}$ | $y > 0$ |
| `Power` | $y = b\,x^{m}$ | $(\ln x, \ln y)$ | $b = e^{a}$ | $x > 0,\ y > 0$ |
| `Logarithmic` | $y = b + m \ln x$ | $(\ln x, y)$ | $b = a$ | $x > 0$ |

Here $a$ and $m$ are the intercept and slope of the line fitted to the transformed points ($a$ is `YIntercept`,
$m$ is `Slope`). With $x' = f(x)$ and $y' = g(y)$, the predictions in original units are

$$
\hat y(x) = g^{-1}\!\left(\bar y' + m\,(f(x) - \bar x')\right), \qquad
\hat x(y) = f^{-1}\!\left(\bar x' + \frac{g(y) - \bar y'}{m}\right).
$$

Members: `Curve`, `Transform`, `CurveB`, `CurveM`, `PredictY(x)` and `PredictX(y)` on `Regression`, and on
`RegressionPvalue` the constructors that take a curve plus `CurveMeanResponseInterval` and `CurvePredictionInterval`.
A `CurveTransform` built with its constructor holds your own $f$ and $g$ and, optionally, $f^{-1}$ and $g^{-1}$;
without an inverse, the predictions that need it are NaN.

**What the statistics describe.** With a curve, `DataPoints` holds the transformed points, and every existing
statistic (sums, means, min/max, `Slope`, `YIntercept`, `Correlation`, `RSquared`, `PValue`, the standard errors
and all the intervals) describes the **linearized** fit, with $\mathrm{df} = n - 2$ as before. For example, $r$ for an
exponential fit is the correlation of $x$ with $\ln y$, and `PValue` tests $m = 0$ on those points.

**Original-units likelihood.** Linearized $R^2$ cannot rank two different $y$ transforms. With normal errors on
$y' = T(y)$ and $\hat\sigma^2 = \mathrm{RSS}/n$, the original-units log-likelihood is

$$
\ell = -\frac n2\bigl(\ln 2\pi + 1 + \ln(\mathrm{RSS}/n)\bigr) + \sum_{i=1}^{n} \ln\lvert T'(y_i)\rvert.
$$

Only $T'(y)$ enters; $x$ is conditioned on. `CurveTransform.DerivY` returns $T'(y)$. The fit keeps
$\sum\ln\lvert T'(y_i)\rvert$ as a running sum on `Add` / `Dec` / `Merge`. Built-in maps: identity $T' = 1$,
$\ln y$ has $T' = 1/y$, signed offset $T' = 1/(a+\lvert y\rvert)$, unsigned offset $T' = 1/(y+a)$.
A custom $y$ map without `DerivY` leaves $\ell$ NaN. AIC, AICc and BIC use $k = 3$ (slope, intercept, $\sigma$),
plus one per offset tuned on the same data:

$$
\mathrm{AIC} = 2k - 2\ell, \qquad
\mathrm{AICc} = \mathrm{AIC} + \frac{2k(k+1)}{n-k-1}, \qquad
\mathrm{BIC} = k\ln n - 2\ell.
$$

AICc is NaN when $n \le k+1$. Two fits may be ranked only on the same original points
(`FitLikelihood.DeltaAic` and the AICc / BIC twins). `FitLikelihood.ProfileLogOffset` reports $\ell$ over a
log-spaced offset grid; it does not install a transform. Limit candidates in that report use the same
retained original points as the profiled fits.

**Log-space least squares.** Fitting $\ln y$ minimizes $\sum(\ln y_i - \ln \hat y_i)^2$, the squared *relative*
(multiplicative) error, not $\sum (y_i - \hat y_i)^2$. The back-transformed exponential or power curve is therefore
not the least-squares curve in $y$: it gives small values as much weight as large ones, and a different (non-linear)
fit in $y$ would give a somewhat different $b$ and $m$. This is the right model when the scatter grows with $y$; it is
the wrong one when the errors in $y$ are additive and constant.

**Intervals in original units.** $g^{-1}$ is monotone (exp, identity), so a probability statement about $y'$ carries
over to $y$ unchanged: `CurveMeanResponseInterval` and `CurvePredictionInterval` compute `MeanResponseInterval` or
`PredictionInterval` at $f(x)$ and pass Fit, Lower and Upper through $g^{-1}$. They are not symmetric around Fit. For
the exponential and power fits, $e^{\text{mean of } \ln y}$ is the median (geometric mean) of $y$ at $x$, not its
mean, so the back-transformed mean-response band is a band for the median. A decreasing custom inverse swaps the
bounds, and the library reorders them; a non-monotone inverse gives meaningless intervals.

**Domain.** $\ln$ of a value $\le 0$ is undefined, so that transformed value is NaN (not $-\infty$). By default
(`OutOfDomainPoints.Include`) the point is still counted, and the affected statistics become NaN exactly as for NaN
in the data (see below). Nothing throws. The same holds for `PredictY` or `PredictX` at a value outside the domain,
and for a custom transform that returns NaN or $\pm\infty$.

`OutOfDomainPoints.Drop`, passed to a `RegressionPvalue` or `RegressionQValue` constructor (and honoured by later
`Add` calls), leaves that point out: it is not stored, not counted in $n$, and `ExcludedPointCount` increases by
one. Immediately after construction, $n + \texttt{ExcludedPointCount}$ is the number of points that were supplied.
`Dec` of a point that was dropped is a no-op and does not reduce the count, because the point was never stored.
`Regression` itself has no stored points and no such option; a non-finite transform there still poisons the sums.

**Naming a custom transform.** Built-in transforms expose `Name` `Linear`, `Exponential`, `Power` and
`Logarithmic`. A custom transform built with the original constructor has `Name` `""`. The constructor that takes
a name stores that string as given (empty or null becomes `""`; it is not trimmed). Slope comparison treats two
transforms as the same curve when `IsCompatibleWith` is true: built-in curves match on `CurveFit`; two custom
transforms match when both names are non-empty and ordinally equal, and otherwise only when they are the same
object. A custom transform never matches a built-in curve, even if its name is `Exponential`. `==` remains
reference equality.

**Log-offset transforms.** Six named factories apply a log with an offset $a$, so a coordinate of 0 (and, for
the signed form, a negative coordinate) can enter the fit. Each returns a named `CurveFit.Custom` transform.

Signed, $a > 0$:

$$
T_a(w) = \mathop{\mathrm{sign}}(w)\ln\bigl(1 + |w|/a\bigr), \qquad
T_a^{-1}(z) = \mathop{\mathrm{sign}}(z)\,a\,(e^{|z|} - 1).
$$

$T_a$ is defined for every finite $w$, including 0 and negatives. It is continuous and $C^1$ at 0, with slope
$1/a$. Near 0, $T_a(w) \sim w/a$; for large $|w|$, $T_a(w) \sim \mathop{\mathrm{sign}}(w)(\ln|w| - \ln a)$. It is
odd: $T_a(-w) = -T_a(w)$. $\pm 0$ maps to $+0$. A non-finite $w$, or an inverse whose result is not finite, is
NaN. At $a = 1$, $T_a(w) = \mathop{\mathrm{sign}}(w)\ln(1 + |w|)$; at $a = 0.5$,
$T_a(w) = \mathop{\mathrm{sign}}(w)\ln(1 + 2|w|)$.

The nearby map $\mathop{\mathrm{sign}}(w)\ln(|w| + a)$ is not used. As $w \to 0^+$ it tends to $\ln a$; as
$w \to 0^-$ it tends to $-\ln a$. Unless $a = 1$, that is a jump of $2|\ln a|$ at 0. For $a = 0.5$, a small
positive $w$ maps near $-0.693$ (the sign flips) and a small negative $w$ maps near $+0.693$, so the map is
not monotonic and has no inverse across 0. For $a > 1$ it also leaves a gap $(-\ln a, \ln a)$ that no data
can reach.

The trick is to subtract $\ln a$ on each side:
$\ln(|w| + a) - \ln a = \ln(1 + |w|/a)$. Subtracting a constant only shifts the intercept of a fit, never
the slope, so nothing statistical is lost on one side, and the jump disappears. The result is
$T_a(0) = 0$, odd, strictly increasing, continuous and $C^1$ with slope $1/a$ at 0 from both sides. Near 0
it is linear ($\approx w/a$); far out it is logarithmic
($\approx \mathop{\mathrm{sign}}(w)(\ln|w| - \ln a)$). The inverse is the closed form
$\mathop{\mathrm{sign}}(z)\,a\,(e^{|z|} - 1)$. This is exactly the `LogP1`/`ExpM1` form, so the cure for the
discontinuity is also the cure for precision loss when $|w| \ll a$. The offset $a$ is the scale where the
transform switches from linear to logarithmic behaviour ($|w| \approx a$).

**Prior work.** This is the John & Draper (1980) log-modulus transform
$\mathop{\mathrm{sign}}(y)\ln(|y| + 1)$ applied to $w/a$ ($a = 1$ gives it exactly).
- John, J. A. & Draper, N. R. (1980), "An Alternative Family of Transformations", Journal of the Royal Statistical Society, Series C
(Applied Statistics) 29(2), 190–197, https://doi.org/10.2307/2986305.
- A common alternative is
$\mathop{\mathrm{asinh}}(w/a)$, also odd, $\sim w/a$ near 0 and
$\sim \mathop{\mathrm{sign}}(w)\ln(2|w|/a)$ far out. Log-modulus was chosen because its inverse is elementary
and the unsigned form $\ln(w + a)$ on $w \ge 0$ stays consistent with it.

Unsigned, $a \ge 0$: $\ln(w + a)$ on $w \ge 0$, inverse $e^z - a$. The forward map is NaN for $w < 0$, for
$w = 0$ when $a = 0$, and for a non-finite $w$. The inverse is NaN when $z < \ln a$ (the result would be
negative), when $z$ is not finite, or when $e^z$ is not finite. $a = 0$ is the standard $\ln w$ on $w > 0$.
Out-of-domain values follow the `OutOfDomainPoints` Include/Drop rules above.

Axis mapping: `SignedLogX` / `UnsignedLogX` transform $x$ only (like Logarithmic); `SignedLogY` /
`UnsignedLogY` transform $y$ only (like Exponential); `SignedLogXY(a)` / `UnsignedLogXY(a)` transform both axes
with the same $a$ (like Power). `SignedLogXY(a_x, a_y)` / `UnsignedLogXY(a_x, a_y)` transform both axes with a
separate offset on each; each axis uses the same maps as above, with that axis's offset. Equal offsets are the
same transform as the one-argument factory.

**Scale.** The signed map depends only on the ratio $w/a$:

$$
T_a(w) = \mathop{\mathrm{sign}}(w)\ln\bigl(1 + |w|/a\bigr) = T_1(w/a), \qquad a > 0.
$$

So $a$ is a scale parameter. Rescaling one axis by a constant $c > 0$ and sending that axis's offset to
$c\cdot a$ leaves every signed transformed coordinate unchanged: $T_{ca}(cw) = T_a(w)$. The unsigned map is
the same idea up to a constant that ordinary least squares absorbs into the intercept:
$\ln(cw + ca) = \ln c + \ln(w + a)$ for $w \ge 0$, $a \ge 0$, $c > 0$. Per-axis offsets $(a_x, a_y)$ therefore
make the linearized slope and its p-value invariant to each axis's units separately: scale $x$ by $c$ and
$a_x$ by $c$, and leave $y$ and $a_y$ alone. A shared $a$ ties the two axes' units together. A caller who
wants the bend near a typical magnitude or a noise floor of that variable can set the offset to that scale,
in that variable's units.

Precision: the signed map uses `double.LogP1` and `double.ExpM1` (.NET 10) so $|w| \ll a$ keeps its digits.
A port that writes `Math.Log(1 + u)` or `Math.Exp(z) - 1` loses that precision.

`CurveB`: these are `CurveFit.Custom` transforms, so `CurveB` equals `YIntercept` (the linearized intercept),
not $e^{\text{YIntercept}}$. Use `PredictY` / `PredictX` for original units.

Names: `signed-log-x(a=…)`, `signed-log-y(a=…)`, `signed-log-xy(a=…)`, `unsigned-log-x(a=…)`,
`unsigned-log-y(a=…)`, `unsigned-log-xy(a=…)`. The offset is written with invariant culture; $-0$ is written
as $0$, so `SignedLogY(0.5)` and `SignedLogY(0.50)` share `signed-log-y(a=0.5)`, and `UnsignedLogXY(0)` is
`unsigned-log-xy(a=0)`. Equal per-axis offsets keep that one-argument name:
`SignedLogXY(0.5, 0.5)` is `signed-log-xy(a=0.5)` and `UnsignedLogXY(0, 0)` is `unsigned-log-xy(a=0)`.
Unequal offsets use `signed-log-xy(ax=…,ay=…)` / `unsigned-log-xy(ax=…,ay=…)`, for example
`signed-log-xy(ax=0.5,ay=10)` and `unsigned-log-xy(ax=0,ay=10)`. `IsCompatibleWith`, `SlopeComparisons` and
`StackedRegression` therefore require the same mode, axis and canonical offset on each transformed axis.
Invalid $a$ throws `ArgumentOutOfRangeException`: signed, $a \le 0$ or not finite
(including $-0$); unsigned, $a < 0$ or not finite. Unsigned $-0$ is accepted and named as $a=0$. The
two-argument factories validate $a_x$ then $a_y$ and name the first bad argument `ax` or `ay`.

`ToJson` on a fit that uses one of these transforms throws `InvalidOperationException`, the same as any other
custom transform.

**Add and Dec.** `Add` and `Dec` take raw values and apply the transform, so removing a point re-applies the same
mapping, as on the calculator. On `RegressionPvalue`, `Add` appends the (linearized) point to `DataPoints` and
`Dec` removes one matching stored occurrence, so every point-based result (p-values, intervals, residuals) matches
a fresh instance built from the resulting point set. If `Dec` names a pair that is not in `DataPoints`, it is a
no-op: the sums and the stored points stay aligned, and nothing is thrown. (`Regression` has no stored points, so
`Dec` of a pair that was never added still subtracts from the sums, as before.) `Dec` also updates min and max:
an empty instance is restored to the empty sentinels, and `RegressionPvalue` rescans the remaining points when the
removed value was an extreme. On `Regression` itself, removing the last occurrence of the current min or max
leaves that extreme unchanged, because the points are not stored.

**Census example** (*Applied Statistics*, p. 5-11): US population 1890–1970, exponential fit. $m = 0.0141183064$,
$a = \ln b = -8.67008371$, $b = 0.000171644735$, $r = 0.99572387$, $\hat y(2000) = 314{,}510{,}829$ and
$\hat x(300{,}000{,}000) = 1996.654$. The 95% band at 2000 is about 288.2 to 343.2 million. The 2000 census counted
about 281 million, which is the manual's own warning about extrapolating.

**Lineage.** This follows TI's ST-12 Bivariate Data Transforms program (*Applied Statistics*, 1977, p. 3-16, with
ST-11 Univariate Data Transforms on p. 3-15 and curve fitting on pp. 5-8 to 5-11). ST-12 transformed each pair as it
was entered, before it reached the same sum registers, so one regression engine fitted all three curves. For the
built-in curves it displayed $b$ rather than $\ln b$ and offered $x \to y'$ and $y \to x'$ in original units. User
transforms $f(x)$ and $g(y)$ went under labels A′ and B′ and applied to input only (p. 5-9: you convert the outputs
yourself); the library also accepts their inverses. Deletion followed the Bivariate Data rules: re-enter the raw pair
and the transform runs again.

## Invalid results


Every p-value, standard error and interval is `double.NaN` (never 1, never ∞, never an exception) when:
$n < 3$; any $x$ or $y$ is NaN or ±∞; or all $x$ are equal ($S_{xx} = 0$). A confidence level outside $(0, 1)$
makes only the interval NaN. `Residuals()` follows the same conditions, with its own perfect-fit and leverage-1 cases (see "Residuals, leverage and Cook's distance"). If the residual is zero (perfect fit), SE is 0, the interval collapses to the
estimate, and p is 0 for a non-zero estimate or NaN for a zero one ($t = 0/0$).

## Comparing slopes

`SlopeComparisons` tests the linearized slope $m$ (`CurveM`, which equals `Slope`) across $K \ge 2$ fits that
share one curve. The arithmetic is the same one `StackedRegression` uses for adjacent levels; that type still
reports only adjacent pairs and always pools each pair on its own, so those numbers do not change.
`CompareSlopes(fits)` reports every pair, and `TestSlopeHomogeneity` reports only the F test.

A group is valid when the slope t-test is defined ($n \ge 3$, every coordinate finite, $S_{xx} > 0$). A pair
that includes an invalid group is NaN in every field. Invalid groups are left out of the sums below. $K$ and $N$
in those sums are the valid groups only. Point fits and `FromSums` / `FromCenteredSums` fits both contribute
their $n$, RSS and $S_{xx}$.

**Pairwise t-test**, $H_0\colon m_i = m_j$. The reported difference is $m_j - m_i$ (the second fit minus the
first; in a list, the higher index minus the lower index).

$$
s_p^2 = \frac{\mathrm{RSS}_i + \mathrm{RSS}_j}{n_i + n_j - 4}, \qquad
\mathrm{SE} = \sqrt{s_p^2\left(\frac{1}{S_{xx,i}} + \frac{1}{S_{xx,j}}\right)}, \qquad
t = \frac{m_j - m_i}{\mathrm{SE}}, \qquad \mathrm{df} = n_i + n_j - 4 .
$$

That is `SlopeVariancePooling.Pairwise`, the default. `Overall` replaces $s_p^2$ and the degrees of freedom with
the homogeneity residual mean square and $N - 2K$, using every valid group, not only the pair:

$$
\mathrm{MSE} = \frac{\sum_k \mathrm{RSS}_k}{N - 2K}, \qquad
\mathrm{SE} = \sqrt{\mathrm{MSE}\left(\frac{1}{S_{xx,i}} + \frac{1}{S_{xx,j}}\right)}, \qquad
\mathrm{df} = N - 2K .
$$

With exactly two valid groups the two poolings are the same formula. The p-value is the two-tailed Student-t
probability. `Log10PValue` is $\log_{10}$ of that probability, and when the probability underflows to 0 it uses
the same log incomplete-beta tail as `RegressionPvalue.Log10PValue`. A perfect pair of fits ($s_p^2 = 0$) with
different slopes has $t = \pm\infty$, p-value 0 and log10 p-value $-\infty$; equal perfect slopes are 0/0 and
NaN. The confidence interval is $(\,m_j - m_i\,) \pm t_{1-\alpha/2,\,\mathrm{df}}\cdot\mathrm{SE}$, default
95%. A confidence level outside $(0, 1)$ makes only the interval NaN.

**Homogeneity**, $H_0\colon m_1 = \cdots = m_K$, is the ANCOVA parallel-slopes F test (separate intercepts, one
common slope, against a separate slope per group):

$$
m_{\mathrm{common}} = \frac{\sum_k m_k S_{xx,k}}{\sum_k S_{xx,k}}, \qquad
\mathrm{SS}_{\mathrm{extra}} = \sum_k S_{xx,k}\,(m_k - m_{\mathrm{common}})^2,
$$

$$
F = \frac{\mathrm{SS}_{\mathrm{extra}} / (K - 1)}{\sum_k \mathrm{RSS}_k / (N - 2K)}, \qquad
\mathrm{df}_1 = K - 1, \qquad \mathrm{df}_2 = N - 2K .
$$

The p-value is the upper tail of $F$, computed as the regularized incomplete beta so a tiny tail is not rounded
to 0. `CommonSlope` is $m_{\mathrm{common}}$. `GroupIndices` lists which input fits were valid. With two valid
groups, $F = t^2$ and the p-values agree with the pairwise test. Fewer than two valid groups, or a 0/0 (every
valid fit perfect and the slopes equal), leaves $F$ and the p-value NaN.

`CompareSlopes(fits)` can adjust the pairwise p-values with Holm, Benjamini–Hochberg or Benjamini–Yekutieli
(`PValueAdjustment`). The procedures are the ones on `RegressionQValue`: NaN p-values stay NaN and are left out
of $m$. The result is `AdjustedPValue` (an FWER-adjusted p-value for Holm, a q-value for the other two). The F
test is not adjusted, and the confidence intervals stay unadjusted. The default adjustment is `None`, which
copies `PValue`.

## Multiple testing (Holm, Benjamini–Hochberg, Benjamini–Yekutieli)

When many slope tests are run as a family (for example a data dredge that reuses the same subjects across
many $x$, $y$ pairs), raw p-values can be adjusted so that a chosen error rate is controlled. Invalid
p-values (NaN, or outside $[0, 1]$) are left out of the ranking and of the family size $m$, and the
corresponding result is NaN. Adjusted values are clamped to $[0, 1]$.

Sort the $m$ valid p-values $p_{(1)} \le \cdots \le p_{(m)}$.

**Benjamini–Hochberg** (BH) controls the false discovery rate (FDR) under independence or the PRDS
positive-dependence condition. Members: `QValue(...)`, `BenjaminiHochberg(pValues)`.

$$
q_{(i)}^{\mathrm{BH}} = \min_{k \ge i} \min\bigl(1,\, p_{(k)}\, m / k\bigr)
$$

**Holm** (Holm, 1979) controls the family-wise error rate (FWER): the chance of even one false
rejection. The result is an FWER-adjusted p-value, not a q-value. Holm is uniformly more powerful than
Bonferroni ($\min(1, m p_i)$) and still controls FWER under arbitrary dependence. Member: `Holm(pValues)`.

$$
\tilde p_{(i)} = \max_{j \le i} \min\bigl(1,\, (m - j + 1)\, p_{(j)}\bigr)
$$

**Benjamini–Yekutieli** (BY; Benjamini and Yekutieli, 2001) is the BH step-up with the extra factor
$c(m) = \sum_{k=1}^{m} 1/k$ (the $m$-th harmonic number). It controls FDR under arbitrary dependence.
For a family of about 300,000 tests, $c(m) \approx \ln m + \gamma \approx 13.2$, so BY q-values are much
more conservative than BH. That is the cost of not assuming independence. Member: `BenjaminiYekutieli(pValues)`.

$$
q_{(i)}^{\mathrm{BY}} = \min_{k \ge i} \min\bigl(1,\, p_{(k)}\, m\, c(m) / k\bigr)
$$

**Caveats.** When the tests share subjects and may not be independent, use Benjamini–Yekutieli or Holm
rather than Benjamini–Hochberg. Adjust the full family of tests you ran, not a pre-filtered subset.
With a curve fit, the p-values being adjusted are those of the linearized slope.

## Worked example (tiny5)

$x = 1, 2, 3, 4, 5$ and $y = 2, 4, 5, 4, 5$, so $n = 5$ and $\mathrm{df} = 3$.

| Quantity | Value |
|---|---|
| $\bar x$, $\bar y$ | 3, 4 |
| $S_{xx}$, $S_{yy}$, $S_{xy}$ | 10, 6, 6 |
| $b = 6/10$, $a = 4 - 0.6 \cdot 3$ | 0.6, 2.2 |
| fitted $\hat y$ | 2.8, 3.4, 4.0, 4.6, 5.2 |
| residuals | −0.8, 0.6, 1.0, −0.6, −0.2 |
| $\mathrm{RSS}$, $s^2 = 2.4/3$, $s$ | 2.4, 0.8, 0.894427 |
| $r$, $R^2$ | 0.774597, 0.6 |
| $\mathrm{SE}_b = \sqrt{0.8/10}$ | 0.282843 |
| $t_b$, $p_b$ | 2.121320, 0.124027 |
| $\mathrm{SE}_a = \sqrt{0.8\,(1/5 + 9/10)} = \sqrt{0.88}$ | 0.938083 |
| check: $\mathrm{SE}_b\sqrt{10/5 + 9} = 0.282843\cdot\sqrt{11}$ | 0.938083 |
| $t_a = 2.2/0.938083$ | 2.345208 |
| $p_a = 2\,F_3(-2.345208)$ | 0.100743 |
| $t_{0.975,\,3}$ | 3.182446 |
| 95% CI for $b$ | [−0.300132, 1.500132] |
| 95% CI for $a$: $2.2 \pm 3.182446 \cdot 0.938083$ | [−0.785399, 5.185399] |
| `VarianceX` $= 10/4$, `StdDevX` | 2.5, 1.581139 |

These match Excel `LINEST`, `STEYX`, `T.DIST.2T` and `STDEV.S`, and statsmodels `OLS`.

## Why Add and Dec exist

`Add` and `Dec` were the main interface of the original calculator program: 1978 algorithms for the TI-58 and
TI-59, later ported to C, then Perl, then C#. Basic linear regression was built into the 58/59, so no extra module
was needed. Data sets were entered by hand, one (x, y) pair at a time:

| Calculator keys | What the manual says | Library |
|---|---|---|
| `xᵢ x:t yᵢ 2nd Σ+` | enters one point (x goes to the T-register); the point number i is displayed | `Add(x, y)` |
| `xᵢ x:t yᵢ INV 2nd Σ+` | "reenter both the undesired x and y values again, but press INV immediately before 2nd Σ+"; N drops by 1 | `Dec(x, y)` |
| `2nd Pgm 1 SBR CLR` | zeroes registers 01-06 and the T-register (with a library module) | `new Regression()` |

The calculator didn't have enough memory to store the pairs, so the interface was limited on purpose. Its whole
state was six data registers of running sums:

| Register | 01 | 02 | 03 | 04 | 05 | 06 |
|---|---|---|---|---|---|---|
| Holds | Σy | Σy² | N | Σx | Σx² | Σxy |
| Library | `Sy` | `Sy2` | `N` | `Sx` | `Sx2` | `Sxy` |

Every statistic was computed from these registers. The same page covers the mean (`2nd x̄`), standard deviation
(`INV 2nd x̄`) and variance (`2nd Op 11`). The manual also notes that "data that has already been so grouped can be
entered directly into these registers"; the library's settable `Sx`, `Sy`, `Sx2`, `Sy2` and `Sxy` do the same,
and `RegressionPvalue.FromSums` loads `N` together with those five (assigning a raw sum still does not set `N`).
`Regression` keeps that design: it streams data and never stores the points. A point-based `RegressionPvalue`
keeps them, because per-point residuals need them. A sums-only `RegressionPvalue` does not: its RSS is
$S_{yy} - S_{xy}^2/S_{xx}$, so the p-values and intervals do not read the point list. `ToJson` still writes
points only.

Because the running sums are all there is, their precision matters. Each pair is folded in and can later be taken
out again, and that must not wear away the digits of the points that stay. The library therefore keeps centred,
numerically stable sums (see [Sums and means](#sums-and-means)). Issue #14 covers removing a point far from the
rest of the data.

Sources: Texas Instruments, *Personal Programming* (1977), the owner's guide for the TI-58 and TI-59, p. V-33
(section V, "The Details"), and its Statistics section, "Data Entry"; Texas Instruments, *Applied Statistics*
(1977), the manual for the Statistics library module, which covers regression in more depth.

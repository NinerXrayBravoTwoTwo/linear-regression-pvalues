# Design: multiple linear regression and a cosinor layer

Status: design note only. No library code. Target: `LinearRegression.Pvalues` 2.4.1 (`net10.0`). Jill accepted the first-release scope on 2027-01-01. Implementation, README, `docs/MATH.md`, and `docs/API-MAP.md` stay out of this note.

Two requests meet here.

- MetabolicGames: per-participant fixed-effects cosinor of a 24-hour BHB or glucose series, \(y = M + b_1\cos(2\pi t/24) + b_2\sin(2\pi t/24)\), with mesor, amplitude, acrophase, and uncertainty.
- Keto_Cta: ordinary multiple regression. That tool has no time series, so it does not need cosinor. Its cases are baseline-adjusted change (\(y_1 \sim y_0 + x_1 + x_0\)), an interaction that tests a slope difference between sets (\(y \sim x + \mathrm{Set} + x:\mathrm{Set}\)), and several predictors at once. Wished outputs: coefficients with SE, \(t\), \(p\); overall \(F\); \(R^2\) and adjusted \(R^2\); `LogLikelihood` / AICc / BIC on the current \(k\) rule; nested-model comparison; mergeable sufficient statistics \((n, X'X, X'y, y'y)\).

Hard requirement on both: an additive representation that merges the way `Regression.Merge` does.

Citations below were checked on 2027-01-01 against doi.org, Crossref, PubMed, and the Cornelissen 2014 full text. Nelson et al. (1979) and Bingham et al. (1982) have no DOI in Crossref; none is invented here.

## 1. Feasibility and scope

A cosinor with known period is ordinary least squares on two constructed predictors. Multiple regression with \(k\) predictors is the same estimator with a wider design. Both fit a library whose public identity is bivariate, provided they are new types. `Regression`, `RegressionPvalue`, and `StackedRegression` stay as they are.

**Decided 2027-01-01.** Add `MultipleRegression` with \(k\) predictors fixed at construction, and `Cosinor` as a thin layer that builds \(\cos(2\pi t/\tau)\) and \(\sin(2\pi t/\tau)\) and calls that engine, not a cosinor-only class. Multiple regressions will come up in other problems and studies with different predictors; neural networks are one complex application. Do not grow `Regression` into a matrix fit.

`MultipleRegression` can serve as a neural network's linear output layer or as a linear baseline for comparison, but training hidden layers is iterative and nonlinear and is not a sums-and-merge computation (cf. Kutner et al. 2004, Ch. 13, "Neural Network as Generalization of Linear Regression", p. 541); the library stays pure math, and no neural-network code is proposed.

**Decided 2027-01-01.** Public acrophase is the Halberg acrophase \(\phi = \mathop{\mathrm{atan2}}(-b_2, b_1)\), reported as `Acrophase`, with the peak clock time reported beside it. Halberg acrophase, peak clock time (§5.1).

**Decided 2027-01-01.** Caller-built columns only. No dummy-variable generation helper, no interaction-term generation helper, and no automatic categorical-variable expansion. `MultipleRegression` accepts caller-supplied design columns (§8).

**Decided 2027-01-01.** Population-mean cosinor is deferred to a caller-side note. The library has no averaging helper. `Merge` remains a pooled fixed-effects fit, not a population-mean or mixed model (§6).

**Decided 2027-01-01.** The package description keeps "bivariate" and adds multiple regression as a second type. Do not want to abandon my roots just yet. Intended wording, not applied in this commit: keep the current csproj `<Description>` opening "Bivariate (x, y) linear regression for .NET" and the README opening "a small, dependency-light C# library for bivariate (x, y) linear regression", and add that the package also provides multiple regression as a second type. The csproj and README stay unchanged here.

**Decided 2027-01-01.** Point storing only for this pass; no `FromSums` constructor. All the bells and whistles eventually, but they are not needed yet.

**Decided 2027-01-01.** The first release includes residuals, leverage (hat values) and Cook's distance.

**Decided 2027-01-01.** First-release inference also includes the mean-response confidence interval and the prediction interval at a new predictor vector, the public coefficient covariance \(\mathrm{Cov}(\mathbf{b}) = s^2 (X'X)^{-1}\), the Durbin–Watson statistic as a diagnostic only, internally and externally studentized residuals, and a Cosinor cycle-coverage diagnostic. VIF is deferred (§4, §5.5).

**Decided 2027-01-01.** Client time guidance: the default hour is local clock time (UTC plus the reading's recorded offset). Solar time is optional, and only when location is known. The library still has no time logic (§5.4).

Why this is the smallest thing that serves both requests:

- Cosinor-only would leave Keto_Cta composing dummy columns by hand or leaving the library. The added-variable note already shows that a two-predictor slope can be recovered from three bivariate fits, with a degrees-of-freedom correction. That construction does not give the intercept SE of the plane, the overall \(F\), AICc with the extra slope counted, or a clean path to three or more predictors, a dummy, and a product column.
- A general \(k\)-predictor type is one Cholesky solve, one covariance, and the same Student \(t\) and \(F\) tails the library already uses. Cosinor is then column construction plus two derived quantities. Improvement by deletion later can drop unused helpers; it cannot recover a missing engine from a cosinor-only type.
- `StackedRegression` keeps fitting one bivariate line or curve per Z level. The interaction model in §8 is a different analysis of the same sets. Stacked JSON, slope comparisons, and the shared grid do not change.

`k` is fixed at construction so `Add` / `Dec` / `Merge` know the width of the sums. A mismatched width throws `ArgumentException` (structural misuse, same class as mismatched span lengths). Ordinary bad data returns NaN.

Out of scope for the first release: mixed-effects models, formula parsers, automatic dummy coding, plotting, period search, population-mean inference as a library type, `FromSums`, VIF, and any change to `StackedRegression`.

### 1.1 Why mixed effects stay out

Soto-Mota, Boëthius, Deloudi, Fante, Spritzler and Greenow, "Morning trough, evening peak: 11.8 million measurements reveal a circadian rhythm of blood β-hydroxybutyrate and its inverse coupling with glucose," *Nutrition & Metabolism* (2026), https://doi.org/10.1186/s12986-026-01245-7. Crossref and the publisher page confirm the title, authors, journal, and online date 12 November 2026. The abstract states that rhythms were assessed by single-component cosinor analysis and linear mixed-effects models with random intercepts for user. The circadian analysis covered 140,024 users and 11,858,248 BHB readings. Reported BHB rhythm: amplitude 0.085 mmol/L (7.42% of the mesor), acrophase 19:15, \(p < 0.001\).

A mixed model estimates a population mean curve and a variance of user-level deviations. That needs a grouping factor, a covariance structure, and an iterative fit (REML or ML). It is not OLS, it is not determined by one \((X'X, X'y, y'y, n)\), and it is not what `Merge` can produce. This library stays ordinary least squares. A per-participant fixed-effects cosinor is the matching OLS object: one series, one mesor, one amplitude, one acrophase. Pooling every user's readings into one OLS fit is a different model (§6).

The publisher methods section was not fully retrieved (the landing page returned the abstract). The mixed-effects claim above is the abstract's own wording.

## 2. Representation and merge

### 2.1 What is stored

Keep both a raw Gram representation and a centred one.

Raw, matching the request's merge list:

\[
n,\qquad
X'X,\qquad
X'y,\qquad
y'y.
\]

Here \(X\) is \(n \times (k+1)\) with a leading column of ones. \(X'X\) is therefore \((k+1)\times(k+1)\). These four quantities determine the OLS coefficients, RSS, \(R^2\), and the Gaussian likelihood. They add under `Merge`. A later `FromSums` constructor could take them; that constructor is not in the first release.

Centred, matching the library's Welford path:

\[
\bar{\mathbf{x}},\ \bar y,\qquad
C_{xx}\ (k\times k),\qquad
\mathbf{c}_{xy}\ (k),\qquad
C_{yy}.
\]

\(C_{xx}\) is the matrix of co-moments \(\sum_i (x_{ij}-\bar x_j)(x_{il}-\bar x_l)\). The slope equations are \(C_{xx}\mathbf{b} = \mathbf{c}_{xy}\), and the intercept is \(\bar y - \mathbf{b}'\bar{\mathbf{x}}\). RSS is \(C_{yy} - \mathbf{b}'\mathbf{c}_{xy}\).

**Recommendation.** Stream the centred moments (multivariate Welford, Chan pairwise merge, reverse Welford for `Dec`), and accumulate the raw Gram sums alongside for inspection. A `FromSums` constructor is deferred. Solve from the centred moments. Cosinor columns lie in \([-1,1]\), so their raw Gram matrix is well scaled; \(y\) may still sit far from zero (a glucose series near 100 mg/dL, or a shifted laboratory value). Keto_Cta predictors can sit far from zero on their own. The bivariate library already treats that as the reason Welford exists. The same reason applies here.

A scratch check on the worked cosinor series of §9, with \(10^8\) added to every \(y\): statsmodels still recovered RSS \(0.00718333336\), while the raw identity \(y'y - \mathbf{b}'X'y\) returned \(-48\). Centred moments are what keep RSS defined after that shift.

Double-double accumulation, as on `Regression` after issue #14, is the matching `Dec` path. A first implementation can use ordinary doubles and document the same cancellation limit; the design should leave room for double-double co-moments.

### 2.2 Add, Dec, Merge

Let \(\mathbf{z}_i = (x_{i1},\ldots,x_{ik})'\).

**Add** one row \((\mathbf{z}, y)\). Update raw sums by the outer products \(\mathbf{x}\mathbf{x}'\), \(\mathbf{x} y\), \(y^2\), with \(\mathbf{x} = (1, \mathbf{z}')'\). Update centred moments by multivariate Welford. With \(n\) the count after the add:

\[
\boldsymbol{\delta} = \mathbf{z} - \bar{\mathbf{x}}_{\mathrm{old}},\qquad
\bar{\mathbf{x}} \leftarrow \bar{\mathbf{x}}_{\mathrm{old}} + \boldsymbol{\delta}/n,\qquad
C_{xx} \leftarrow C_{xx} + \boldsymbol{\delta}\,(\mathbf{z} - \bar{\mathbf{x}})',
\]

and the same pattern for \(\bar y\), \(\mathbf{c}_{xy}\) and \(C_{yy}\). The first row sets the means to that row and the co-moments to zero. A non-finite coordinate poisons the fit: later statistics are NaN, nothing throws.

**Dec** reverses those updates. On the first-release point-storing instance, `Dec` of a row that is not stored is a no-op. A later sums-only instance could keep the `Regression.Dec` rule that a row never added still subtracts.

**Merge** of left \(L\) and right \(R\), both with the same \(k\):

\[
n = n_L + n_R,\qquad
X'X = (X'X)_L + (X'X)_R,\qquad
X'y = (X'y)_L + (X'y)_R,\qquad
y'y = y'y_L + y'y_R.
\]

Centred Chan merge, with \(\boldsymbol{\delta} = \bar{\mathbf{x}}_R - \bar{\mathbf{x}}_L\) and \(w = n_L n_R / n\):

\[
\bar{\mathbf{x}} = \bar{\mathbf{x}}_L + \boldsymbol{\delta}\, n_R / n,
\qquad
C_{xx} = C_{xx,L} + C_{xx,R} + w\,\boldsymbol{\delta}\boldsymbol{\delta}',
\]

and likewise for \(\bar y\), \(\mathbf{c}_{xy}\) and \(C_{yy}\). An empty side copies the other side.

### 2.3 Merge equals fitting the union

Raw form. \(X'X = \sum_i \mathbf{x}_i\mathbf{x}_i'\) is a sum over rows. The union of two disjoint row sets has Gram matrix equal to the sum of the two Gram matrices, and the same for \(X'y\) and \(y'y\). OLS coefficients are \((X'X)^{-1}X'y\) when \(X'X\) is invertible, so the merged fit equals the fit of the union, up to rounding.

Centred form. \(C_{xx} = \sum_i (\mathbf{z}_i - \bar{\mathbf{z}})(\mathbf{z}_i - \bar{\mathbf{z}})'\) expands to \(\sum_i \mathbf{z}_i\mathbf{z}_i' - n\bar{\mathbf{z}}\bar{\mathbf{z}}'\). Chan's update is that identity written for two groups (Chan, Golub and LeVeque, 1979, already the pairwise combine in `Regression.Merge`). The centred slope equations are the normal equations after the intercept has been projected out, so they give the same \(\mathbf{b}\) and intercept as the raw solve.

The worked split in §9 confirms this on the cosinor columns: left six rows merged with right six rows reproduced the twelve-row coefficients.

## 3. Solving

**Recommendation.** Solve the centred \(k\times k\) system by Cholesky, using MathNet.Numerics 5.0.0 (`LinearAlgebra`, already the package's only dependency). Recover the intercept from the means. Do not special-case a closed form for \(k=2\): cosinor and a two-predictor Keto_Cta model share the same solve, and a closed form would be a second implementation to keep in agreement.

Conditioning. Form \(C_{xx}\) from centred columns, not from \(X'X - n\bar{\mathbf{x}}\bar{\mathbf{x}}'\). When two predictors are nearly collinear, or when every sample sits at one clock time so \(\cos\) and \(\sin\) do not vary, \(C_{xx}\) is singular or nearly so. Cholesky then fails, or a pivot falls below a relative tolerance on the order of \(n\) times machine epsilon times the largest diagonal. Every coefficient, SE, and test is then NaN.

NaN, not throw, in these ordinary cases:

- \(n < k+1\): the design cannot have full column rank, so coefficients and every derived statistic are NaN;
- \(n = k+1\) and full rank: coefficients may be defined and RSS is 0; SEs, tests and intervals are NaN because residual df \(= n-k-1 = 0\);
- inference needs \(n \ge k+2\);
- any non-finite coordinate;
- singular or indefinite \(C_{xx}\) (duplicate predictors, a dummy that never changes, all cosinor samples at one clock time);
- a confidence level outside \((0,1)\), which makes only that interval NaN.

A perfect fit (RSS \(= 0\)) with a non-zero coefficient gives SE \(0\) and \(p = 0\), matching the bivariate rule. Structural misuse still throws: null arguments, a row whose length is not \(k\), `Merge` of two different \(k\), a non-positive or non-finite period.

QR of the centred design is more stable than Cholesky of \(C_{xx}\) for large \(k\) or severe collinearity. For the \(k\) these callers have (2 for cosinor, a handful for Keto_Cta), Cholesky of the centred co-moment matrix is enough, and it uses only the sufficient statistics. If a later caller brings a wide, ill-conditioned design, QR can replace the solve without changing the public moments.

## 4. Statistics

Let \(p = k+1\) be the number of coefficients (intercept plus \(k\) slopes), \(\mathrm{df} = n - k - 1\), and \(s^2 = \mathrm{RSS}/\mathrm{df}\).

Coefficient covariance is \(s^2 (X'X)^{-1}\). In centred form the slope block is \(s^2 C_{xx}^{-1}\), and the intercept variance is \(s^2\bigl(1/n + \bar{\mathbf{x}}' C_{xx}^{-1}\bar{\mathbf{x}}\bigr)\). Each coefficient has

\[
\mathrm{SE}_j = \sqrt{\widehat{\mathrm{Var}}(b_j)},\qquad
t_j = b_j / \mathrm{SE}_j,\qquad
p_j = 2\,F_{\mathrm{df}}(-\lvert t_j\rvert),
\]

with the same lower-tail Student \(t\) the library already uses, including the log-incomplete-beta path behind `Log10PValue`. A confidence interval is \(b_j \pm t_{1-\alpha/2,\,\mathrm{df}}\,\mathrm{SE}_j\).

Overall \(F\) test of \(H_0\): all slopes are zero, against the intercept-only model:

\[
F = \frac{(C_{yy} - \mathrm{RSS})/k}{\mathrm{RSS}/\mathrm{df}},\qquad
\mathrm{df}_1 = k,\qquad
\mathrm{df}_2 = \mathrm{df}.
\]

The upper tail uses the same regularized incomplete beta as `SlopeComparisons`. For the cosinor this \(F\) is also the zero-amplitude rhythm test (§5).

\[
R^2 = 1 - \mathrm{RSS}/C_{yy},\qquad
\bar R^2 = 1 - (1-R^2)\frac{n-1}{n-k-1}.
\]

\(R^2\) is NaN when \(C_{yy} = 0\).

**Likelihood.** Same Gaussian original-units score as the likelihood specs, identity \(y\) map (Jacobian 0):

\[
\ell = -\frac n2\bigl(\ln 2\pi + 1 + \ln(\mathrm{RSS}/n)\bigr),\qquad
\hat\sigma^2 = \mathrm{RSS}/n.
\]

Library \(k_{\mathrm{AIC}} = k_{\mathrm{predictors}} + 2\): intercept, \(k\) slopes, and \(\sigma\). That is the current rule "predictors + 2". Cosinor has two constructed predictors, so \(k_{\mathrm{AIC}} = 4\). The interaction model in §9 has three predictors, so \(k_{\mathrm{AIC}} = 5\). AIC, AICc and BIC keep the existing formulas. AICc is NaN when \(n \le k_{\mathrm{AIC}}+1\). A later \(y\) transform would add the Jacobian sum; that is not proposed here.

**Nested models and the partial \(F\) test.** For a reduced model nested in a full model on the same rows, with \(q\) extra slopes in the full model,

\[
F = \frac{(\mathrm{RSS}_{\mathrm{red}} - \mathrm{RSS}_{\mathrm{full}})/q}{\mathrm{RSS}_{\mathrm{full}}/(n - k_{\mathrm{full}} - 1)}.
\]

When \(q = 1\) this \(F\) equals the square of the full model's \(t\) for that coefficient. AIC / AICc / BIC rank the same pair when both fits share the rows; the partial \(F\) is the hypothesis test. `DeltaAic` still needs the identical-row check. A helper can take two `MultipleRegression` instances and return NaN when \(n\) differs, \(k\) is not nested, or stored rows differ.

**Decided 2027-01-01.** Mean-response and prediction intervals ship in the first release. Let \(\mathbf{x}_0 = (1, \mathbf{z}_0')'\) be the new predictor vector with its intercept coordinate, and \(\hat y_0 = \mathbf{x}_0'\hat{\mathbf{b}}\). With \(\mathrm{df} = n-k-1\),

\[
\hat y_0 \pm t_{1-\alpha/2,\, n-k-1}\, s \sqrt{\mathbf{x}_0'(X'X)^{-1}\mathbf{x}_0}
\]

is the mean-response confidence interval, and

\[
\hat y_0 \pm t_{1-\alpha/2,\, n-k-1}\, s \sqrt{1 + \mathbf{x}_0'(X'X)^{-1}\mathbf{x}_0}
\]

is the prediction interval for a new observation. Both use \(\mathbf{x}_0'(X'X)^{-1}\mathbf{x}_0\). They serve MetabolicGames `DESIGN.md`'s mean-response and prediction-interval need, and they are the same hat-matrix intervals Keto_Cta can use. They are NaN when inference is undefined or the confidence level is outside \((0,1)\).

**Decided 2027-01-01.** The first release exposes the coefficient covariance

\[
\mathrm{Cov}(\mathbf{b}) = s^2 (X'X)^{-1}.
\]

The acrophase delta-method SEs and the Bingham ellipse already use the \((b_1, b_2)\) block of that matrix internally. Making the full matrix public lets a caller form any linear contrast without recomputing \((X'X)^{-1}\).

**Decided 2027-01-01.** Residuals, leverage and Cook's distance ship with the point-storing type. For stored row \(i\), with \(\mathbf{x}_i = (1, \mathbf{z}_i')'\) and residual \(e_i = y_i - \mathbf{x}_i'\hat{\mathbf{b}}\),

\[
h_i = \mathbf{x}_i'(X'X)^{-1}\mathbf{x}_i,\qquad
r_i = \frac{e_i}{s\sqrt{1-h_i}},\qquad
D_i = \frac{r_i^2}{k+1}\cdot\frac{h_i}{1-h_i}.
\]

\(h_i\) is the leverage (hat value). \(r_i\) is the internally studentized residual, matching the bivariate library. The externally studentized residual is trivial from that leverage and the internal residual:

\[
t_i = r_i \sqrt{\frac{n-k-2}{n-k-1-r_i^2}}.
\]

The first release reports both. \(D_i\) uses \(p = k+1\). When \(h_i = 1\), the studentized residuals and Cook's distance are NaN.

**Decided 2027-01-01.** The Durbin–Watson statistic on residuals in input order is a diagnostic only; there is no p-value:

\[
d = \frac{\sum_{i=2}^{n}(e_i - e_{i-1})^2}{\sum_{i=1}^{n} e_i^2}.
\]

Several readings per day form a time series. Serial correlation makes the usual OLS standard errors too small. The library reports \(d\) and does not adjust the SEs.

**Deferred.** VIF is not in the first release. MetabolicGames wanted it because one participant's readings cluster in the morning, so \(\cos\) and \(\sin\) are far from orthogonal. The condition-number part of the Cosinor coverage diagnostic (§5.5) partly covers that.

## 5. Cosinor derived quantities

### 5.1 Model and sign convention

With period \(\tau\) fixed,

\[
y(t) = M + b_1\cos(2\pi t/\tau) + b_2\sin(2\pi t/\tau) + e(t).
\]

Amplitude:

\[
A = \sqrt{b_1^2 + b_2^2}.
\]

Two phase conventions are in use.

**Halberg / Cornelissen** (the reported acrophase):

\[
y(t) = M + A\cos(2\pi t/\tau + \phi),\qquad
b_1 = A\cos\phi,\qquad
b_2 = -A\sin\phi,\qquad
\phi = \mathop{\mathrm{atan2}}(-b_2,\, b_1).
\]

Cornelissen, "Cosinor-based rhythmometry," *Theoretical Biology and Medical Modelling* 11, 16 (2014), https://doi.org/10.1186/1742-4682-11-16, writes \(\beta = A\cos\phi\), \(\gamma = -A\sin\phi\), and \(\phi = \arctan(-\gamma/\beta)\) with a quadrant correction. The peak is at \(t = -\phi\,\tau/(2\pi)\) modulo \(\tau\). Chronobiology often reports \(\phi\) in negative degrees, with \(360^\circ\) equal to one period.

**Plus-sine phase** (the request's \(\mathop{\mathrm{atan2}}(b_2, b_1)\)):

\[
y(t) = M + A\cos(2\pi t/\tau - \varphi),\qquad
\varphi = \mathop{\mathrm{atan2}}(b_2,\, b_1).
\]

The peak is at \(t = \varphi\,\tau/(2\pi)\) modulo \(\tau\).

Conversion:

\[
\phi = -\varphi,\qquad
\varphi = -\phi.
\]

Both name the same peak. On the worked series, \(\phi = 1.19398579638\) rad and \(\varphi = -1.19398579638\) rad, and both give peak clock time \(19.4393\) h.

**Decided 2027-01-01.** Report the Halberg acrophase \(\phi = \mathop{\mathrm{atan2}}(-b_2, b_1)\) as `Acrophase`, and report the peak clock time in hours beside it. Halberg acrophase, peak clock time. The peak clock time does not depend on the phase convention. The MetabolicGames use case sits in that literature; Soto-Mota et al. report acrophase as a clock time of the peak (19:15); Cornelissen 2014 is the methods paper that request named. Document \(\varphi = \mathop{\mathrm{atan2}}(b_2, b_1)\) as the polar angle of \((b_1, b_2)\) so a caller matching the request's formula can convert in one line. Do not use plain `atan(b_2/b_1)`: the R `cosinor` package does, and the wrong quadrant is a known defect that `cosinor2::correct.acrophase` repairs with the Bingham sign table.

`Math.Atan2` is the quadrant-safe form of that table.

### 5.2 Delta method, and when it is poor

Let \(\Sigma\) be the \(2\times 2\) covariance of \((b_1, b_2)\).

\[
\frac{\partial A}{\partial b_1} = \frac{b_1}{A},\qquad
\frac{\partial A}{\partial b_2} = \frac{b_2}{A},
\]

\[
\mathrm{SE}(A) = \sqrt{\nabla A\,'\,\Sigma\,\nabla A}.
\]

For \(\phi = \mathop{\mathrm{atan2}}(-b_2, b_1)\),

\[
\frac{\partial\phi}{\partial b_1} = \frac{b_2}{A^2},\qquad
\frac{\partial\phi}{\partial b_2} = -\frac{b_1}{A^2},
\]

\[
\mathrm{SE}(\phi) = \sqrt{\nabla\phi\,'\,\Sigma\,\nabla\phi}.
\]

A Wald interval \(A \pm t_{1-\alpha/2,\,\mathrm{df}}\,\mathrm{SE}(A)\) is the usual approximation. It is poor when \(A\) is small relative to \(\mathrm{SE}(A)\): \(A\) is a radius, its sampling distribution is skewed, a symmetric interval can cross zero, and the acrophase is weakly identified as \(A \to 0\). A scratch series with \(A/\mathrm{SE}(A) \approx 1.04\) (§9) is in that regime. In that case report the delta-method SE, leave the Wald interval as an approximation, and treat the joint region and the zero-amplitude \(F\) test as the inference that still has a defined null.

Mesor \(M\) is a linear coefficient, so its SE, \(t\), \(p\) and interval are the ordinary ones.

### 5.3 Joint region and rhythm detection

Nelson, Tong, Lee and Halberg, "Methods for cosinor-rhythmometry," *Chronobiologia* 6(4), 305–323 (1979), PMID 548245. Bingham, Arbogast, Cornelissen Guillaume, Lee and Halberg, "Inferential statistical methods for estimating and comparing cosinor parameters," *Chronobiologia* 9(4), 397–439 (1982), PMID 7168995. Neither paper has a Crossref DOI.

The exact joint confidence region for \((b_1, b_2)\) is the ellipse

\[
(\mathbf{b} - \hat{\mathbf{b}})' \Sigma^{-1} (\mathbf{b} - \hat{\mathbf{b}}) \le 2\, F_{1-\alpha;\, 2,\, \mathrm{df}},
\]

equivalently the set of \((A, \phi)\) whose \((b_1, b_2)\) lie in that ellipse. Cornelissen 2014 describes the same ellipse: when it covers the pole, the zero-amplitude hypothesis is accepted; when it does not, conservative limits for \(A\) and \(\phi\) come from tangents to the ellipse (Bingham et al.). Drawing the ellipse is a consumer's job. The library can report the ellipse parameters (centre, \(\Sigma\), the \(F\) cutoff) without plotting.

Zero-amplitude test, \(H_0: b_1 = b_2 = 0\): the overall \(F\) of the two-predictor fit, \(\mathrm{df}_1 = 2\), \(\mathrm{df}_2 = n-3\). On the worked series this is the overall \(F\) already computed, \(27.709\), \(p = 0.000142\).

### 5.4 Period and time input

\(\tau\) is a fixed parameter, default 24, in the same units as \(t\). The library does not search for a period.

**Decided 2027-01-01.** `Cosinor` takes plain `double` time \(t\) in hours within \([0, \tau)\) plus the period \(\tau\). The library has no `DateTime`, `DateTimeOffset`, time-zone, DST, location or clock logic.

**Client responsibilities.** The client (for example MetabolicGames) owns time. It keeps timestamps as .NET `DateTimeOffset`, which preserves the UTC offset that exports such as Keto-Mojo carry (`DateTime` can silently drop that offset). The default hour passed to the library is local clock time: UTC hour plus the reading's recorded offset. MetabolicGames does not collect participant location, Keto-Mojo exports carry none, and Soto-Mota et al. 2026 used local clock time, so comparisons stay in clock time. Solar time is optional, and only when location is known: solar hour = UTC hour + longitude/15 (east positive) + equation of time (about \(\pm 16\) min). Mean solar time omits the equation of time. Circadian rhythm entrains to the solar day, so a solar phase is solar rather than sidereal: a sidereal day is about 23 h 56 m 4 s, so a sidereal phase drifts about 4 min/day against the body clock. The library still has no time logic.

### 5.5 Cycle-coverage diagnostic

**Decided 2027-01-01.** `Cosinor` reports a cycle-coverage diagnostic. When the Cholesky solve fails or \(n < k+1\), every coverage field is NaN. Otherwise the library reports the largest circular phase gap in the observed hours, in hours and as a fraction of \(\tau\), and the condition number of the centred cosine and sine columns. Callers choose their own cutoff. The library does not pick a threshold.

Sort the observed hours \(t_{(1)} \le \cdots \le t_{(n)}\) in \([0, \tau)\). The circular gaps are \(t_{(i+1)} - t_{(i)}\) and the wrap-around gap \(t_{(1)} + \tau - t_{(n)}\). The reported gap is the largest of those, and the fraction is that gap divided by \(\tau\).

The condition number is the 2-norm condition number of the \(n \times 2\) matrix whose columns are the centred cosine and sine values. A large gap or a large condition number means the cycle is poorly covered. An ill-posed case is a weekly bin with only morning readings: the hours sit on a short arc, \(\cos\) and \(\sin\) are far from orthogonal, and both diagnostics are large. The fit may still be defined; the diagnostic tells the caller that, and the caller decides whether to use it.

`Cosinor.Add` stores \(t\) and \(y\), converts \(t\) to the two columns, and adds that row to the underlying `MultipleRegression`.

## 6. Merge semantics for cosinor

`Cosinor.Merge` adds the two Gram matrices (or centred moments). The result is one OLS fit with a single \(M\), \(b_1\) and \(b_2\). That is a pooled fixed-effects curve: every retained sample, from every merged series, is treated as an independent draw around one common rhythm.

That pooled fit is appropriate when the scientific question is one curve for the combined sample, for example repeated days of one participant, or a laboratory series that is one process. It is not a mixed model, and it is not a population-mean rhythm. Participants with more samples dominate it. Between-participant differences in mesor inflate RSS and can hide or invent a rhythm.

Per-participant fits are separate `Cosinor` objects. Merging the raw series is the wrong default for a multi-participant study.

**Decided 2027-01-01.** Population-mean cosinor is deferred to a caller-side note. The library has no averaging helper.

**Caller-side note.** Individual cosinor fits estimate each subject's MESOR, amplitude and acrophase. Population-mean cosinor estimates population-level rhythm parameters. Averaging individual acrophases directly is generally inappropriate because phase is circular. Averaging amplitudes and phases separately does not necessarily produce the population rhythm. The standard population-mean cosinor (Nelson, Tong, Lee and Halberg, "Methods for cosinor-rhythmometry," *Chronobiologia* 6(4), 305–323, 1979) averages the per-subject linear coefficients (MESOR, \(b_1\), \(b_2\)) and derives population amplitude and acrophase from those means, with confidence regions from the between-subject covariance of \((b_1, b_2)\). Cornelissen 2014 describes the same procedure for at least three participants as a sample from the population. `Merge` remains a pooled fixed-effects fit of the combined rows, not a population-mean or mixed model.

## 7. JSON

New types get their own `schemaVersion` 1, camelCase, NaN as `null`. Sums are not written. Reload rebuilds the sums from the stored rows, matching AGENTS.md.

`MultipleRegression` writes `schemaVersion`, `predictorCount`, `rows` (each row: `x` array of length \(k\), and `y`), and optional `ids`. The first release stores rows, so `rows` is the fit. A later sums-only instance would write empty `rows` and would not round-trip, the same rule as `RegressionPvalue.FromSums`.

`Cosinor` writes `schemaVersion`, `period`, and `points` of `(t, y)`, with \(t\) the hour value the client supplied. It does not need to store the cosine and sine columns: reload rebuilds them from \(t\) and \(\tau\). A cosinor therefore stores points. A later sums-only cosinor would have to store the constructed columns or the raw Gram matrix; that is not in the first release. Time stamps, offsets, zones and locations stay with the client and are not part of that document.

Existing `RegressionPvalue` JSON stays `schemaVersion` 1 and is untouched.

## 8. Relation to existing pieces

**\(k = 1\) oracle.** `MultipleRegression` with one predictor is ordinary bivariate OLS. On the tiny5 example of `docs/MATH.md` (\(x = 1\ldots 5\), \(y = 2,4,5,4,5\)), statsmodels gives intercept \(2.2\), slope \(0.6\), \(\mathrm{SE}\) of the slope \(0.282842712475\), \(R^2 = 0.6\), RSS \(= 2.4\). A later implementation test should match `RegressionPvalue` on slope, intercept, SEs, \(t\), \(p\), \(R^2\), residual SE, \(\ell\), AIC, AICc and BIC, within ordinary rounding. `k = 1` overall \(F\) equals the square of the slope \(t\).

**Added-variable composition.** The three-bivariate construction in `docs/note-added-variable-plots.md` remains valid. After `MultipleRegression` exists, the two-predictor coefficients from that construction must match the plane, and the residual-on-residual SE times \(\sqrt{(n-2)/(n-3)}\) must match the plane SE. The composition stays documented as a bivariate identity; it is no longer the only way to get the partial slope.

**Keto_Cta columns.** **Decided 2027-01-01.** Caller-built columns only. The library fits numeric columns. It does not parse formulas, generate dummy variables, generate interaction terms, or expand categorical variables. `MultipleRegression` accepts caller-supplied design columns.

- Baseline-adjusted change: caller passes three predictors \(y_0\), \(x_1\), \(x_0\) and response \(y_1\).
- Two sets, slope difference: caller builds `Set` as 0/1 and `xSet` as \(x \times \mathrm{Set}\), then fits predictors `(x, Set, xSet)`. Coefficient of `x` is the reference-set slope; coefficient of `xSet` is the slope difference; its \(t\) test is the usual interaction test.
- Several predictors: caller passes the numeric columns.

No dummy-variable helper and no interaction-term helper.

**Interaction versus `StackedRegression`.** Fit set A and set B as two bivariate lines, and fit the full interaction model on the stacked rows. The interaction coefficients reproduce the two intercepts and two slopes: reference intercept and slope, plus the two differences. RSS of the interaction model equals the sum of the two separate RSS values, and residual df is \(n-4\), the same total as the two bivariate df values \(n_A-2\) and \(n_B-2\). The variance is pooled: \(s^2 = (\mathrm{RSS}_A + \mathrm{RSS}_B)/(n-4)\). Separate `RegressionPvalue` fits, and each `StackedRegression` level, use that level's own \(s^2\). So the coefficients agree and the standard errors do not, unless the two residual variances happen to match. `StackedRegression` also draws each level on a shared grid and compares adjacent slopes with pairwise pooling. The interaction model answers a different question: one pooled-variance test of equal slopes, with a single residual df. Both stay. Neither replaces the other.

On the worked interaction set in §9, slopes \(0.9\) and \(1.1\) match; the interaction SE of the reference slope is \(0.223607\), while the separate set-A slope SE is \(0.251661\).

## 9. Test plan and worked numbers

Reference tools for a later implementation: R `lm` / `summary.lm`, and statsmodels `OLS`. Cosinor coefficients are `lm` on the cosine and sine columns; amplitude and acrophase are then the formulas in §5. The R packages `cosinor` and `cosinor2` are useful as a cross-check only after correcting `cosinor`'s plain `atan`. This VM had no R. Numbers below were computed here with CPython 3.12.3, NumPy 2.6.0, SciPy 1.18.1 and statsmodels 0.15.0 (`OLS` with an intercept).

Implementation tests, when code is written:

- \(k=1\) matches `RegressionPvalue` on tiny5 and on a far-from-zero series.
- Dwaine Studios two-predictor fit matches the added-variable note (\(b_1 \approx 1.45456\), \(b_2 \approx 9.36550\)).
- Interaction example below: coefficients, pooled SE, partial \(F\), and equality of RSS with the two bivariate fits.
- Baseline-adjusted example below.
- Cosinor example below: \(M\), \(b_1\), \(b_2\), \(A\), \(\phi\), peak time, SEs, zero-amplitude \(F\), \(\ell\), AIC with \(k_{\mathrm{AIC}}=4\).
- Mean-response and prediction intervals at a new \(\mathbf{x}_0\), and the public \(\mathrm{Cov}(\mathbf{b})\).
- Residuals, leverage, internally and externally studentized residuals, Cook's distance, and Durbin–Watson in input order.
- Cosinor cycle coverage: largest circular gap and centred cos/sin condition number; NaN when Cholesky fails or \(n < k+1\); a morning-only cluster reports a large gap and a large condition number, with no library cutoff.
- Merge of a split sample equals the union fit, raw and centred.
- All samples at one clock time: every inferential field NaN, nothing thrown.
- \(n = k+1\): coefficients may exist; SEs and tests NaN.
- JSON round-trip rebuilds the same coefficients; sums are absent from the document.
- `StackedRegression` fixtures unchanged.

### 9.1 Cosinor worked series

Twelve clock hours \(0,2,\ldots,22\). Synthetic BHB-like values: true mesor \(1.15\), true amplitude \(0.09\), true peak at \(19.25\) h, plus the fixed noise vector
\((0.02, -0.03, 0.01, 0.04, -0.02, -0.01, 0.03, -0.04, 0, 0.02, -0.03, 0.01)\).

| \(t\) (h) | \(y\) |
|---:|---:|
| 0 | 1.198929551877284 |
| 2 | 1.102441871018548 |
| 4 | 1.100658876640994 |
| 6 | 1.10477628834544 |
| 8 | 1.041729324763709 |
| 10 | 1.072334417326892 |
| 12 | 1.151070448122715 |
| 14 | 1.127558128981451 |
| 16 | 1.209341123359006 |
| 18 | 1.255223711654559 |
| 20 | 1.208270675236291 |
| 22 | 1.227665582673108 |

Equal spacing over a full day makes the cosine and sine columns orthogonal, each with sum of squares 6, and uncorrelated with the intercept. That is a convenience of the example, not a requirement of the fit.

| Quantity | Value |
|---|---:|
| \(n\), df | 12, 9 |
| \(M\), \(b_1\), \(b_2\) | 1.15000000000, 0.0315930122295, −0.0798369603086 |
| SE of \(M\), \(b_1\), \(b_2\) | 0.00815551014217, 0.0115336330511, 0.0115336330511 |
| \(t\) of \(b_1\), \(b_2\) | 2.73920733298, −6.92209991030 |
| \(p\) of \(b_1\), \(b_2\) | 0.0228772274130, \(6.89508769591\times 10^{-5}\) |
| \(A\) | 0.0858606932947 |
| Halberg \(\phi\) (rad, deg) | 1.19398579638, 68.4103469310 |
| plus-sine \(\varphi\) (rad) | −1.19398579638 |
| peak clock time | 19.4393102046 h (19:26.359) |
| delta-method SE of \(A\) | 0.0115336330511 |
| delta-method SE of \(\phi\) | 0.134329605417 rad (0.513101296937 h) |
| RSS, \(s\) | 0.00718333333333, 0.0282515158558 |
| \(R^2\), adjusted \(R^2\) | 0.860289067467, 0.829242193571 |
| overall / zero-amplitude \(F(2,9)\), \(p\) | 27.7093619906, 0.000142408778581 |
| \(\ell\) | 27.4981280069 |
| AIC, AICc, BIC (\(k_{\mathrm{AIC}}=4\)) | −46.9962560137, −41.2819702995, −45.0566294146 |
| 95% CI for \(M\) | [1.13155095432, 1.16844904568] |
| 95% Wald CI for \(A\) (delta method) | [0.0597698026751, 0.111951583914] |

On this orthogonal design, \(\mathrm{SE}(A)\) equals \(\mathrm{SE}(b_1)\) because \(\Sigma\) is a multiple of the identity and the gradient of \(A\) is a unit vector. That equality is not general.

**Merge equals union.** Left rows \(t = 0\ldots 10\), right rows \(t = 12\ldots 22\). Adding the two raw Gram matrices reproduced the twelve-row \(X'X\), \(X'y\), \(y'y\) and \(n\), and the merged solve reproduced \(M, b_1, b_2\).

**Small amplitude.** A second series on the same times, true amplitude 0.01 and Gaussian noise of SD 0.08 (seed 1), gave \(A = 0.022323\), \(\mathrm{SE}(A) = 0.021522\), \(A/\mathrm{SE}(A) \approx 1.04\), zero-amplitude \(F = 0.538\), \(p = 0.602\). That is the regime where a Wald interval for \(A\) is a poor summary.

### 9.2 Interaction worked series

Set A: \(x = 1,2,3,4,5\), \(y = 2,3,5,4,6\). Set B: \(x = 1,2,3,4,5\), \(y = 5,5,6,8,9\). Predictors: \(x\), \(\mathrm{Set}\) (0 for A, 1 for B), \(x:\mathrm{Set}\).

Separate bivariate fits: A intercept 1.3, slope 0.9, RSS 1.9, slope SE 0.251661147842; B intercept 3.3, slope 1.1, RSS 1.1, slope SE 0.191485421551.

| Interaction term | Estimate | SE | \(t\) | \(p\) |
|---|---:|---:|---:|---:|
| intercept | 1.3 | 0.741619848710 | 1.75292 | 0.130164 |
| \(x\) | 0.9 | 0.223606797750 | 4.02492 | 0.00692005 |
| Set | 2.0 | 1.04880884817 | 1.90693 | 0.105155 |
| \(x:\mathrm{Set}\) | 0.2 | 0.316227766017 | 0.632456 | 0.550415 |

RSS \(= 3.0 = 1.9+1.1\), df \(= 6\), pooled \(s^2 = 0.5\). Overall \(F(3,6) = 24.7333\), \(p = 0.000889870\). \(R^2 = 0.925187\), adjusted \(R^2 = 0.887781\). \(\ell = -8.16952131042\). AIC, AICc, BIC with \(k_{\mathrm{AIC}}=5\): \(26.3390426208\), \(41.3390426208\), \(27.8519680858\).

The reduced model without \(x:\mathrm{Set}\) has RSS \(3.2\). Partial \(F(1,6) = 0.400000\), \(p = 0.550415\), equal to the square of the interaction \(t\). The slope difference is not detected on this small set. The interaction slope SE \(0.223607\) is the pooled-variance SE; it is not the set-A bivariate SE \(0.251661\).

### 9.3 Baseline-adjusted change

Eight rows, response \(y_1\), predictors \(y_0\), \(x_1\), \(x_0\):

| \(y_0\) | \(x_0\) | \(x_1\) | \(y_1\) |
|---:|---:|---:|---:|
| 10 | 1.0 | 1.2 | 10.5 |
| 12 | 2.0 | 2.1 | 12.4 |
| 11 | 1.5 | 1.4 | 11.1 |
| 13 | 2.5 | 2.8 | 13.8 |
| 14 | 3.0 | 3.1 | 14.2 |
| 9 | 1.0 | 1.3 | 9.6 |
| 15 | 3.5 | 3.2 | 14.7 |
| 11 | 2.0 | 2.2 | 11.5 |

Coefficients (intercept, \(y_0\), \(x_1\), \(x_0\)): \(-0.343591440547\), \(1.07416721818\), \(1.62475181999\), \(-1.79426428414\). SEs: \(0.760853025820\), \(0.0985514378690\), \(0.240722729471\), \(0.349024899238\). \(p\): \(0.675\), \(0.000402281\), \(0.00251215\), \(0.00678756\). df \(= 4\). Overall \(F = 717.123\), \(p = 6.45371\times 10^{-6}\). \(R^2 = 0.998144\), adjusted \(R^2 = 0.996752\).

## 10. Proposed public API

Names are proposals. Statistics stay read-only properties. Ordinary bad data returns NaN.

```csharp
public sealed class MultipleRegression
{
    public MultipleRegression(int predictorCount);
    public int PredictorCount { get; }          // k, fixed
    public double N { get; }

    public void Add(ReadOnlySpan<double> x, double y);
    public void Dec(ReadOnlySpan<double> x, double y);
    public MultipleRegression Merge(MultipleRegression other);

    // Raw sufficient statistics. X includes the intercept column.
    public double Yty { get; }
    // XtX and Xty as read-only views, or indexed accessors.

    public double Intercept { get; }
    public double Coefficient(int j);            // j = 0 .. k-1, the slopes
    public double CoefficientStandardError(int j); // j = -1 for the intercept, else slope j
    public double CoefficientT(int j);
    public double CoefficientPValue(int j);
    public (double Lower, double Upper) CoefficientInterval(int j, double confidenceLevel = 0.95);

    public double ResidualSumOfSquares { get; }
    public double ResidualStandardError { get; }  // sqrt(RSS / (n-k-1))
    public double DegreesOfFreedom { get; }       // n-k-1
    public double RSquared { get; }
    public double AdjustedRSquared { get; }
    public double FStatistic { get; }
    public double FPValue { get; }

    public double LogLikelihood { get; }
    public double Aic(int extraParameters = 0);   // kAic = PredictorCount + 2 + extra
    public double Aicc(int extraParameters = 0);
    public double Bic(int extraParameters = 0);

    public double Predict(ReadOnlySpan<double> x);
    public (double Fit, double Lower, double Upper) MeanResponseInterval(
        ReadOnlySpan<double> x, double confidenceLevel = 0.95);
    public (double Fit, double Lower, double Upper) PredictionInterval(
        ReadOnlySpan<double> x, double confidenceLevel = 0.95);

    // Cov(b) = s^2 (X'X)^{-1}. Index -1 is the intercept; 0 .. k-1 are the slopes.
    public double CoefficientCovariance(int i, int j);

    public IReadOnlyList<MultipleResidualPoint> Residuals();
    public double DurbinWatson { get; }           // diagnostic only; no p-value

    public string ToJson();
    public static MultipleRegression FromJson(string json);
}

public readonly record struct MultipleResidualPoint(
    double[] X, double Y, double Fit, double Residual,
    double Standardized, double Studentized, double StudentizedExternal,
    double Leverage, double CooksDistance);

public readonly record struct NestedModelTest(
    double FStatistic, double Df1, double Df2, double PValue,
    double RssReduced, double RssFull);

public static class NestedModels
{
    public static NestedModelTest PartialF(MultipleRegression reduced, MultipleRegression full);
}

public sealed class Cosinor
{
    public Cosinor(double period = 24.0);

    public double Period { get; }
    public void Add(double hours, double y);
    public void Dec(double hours, double y);
    public Cosinor Merge(Cosinor other);

    public MultipleRegression Fit { get; }       // the k = 2 engine
    public double Mesor { get; }
    public double CosCoefficient { get; }        // b1
    public double SinCoefficient { get; }        // b2
    public double Amplitude { get; }
    public double Acrophase { get; }             // Halberg phi = atan2(-b2, b1), radians
    public double AcrophaseHours { get; }        // peak clock time in [0, Period)
    public double MesorStandardError { get; }
    public double AmplitudeStandardError { get; } // delta method
    public double AcrophaseStandardError { get; } // delta method, radians
    public double RhythmFStatistic { get; }      // zero-amplitude F
    public double RhythmPValue { get; }

    public double LargestPhaseGapHours { get; }  // NaN if Cholesky fails or n < k+1
    public double LargestPhaseGapFraction { get; } // gap / Period
    public double CosSinConditionNumber { get; } // centred cos/sin columns

    public string ToJson();
    public static Cosinor FromJson(string json);
}
```

`Merge` of two `Cosinor` instances requires the same period. Hours are the values the client supplied; merge does not convert time.

The first release ships point-storing `MultipleRegression` (inference needs RSS from the moments, residuals need the rows, and JSON needs the rows). There is no `FromSums` constructor in this pass. Cosinor stores `(t, y)`. VIF is deferred.

## 11. Decisions

No open questions remain.

1. **Decided 2027-01-01.** Accept `MultipleRegression` with \(k\) predictors fixed at construction, and `Cosinor` as a thin layer on it, not a cosinor-only class. Multiple regressions will come up in other problems and studies with different predictors; neural networks are one complex application.
2. **Decided 2027-01-01.** Report the Halberg acrophase \(\phi = \mathop{\mathrm{atan2}}(-b_2, b_1)\) as `Acrophase`, with the peak clock time reported beside it. Halberg acrophase, peak clock time.
3. **Decided 2027-01-01.** Hours only. `Cosinor` takes plain `double` time in hours within \([0, \tau)\) plus the period \(\tau\). No `DateTime`, `DateTimeOffset`, time-zone, DST, location or clock logic in the library. The client supplies local clock hours by default, and solar hours only when location is known (§5.4).
4. **Decided 2027-01-01.** Point storing only for this pass; no `FromSums` constructor. All the bells and whistles eventually, but they are not needed yet.
5. **Decided 2027-01-01.** The first release includes residuals, leverage (hat values) and Cook's distance.
6. **Decided 2027-01-01.** Caller-built columns only. No dummy-variable generation helper, no interaction-term generation helper, and no automatic categorical-variable expansion. `MultipleRegression` accepts caller-supplied design columns.
7. **Decided 2027-01-01.** Population-mean cosinor is deferred to a caller-side note. No averaging helper in the library. Individual fits estimate each subject's MESOR, amplitude and acrophase; population-mean cosinor estimates population-level rhythm parameters by averaging the per-subject linear coefficients and deriving amplitude and acrophase from those means (§6).
8. **Decided 2027-01-01.** Keep "bivariate" in the package description and add multiple regression as a second type. Do not want to abandon my roots just yet. Intended wording is noted in §1; the csproj and README are unchanged in this commit.

Also accepted for the first release on 2027-01-01: mean-response and prediction intervals at a new predictor vector; public \(\mathrm{Cov}(\mathbf{b}) = s^2 (X'X)^{-1}\); Durbin–Watson as a diagnostic only; internally and externally studentized residuals; and the Cosinor cycle-coverage diagnostic. VIF is deferred.

## References

See [academic-references.md](academic-references.md) for Soto-Mota et al. (2026), Cornelissen (2014), Nelson et al. (1979), Bingham et al. (1982), and Chan, Golub and LeVeque (1979). Kutner, the added-variable note, and the likelihood specs remain the references for the bivariate library this design sits beside.

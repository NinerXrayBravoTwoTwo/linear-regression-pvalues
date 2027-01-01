# Note: added-variable plots and a two-predictor slope

This library fits one predictor. A two-predictor slope can still be recovered from three bivariate fits. The construction is the added-variable plot (also called a partial regression plot). Page numbers below are from the owner's copy of Kutner, Nachtsheim and Neter, *Applied Linear Regression Models*, 4th edition.

The library stays bivariate. Drawing belongs to a consumer such as Keto_Cta.

## 1. Kutner's two-predictor example

Kutner, M. H., Nachtsheim, C. J., Neter, J. (2004). *Applied Linear Regression Models*, 4th ed., McGraw-Hill/Irwin, New York. ISBN 0-07-301344-7 (the printing used). The LC CIP ISBN is 0-07-238691-6. Copyright 2004; earlier editions 1996, 1989 and 1983, entered under John Neter. LC call number QA278.2.N46 2004.

§6.9, "An Example—Multiple Regression with Two Predictor Variables" (Part Two, Multiple Linear Regression), p. 236. The example is Dwaine Studios: sales \(Y\) in 21 cities, predicted from target population \(X_1\) (persons aged 16 or younger) and per-capita disposable income \(X_2\). The data table is Figure 6.5b (§6.9).

The first-order model is

$$
Y_i = \beta_0 + \beta_1 X_{i1} + \beta_2 X_{i2} + \varepsilon_i.
$$

The matrix form of least squares is in Chapter 5, "Matrix Approach to Simple Linear Regression Analysis", §5.10, "Least Squares Estimation of Regression Parameters", p. 198. Finding the inverse is on p. 190; the worked example that inverts \(X'X\) is on p. 191. For simple regression, \(X'X = \begin{bmatrix} n & \sum x \\ \sum x & \sum x^2 \end{bmatrix}\) and \(X'Y = \begin{bmatrix} \sum y \\ \sum xy \end{bmatrix}\), the running sums this library keeps (`N`, `Sx`, `Sx2`, `Sy`, `Sxy`). The same estimator for the multiple-regression model is in §6.3:

$$
\mathbf{b} = (X'X)^{-1} X'Y.
$$

§6.9 reports the fitted plane \(\hat Y = -68.857 + 1.455 X_1 + 9.366 X_2\) and a three-dimensional plot of that plane with the responses superimposed (Figure 6.7). \(b_1\) is the change in mean sales when \(X_1\) rises by one unit and \(X_2\) is held fixed; \(b_2\) holds \(X_1\) fixed.

Added-variable plots are in Chapter 10, §10.1, "Model Adequacy for a Predictor Variable—Added-Variable Plots", p. 384. The same authors also treat the construction in the larger companion volume *Applied Linear Statistical Models*; that is a different book (already listed in [academic-references.md](academic-references.md)).

## 2. Marginal slopes and partial slopes

A bivariate fit of \(Y\) on \(X_1\) alone estimates the **marginal** slope

$$
b_{Y1} = r_{Y1}\,\frac{s_Y}{s_1}.
$$

The two-predictor plane estimates the **partial** slope. With sample correlations and sample standard deviations,

$$
b_1 = \frac{r_{Y1} - r_{Y2}\, r_{12}}{1 - r_{12}^2}\,\frac{s_Y}{s_1},
\qquad
b_2 = \frac{r_{Y2} - r_{Y1}\, r_{12}}{1 - r_{12}^2}\,\frac{s_Y}{s_2}.
$$

The two slopes agree when \(r_{12} = 0\). They can also agree in a special dependent case (\(r_{Y2} = r_{12}\, r_{Y1}\)). On the Dwaine data, \(r_{12} \approx 0.781\), the marginal slope of sales on target population is about \(1.836\), and the partial slope is about \(1.455\).

Two scatter plots, \(Y\) against \(X_1\) and \(Y\) against \(X_2\), show the marginal relations. They show the partial slopes when the predictors are uncorrelated.

## 3. Added-variable plot and Frisch–Waugh–Lovell

To see the partial slope of \(X_1\) after \(X_2\):

1. Fit \(Y\) on \(X_2\). Keep the residuals \(e(Y \mid X_2)\).
2. Fit \(X_1\) on \(X_2\). Keep the residuals \(e(X_1 \mid X_2)\).
3. Fit \(e(Y \mid X_2)\) on \(e(X_1 \mid X_2)\).

The slope of that third fit equals \(b_1\) from the two-predictor regression. The residuals of the third fit equal the two-predictor residuals. Both residual vectors have mean 0, so the intercept of the third fit is 0 (numerically, rounding error around 0). The same construction with the roles of \(X_1\) and \(X_2\) swapped recovers \(b_2\).

This is the Frisch–Waugh–Lovell theorem: Frisch and Waugh (1933) for a linear trend, Lovell (1963) for the general case of extra regressors. Kutner §10.1 states the same slope identity for the added-variable plot.

## 4. How this library would deviate

**(a) The library stays bivariate.** A two-predictor coefficient is composed from three `RegressionPvalue` fits (or three `FromSums` fits). No new package dependency is required. MathNet.Numerics is already present for the Student \(t\) distribution; a matrix solver is not proposed.

**(b) Degrees of freedom.** The residual-on-residual fit uses the library's usual \(\mathrm{df} = n-2\). The two-predictor model has \(\mathrm{df} = n-3\). Residual sums of squares are identical, so

$$
s_{\text{AVP}}^2 = \frac{\mathrm{RSS}}{n-2}, \qquad
s_{\text{mult}}^2 = \frac{\mathrm{RSS}}{n-3},
$$

and the slope standard errors differ only by that divisor:

$$
\mathrm{SE}_{\text{mult}}(b_1)
  = \mathrm{SE}_{\text{AVP}}(b_1)\,\sqrt{\frac{n-2}{n-3}}.
$$

The slope itself needs no correction. \(t\), the two-sided \(p\)-value, and a confidence interval for the partial slope do: use \(\mathrm{SE}_{\text{mult}}\) and \(\mathrm{df} = n-3\). Reading `SlopeStandardError`, `PValue` or `ConfidenceInterval` from the third fit as if they belonged to the plane understates the standard error and uses the wrong \(t\) quantile. The intercept of the residual-on-residual fit is 0. Recover the plane intercept from the means: \(b_0 = \bar Y - b_1 \bar X_1 - b_2 \bar X_2\).

**(c) Transforms.** The added-variable construction lives in whatever space the three fits use. All three must apply the same maps. That is the same rule as stacked members sharing one fit, and as `SlopeComparisons` requiring a compatible curve. A log of \(Y\) on the first fit and raw \(Y\) on the second is a different model.

**(d) Point sets.** All three fits must use the same rows. Drop a row from one fit and keep it in another, and the residuals no longer line up. Use the same NaN and `OutOfDomainPoints` rules as the likelihood specs: a poisoned point makes the composed slope NaN; `Drop` must drop the same original rows in every fit. `FitLikelihood` already returns NaN when two fits do not share the same original points.

**(e) Likelihood and AIC.** After the three fits, RSS and \(n\) match the two-predictor Gaussian model, so \(\ell\) matches that model (including the Jacobian of a shared \(y\) map). The library's `Aic()` counts \(k = 3\) (intercept, one slope, \(\sigma\)). The two-predictor model has four parameters: \(b_0\), \(b_1\), \(b_2\), \(\sigma\). Score it with `Aic(extraParameters: 1)` (and the same extra 1 on AICc and BIC). `DeltaAic` still requires the identical-point-set check.

**(f) Plots.** A three-dimensional point cloud and fitted plane are rendering. They are out of scope for this library. Keto_Cta can draw each added-variable plot as an ordinary two-dimensional scatter of the two residual series, with the residual-on-residual line.

**(g) Two-scatter practice.** Keto_Cta currently draws two bivariate scatters and regressions, sometimes after changing one variable (a difference such as Cac1−Cac0, or a transformed axis). Those slopes are marginal (or marginal in the transformed space). They answer "how does \(Y\) move with this \(X\) alone?" They coincide with the partial slopes when the two predictors, after the same transforms, are uncorrelated. When the predictors are correlated, the two-scatter slopes and the plane slopes answer different questions. An added-variable pair is the plot that matches the plane.

## 5. Worked example (Dwaine Studios)

The 21 rows below are the Dwaine Studios values as published for the same example in UCLA's SAS textbook notes for *Applied Linear Statistical Models* ([UCLA OARC](https://stats.oarc.ucla.edu/sas/examples/alsm/applied-linear-statistical-models-by-neter-kutner-et-al-chapter-6-multiple-regression-i/)). They match Figure 6.5b of *Applied Linear Regression Models*, 4th ed., and the reported fit \(\hat Y = -68.857 + 1.455 X_1 + 9.366 X_2\). Units: \(X_1\) thousands of persons, \(X_2\) thousands of dollars, \(Y\) thousands of dollars.

| City | \(X_1\) | \(X_2\) | \(Y\) |
|---:|---:|---:|---:|
| 1 | 68.5 | 16.7 | 174.4 |
| 2 | 45.2 | 16.8 | 164.4 |
| 3 | 91.3 | 18.2 | 244.2 |
| 4 | 47.8 | 16.3 | 154.6 |
| 5 | 46.9 | 17.3 | 181.6 |
| 6 | 66.1 | 18.2 | 207.5 |
| 7 | 49.5 | 15.9 | 152.8 |
| 8 | 52.0 | 17.2 | 163.2 |
| 9 | 48.9 | 16.6 | 145.4 |
| 10 | 38.4 | 16.0 | 137.2 |
| 11 | 87.9 | 18.3 | 241.9 |
| 12 | 72.8 | 17.1 | 191.1 |
| 13 | 88.4 | 17.4 | 232.0 |
| 14 | 42.9 | 15.8 | 145.3 |
| 15 | 52.5 | 17.8 | 161.1 |
| 16 | 85.7 | 18.4 | 209.7 |
| 17 | 41.3 | 16.5 | 146.4 |
| 18 | 51.7 | 16.3 | 144.0 |
| 19 | 89.6 | 18.1 | 232.6 |
| 20 | 82.7 | 19.1 | 224.1 |
| 21 | 52.3 | 16.0 | 166.5 |

Numbers were computed in this VM with CPython 3.12.3, NumPy 2.6.0, SciPy 1.18.1 and statsmodels 0.15.0 (`OLS` with an intercept). \(n = 21\).

| Quantity | Value |
|---|---:|
| Multiple regression \(b_1\) | 1.45455958285 |
| Multiple regression \(b_2\) | 9.36550037649 |
| Multiple regression \(\mathrm{SE}(b_1)\), \(\mathrm{df}=18\) | 0.211781749983 |
| Marginal slope of \(Y\) on \(X_1\) | 1.83587797582 |
| \(r_{12}\) | 0.781299348418 |
| AVP slope of \(e(Y\mid X_2)\) on \(e(X_1\mid X_2)\) | 1.45455958285 |
| AVP intercept | \(\approx -1.06\times 10^{-13}\) |
| AVP naive \(\mathrm{SE}\), \(\mathrm{df}=19\) | 0.206133218711 |
| \(\sqrt{(n-2)/(n-3)} = \sqrt{19/18}\) | 1.02740233383 |
| Naive AVP SE \(\times\) that factor | 0.211781749983 |
| RSS, multiple regression and AVP | 2180.92741143 |
| Naive AVP \(t\) / two-sided \(p\) (\(\mathrm{df}=19\)) | 7.0564 / \(1.026\times 10^{-6}\) |
| Corrected \(t\) / two-sided \(p\) (\(\mathrm{df}=18\)) | 6.8682 / \(2.002\times 10^{-6}\) |

The corrected AVP standard error matches the multiple-regression standard error. The naive AVP \(p\)-value uses \(\mathrm{df}=19\) and the uncorrected SE. \(\ell\) for the plane (identity transforms) is \(-78.5490311769\). Library-style AIC with \(k=3\) is \(163.098\); with \(k=4\) it is \(165.098\).

## References

See [academic-references.md](academic-references.md) for Kutner, Nachtsheim and Neter (4th ed.), Frisch and Waugh (1933), and Lovell (1963).

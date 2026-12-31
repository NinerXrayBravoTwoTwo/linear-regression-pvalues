# Spec: BIC and a log-offset profile report

Status: specification only. Target library: `LinearRegression.Pvalues` after the 2.4.0 likelihood surface in [spec-fit-likelihood-comparison.md](spec-fit-likelihood-comparison.md). Proposed release: **2.5.0** (semver minor), or **2.4.0** if this ships with that surface. Implementation, README, `docs/MATH.md`, `docs/API-MAP.md`, and `CHANGELOG.md` are out of scope for this note.

This note adds two follow-ons the first spec left out of scope: BIC, and a library **report** that profiles \(\ell\) over log offsets. Offset choice stays a caller decision. The library still does not pick a transform, write a chart title, or plot.

\(\ell\), the Jacobian, \(k\), the identical-point-set rule, and NaN-never-throw are defined in the first spec. This note reuses them.

Numbers below were computed in this VM with CPython 3.12.3, NumPy 2.6.0, and SciPy 1.18.1 (OLS via `numpy.linalg.lstsq`, \(\chi^2\) quantiles via `scipy.stats.chi2.ppf`). The first spec's worked \(\ell\) and AIC values reproduced.

## 1. BIC

**Recommendation.** Add BIC beside AIC and AICc, same \(k\) rules as the first spec §4, same identical-point-set rule, same NaN behaviour.

$$
\mathrm{BIC} = k\ln n - 2\ell.
$$

BIC is NaN when \(\ell\) is NaN. BIC is \(-\infty\) when \(\ell = +\infty\). Negative `extraParameters` returns NaN. BIC has no AICc-style \(n \le k+1\) cutoff: \(\ln n\) is defined for every \(n \ge 1\), and \(\ell\) is already NaN when the line is undefined.

On `RegressionPvalue` (and `RegressionQValue`):

| Member | Meaning |
|---|---|
| `Bic(int extraParameters = 0)` | \(k\ln n - 2\ell\), \(k = 3 +\) `extraParameters`. Same C# property/method clash as AIC: the \(k = 3\) value is `Bic()`. |

`FitLikelihood.DeltaBic` matches `DeltaAic`: \(\mathrm{BIC}_a - \mathrm{BIC}_b\), NaN on a mismatched sample, `ArgumentNullException` on null.

Stacked: `Bic` on `StackedLevelFit` (\(k = 3\), that level's \(n\)) and on `StackedRegressionResult` (\(k = 3L\), \(n = \sum n_j\)). A tuned offset shared by the stack still adds \(1\) per tuned axis, once.

When every candidate uses the same \(k\) and the same points, \(\Delta\mathrm{BIC} = \Delta\mathrm{AIC}\). BIC changes a ranking only when \(k\) differs. At \(N = 50\), each extra parameter costs \(\ln 50 \approx 3.912\) under BIC and \(2\) under AIC, about twice as hard. That is the useful second opinion after a sweep that **tuned** an offset (\(k\) rises by \(1\) per tuned axis) and then ranks that winner against a simpler fixed fit.

### 1.1 Worked BIC, first spec's \(n = 8\) set

\(k = 3\) unless noted. \(\ln 8 \approx 2.07944154168\). At this \(n\), BIC \(=\) AIC \(+ 0.23832462504\) for every \(k = 3\) fit.

| Fit | \(\ell\) | AIC | BIC |
|---|---:|---:|---:|
| linear \(y\sim x\) | −12.9340090169 | 31.8680180339 | 32.1063426589 |
| logarithmic \(y\sim\ln x\) | −18.0031013839 | 42.0062027678 | 42.2445273928 |
| exponential \(\ln y\sim x\) | −2.42432603103 | 10.8486520621 | 11.0869766871 |
| power \(\ln y\sim\ln x\) | −12.6867976050 | 31.3735952100 | 31.6119198350 |
| `SignedLogY(2)` | −5.36911855914 | 16.7382371183 | 16.9765617433 |
| `UnsignedLogY(2)` | −5.36911855914 | 16.7382371183 | 16.9765617433 |
| `SignedLogXY(1, 2)` | −12.7332795987 | 31.4665591974 | 31.7048838224 |

`SignedLogY(2)` treated as tuned: \(k = 4\), AIC \(= 18.7382371183\), BIC \(= 19.0560032850\). The extra-parameter cost is \(2\) on AIC and \(\ln 8 \approx 2.079\) on BIC.

Stacked linear illustration from the first spec: stack \(\ell = -1.24574009112\), \(k = 6\), AIC \(= 14.4914801822\), BIC \(= 14.9681294323\).

Signed fit with a negative \(y\), \(a = 1.5\): \(\ell = -8.36915861575\), AIC \(= 22.7383172315\), BIC \(= 22.9766418565\).

BIC ranks this \(n = 8\) table in the same order as AIC. The \(N = 50\) sweep is where the heavier BIC penalty matters, and only across unequal \(k\).

## 2. Offset profile: a report, not a fit option

Keto_Cta already sweeps offsets by hand. The question is whether values such as \(a_y = 30\), \(a_y = 100\), and "no log" are distinguishable on one dataset. A helper that profiles \(\ell\) over the offset, returns the best \(a\), and returns an interval answers that. It does **not** install the winning transform on a fit, and it does **not** add a `CurveFit` or factory that means "auto".

The caller still builds `SignedLogY(a)` / `SignedLogXY(ax, ay)` (or the unsigned factories) with an explicit offset.

### 2.1 What \(a_x\) and \(a_y\) do to \(\ell\)

From the first spec, only \(T'(y)\) enters the Jacobian.

- Tuning \(a_x\) changes \(f(x)\) and therefore RSS of the same \(y'\). The Jacobian is unchanged. \(\Delta\ell\) is then only the RSS difference on that shared \(y\) scale.
- Tuning \(a_y\) changes both RSS and the Jacobian \(\sum\ln\lvert T'(y_i)\rvert\).

Scratch check on the first spec's \(n = 8\) set, `SignedLogXY(ax, 2)`: Jacobian stayed \(-16.3139782367\) for every \(a_x\); RSS moved from \(0.228378799021\) at \(a_x = 0.5\) to \(0.0303597060216\) at \(a_x = 10^6\). `SignedLogXY(1, ay)`: Jacobian moved from \(-14.270296181\) at \(a_y = 0.5\) to \(-37.3526791264\) at \(a_y = 100\), and RSS moved too.

A tuned offset still adds \(1\) to \(k\) per tuned axis, including a tuned \(a_x\).

### 2.2 Limits of the offset

**Linear (no log on that axis) is \(a \to \infty\).** For the signed map, \(T_a(w) = \mathop{\mathrm{sign}}(w)\ln(1+\lvert w\rvert/a) \sim w/a\). That is a rescaled identity. OLS absorbs the \(1/a\) into slope and intercept, so RSS of the transformed fit scales as \(1/a^2\). The signed derivative is \(1/(a+\lvert y\rvert) \to 1/a\), so the Jacobian tends to \(-n\ln a\). Those two \(a\)-dependent pieces cancel, and \(\ell\) tends to the identity-fit \(\ell\).

Checked on the \(n = 8\) set, `SignedLogY(a)` against linear \(\ell = -12.9340090169\):

| \(a_y\) | \(\ell\) | \(\ell - \ell_{\mathrm{linear}}\) |
|---:|---:|---:|
| \(10^3\) | −12.8796343751 | \(5.44\times 10^{-2}\) |
| \(10^6\) | −12.9339542770 | \(5.47\times 10^{-5}\) |
| \(10^{12}\) | −12.9340090169 | \(5.48\times 10^{-11}\) |

The same limit holds for unsigned \(\ln(y+a)\), for `SignedLogX` (\(a_x \to \infty\), Jacobian already \(0\)), and for both axes of `SignedLogXY` together. At \(a_x = 10^{12}\), `SignedLogX` \(\ell\) matched linear \(\ell\) to \(3\times 10^{-11}\).

Do **not** evaluate a huge finite \(a\) as a stand-in for the linear limit. Unsigned \(\ln(y+a)\) at \(a_y = 10^{12}\) already lost digits on this set (\(\ell\) missed linear \(\ell\) by \(1.3\times 10^{-3}\)); at \(10^{14}\) the miss was \(2.85\). Report \(\ell\) of the identity fit (or of the fit that leaves that axis untransformed).

**Unsigned \(a \to 0\) is plain \(\ln w\)**, Jacobian \(-\sum\ln w_i\). On the \(n = 8\) set, `UnsignedLogY(10^{-8})` matched exponential \(\ell = -2.42432603103\) to \(1.3\times 10^{-8}\). Unsigned \(a = 0\) is in the factory domain.

**Signed \(a = 0\) is rejected** by the factory. On \(y > 0\), signed and unsigned maps share RSS, Jacobian, and \(\ell\), so signed \(a_y \to 0^+\) approaches the same plain-log \(\ell\). On mixed-sign \(y\), that identification fails: signed \(a \to 0^+\) is not \(\ln\lvert y\rvert\).

The signed a → 0 edge is plain \(\ln\) only on the axis whose offset is going to 0. Any other axis keeps the same map as the profiled fits: a held signed offset stays signed, so negative coordinates on that axis remain in the sample. Replacing that held axis with an unsigned map is a different point set whenever a coordinate is negative.

### 2.3 Grid, then a 1-D search

**Recommendation.** Build the profile table on a **log-spaced** grid. \(a\) is a scale parameter (per-axis spec: \(T_a(w) = T_1(w/a)\)). Decade sweeps (\(1, 10, 100\)) are already log-spaced. Then refine the maximizer by a bounded 1-D search on \(\ln a\) (golden section or Brent). A search alone hides the shape the caller needs in order to see whether \(30\), \(100\), and the linear limit sit on one plateau. A grid alone can miss the peak between nodes.

Default grid: \(41\) points, caller-supplied range. Guidance: from well below a typical \(\lvert w\rvert\) to well above \(\max\lvert w\rvert\), and include the decade values the caller cares about. Always evaluate the linear-limit fit, even when the range stops at a finite \(a_{\max}\). For unsigned, also evaluate \(a = 0\) when every retained point is in that domain.

Joint \((a_x, a_y)\): a 2-D log grid, with each 1-D profile also reported. The 1-D profile of \(a_y\) maximises \(\ell\) over \(a_x\) at each \(a_y\) (profile likelihood), unless the caller holds the other offset fixed.

Ordinary bad data: every \(\ell\) NaN, interval NaN, nothing thrown. A non-finite range, \(a_{\min} \le 0\) for signed, \(a_{\min} < 0\) for unsigned, \(a_{\max} \le a_{\min}\), or `gridCount < 2` throws `ArgumentOutOfRangeException`, matching the factories.

### 2.4 Inputs and return type

Inputs:

- raw points \((x_i, y_i)\), or stacked levels
- mode: signed or unsigned
- which offset to profile: \(x\), \(y\), or joint \((a_x, a_y)\)
- optional fixed offset on the other axis, or identity on that axis
- range, grid count, confidence level (default \(0.95\))
- `OutOfDomainPoints` (default `Include`)

Return a report object:

| Field | Meaning |
|---|---|
| `Points` | table of \((a, \mathrm{RSS}, \mathrm{Jacobian}, \ell)\) on the grid; joint table is \((a_x, a_y, \ldots)\) |
| `BestOffset` / `BestOffsetX`, `BestOffsetY` | refined maximizer; NaN when every \(\ell\) is NaN |
| `BestLogLikelihood` | \(\ell\) at that maximizer |
| `IntervalLower`, `IntervalUpper` | profile interval at the requested level |
| `LinearLimitLogLikelihood` | \(\ell\) of the identity (or untransformed-axis) fit; NaN when that fit would keep a different original point set |
| `PlainLogLogLikelihood` | unsigned \(a = 0\), or the signed \(a \to 0^+\) plain-log \(\ell\) on same-sign data, with the other axis mapped as in the profiled fits; NaN when that fit is out of domain or would keep a different original point set |
| `IntervalReachesLinearLimit` | true when the interval is unbounded above |
| `IntervalReachesPlainLogLimit` | true when the interval reaches unsigned \(a = 0\), or signed \(a \to 0^+\) on same-sign data |

The helper lives on `FitLikelihood` as `ProfileLogOffset`. It needs stored original points, so it is not a property of a single finished fit.

### 2.5 Interval and the linear boundary

Interior 1-D profile interval, one offset:

$$
\bigl\{ a : 2\bigl(\ell_{\max} - \ell(a)\bigr) \le \chi^2_{1,\,1-\alpha} \bigr\}.
$$

At \(95\%\), \(\chi^2_{1, 0.95} = 3.84145882\). Joint \((a_x, a_y)\) region:

$$
\bigl\{ (a_x, a_y) : 2\bigl(\ell_{\max} - \ell(a_x, a_y)\bigr) \le \chi^2_{2,\,1-\alpha} \bigr\},
$$

\(95\%\) cutoff \(5.99146455\). The 1-D interval is **not** the projection of the joint region.

\(a \to \infty\) is a boundary of the offset family, so the usual \(\chi^2_1\) cutoff is not exact for "is this distinguishable from linear?" The Chernoff / Self–Liang boundary case is a \(50:50\) mixture of \(\chi^2_0\) and \(\chi^2_1\). The \(95\%\) cutoff of that mixture is the \(90\%\) point of \(\chi^2_1\), \(2.70554345 \approx 2.71\).

Unsigned \(a = 0\) is the other boundary (plain log). The same mixture applies to "is this distinguishable from plain log?"

**How to report "indistinguishable from linear".** Always return `LinearLimitLogLikelihood` and \(2(\ell_{\max} - \ell_{\mathrm{linear}})\).

- If \(2(\ell_{\max} - \ell_{\mathrm{linear}}) \le 2.71\), set `IntervalUpper` to \(+\infty\) and `IntervalReachesLinearLimit`. Linear stays inside even the boundary \(95\%\) rule.
- If \(2.71 < 2(\ell_{\max} - \ell_{\mathrm{linear}}) \le 3.84\), the interior cutoff and the boundary cutoff disagree. Keep `IntervalUpper` \(= +\infty\) under the interior rule, and state that the linear limit is a boundary so \(3.84\) is not exact.
- If \(2(\ell_{\max} - \ell_{\mathrm{linear}}) > 3.84\), linear is outside the \(95\%\) interval.

The same three-way report applies at unsigned \(a = 0\), with `IntervalLower` \(= 0\) when the plain-log edge is inside.

A finite grid that stops at \(a_{\max}\) does not by itself mean the interval is bounded. Compare against \(\ell_{\mathrm{linear}}\).

### 2.6 Point sets, stacking, \(k\)

Unsigned mode requires every coordinate that the sweep transforms to stay \(\ge 0\) for **every** \(a\) in the sweep, including \(a = 0\) if that edge is evaluated. Then every \(a\) uses the same points. A point that is valid at \(a = 2\) and invalid at \(a = 0\) (\(w = 0\)) makes a comparison of those two \(\ell\) values invalid unless both fits drop the same rows. If `Drop` would change the retained set anywhere on the sweep, the helper returns NaN rather than rank mixed subsets. Signed mode keeps every finite point.

Every candidate that is compared or selected in one profile, including the linear limit and the plain-log edge, uses that same retained original point set. A signed profile with `Drop` still keeps every finite point on the signed maps. The plain-log candidate is therefore evaluated with the signed map on any axis that is not taking the \(a \to 0\) edge. If a limit fit would still retain a different original sample — for example an unsigned `Drop` profile whose linear (identity) limit would keep a negative coordinate the unsigned fits omitted — that limit's \(\ell\) is NaN and is not selected. Returning NaN for the whole unsigned report remains the rule when the unsigned grid itself would change the retained set.

`StackedRegression` uses one `CurveTransform` for every level. The profile uses one shared \(a\) (or one shared pair \((a_x, a_y)\)) and the stacked \(\ell = \sum_j \ell_j\). Jill's rule still holds: all stacked members use the same fit and the same transforms. A per-level offset is out of this report.

After the caller adopts the reported \(a\), ranking that fit against a fixed transform adds \(1\) to \(k\) per tuned axis (first spec §4). The profile table itself is of \(\ell\); it does not apply that penalty. Reporting the winning \(a\) with \(k = 3\) overstates the evidence.

### 2.7 Chart titles (Keto_Cta caller requirement)

A chosen offset is written explicitly in the chart title, for example `+30:100`. The title never says `auto`, `best`, or any other hidden token. The library does not format titles. This is a requirement on Keto_Cta (and any other caller that draws the fit).

### 2.8 Worked profile: \(a_y\) on the \(n = 8\) set

`SignedLogY(a_y)`, \(x\) untransformed. On this all-positive set, `UnsignedLogY` matches to ordinary rounding. \(\ell\) falls as \(a_y\) grows, toward linear \(\ell\). The maximizer is the plain-log edge: \(\ell_{\max} = -2.42432603103\).

| \(a_y\) | RSS | Jacobian | \(\ell\) | \(2(\ell_{\max}-\ell)\) |
|---|---:|---:|---:|---:|
| plain \(\ln y\) | 0.0300976259409 | −13.4038198630 | −2.42432603103 | 0 |
| 0.1 | 0.0297236602632 | −13.5877232157 | −2.55821768075 | 0.267783 |
| 0.2 | 0.0294903093627 | −13.7659427723 | −2.70491060809 | 0.561169 |
| 0.5 | 0.0293165045751 | −14.2702961810 | −3.18561977804 | 1.522587 |
| 1 | 0.0297248852758 | −15.0273502411 | −3.99800955628 | 3.147367 |
| 1.22799291575 | 0.0299503175766 | −15.3441747461 | −4.34505544137 | 3.841459 |
| 2 | 0.0303593588742 | −16.3139782367 | −5.36911855914 | 5.889585 |
| 5 | 0.0272012826995 | −19.1431397418 | −7.75891724584 | 10.669182 |
| 10 | 0.0192473439916 | −22.2611968457 | −9.49341013572 | 14.138168 |
| 30 | 0.00614102067637 | −28.7654264265 | −11.4281112586 | 18.007570 |
| 100 | 0.000919686184449 | −37.3526791264 | −12.4205090255 | 19.992366 |
| linear | 11.8825 | 0 | −12.9340090169 | 21.019366 |

\(95\%\) interior interval: \(a_y \in (0,\, 1.22799291575]\). It reaches the plain-log edge and does not reach the linear limit. \(a_y = 2\), the first spec's illustration offset, sits outside this interval (\(2\Delta\ell = 5.89\)).

Pairwise, treating \(30\), \(100\), and linear as fixed \(k = 3\) fits:

| Comparison | \(2\lvert\Delta\ell\rvert\) |
|---|---:|
| \(a_y = 30\) vs \(a_y = 100\) | 1.984796 |
| \(a_y = 100\) vs linear | 1.027000 |
| \(a_y = 30\) vs linear | 3.011796 |

\(100\) and linear are not distinguishable at \(95\%\) (\(1.03 < 2.71\)). \(30\) and \(100\) are not distinguishable (\(1.98 < 3.84\)). \(30\) vs linear is the boundary case: \(3.01\) lies between \(2.71\) and \(3.84\). All three sit far from the plain-log edge (\(2\Delta\ell \approx 18\) to \(21\)).

This set is nearly exponential, so the profile prefers a small \(a_y\). The same report on the \(N = 50\) Ncpv/Cac sweep is the intended use; that dataset is not in this repository.

## 3. Test plan (later implementation)

- BIC equals \(k\ln n - 2\ell\) on the §1.1 table, including \(k = 4\) and the stacked \(k = 6\) row.
- `DeltaBic` NaN on the same mismatches as `DeltaAic`.
- `SignedLogY(a)` \(\ell\) at \(a = 10^6\) and \(10^{12}\) approaches linear \(\ell\); the helper's `LinearLimitLogLikelihood` equals the identity fit, not a huge-\(a\) unsigned evaluation.
- `UnsignedLogY(0)` \(\ell\) equals exponential \(\ell\) on \(y > 0\).
- `SignedLogXY(ax, 2)` Jacobian independent of \(a_x\); RSS changes with \(a_x\).
- Profile of §2.8: best \(\ell\) at the plain-log edge, interval upper end \(1.22799291575\) at \(95\%\), `IntervalReachesLinearLimit` false.
- Unsigned sweep that includes \(a = 0\) with a zero coordinate: NaN when `Drop` would change the retained set.
- Signed y-offset profile, x held at a fixed offset, `Drop`, and a few negative x: Drop and Include share `BestOffset`, `BestLogLikelihood`, and `PlainLogLogLikelihood`. The plain-log \(\ell\) is the signed-x plus \(\ln y\) fit on every finite point, not the unsigned fit that drops negative x.
- Unsigned `Drop` with a negative transformed coordinate: the unsigned grid may rank the retained subset; `LinearLimitLogLikelihood` is NaN because the identity fit would keep the dropped rows.
- Stacked profile uses one shared offset and stacked \(\ell\).
- Invalid range throws; empty or poisoned data returns NaN fields.

## 4. Related ideas (not in scope)

- A calibrated boundary p-value that estimates the Chernoff mixture weight from the profile, instead of the \(50:50\) rule of thumb.
- Joint ranking of the discrete named family (linear, exponential, power, logarithmic, log-offset) in one report.
- Keto_Cta grammar, sweep driver, and title formatting.

## 5. Backward compatibility

Purely additive on top of the first spec's 2.4.0 surface.

- New public surface: `Bic` / `Bic(int)` on `RegressionPvalue`; `FitLikelihood.DeltaBic`; stacked `Bic`; `FitLikelihood` offset-profile helper and its report type.
- JSON, `schemaVersion` 1, and every current statistic stay unchanged.
- Semver: **2.5.0**, or **2.4.0** if shipped with the first spec.

## 6. Out of scope

- Implementation, tests, README, `docs/MATH.md`, `docs/API-MAP.md`, `CHANGELOG.md`.
- Installing a chosen offset as a fit option, or a factory named auto.
- Plotting or rendering.
- Changing linearized \(R^2\), p-values, or residual SE.

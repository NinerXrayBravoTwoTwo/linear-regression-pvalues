## Suggested Regression Textbooks

1. **Applied Linear Statistical Models** — Michael H. Kutner, Christopher J. Nachtsheim, John Neter, William Li.
  >[Library of Congress Catalog](https://lccn.loc.gov/2004052447)

2. **Linear Models with R** — Julian J. Faraway.
>[Publisher - Routledge](https://www.routledge.com/Linear-Models-with-R/Faraway/p/book/9781032583983)

3. **Plane Answers to Complex Questions** — Ronald Christensen.
>[Publisher - Springer](https://link.springer.com/book/10.1007/978-3-030-32097-3)

4. **Regression Diagnostics: Identifying Influential Data and Sources of Collinearity** — David A. Belsley, Edwin Kuh, Roy E. Welsch.
>[Publisher - Wiley](https://www.wiley.com/en-us/shop/general-introductory-statistics/regression-diagnostics-identifying-influential-data-and-sources-of-collinearity-p-9780471725145)

5. **Regression Modeling Strategies** — Frank E. Harrell Jr.
>[Publisher – Springer](https://link.springer.com/book/10.1007/978-3-319-19425-7)

6. **Applied Linear Regression 4th Edition** — Sanford Weisberg.
>[Publisher – Wiley](https://www.wiley.com/en-us/shop/general-introductory-statistics/applied-linear-regression-4th-edition-p-9781118594858)

7. **Introduction to Linear Regression Analysis 6th Edition** — Douglas C. Montgomery, Elizabeth A. Peck, G. Geoffrey Vining.
>[Publisher – Wiley](https://www.wiley.com/en-us/shop/general-introductory-statistics/introduction-to-linear-regression-analysis-6th-edition-p-9781119578758)

8. **All of Regression** — Isabella Verdinelli, Larry Wasserman (2026).
- Note: the term "stacked regression" comes from Breiman (1996), item 9. Breiman's stacking is an ensemble that blends several predictors using nonnegative least-squares weights chosen by cross-validation. That differs from this library's per-level StackedRegression. Consider adding a sentence to the StackedRegression docs that points out the difference.
>[Publisher – Cambridge University Press](https://www.cambridge.org/core/books/all-of-regression/3CF84F65514446FD8311AAF469C814C5)

9. **Breiman, Leo (1996). "Stacked Regressions." Machine Learning 24, 49–64**
>[Publisher – Springer](https://doi.org/10.1007/BF00117832)

10. **Cleveland, William S. (1993). Visualizing Data. Hobart Press. ISBN 0-9634884-0-6**
- Chapter 4, "Trivariate Data," covers coplots (conditioning plots): y against x in slices of a third variable. This is the visual counterpart of StackedRegression, and it relates to the original stereogram problem.
>[Library of Congress Catalog](https://lccn.loc.gov/92075077)

11. **Hastie, Trevor & Tibshirani, Robert (1993). "Varying-Coefficient Models." Journal of the Royal Statistical Society, Series B 55(4), 757–796 (including the discussion).**
- These models let the coefficients vary smoothly with another variable. StackedRegression is the discrete-level version of this idea.
>[Publisher – Oxford University Press](https://doi.org/10.1111/j.2517-6161.1993.tb01939.x)

12. **John, J. A. & Draper, N. R. (1980). "An Alternative Family of Transformations." Journal of the Royal Statistical Society, Series C (Applied Statistics) 29(2), 190–197**
- The modulus family with λ = 0 is the log-modulus transform, sign(y)·ln(|y| + 1). Our SignedLog*(a) is the log-modulus applied to w/a: sign(w)·ln(1 + |w|/a), so a = 1 gives exactly John & Draper.
- The usual alternative is the inverse hyperbolic sine, asinh(w/a), which behaves like w/a near 0 and like sign(w)·ln(2|w|/a) for large |w|. It's worth one sentence in docs/MATH.md on why we chose log-modulus: it has an exact, simple inverse and its offset is easy to read.
- Add a "Prior work" note to the MATH.md log-offset subsection citing this.
>[Publisher – JSTOR](https://doi.org/10.2307/2986305)

13. **Applied Linear Regression Models, 4th Edition** — Kutner, M. H., Nachtsheim, C. J., Neter, J. (2004). McGraw-Hill/Irwin, New York. ISBN 0-07-301344-7 (the printing used). LC CIP ISBN 0-07-238691-6. LC call number QA278.2.N46 2004. Copyright 2004; earlier editions 1996, 1989 and 1983, entered under John Neter.
- §6.9 (p. 236) is the two-predictor Dwaine Studios example (matrix fit and a 3-D fitted plane). Matrix least squares is §5.10 (p. 198); the multiple-regression form is also in §6.3. §10.1 (p. 384) covers added-variable plots. Chapter 13, "Introduction to Nonlinear Regression and Neural Networks," begins p. 510; "Neural Network as Generalization of Linear Regression" is p. 541; the chapter also covers "Parameter Estimation: Penalized Least Squares." AIC/BIC ([spec-fit-likelihood-comparison.md](spec-fit-likelihood-comparison.md), [spec-fit-likelihood-followon.md](spec-fit-likelihood-followon.md)) are penalized likelihood that charge per parameter, whereas penalized least squares (ridge / weight decay, \(\mathrm{RSS} + \lambda\sum\beta^2\)) charges for coefficient size; a network with no hidden layer and identity output is linear regression. Item 1 is the companion volume *Applied Linear Statistical Models*. See [note-added-variable-plots.md](note-added-variable-plots.md).
>[Library of Congress Catalog](https://lccn.loc.gov/2003044224)

14. **Frisch, Ragnar & Waugh, Frederick V. (1933). "Partial Time Regressions as Compared with Individual Trends." Econometrica 1(4), 387–401.**
- Residualizing each series on a linear trend, then regressing the residuals, gives the same slope as including the trend in the multiple regression.
>[Publisher – JSTOR](https://doi.org/10.2307/1907330)

15. **Lovell, Michael C. (1963). "Seasonal Adjustment of Economic Time Series and Multiple Regression Analysis." Journal of the American Statistical Association 58(304), 993–1010.**
- Extends the Frisch–Waugh result from a time trend to a general set of extra regressors (Frisch–Waugh–Lovell).
>[Publisher – Taylor & Francis](https://doi.org/10.1080/01621459.1963.10480682)

16. **Soto-Mota, Adrian; Boëthius, Sebastian; Deloudi, Sofia; Fante, Cristina; Spritzler, Franziska; Greenow, Dorian (2026). "Morning trough, evening peak: 11.8 million measurements reveal a circadian rhythm of blood β-hydroxybutyrate and its inverse coupling with glucose." Nutrition & Metabolism.**
- Verified on doi.org and Crossref (published online 12 November 2026). The abstract reports single-component cosinor analysis and linear mixed-effects models with random intercepts for user: BHB amplitude 0.085 mmol/L, acrophase 19:15. Mixed effects are out of scope for this library; see [design-multiple-regression-cosinor.md](design-multiple-regression-cosinor.md).
>[Publisher – Springer Nature](https://doi.org/10.1186/s12986-026-01245-7)

17. **Cornelissen, Germaine (2014). "Cosinor-based rhythmometry." Theoretical Biology and Medical Modelling 11, 16.**
- Single cosinor as OLS on cosine and sine, Halberg acrophase \(\phi = \arctan(-\gamma/\beta)\) with a quadrant correction, the joint amplitude–acrophase ellipse, the zero-amplitude test, and the population-mean cosinor. Verified on doi.org and Crossref.
>[Publisher – Springer Nature](https://doi.org/10.1186/1742-4682-11-16)

18. **Nelson, W.; Tong, Y. L.; Lee, J. K.; Halberg, F. (1979). "Methods for cosinor-rhythmometry." Chronobiologia 6(4), 305–323.**
- Classical single-cosinor estimation and rhythm detection. PubMed PMID 548245. Crossref has no DOI for this article; none is listed here.
>[PubMed](https://pubmed.ncbi.nlm.nih.gov/548245)

19. **Bingham, C.; Arbogast, B.; Cornelissen Guillaume, G.; Lee, J. K.; Halberg, F. (1982). "Inferential statistical methods for estimating and comparing cosinor parameters." Chronobiologia 9(4), 397–439.**
- Joint confidence region for amplitude and acrophase, conservative limits from the error ellipse, and tests comparing mesor, amplitude and acrophase. PubMed PMID 7168995. Crossref has no DOI for this article; none is listed here.
>[PubMed](https://pubmed.ncbi.nlm.nih.gov/7168995)

20. **Chan, Tony F.; Golub, Gene H.; LeVeque, Randall J. (1979). "Updating Formulae and a Pairwise Algorithm for Computing Sample Variances." Stanford University Technical Report STAN-CS-79-773.**
- Pairwise combine of centred sums of squares. `Regression.Merge` already uses this update; the multiple-regression design uses the multivariate form.
>[Stanford – technical report](https://i.stanford.edu/TR/CS-TR-79-773.html)

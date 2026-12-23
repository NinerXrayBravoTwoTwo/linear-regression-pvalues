
**Edit Note OR Prompt**

An iteration of the following markdown should become documentation in LinerRegression Data-Transforms. 

This expands on the 1978 TI-59 curve fit. 

Particularly the sign(x)*ln(|x| + a) data transform 

---
### Logarithmic transformations for linear regression

When transforming the independent variable , there are several useful approaches. The choice depends on whether zero, negative values, and the sign of the original observations carry information.

### 1\. Transformation options

| Transformation       | Zero allowed? | Negative allowed? | Primary purpose                        |
| -------------------- | ------------- | ----------------- | -------------------------------------- |
| ln(x)                | No            | No                | Standard logarithmic scaling           |
| ln(\|x\|)            | No            | Yes               | Logarithmic magnitude                  |
| ln(\|x\| + 0.5)      | Yes           | Yes               | Compress magnitude with smaller offset |
| ln(\|x\| + 1)        | Yes           | Yes               | Conventional zero-safe log             |
| ln(\|x\| + 2)        | Yes           | Yes               | Greater compression near zero          |
| sign(x)ln(1 + \|x\|) | Yes           | Yes               | Preserve sign and compress magnitude   | 

### 2\. When to use each

### A. Standard logarithm:

Use when:

* All observations are positive.

* The relationship is multiplicative or exponential.

* Relative rather than absolute changes matter.

### B. Absolute logarithm:

Use when:

* Positive and negative observations represent comparable magnitudes.

* Sign is irrelevant to the relationship.

* Zero observations can be excluded.

Important: +10 and -10 become identical.

### C. Offset logarithm:

Use when:

* Zero observations must be retained.

* Magnitude is more important than sign.

* You want to control compression near zero.

The offset is a parameter. Smaller values preserve more differentiation among small observations.

### D. Signed logarithm:
$$
{sign}(x)\\ln(1+|x|)
$$

Use when:

* Negative and positive values have different meanings.

* Zero must be retained.

* Large magnitudes need compression.

* The direction of the original observation must be preserved.

### 3\. Recommended implementation in a regression library

I'd expose these as independent transformation choices:

| Option           | Suggested enum    |
| ---------------- | ----------------- |
| None             | Linear            |
| ln(x)            | Log               |
| ln(\|x\|)        | LogAbsolute       |
| ln(\|x\| + a)    | LogAbsoluteOffset |
| Signed logarithm | SignedLog         |

For `LogAbsoluteOffset`, expose the offset as a configurable parameter.

### 4\. Important statistical consideration

These transformations are not interchangeable.

* LogAbsolute deliberately discards sign.

* LogAbsoluteOffset also discards sign.

* SignedLog preserves sign.

* Standard Log preserves neither zero nor negative observations.

Also, transforming changes the model's shape and interpretation. It does not simply improve the numerical fit.

My recommendation: Implement all five options, keep the original observations intact, and compare regression diagnostics (R², RMSE, residual distribution and out-of-sample error).

This gives you a reusable regression engine without imposing one particular assumption about the data.
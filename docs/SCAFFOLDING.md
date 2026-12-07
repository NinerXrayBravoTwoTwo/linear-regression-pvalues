> **Closed historical record.** Every item below is resolved; nothing here is open. Kept so earlier decisions are not lost.

# Scaffolding review (2026-11-21)

A record of unfinished or unused code found in a scan of `main` at `eb85e7b`, and what happened to
each item, so nothing disappears silently. Statistics did not change. Tests: 86 passed before, 87 passed after.

| # | Item (where) | What it was | Decision | Commit |
|---|---|---|---|---|
| 1 | `LinearRegression/Regresion.cs` | Misspelled file name | **Renamed** to `Regression.cs` with `git mv` (`git log --follow` keeps history) | `05a8c56` |
| 2 | `//public double SlopeI()` in `Regression` | Commented-out verbatim copy of `Slope`. It sat between Slope's XML doc and `Slope`, so the doc had no member to attach to | **Removed**. The doc now attaches to `Slope` | `a994f52` |
| 3 | Commented-out `throw new InvalidOperationException(...)` in `StdDevX`/`StdDevY` | An older choice to throw when N < 2 | **Removed**. The current behaviour (return NaN when N < 2) is kept and noted in a comment. The n vs n−1 divisor question was later decided: n − 1 everywhere (Unreleased) | `a994f52` |
| 4 | Comment in `YIntercept`: "If something needs to be thrown it will happen in Slope()" | Stale: `Slope` returns NaN and never throws | **Replaced** with an accurate one-line comment | `a994f52` |
| 5 | `RegressionQValue`: commented-out `_isSavedQvalue`/`_savedQvalue` cache | An unfinished cache copied from `PValue` | **Removed**. A comment explains why there's no cache: a q-value depends on the family of p-values passed in | `a994f52` |
| 6 | `//ToDo: create a more detailed ToString method in RegressionPvalue` (`PValueTest`) | Unfinished feature | **Finished**. `RegressionPvalue.ToString()` is `Regression.ToString()` + ` PValue: <G4>`, or `n/a (needs 3+ points)` when n < 3. Two tests added | `e166e47` |
| 7 | Duplicated, commented-out `//testOutputHelper.WriteLine(...)` (`PValueTest`) | Leftover line | **Removed** | `e166e47` |
| 8 | `TestConfidenceIntervalWithNegativeData` (`ConfidenceIntervalTest`) | The negative data set was commented out, so the test ran on positive data and asserted nothing | **Finished**. Negative data restored. It asserts slope 0.9 and the SciPy 95% CI [0.0991, 1.7009] | `0726d4a` |
| 9 | `StatAddStatWithNaN` (`RegressionTest`) | A verbatim copy of `StatAddStat` with no NaN in it | **Finished**. It now adds a NaN point and checks that combining regressions keeps N and x sums while NaN propagates to the y sums and `IsNaN` | `0726d4a` |
| 10 | Three commented-out asserts on `stat.DataPoints` / `DataPointsCount()` (`RegressionTest`) | `Regression` has no `DataPoints` (only `RegressionPvalue` does, and it is tested there) | **Removed** | `0726d4a` |
| 11 | "Ensure this namespace ... contains the 'Statistic' class" (`RegressionTest`) | Stale comment from an old class name | **Removed** | `0726d4a` |
| 12 | "Assuming a QValueCalculator class exists" (`QValueTest`) | Stale comment | **Replaced**: it's a test-only reference implementation, also used by `RegressionQValueTests` | `0726d4a` |
| 13 | `RegressionPvalue` as a `partial` class over 3 files | Intentional since 1.0.6, to separate confidence-interval and margin-of-error code | **Kept**, documented here | — |
| 14 | `RegressionQValue` marked experimental | Working and tested since PR 3 | **Kept** as experimental (2026-11-21). **Graduated** 2026-12-04 (Jill's decision, issue #34); the public API is unchanged | — |
| 15 | `StatTest/QValueCalculator.cs` | Test-only Benjamini-Hochberg implementation | **Kept** as a test reference | — |
| 16 | `Regression.Add(Regression other)` | Older way to combine two regressions in place; its doc said "DEPRECATED, use Merge" | **Removed** (Jill's decision, 2026-11-21). `Merge` replaces it. Callers updated: `RegressionTest.StatAddStat` and `StatAddStatWithNaN` now use `original.Merge(original)` (the form Jill used on main in 5659b42). Before removal, a check showed bit-identical sums, N and min/max (and the same `IsNaN`) for both on normal, NaN, ±∞ and empty inputs. Differences: `Merge` returns a new instance instead of changing the caller, and `Merge(null)` throws `ArgumentNullException` where `Add(null)` threw `NullReferenceException`. Breaking change, noted in CHANGELOG | "Remove Add(Regression); Merge replaces it" (PR 4) |

## Left for Jill to decide

- ~~`RegressionTest.StatTestAccessDataPoints` and `RegressionTest.KnownDatasetStat` are identical tests.~~ Resolved: `KnownDatasetStat` (still identical apart from a blank line) was removed.
- ~~`PValueWithSingleDataPointReturnsNaN` and `PValueWithTwoDataPointsReturnsNaN` assert a throw, not NaN.~~ Resolved: `PValue` now returns NaN for n < 3, so the names are accurate.
- ~~`PValueWithMixedDataTypesReturnsNaN`: its comment mentions "string, null", but the data is only a NaN.~~ Resolved: renamed to `PValueWithNaNYReturnsNaN` and the comments were corrected (issue #35).
- ~~`TestConfidenceIntervalWithZeroData` uses random data for its first point. It only checks that `ConfidenceInterval` and `ConfidenceIntervalPlus` agree, so it can't fail on a value, but the name doesn't describe it.~~ Resolved: renamed to `ConfidenceInterval_MatchesConfidenceIntervalPlus`; the first point is now the fixed pair (1.0, 2.0) (issue #35).
- ~~`Regression.ToString()` throws `DivideByZeroException` on an empty instance (via `VarianceX`).~~ Resolved: `VarianceX`/`VarianceY` use n − 1 and return NaN for N < 2, and `ToString()` prints `MinMax: x(n/a) y(n/a)` when empty.
- ~~`QValueTest` has an unused `testOutputHelper` parameter (warning CS9113).~~ Resolved: the unused parameter is gone (verified 2026-12-04).
- ~~XML `cref="RegressionQvalue"` (wrong case) in `RegressionQValue` constructors. Fix in the XML-docs PR.~~ Resolved: constructors use `cref="RegressionQValue"` (verified 2026-12-04).
- ~~Package `<Description>` mentioned only experimental Benjamini-Hochberg q-values.~~ Resolved: rewritten in PR 36 (issue #34); also issue #35, item 4.

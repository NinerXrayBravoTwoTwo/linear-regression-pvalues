# Agent notes

Bivariate linear-regression library. Read `README.md` and `CHANGELOG.md` before changing public behavior.

## Layout

- `LinearRegression/` is the package project. Package id `LinearRegression.Pvalues`. Version is in that csproj.
- `StatTest/RegressionTest.csproj` is the test project. The assembly name is `RegressionTest` (`InternalsVisibleTo`).
- Both target `net10.0`.
- `global.json` selects the .NET 10 SDK (`10.0.100`, `rollForward: latestFeature`) and Microsoft.Testing.Platform. Open the terminal in this repo so that SDK is the one used.

## Commands

- `dotnet build`
- `dotnet test`
- Coverage: `dotnet test --coverage --coverage-output-format cobertura` (written under `TestResults/`)
- Pack: `dotnet pack LinearRegression/LinearRegression.csproj -c Release`
- Do not set `GeneratePackageOnBuild`. It made `dotnet pack` fail with NU5026.

## Behavior that must stay

- Ordinary bad data returns `double.NaN`. Do not throw for that. The exceptions that do exist are listed in the API overview.
- Fits keep streaming running sums. `Dec` and `Merge` must leave those sums correct. Welford updates are the stable path for data far from zero.
- JSON is camelCase with `schemaVersion` 1. A reload rebuilds the sums. Do not write the sums into that document.
- The only dependency is MathNet.Numerics 5.0.0.
- The license is AGPL-3.0-or-later. Do not change it unless asked.

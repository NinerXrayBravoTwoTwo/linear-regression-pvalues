using System.Text.Json;
using System.Text.Json.Serialization;

namespace LinearRegression;

/// <summary>
///     A closed interval (lower, upper), used for slope, intercept and mean-response confidence
///     intervals in <see cref="StackedRegressionResult" />. Either bound may be
///     <see cref="double.NaN" /> when the interval is undefined.
/// </summary>
/// <param name="Lower">The lower bound.</param>
/// <param name="Upper">The upper bound.</param>
public readonly record struct StackedInterval(
    [property: JsonPropertyOrder(0)] double Lower,
    [property: JsonPropertyOrder(1)] double Upper);

/// <summary>
///     One point on a fitted line, evaluated at a shared-grid x. <see cref="InRange" /> is true
///     when <see cref="X" /> lies inside that level's data range [<c>XMin</c>, <c>XMax</c>];
///     false means the point is an extrapolation (or the range is undefined) and a renderer may
///     fade or clip it.
/// </summary>
/// <param name="X">The shared-grid x (the same value as the parent result's <c>XGrid</c> at this index).</param>
/// <param name="YHat">The fitted ŷ = intercept + slope · x. NaN when the slope or intercept is undefined,
///     or when <paramref name="X" /> is not finite.</param>
/// <param name="MeanLower">Lower bound of the mean-response interval at x (see
///     <see cref="RegressionPvalue.MeanResponseInterval" />).</param>
/// <param name="MeanUpper">Upper bound of the mean-response interval at x.</param>
/// <param name="InRange">True when x is inside this level's observed x-range.</param>
public readonly record struct StackedLinePoint(
    [property: JsonPropertyOrder(0)] double X,
    [property: JsonPropertyOrder(1)] double YHat,
    [property: JsonPropertyOrder(2)] double MeanLower,
    [property: JsonPropertyOrder(3)] double MeanUpper,
    [property: JsonPropertyOrder(4)] bool InRange);

/// <summary>
///     The fitted line and inference for one Z level in a <see cref="StackedRegressionResult" />.
///     Numeric fields follow the same NaN-never-throw rules as <see cref="RegressionPvalue" />.
/// </summary>
/// <param name="Z">The stacking-axis coordinate of this level.</param>
/// <param name="Label">The optional label supplied at fit time; may be null.</param>
/// <param name="N">The number of points, as <see cref="Regression.N" />.</param>
/// <param name="Slope">The fitted slope (same as <see cref="Regression.Slope" />).</param>
/// <param name="Intercept">The fitted y-intercept (same as <see cref="Regression.YIntercept" />).</param>
/// <param name="SlopeStandardError">Same as <see cref="RegressionPvalue.SlopeStandardError" />.</param>
/// <param name="InterceptStandardError">Same as <see cref="RegressionPvalue.InterceptStandardError" />.</param>
/// <param name="SlopePValue">Same as <see cref="RegressionPvalue.PValue" />.</param>
/// <param name="InterceptPValue">Same as <see cref="RegressionPvalue.InterceptPValue" />.</param>
/// <param name="RSquared">Same as <see cref="Regression.RSquared" />.</param>
/// <param name="SlopeCI">Slope confidence interval at the result's confidence level.</param>
/// <param name="InterceptCI">Intercept confidence interval at the result's confidence level.</param>
/// <param name="XMin">The smallest finite x in this level's data, or NaN if there is none.</param>
/// <param name="XMax">The largest finite x in this level's data, or NaN if there is none.</param>
/// <param name="Line">Fitted points on the shared x-grid, in grid order, one entry per grid x.</param>
public readonly record struct StackedLevelFit(
    [property: JsonPropertyOrder(0)] double Z,
    [property: JsonPropertyOrder(1)] string? Label,
    [property: JsonPropertyOrder(2)] double N,
    [property: JsonPropertyOrder(3)] double Slope,
    [property: JsonPropertyOrder(4)] double Intercept,
    [property: JsonPropertyOrder(5)] double SlopeStandardError,
    [property: JsonPropertyOrder(6)] double InterceptStandardError,
    [property: JsonPropertyOrder(7)] double SlopePValue,
    [property: JsonPropertyOrder(8)] double InterceptPValue,
    [property: JsonPropertyOrder(9)] double RSquared,
    [property: JsonPropertyOrder(10)] StackedInterval SlopeCI,
    [property: JsonPropertyOrder(11)] StackedInterval InterceptCI,
    [property: JsonPropertyOrder(12)] double XMin,
    [property: JsonPropertyOrder(13)] double XMax,
    [property: JsonPropertyOrder(14)] IReadOnlyList<StackedLinePoint> Line);

/// <summary>
///     The serializable result of <see cref="StackedRegression.Fit(System.Collections.Generic.IEnumerable{StackedLevelInput}, double, int)" />:
///     a schema version, the confidence level used, a shared x-grid, and one fitted level per input
///     dataset, sorted by Z. Use <see cref="ToJson" /> to hand the result to a consumer such as
///     PythonMathPlot. The JSON shape is documented in docs/stacked-regression-contract.md.
/// </summary>
public sealed class StackedRegressionResult
{
    /// <summary>The schema version written by the current library. This release writes 1.</summary>
    public const int CurrentSchemaVersion = 1;

    /// <summary>
    ///     Creates a result. Prefer <see cref="StackedRegression.Fit(System.Collections.Generic.IEnumerable{StackedLevelInput}, double, int)" />;
    ///     this constructor exists so <see cref="FromJson" /> can rebuild a result.
    /// </summary>
    [JsonConstructor]
    public StackedRegressionResult(
        int schemaVersion,
        double confidenceLevel,
        IReadOnlyList<double> xGrid,
        IReadOnlyList<StackedLevelFit> levels)
    {
        SchemaVersion = schemaVersion;
        ConfidenceLevel = confidenceLevel;
        XGrid = xGrid ?? Array.Empty<double>();
        Levels = levels ?? Array.Empty<StackedLevelFit>();
    }

    /// <summary>Schema version of this result. The current library writes <see cref="CurrentSchemaVersion" />.</summary>
    [JsonPropertyOrder(0)]
    public int SchemaVersion { get; }

    /// <summary>The confidence level passed to <c>Fit</c>, stored even when it is outside (0, 1).</summary>
    [JsonPropertyOrder(1)]
    public double ConfidenceLevel { get; }

    /// <summary>
    ///     The shared x-grid. Every level's <see cref="StackedLevelFit.Line" /> has the same length,
    ///     and <c>Line[i].X</c> equals <c>XGrid[i]</c>. A consumer meshes by connecting the same index
    ///     across adjacent levels.
    /// </summary>
    [JsonPropertyOrder(2)]
    public IReadOnlyList<double> XGrid { get; }

    /// <summary>Fitted levels, sorted by increasing <see cref="StackedLevelFit.Z" />.</summary>
    [JsonPropertyOrder(3)]
    public IReadOnlyList<StackedLevelFit> Levels { get; }

    /// <summary>
    ///     Serialize this result to JSON: camelCase names, stable property order, indented.
    ///     Non-finite numbers (NaN, ±∞) are written as <c>null</c> (see
    ///     docs/stacked-regression-contract.md). Never throws for ordinary NaN data.
    /// </summary>
    public string ToJson() => JsonSerializer.Serialize(this, JsonOptions);

    /// <summary>
    ///     Rebuild a result from JSON produced by <see cref="ToJson" />. JSON <c>null</c> in a numeric
    ///     field becomes <see cref="double.NaN" />. Does not require <see cref="SchemaVersion" /> to
    ///     equal <see cref="CurrentSchemaVersion" />.
    /// </summary>
    /// <exception cref="ArgumentNullException"><paramref name="json" /> is null.</exception>
    /// <exception cref="JsonException">The text is not valid JSON or does not match this shape.</exception>
    public static StackedRegressionResult FromJson(string json)
    {
        ArgumentNullException.ThrowIfNull(json);
        return JsonSerializer.Deserialize<StackedRegressionResult>(json, JsonOptions)
               ?? throw new JsonException("JSON deserialized to null.");
    }

    internal static readonly JsonSerializerOptions JsonOptions = CreateOptions();

    private static JsonSerializerOptions CreateOptions()
    {
        var options = new JsonSerializerOptions
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
            PropertyNameCaseInsensitive = true,
            WriteIndented = true,
        };
        options.Converters.Add(new NonFiniteAsNullConverter());
        return options;
    }

    /// <summary>
    ///     Writes non-finite doubles as JSON null, and reads JSON null as <see cref="double.NaN" />.
    ///     ±∞ also become null, so a round-trip cannot distinguish infinity from NaN.
    /// </summary>
    private sealed class NonFiniteAsNullConverter : JsonConverter<double>
    {
        public override double Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
        {
            if (reader.TokenType == JsonTokenType.Null)
                return double.NaN;
            return reader.GetDouble();
        }

        public override void Write(Utf8JsonWriter writer, double value, JsonSerializerOptions options)
        {
            if (double.IsFinite(value))
                writer.WriteNumberValue(value);
            else
                writer.WriteNullValue();
        }
    }
}

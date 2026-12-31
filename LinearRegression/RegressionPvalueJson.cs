using System.Text.Json;
using System.Text.Json.Serialization;

namespace LinearRegression;

// JSON for RegressionPvalue: the stored points (already linearized for a curve fit), optional ids and the
// built-in curve. FromJson adds those points in order, so the running sums — and therefore the residuals and
// every derived statistic — match the instance that was written. See ToJson / FromJson for the missing-key rules.
public partial class RegressionPvalue
{
    /// <summary>The schema version written by <see cref="ToJson" />. This release writes 1.</summary>
    public const int CurrentSchemaVersion = 1;

    /// <summary>
    ///     Serialize this regression to JSON: camelCase names, stable property order, indented.
    ///     The document is <c>schemaVersion</c>, <c>curve</c>, <c>points</c>, <c>ids</c>.
    ///     <c>points</c> are <see cref="DataPoints" /> (for a curve fit, the linearized coordinates, not the raw
    ///     inputs). <c>ids</c> is JSON <c>null</c> when this instance has no ids, and one string per point when
    ///     <see cref="IdPoints" /> is in use. Derived statistics are not written.
    ///     Non-finite numbers (NaN, ±∞) are written as <c>null</c>, the same rule as
    ///     <see cref="StackedRegressionResult.ToJson" />. Never throws for ordinary NaN or infinite data.
    ///     A sums-only fit has no stored points, so <c>points</c> is empty and <c>ids</c> is null. The sums
    ///     themselves are not in the document (<see cref="CurrentSchemaVersion" /> stays 1).
    ///     <see cref="FromJson" /> of that document is an empty regression: keep the sums, or serialize a
    ///     point-based instance when the points have to round-trip.
    /// </summary>
    /// <returns>The JSON text.</returns>
    /// <exception cref="InvalidOperationException">
    ///     <see cref="Regression.Curve" /> is <see cref="CurveFit.Custom" />. A custom
    ///     <see cref="CurveTransform" /> is a pair of functions and has no JSON form.
    /// </exception>
    public string ToJson()
    {
        if (Curve == CurveFit.Custom)
            throw new InvalidOperationException(
                "A custom CurveTransform cannot be written to JSON. Only built-in curves (linear, exponential, power, logarithmic) have a JSON form.");

        var model = new JsonModel
        {
            SchemaVersion = CurrentSchemaVersion,
            Curve = Curve,
            Points = new List<JsonPoint>(_dataPoints.Count),
            Ids = _idPoints.Count == 0 ? null : new List<string?>(_idPoints.Count),
        };
        foreach (var (x, y) in _dataPoints)
            model.Points.Add(new JsonPoint(x, y));
        if (model.Ids is not null)
        {
            foreach (var id in _idPoints)
                model.Ids.Add(id);
        }

        return JsonSerializer.Serialize(model, JsonOptions);
    }

    /// <summary>
    ///     Rebuild a regression from JSON produced by <see cref="ToJson" />.
    ///     The points are added in order as already-stored coordinates (the curve is not applied a second time),
    ///     then the curve is installed, so the running sums, residuals and derived statistics match an instance
    ///     built from the same stored points. A direct write to a raw sum (<see cref="Regression.Sx" /> and the
    ///     rest) is not in the document and is not restored. A sums-only fit (<see cref="FromSums(double, double, double, double, double, double, CurveFit, double?, double?, double?, double?)" />) writes
    ///     an empty <c>points</c> array, so reading that document does not restore n or the sums.
    /// </summary>
    /// <param name="json">JSON text from <see cref="ToJson" />, or the same shape.</param>
    /// <returns>A new <see cref="RegressionPvalue" />. Not a <see cref="RegressionQValue" />.</returns>
    /// <remarks>
    ///     <para>
    ///     <c>schemaVersion</c> is informational. <see cref="FromJson" /> does not require it to equal
    ///     <see cref="CurrentSchemaVersion" /> and does not store it; <see cref="ToJson" /> always writes
    ///     <see cref="CurrentSchemaVersion" />. A published breaking change to this shape would need a new
    ///     schema version.
    ///     </para>
    ///     <para>
    ///     Missing keys are accepted. A missing <c>curve</c> means <see cref="CurveFit.Linear" />. A missing
    ///     or JSON-null <c>points</c> means no points. A missing or JSON-null <c>ids</c> means this instance
    ///     has no ids. A missing <c>schemaVersion</c> is read as 0 and accepted. A missing <c>x</c> or
    ///     <c>y</c> on a point is 0 (the System.Text.Json default for an absent double, the same caveat as a
    ///     missing value-type field on a stacked result); JSON <c>null</c> for <c>x</c> or <c>y</c> is
    ///     <see cref="double.NaN" />. A null entry in <c>ids</c> is stored as <c>""</c>. Unknown properties
    ///     are ignored. <c>curve</c> is the camelCase name <c>linear</c>, <c>exponential</c>, <c>power</c> or
    ///     <c>logarithmic</c> (any casing), or the enum's integer value.
    ///     </para>
    ///     <para>
    ///     JSON has no NaN or Infinity. <c>null</c> in a numeric field becomes <see cref="double.NaN" />, so a
    ///     round trip cannot tell ±∞ from NaN: an infinite coordinate comes back as NaN.
    ///     </para>
    ///     <para>
    ///     An <c>ids</c> array, when present (including an empty array), must have the same length as
    ///     <c>points</c>. <c>curve</c> of <c>custom</c> cannot be restored.
    ///     </para>
    /// </remarks>
    /// <exception cref="ArgumentNullException"><paramref name="json" /> is null.</exception>
    /// <exception cref="JsonException">
    ///     The text is not valid JSON or does not match this shape: a JSON <c>null</c> document, a wrong JSON
    ///     type, an unknown curve name, <c>custom</c> (the name or the integer 4), or an <c>ids</c> array whose
    ///     length differs from <c>points</c>.
    /// </exception>
    public static RegressionPvalue FromJson(string json)
    {
        ArgumentNullException.ThrowIfNull(json);
        var model = JsonSerializer.Deserialize<JsonModel>(json, JsonOptions)
                    ?? throw new JsonException("JSON deserialized to null.");

        CurveTransform transform;
        try
        {
            transform = CurveTransform.For(model.Curve);
        }
        catch (ArgumentOutOfRangeException ex)
        {
            throw new JsonException(
                "Only built-in curves (linear, exponential, power, logarithmic) can be read from JSON. " +
                "A custom CurveTransform is a pair of functions and is not stored.",
                ex);
        }

        var points = model.Points ?? [];
        var coordinates = new List<(double x, double y)>(points.Count);
        foreach (var point in points)
            coordinates.Add((point.X, point.Y));

        if (model.Ids is not null && model.Ids.Count != coordinates.Count)
            throw new JsonException(
                $"ids has {model.Ids.Count} entries but points has {coordinates.Count}.");

        // Points are already in stored form. Add them with the identity transform, then install the curve,
        // so a curve fit is not applied a second time.
        var result = new RegressionPvalue(coordinates);
        result.RestoreTransform(transform);
        result.RebuildJacobianFromStoredPoints();
        if (model.Ids is not null)
        {
            foreach (var id in model.Ids)
                result._idPoints.Add(id ?? "");
        }

        return result;
    }

    private static readonly JsonSerializerOptions JsonOptions = CreateJsonOptions();

    private static JsonSerializerOptions CreateJsonOptions()
    {
        var options = new JsonSerializerOptions
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
            PropertyNameCaseInsensitive = true,
            WriteIndented = true,
        };
        options.Converters.Add(new NonFiniteAsNullConverter());
        options.Converters.Add(new CurveFitJsonConverter());
        return options;
    }

    private sealed class JsonModel
    {
        [JsonPropertyOrder(0)]
        public int SchemaVersion { get; set; }

        [JsonPropertyOrder(1)]
        public CurveFit Curve { get; set; }

        [JsonPropertyOrder(2)]
        public List<JsonPoint>? Points { get; set; }

        [JsonPropertyOrder(3)]
        public List<string?>? Ids { get; set; }
    }

    private readonly record struct JsonPoint(
        [property: JsonPropertyOrder(0)] double X,
        [property: JsonPropertyOrder(1)] double Y);

    /// <summary>
    ///     camelCase curve names, any casing on read, plus the enum's integer value.
    ///     <see cref="CurveFit.Custom" /> is a defined value and is returned; <see cref="FromJson" /> rejects it.
    /// </summary>
    internal sealed class CurveFitJsonConverter : JsonConverter<CurveFit>
    {
        public override CurveFit Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
        {
            if (reader.TokenType == JsonTokenType.String)
            {
                var text = reader.GetString();
                if (text is not null
                    && Enum.TryParse<CurveFit>(text, ignoreCase: true, out var parsed)
                    && Enum.IsDefined(parsed))
                    return parsed;
                throw new JsonException(
                    $"Unknown curve \"{text}\". Expected linear, exponential, power or logarithmic.");
            }

            if (reader.TokenType == JsonTokenType.Number
                && reader.TryGetInt32(out var n)
                && Enum.IsDefined(typeof(CurveFit), n))
                return (CurveFit)n;

            throw new JsonException(
                "curve must be a built-in curve name (linear, exponential, power, logarithmic).");
        }

        public override void Write(Utf8JsonWriter writer, CurveFit value, JsonSerializerOptions options) =>
            writer.WriteStringValue(JsonNamingPolicy.CamelCase.ConvertName(value.ToString()));
    }
}
